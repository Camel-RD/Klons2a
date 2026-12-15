# Salary module (KlonsA)

Payroll for Latvian employers. It covers personnel records, work-time accounting, salary calculation with all
statutory taxes, payouts, and the EDS (VID) reports. Tables: see [database/salary.md](../database/salary.md).
Terms: see [glossary.md](../glossary.md#salary-module).

Code: `Klons2/ClassesA` (engine), `ClassesARep` (report builders), `FormsA`, `FormsA_rep`. Data is in
`KlonsADataSet` / `KlonsARepDataSet`.

## Data model in one picture

```mermaid
flowchart LR
    P[A_PERSONS\nemployee] --> PR[A_PERSONS_R\ntax data by date]
    P --> POS[A_POSITIONS\npositions] --> POSR[A_POSITIONS_R\nterms by date]
    P --> EV[A_EVENTS\nhire, dismissal, vacation, sick leave]
    P --> UM[A_UNTAXED_MIN\nby date]
    PL[A_TIMEPLAN_LIST\nwork plans] --> TS[A_TIMESHEET_LISTS / _R / A_TIMESHEET\ntimesheets]
    POS --> TS
    TS --> SS[A_SALARY_SHEETS / _R\nsalary sheets]
    POSR --> SS
    PR --> SS
    EV --> SS
    RATES[A_RATES\nstatutory rates] --> SS
    SS --> PAY[A_PAYLISTS / _R\npayout lists]
    SS --> REP[VSAOI report, employee reports\nEDS XML]
```

Several design choices follow from the domain:

- **One employee can hold several positions.** Pay and time are recorded per person-position (`IDP` + `IDAM`). Taxes,
  however, are computed **per person**, because reliefs and the income-tax threshold apply to the person's total
  income.
- **Personal tax data and position terms are versioned by date.** `A_PERSONS_R.EDIT_DATE` and `A_POSITIONS_R` rows
  each apply from their date onwards. If a change happens within a month, the calculation splits the month into
  sub-periods (`CalcRInfo`, `PeriodInfo`).
- **Statutory rates live in data, not code.** Social insurance, IIN rates, untaxed minimum, reliefs and minimum wage
  come from `A_RATES` rows, each with an effective date. The progressive-rate period 2018–2024 and its threshold are
  the exception: they are in `PayFx`.

## Workflow

1. **Choose the working period** (`FormA_DataLoad`, *Atlasīt datus*). Sheets, timesheets and pay lists are loaded for
   a year/month range only, and new documents can only be created inside that range. Persons, events and code lists
   are always loaded in full. At database open, the last `LoadMonths` months are loaded automatically
   (`ClassesA/DataLoader`, run lazily from `Form_Main.ShowFormA`).
2. **Personnel.** Employees, positions with their terms, recurring additions and deductions, and events
   (`FormA_PersonsR`). Sick-leave certificates and the tax-book data (untaxed minimum, dependants) can be imported
   from EDS XML (`eds_dn_lapas_import`, `nm_e_gram_import`). Each import proposes changes that the user confirms.
3. **Work time.**
   - Work plans (`A_TIMEPLAN_LIST`) get a monthly calendar (`FormA_Plan`, `CalendarMonthInfo` with `A_HOLIDAYS`).
   - Timesheet templates assign person-positions to sheets.
   - `FormA_TimeSheets` creates the month's timesheets from the templates. `FormA_TimeSheet` holds planned and actual
     day codes and hours, filled from the plan and checked against the events.
4. **Salary calculation.**
   - Salary sheet templates group person-positions into sheets. `FormA_SalarySheets` creates the month's sheets
     (`DataTasks.MakeSalarySheetsFromTemplate`).
   - An *interim* sheet (starpaprēķins) ends before the month end. It is used for vacation pay or for final pay on
     dismissal, and is excluded from VID reports.
   - `FormA_SalarySheet` recalculates rows (`DataTasks.CalcSalarySheetRow`) or the whole sheet (`CalcSalarySheet`).
5. **Payouts.** Payout list templates and `FormA_PayLists` fill each person-position's amount still to pay from the
   calculated sheets (`PayListCalcInfo`, `DataTasks.FillPayList*`). Partial payments are supported:
   - non-payable items (pension-fund and insurance contributions) count first;
   - IIN is attributed to the part actually paid;
   - the "partly paid calculations" view shows the split.

   Payouts to non-employees (royalties, services) use the separate FP lists (`FormA_FpPayLists`, `A_FP_PAYLISTS*`).
6. **Reports to VID.**
   - Monthly social-insurance and IIN report (`FormARep_VSAOI`).
   - Report on employees (`FormARep_Zinas`).
   - Notification of amounts paid to natural persons (`FormARep_IINK`).

   Each can be printed or exported as EDS XML.

## Calculation pipeline

```mermaid
flowchart TB
    A[SalarySheetRowSetInfo\nall rows of one person this month] --> B{one position?}
    B -- yes --> C[SalaryCalcInfo.FillRow]
    B -- no --> D[SalaryCalcTInfo.FillRow\ntotal row]
    D --> C2[SalaryCalcInfo per position]
    C --> E
    C2 --> E[pay parts per position]
    E --> E1[WorkPayCalcInfo: salary / hourly pay,\nnight, overtime, holiday surcharges, piecework]
    E --> E2[AvPayCalcInfo: average earnings]
    E2 --> E3[VacationCalcInfo: vacation pay,\nsplit by month]
    E2 --> E4[SickDayCalcInfo: employer sick pay\n75% days 2-3, 80% days 4-10]
    E --> E5[BonusCalcInfo: additions / deductions]
    E1 & E3 & E4 & E5 --> F[CalcRInfo: rates and reliefs of the period]
    F --> G[PayFx: social insurance, IIN, cash\non the person's total]
    G --> H[SplitAndRound / PayFxA:\nback to positions and pay components]
    H --> W[WriteData to A_SALARY_SHEETS_R\n+ history snapshot]
```

### Tax arithmetic (`PayFx`)

Income is split into three parts, each treated differently:

- `Pay`: taxable and subject to social insurance;
- `PayNs`: taxable, but not subject to social insurance;
- `PayNt`: not taxable.

The employee's social insurance is `DNS = Pay × rate`. Income tax depends on the period:

- **Up to 2017, and from 2025:** one IIN rate on `Pay + PayNs − DNS − reliefs`.
  - From 2025 that is 25.5% on all monthly income of employees insured in Latvia. The 33% rate above 105 300 EUR a
    year is settled outside the monthly withholding.
  - Employees with a foreign A1 certificate are not modelled (ISSUES A-2, deferred: needs research).
- **2018–2024, with a tax book:** 20% up to 1 667 EUR a month, 23% above.
- **2018–2024, without a tax book:** a separate formula (ISSUES A-1; owner: the rule of that time).

Finally, `Cash = income − DNS − IIN`.

`GetPayByIncCash*` runs the calculation backwards: it finds the gross amount for a wanted net amount. This is used
for additions agreed as a net amount.

**Understanding note (`PayFx`).**
- *Inputs:* the three income parts, available reliefs (`IinEx`, from `CalcRInfo.ExDivided`), rates as fractions
  (`Ir`, `Ir2`, `Sr`), the threshold `IM` and the flags `HasProgressiveIIN` (2018–2024) and `HasTaxDoc`.
  In single-rate periods `CalcRInfo` sets `Ir2 = Ir`; several formulas depend on that.
- *Forward:* `CalcIIN`/`CalcAll` unrounded (used inside proportional and iterative work), `CalcIINAndRound`/
  `CalcAllAndRound` rounded to cents (pay slip). With a tax book above the threshold, DNS and all reliefs come off
  the lower band; reliefs that exceed it reduce the upper band's tax at `Ir`. `UsedIinEx` reports how much relief
  was actually used.
- *Inverse:* `GetPayByIncCash*` (bonus agreed net, `BonusCalcInfo`) returns the new total gross. `IncPayByIncCash*`
  (partial payout, `PayListCalcInfo`) takes the same fraction of all unpaid parts and returns the net covered.
  Both walk through zones in which net cash grows linearly with gross: reliefs still cover the base → below the
  threshold → (tax book only) reliefs still cancel the tax above the threshold → top rate. Checked numerically
  against the forward formula: correct for the single rate and for progressive-with-tax-book `GetPayByIncCashB`.
  Without a tax book `GetPayByIncCashA` is used (exact with `Ir2`). A remainder of only untaxed pay is paid directly (`IncPayByIncCash`).
- *Splitting:* `SplitAndRound` divides a total's DNS by insured pay and IIN/reliefs/cash by the IIN base, makes the
  cents add up, and recomputes each part's IIN as the remainder, so `Cash = income − DNS − IIN` holds per part.
- *Unused:* `GetPayByIncCashC`, `IncPayByIncCashC`.

### Person-level calculation (`SalaryCalcTInfo`)

**Understanding note.**
- *Purpose:* calculates one person in a salary sheet. One position: delegates to `SalaryCalcInfo`. Several
  positions: the KOPĀ row is the person, the position rows get their shares.
- *Why person-wide:* social insurance, reliefs, the IIN threshold and net-agreed bonuses are per person and month,
  not per position. So pay is computed per position, taxes on the total, and the taxes are split back with exact
  cents (social insurance by `MakeExactSum`; IIN, reliefs and cash by `PayFxB` and `MakeExactIINExSplit`).
- *Order* (bonuses can be a % of earlier results, so the order is part of the rules): work pay → rates and reliefs
  → fixed and %-of-salary bonuses → average-pay days, sick pay, vacation → %-of-pay bonuses → social insurance →
  net-agreed bonuses (may change gross, so social insurance again) → IIN → split → %-of-net bonuses → advances and
  payable amounts.
- *Version:* a new calculation always uses calculation version 2; report mode uses the version stored on the row.
- *Reads/writes:* reads the sheet rows, events, timesheets, rates (`CalcRInfo`) and bonuses (`SALARY_PLUSMINUS`);
  writes every position's `SalaryInfo` and, for several positions, the KOPĀ row (`WriteData`).
- *Old periods:* A-11 (NoSAI in the 2018–2024 threshold income; owner: not fixed).
- *Unused:* `Summ1`, `SummForAvPayCalcBruto`, `CheckPlusFromEnd`, `FillLinkedRow`, `CalcAvPay`.

### Position-level calculation (`SalaryCalcInfo`)

**Understanding note.** One calculator per position row. It has two uses:
- *Single-position person:* `FillRow` does the whole calculation on the row (same order as `SalaryCalcTInfo`):
  pay, bonuses, vacation/sick, social insurance, net-agreed bonuses, IIN, and the tax split over components
  (`PayFxA`).
- *Position of a multi-position person:* `SalaryCalcTInfo` calls its parts. `CalcRR` and `CalcSAI` work per
  position, IIN is not computed per position. Instead `FillRowFromParentA` takes the position's IIN share and
  `FillRowFromParentB` the payable amounts.
- *NP additions* are taxable but not paid out in cash: employer-paid pension fund and life insurance (PF; LI = with savings, HI = without savings)
  (always), and additions marked not payable ("Izmaksājama" unticked, `IS_PAID = 0`), e.g. gifts. They are taxed,
  then added to the deductions after IIN (as the manual says), so the payout doesn't include them. PF/LI/HI count
  as NP whatever the flag says. In pay lists, their untaxed parts (`PFNT`, `LINT`, `HINT`) are settled first in a
  partial payout ("Neapl.iemaks.PF"); the taxed parts go with the taxed pay. For several positions each position carries its share.
- *Risk duty (URN):* split equally between positions, each share rounded.
- *Notes:* A-11 (2018–2024 NoSAI, not fixed); `PAY0` (`CalcPay0`) is the cash pay if the income were only the not-paid part; nothing reads it, and the two copies differ (A-19, deferred).

### Operations (`DataTasks`)

**Understanding note.** A static toolbox used by the forms; little calculation of its own.
- *Creating from templates:* salary sheets, timesheets and pay lists are created from their templates (sagataves).
  Each refuses to create a month twice for the same position. Salary sheets are all set up before any is created,
  then calculated. Timesheets get fact rows whose day codes come from the plan and then from the events
  (`CheckDarbaLaiksEvents`). Pay lists are saved straight away, because the stored procedures that fill them read
  the saved rows.
- *Day codes:* the events (employment, vacation, sick leave) decide a day's code unless both the event code and the
  user's code are changeable; hours follow the plan on working days and are 0 otherwise.
- *Pay lists:* step A takes balances owed (`SP_A_PAY_SALDO_*`: net pay from full-month sheets up to the payment date,
  interim sheets as advance) and splits the amount paid into salary, advance and withholdings. Step B
  (`SP_A_PAY_MATCHLISTS_*`) finds which sheets the payment settles and lets `PayListCalcInfo` split the tax by period.
- *IDs:* new rows carry negative temporary IDs. `SetNewIDs` replaces them from the Firebird generators just before
  saving.

### Sheet rows (`SalarySheetRowInfo`)

**Understanding note.** Set-up for one sheet row: person and position data versions over the month, the
position's single timesheet row, the person's events, and checks (data present, rate type not switched during a
vacation, plans for the months a vacation advance covers). Previous month's row (`GetPrevRow`) comes from the final
sheet of the previous month. Additions/deductions belong to the person's KOPĀ row (or the only row);
`CheckAlgasPS` syncs them with the employee's data: adds missing ones, updates and deletes those from definitions.

**Row sets (`SalarySheetRowSetInfo`).** A person's rows are linked across all sheets with the same period. With one
position, that row is the person's row. With several, a KOPĀ row in the period's totals sheet carries the person's
totals and additions (`IDSX` links positions and additions to it). Switching between the two cases moves the
additions to the row that is kept (`CheckLinkedRows`).

### Events (`EventsInfo`, `PeriodInfo`)

**Understanding note.** A person's events become periods: employment (hire–dismissal; `Item1`/`Item2` are the two
events), positions held, vacations (codes 100–199) and sick leave (200–299). Checks: order and dates, events within
employment (vacation and sick leave wholly inside it), a position for every employed person. For a month, each day is then marked for the
person and each position (not employed / employed / vacation / sick; sick wins over vacation) together with the
event kind; these marks drive the timesheet day codes. On a position, vacation/sick days are marked only where it was held.
`PeriodInfo` is the interval toolbox behind this (versions in force, intersection, subtraction, day marking).

### Sick pay (`SickDayCalcInfo`)

**Understanding note.** Employer-paid sick pay for sheet A leaves, paid in the sheet of the month the leave ends (owner: intended, so a sick sheet that might still
change is not paid early): day 1
unpaid, days 2–3 at 75 %, days 4–10 at 80 % of the average day rate (Aggregated: calendar-day rate), for the planned
work days of the leave (owner: the tiers run over work days; weekday holidays don't count). Sheet B days are
paid by the state and only matter for reliefs. Several positions: counted once for the person, then shared by hours.
A leave that started the month before continues from that part's work days. Both rules (and weekday holidays not
counting) are calculation version 3; older rows keep the previous counting (see *Calculation versions*).

### Partial payouts (`PayListCalcInfo`)

**Understanding note.** The matching procedures settle a payout against the person-position's sheets, oldest first,
and return at most two partly settled sheets (R1/R2 = share of the sheet's pay). `Calc2` splits a partly settled
sheet: if the rest fits, the whole remainder; else `SettledAt(earlier + this) − SettledAt(earlier)`, where `SettledAt`
follows the settling order (owner): the NP parts first (PF/LI/HI, gifts and other additions not paid in cash, taxed as
the first income), then a proportional part of the rest (`Calc1`, `PayFx.IncPayByIncCash`). What earlier payouts
settled is traced by replaying that order for their net amount. The result goes to the pay-list row's `_1`/`_2`
columns (pay, reliefs, DNS, IIN); earlier payouts are summed from those columns. The last payout of a sheet takes
the remainder, so per-sheet totals are exact; the split between payouts decides the IIN per month.
Net pay vs cash (owner): the sheet's PAY is net income (income − DNS − IIN, the NP parts' net value included); PAYT
= PAY + ADVANCE − MINUS_AFTER_IIN is the cash. The withholdings (MINUS_AFTER_IIN, which include the NP gross;
WITHHOLD_FROM_PAY is not used) are settled before the cash in `FormA_PayLists`, so a payout's matched PAY is its cash
plus the withholdings it settles; `SP_A_PAY_SALDO_*` return PAY, IIN, ADVANCE and WITHHOLDINGS separately.


### EDS imports (`nm_e_gram_import`, `eds_dn_lapas_import`)

**Understanding note.** The XML model classes are generated (`nm_e_gramatinas.cs`, `eds_dn_lapas.cs`); the logic is
in the `*_import.cs` files (owner); the forms `FormA_Persons_DN_lapas` and `FormA_UntaxedMinimumImport` write the
accepted changes, `FormA_Persons_Egr` only shows the comparison; the user enters the changes in the persons' tax data
(A_PERSONS_R) by hand (intended). Persons are matched by personal code (the code is restored to `DDMMYY-NNNNN`),
or by name among persons without a code; ambiguous matches count as missing. Both importers check that the file's
period covers the requested one and cut stored and EDS data into common periods.
- *Tax books* (`EGrmUntMinImporter`): `GetUntMinResult` proposes A_UNTAXED_MIN rows (forecast untaxed minimum and
  higher-rate mark), written by `FormA_UntaxedMinimumImport`; `GetEgrResult` only shows where the stored tax book,
  dependants, extra relief or pension differ (`FormA_Persons_Egr`). An EDS file has one entry per person with all
  of that person's changes (owner).
- *Sick leave* (`EdsDNLapasImporter`): open and closed certificates; consecutive ones of the same type are joined.
  Proposes new events or a new end date for an event of the same type; other differences go to a mismatch list.
  An open certificate ends yesterday.

### Timesheet grid (`DLJoinView`)

**Understanding note.** The grid's data source (owner: presentation): a JoinView over TIMESHEET, one set of rows per
person-position (plan, plan night, fact, fact night, overtime). A fixed plan's rows are shared by everyone on that
plan and month and only shown; an individual plan is a copy of the plan's rows (kinds PlanIndividual*) owned by the
person-position. It is not only glue: `AddNew`, `EditCurrent` and `DeleteRowSet` create, change and delete the
TIMESHEET_LISTS_R and TIMESHEET rows from the edit dialog; changing the plan of an individual-plan row reloads the
individual plan from the new plan.

### Employee card (`Report_PersonData`)

**Understanding note.** Report ReportA_Kartite_1 from `FormA_PersonsR`: the person's latest data, rates and
reliefs today (`CalcRInfo`), each position with the history of its pay terms (POSITIONS_R versions), the history
of status changes (PERSONS_R versions) and of rates and reliefs (dates of hires, versions, general rate changes
and untaxed-minimum rows), and all events. Read-only.

### Salary sheet form (`FormA_SalarySheet`)

**Understanding note.** Rows of one sheet (a total sheet is read-only) and their additions/deductions; recalculates a
row or the sheet through `DataTasks`, and keeps history snapshots: before a recalculation or restore is saved, the
stored version is copied to A_SALARY_SHEETS_R_HIST if it was calculated at least `SalaryCalcHistoryInterval` days
ago (a version that stood a while, not every quick recalculation). Restore copies a snapshot back (several
positions: all of the person's rows, checked to add up). The breakdown menus recalculate the person in report mode
and show one calculator (average pay, sick pay, vacation, work pay, tax split); nothing is saved.

### Timesheet form (`FormA_TimeSheet`)

**Understanding note.** The grid over `DLJoinView`. Shared plan rows are read-only; individual plan, fact, night and
overtime days are edited as "code hours" (typed or from a right-click menu); a code that cannot have hours clears
that day's hours, also on the night/overtime rows. Typing a total into K1 of a fact row (or Ctrl+F1) spreads the hours
over random plan work days and marks the rest B (owner: an undocumented shortcut for not marking absent days
one by one). Menus reset day codes to the plan and the events, or fill fact hours
from the plan (`DataTasks.CheckDarbaLaiksEvents`), for the sheet or one person; resetting codes also wipes days marked
by hand (owner: intended; run it before marking other days by hand, then check by hand).

### Pay lists form (`FormA_PayLists`)

**Understanding note.** Lists and their rows. A row holds what is owed (PAY0, ADVANCE0, WITHHOLDINGS0, from step A)
and what is paid now (PAY, ADVANCE, WITHHOLDINGS, TPAY = cash); editing TPAY splits it back (salary first), editing
the parts recomputes TPAY, and a changed PAY re-runs step B for the row. Recalculation runs step A, saves, then step B
(its procedures read the saved lists), list by list in date order. Reports: the list, and for a row the sheets its
payment settles and the tax split. A person always has at least one position (the person forms ensure it).

### Codes and enums (`SomeDataDefsA` in Klons2.DataSets, `SomeDataDefs`)

The salary enums are defined in `Klons2.DataSets/Classes/SomeDataDefsA.cs` (the copy at the top of
`SomeDataDefs.cs` is commented out). `SomeDataDefs` holds the rules on them: day-code display and parsing, which fact
codes are work/vacation/sick days, which the user may change or give hours, which fact fits which plan, the code an
event implies (only vacation and sick leave set timesheet codes; absence, business trip and average-pay days
are marked by hand, their events are optional records), the default fact for a plan code, and the
percentage bases allowed per addition type ("no summas IIN aprēķinam" = the IIN base after the reliefs used,
applied right after the IIN step).

### Salary types (`ESalaryType`, `POSITIONS_R.RATE_TYPE`)

From the owner (2026-12-11). Each position has a contract type:
- **Month** (fixed monthly pay): the same pay every month, whatever the number of work days and holidays.
- **Day** and **Hour**: rate × days or hours worked.
- **Aggregated** (summētais darba laiks, pay per hours worked over a reference period): work pay and average pay are
  calculated differently from the other types; for example, vacation uses the calendar-day average rate.
- **Piece** (gabaldarbs or akorda darbs, piecework): pay by units of work done (piecework catalogue, A_PIECEWORK).

The monthly norm (planned days and hours of the month, holidays included) turns a monthly pay into a day rate (so a
full month, holidays paid as S days, gives exactly the monthly pay) and hour rates for bonuses such as night and
overtime work (`SalaryInfo.GetRateDefs`, `WorkPayCalcInfo`): Month hour bonuses = monthly pay × % / planned month hours. Aggregated and Piece
positions are paid for hours worked; their days without work are paid at average earnings (Aggregated: the
calendar-day rate).

### Calendar and timesheet counting (`CalendarMonthInfo`, `TimeSheetRowSetList`, `DateList`)

**Understanding note.** Work-time plans are generated per month from the weekday rule (5- or 6-day week) and the
holiday calendar (A_HOLIDAYS): the day kinds follow the holidays, the hours don't. Planned hours are mainly the
basis for paying days without work time at average earnings, so holidays keep their hours on purpose, and the
shortened pre-holiday day is entered as a full day in plan and fact (8 hours although 7 are worked) so that the
hour not worked is paid (both intended, A-36).
Average pay includes holidays, in the pay and in the day/hour counts. Timesheets copy the plan and
add the facts; `TimeSheetRowSetList` then counts planned time, actual time, days paid at average earnings (with their
planned hours), sick-pay tiers and vacation days. Weekday holidays inside a vacation are paid as vacation days
(intended). A weekday holiday inside a sick leave A keeps the holiday code and is paid as a holiday (owner). The
sick-pay tiers run over the work days of the sick leave (intended).

### Rates and reliefs (`CalcRInfo`)

**Understanding note.**
- *Rates* come from the A_RATES row of the month and the person's status at the start of the first employment
  period (pensioner, service pensioner, prisoner decide the social-insurance rates).
- *Reliefs* (only with the tax book): untaxed minimum (none for pensioners; 2018–2024 the differentiated amount
  from VID), dependants, and one special relief (the largest of disability, repressed, national resistance).
  Monthly amounts are pro-rated by employment days, without state-paid sick leave days (owner: intended, A-28).
- *Stages:* ExMax2 (what the row may use) → ExDivided (the row's share) → ExCorrect (what was used, reduced in a
  reverse order of use: expenses and additional reliefs first, untaxed minimum last). The salary row stores the available (`*0`) and used amounts.

### Tax split to components and positions (`PayFxA`, `PayFxB`, `BonusCalcInfo`)

**Understanding note.**
- *Additions/deductions* (`BonusCalcInfo`): fixed amounts or % of a chosen base, applied at fixed points of the
  calculation (see `SalaryCalcTInfo`). Types: taxed, untaxed, after-tax deduction, net-agreed (gross found from the
  wanted net), pension fund and life insurance parts. A taxable gift (not paid in cash, IS_PAID = 0) should be
  entered as net-agreed ("Aprēķins no neto uz bruto"), so its income part is the gift plus the taxes it triggers;
  entered as a plain taxed addition it adds to income and to WITHHOLD_FROM_PAY and the employee's cash bears its taxes
  (owner). NoSAI, author's fees and before-IIN deduction are retired
  (`TP3 = 0`; old rows are ignored). Shared rows of a multi-position person are divided equally (fixed) or by each
  position's base (%), the first or last position taking the rounding cent.
- *Tax split* (`PayFxA`): components are added to a running total one by one, and each gets the change in DNS,
  reliefs, IIN and cash. The order (salary, early bonuses, average-pay days, sick pay, vacation, later bonuses)
  decides which component gets the reliefs and the lower band. Block A vacation gets an information row only.
- *Several positions* (`PayFxB`): the same on the person total; each component's tax is then split to the
  positions (DNS by insured pay, IIN/reliefs/cash by IIN base, exact cents). Each position's IIN is the sum of its
  shares; `MakeExactSplit` then divides the relief kinds so that rows and columns both add up.
- *What must add up* (nothing checks it): each component's per-position amounts add up to the person amount; the
  split total's DNS and IIN equal TotalSI's because the formulas are the same as `SalaryCalcTInfo.CalcIIN`; the
  parts' used reliefs add up to TotalSI's (else `MakeExactSplit` throws). `Parts[i].IIN` is the position row's IIN on
  the sheet, the row's DNS comes from `CalcSAI`; the two DNS splits can differ by a few cents (the parts round once
  per component). The split works on the reliefs the row actually used (callers set `IinEx` after `CalcIIN`). Post-IIN items
  (`DoPayFxB_BonusSimpleAdd`) are added after the rows are filled and only show in the display.
- *Single position:* PayFxA is display and vacation report only; the row's IIN comes from `SalaryCalcInfo.CalcIIN`.
- Untaxed additions can't take the after-IIN base (only deductions use it). Vacation pay counted into income is never negative (owner, A-66); the advance from next month's
  projected cash is handled outside the split (`_VACATION_ADVANCE_*`).

### Rounding

Amounts are rounded with `KlonsData.RoundA` (half away from zero). When a person's total is split back to positions
or pay components, the remainders are redistributed (`MakeExactSum`), so the parts' DNS, cash and reliefs add up to
the total to the cent; IIN adds up as long as the parts' income adds up to the total's.

### Average earnings (`AvPayCalcInfo`)

- **History:** `SP_A_AVPAYCALC_01`: per month, the person's row on the month-end totals sheet (the single position row
  or the KOPĀ row; they carry `IDST`, the other position rows don't), plus `A_PASTDATA` for months before the program.
- **Window:** the 5 previous months plus this month's own figures; without days, hours or gross there, months 7..12
  back; without those, minimum-wage rates. Rates: pay / hours, pay / days worked, pay / planned work days
  ("calendar day" rate, used for Aggregated positions). Pay is `_FORAVPAYCALC_BRUTO` (time and piece pay incl. the
  part priced at average earnings, plus additions marked for it). This month is in the window on purpose: a person
  who started this month also gets this month's vacation/holiday pay (owner, A-70).
- **Several positions with Aggregated/Piece:** `WorkPayCalcTInfo` prices the person's average-pay time once and splits
  it by hours; that path fails (A-68, not used so far). One average calculation for all positions is intended (owner).

### Vacation pay (`VacationCalcInfo`)

- **Purpose:** vacation pay for the sheet period, priced at average earnings (`AvPayCalcInfo`): the day rate, or the
  calendar-day rate for aggregated working time. Compensation for unused vacation on dismissal always uses the
  calendar-day rate. (Labour Law: vacation is paid at average earnings, before the vacation starts; the article
  references still need checking.)
- **Inputs:** paid-vacation events (`A_EVENTS`, `DATE3` = payment date) that overlap the period or are paid in it;
  dismissal events in the period (`DAYS`, or `DAYS2` from calculation version 1); planned days and hours from the
  timesheets, for this month and for following months; the previous period's row (`_VACATION_*_NEXT`).
- **Blocks:** B = all vacation used this month (taxed this month); A = the part of B paid earlier (information;
  the earlier advance is netted off the payout); C = paid now for later months, kept per month; D = compensation.
  A vacation event without a payment date gets no pay. Days are plan work days marked as paid vacation, including weekday public holidays: holidays inside a vacation are
  paid as vacation days on purpose; the days *used* for the vacation balance are entered by hand in the event (`DAYS`). Pay = rate × days, rounded to the cent per
  vacation piece.
- **Taxes:** A, B and D get only DNS here (`RateDNSN` of the piece's date range); their IIN comes later in
  `PayFxA`/`PayFxB` with the rest of the month. C gets DNS, IIN (reliefs from `ExMax2`, none in progressive-rate
  periods) and net cash here, separately for each month, because each month has its own rates.
- **Outputs:** `WriteTo` fills `_VACATION_PAY/DNS/IIN_PREV` (A), `_CURRENT` (B + D), `_NEXT` (C), `_COMP` (D) and
  `_VACATION_ADVANCE_PREV`. `SalaryCalcInfo`/`SalaryCalcTInfo` then net the earlier advance off and set
  `_VACATION_ADVANCE_NEXT = _VACATION_CASH_NEXT`.
- **Several positions:** the person total is calculated first and is meant to be split by hours (equally for D). As
  `SplitToPositions` gives each position its own counted time and pay share, the shares adding up to the person's
  amount; block C's taxes are split into the positions' block C rows.
- **Dead parts:** `IINReverse` is never set (`_VACATION_IIN_REDUCE_NEXT` is always 0); `SumTotals`, `PrepareListB`
  and the `caldays` counter are unused.

## Sick leave during a vacation

Sick leave may overlap a vacation; on those days the sick leave counts (`EventsInfo.MarkDays` marks it on top) and is
paid as sick leave. Owner: intended, the vacation is spoiled by the illness; the vacation days used are reduced by the
number of sick days by hand.

## Key classes

| Class | Role |
|---|---|
| `ClassesA/DataLoader` | Lazy load of salary data for the chosen period |
| `ClassesA/DataTasks` | Creating sheets, timesheets and pay lists from templates; calculating sheets; filling pay lists; event checks; IDs |
| `SalarySheetInfo`, `SalarySheetRowInfo`, `SalarySheetRowSetInfo` | Sheet / row / a person's rows set up for calculation |
| `SalaryCalcInfo`, `SalaryCalcTInfo` | Calculation of a position row / of a person's total |
| `WorkPayCalcInfo`, `AvPayCalcInfo`, `VacationCalcInfo`, `SickDayCalcInfo`, `BonusCalcInfo` | Pay components |
| `CalcRInfo`, `PayFx`, `PayFxA`, `PayFxB` | Rates and reliefs; tax arithmetic; distribution to components |
| `PayListCalcInfo` | Payout amounts and partial payments |
| `CalendarMonthInfo`, `PeriodInfo`, `DateList`, `EventsInfo`, `TimeSheetRowSetList` | Calendar, periods and work time |
| `eds_dn_lapas*`, `nm_e_gram*` | EDS XML models and importers (sick leave, tax books) |

## Known issues in this module

See [ISSUES.md](../ISSUES.md): A-1 to A-84.

### Calculation versions

`A_SALARY_SHEETS_R.CALC_VER` selects rule variants (owner, 2026-12-14). New sheet rows and every (re)calculation get
`KlonsData.CalcVersion` (now 3; a changed result can be restored from the row history); report mode uses the stored
value, so a report of an older row shows its own rules. Version-dependent code is marked with `KlonsData.VersionRef(n)` (find
it from its callers). Code without a salary row uses the current version. Variants: 0 – the 2018–2024 untaxed minimum
rule (`CalcRInfo`) and the vacation event's `DAYS`; < 2 – the old IIN formula without a tax book; 3 – sick pay
(weekday holidays don't count, a leave from the previous month continues from its work days) and, in the multi-position
path, the positions use the person's version (before 3 they ran as 0). The timesheet holiday code in sick leave A
(`CheckDarbaLaiksEvents`) follows the current version.

