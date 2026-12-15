# Fixed assets module (KlonsP)

Register of fixed assets with accounting and tax depreciation. Tables: see
[database/fixed-assets.md](../database/fixed-assets.md). Code: `Klons2/ClassesP`, `FormsP`; data is in
`KlonsPDataSet`.

## Model: assets are event-sourced

An asset (`P_ITEMS`) is not edited directly. Its state at any date is **rebuilt by replaying its events**
(`P_ITEMS_EVENTS`) in date order (`ItemInfo.FullCalc`):

| Event (`EEvent`) | Meaning |
|---|---|
| `pienuzsk` | Taken into the register: an asset already in use, with its opening values; depreciated from the next month |
| `ieg`, `izv`, `iegeks`, `eks` | Acquired, built, acquired and put into use, put into use |
| `vieta`, `rekat` | Moved to another location / department; re-categorised |
| `parvert`, `kapit` | Revaluation; capital expenditure (increases the depreciable value) |
| `nelieto`, `lieto` | Use suspended (no depreciation) / resumed |
| `likvid` | Disposed (end of the asset's life in the register) |
| `apr` | Virtual calculation point, e.g. the list or report date (not stored) |
| `noliet` | Virtual yearly depreciation row of the asset card (not stored) |

Each event row stores a snapshot of the asset at the event: value before it and the change, accumulated
depreciation, categories, location, depreciation plan, tax values. The item row's `T*` columns hold the state at the date being viewed
(`UpdateItemToDate`). After any change to an asset's events, the asset is recalculated.

## Depreciation

- **Accounting (straight line, monthly).** `EventInfo.RecalcA`, `ItemInfo.FullCalc`.
  - Monthly amount (`RATE_D_MT`) = (acquisition value after the event − sale value) × annual rate of the
    depreciation category (`P_CATD.RATE`, %) / 12, rounded to cents (banker's rounding). It is recomputed at every
    event from the whole value, so a revaluation or capital expenditure changes the amount and the remaining months
    follow. Useful life `MT_TOTAL` = months used + ⌈rest / monthly amount⌉.
  - Depreciation is charged when the replay enters a new month, for the months since the last step, using the state
    before any change in that month: none for the month of acquisition / putting into use, a full month for the month
    of suspension or disposal, none for the month use resumes.
  - The accrual stops at net value 0; the sale value is not kept. By design: the user corrects it with an event (owner, P-3).
- **Tax depreciation is not used (owner, 2026-12-12)**; the code is described for completeness.
- **Tax, per asset (declining balance, yearly).** `FullCalc`: at each completed year the remaining tax value is
  reduced by the tax category rate (`P_CATT.RATE`); the acquisition year counts as a full year. With `TAX_EACH` = 1 a
  remainder ≤ 71.14 EUR (= 50 LVL, most likely the threshold of the former corporate income tax law) and the
  remainder at disposal are written off.
- **Tax, by category (yearly).** `FormP_TaxDeprecYR.CalcYear` from the movement report grouped by tax category, stored
  in `P_TAXDEPRECYEAR`:
  - `KIND` 0 (pool): base = last year's closing value (first year: `P_CATT.VALUE0` if chosen) + the year's
    additions − disposals ± re-categorisations; depreciation = base × rate, or the whole base if it is under 71.14 EUR
    or no asset is left;
  - `KIND` 1 (per asset, e.g. buildings, cars in the template): the sums of the assets' own per-asset values.

## Understanding notes (Tier A)

**Enums: `SomeDataDefsP.cs`, `ClassesP/SomeDataDefs.cs`.** `EEvent` values are the IDs of the `P_EVENTS`
catalogue. `EChColInd` flags name the value columns of an event row; `GetEditableFields` says which of them each event
kind owns. The form refuses edits of other columns, and `FullCalc` overwrites the columns an event doesn't own with the
asset's state, so an event changes only what its kind is about. Opening values (`VALUE_0`, `DEPREC_0`, `TAX_VAL`,
`TAX_VAL_LEFT`) belong only to `pienuzsk` (its months used are derived from `DEPREC_0`); every other kind works with the changes `VALUE_C` / `DEPREC_C`.
States (`EState`) are stored per date in `P_ITEMS.TSTATE`.

**`EventInfo.cs`.** One event (row `DR`) or calculation point (`DR` = null). Naming: `*0` before the event, `*1` after,
`*C` change, `ValueLeft` net value; period fields (`ValueNew` new, `ValueAdd` capital expenditure, `ValueRevalue`,
`ValueExclude` disposal, `ValueRecat` group transfer, `DeprecCalc`, `Tax*Calc`) are the movements since the previous
"apr" point. Rates are float: `P_CATD/P_CATT.RATE` in %, `RATE_D`/`TAX_RATE` stored as fractions (the grid shows %).
`RecalcA` = depreciation plan (above). `UpdateRowFull` writes the snapshot back, only changed columns.

**`ItemInfo.cs` (`FullCalc`).** Input: the asset's events ordered by date, then event kind ID, renumbered (`SNR`),
and calculation points (`Events2`) sorted by date. A point with `LastInDay` comes after that day's events. Each step:
accounting depreciation for the months since the last step (if in use), per-asset tax depreciation for completed
years, then either the event (changes, categories, use state, `RecalcA`, snapshot into the event) or, at a point, the
state and the period movements (reset at "apr" points). `CheckItem` first checks the order of kinds (first event
`pienuzsk`/`iegeks`/`ieg`/`izv`; `ieg`/`izv` → `eks`; changes only in use or suspended; nothing after `likvid`) and
that the value doesn't become negative (`FullCalc` checks the replayed depreciation: not negative, not above the value). `UpdateItemToDate` (asset list) writes the event snapshots and
the `P_ITEMS` T* columns (state at the list date). The statements: `MakeReport_MT` (month ends), `MakeReport_YR`
(31 December), `MakeReport_YR2` + `MakeReportYrMerged` (asset card: events with yearly "noliet"/"apr" rows), turned
into per-period rows by `MakeDataRelative`.

**`Report_Movement.cs`, `EventRepInfo.cs`.** Movement report for DT1–DT2: `FullCalc` with an opening point (end of the
month before DT1) and a closing point (DT2). Simple report: one row per asset, opening = closing − movements. Group
report: rows summed by the grouped codes (category, depreciation category, tax category, department, place, in a
chosen order); an asset re-categorised into another group gets a split point (an "apr" point before the re-categorisation) that moves its values between groups and
gives the old group the movements up to the split; subtotals for "group" codes (`GROUP` = 1, prefix match). Assets with errors are left out silently.

**`FormP_Items.cs`.** The register. All assets are recalculated as of the list date (`SetDate`, at opening too), and
the list shows and filters on the T* columns. Editing rules sit in the `P_ITEMS_EVENTS` table's `ColumnChanged`
handler: `TAX_VAL_C` follows `VALUE_C`, and a change of date, kind, depreciation category, months or values
recalculates the asset. New asset = item + `iegeks`; new event = kind and date, other fields filled from the asset's
state (`InitFields`); "Amortizētās aizstāšanas izmaksas" = a `kapit` event. Statements and cards per asset or for the
filtered list.

**Not commented as Tier A, read for the checks:** `FormP_TaxDeprecYR` (Tier C; P-5), `ItemRepInfo` (P-9).

Depreciation is replayed in `docs/tools/checks/assets_fullcalc_check.py` (a port of `FullCalc`/`RecalcA`).

## Reports

- **Movement report** (`Report_Movement`, `FormPRep_Movement`): opening value, additions, revaluations, capital
  expenditure, disposals, depreciation and closing value, per asset or grouped by category, department or location.
- **Asset cards** and the **tax depreciation reports** (per asset, per category, per year).

## Helpers and dialogs (Tier B)

- **Placeholder rows.** In the five code tables (asset categories, depreciation and tax categories, departments,
  places) ID 0 is "Nenoteikts". The "new asset" dialog doesn't require these, so an unchosen one becomes "not set".
- **Dialogs.** "New asset" (`FormP_Items_New`) asks for number and name, and optionally the acquisition (`iegeks`
  with document, date, positive value); "new event" (`FormP_Items_NewEvent`) asks only for the kind and date. The
  asset form creates the rows and recalculates.
- **Loading** (`DataLoader`): everything is loaded in full on the first use of a fixed-asset menu (`CheckData`).
- **IDs** (`DataTasks.SetNewIDs`): added rows carry negative IDs until the save replaces them from the generators.

## Known issues

See [ISSUES.md](../ISSUES.md): P-1 … P-18. The most important: P-2 (fixed: a taken-over asset starts from its
opening values and is depreciated from the next month), P-13 (fixed: "Amortizētās aizstāšanas izmaksas"), P-4 (fixed: grouped
movement report at re-categorisation) and P-15 (fixed). All fixed-asset issues are fixed (2026-12-14) except P-3 (by design) and P-6 (deferred); P-14 only refuses over-removal (owner).

**Owner answers (2026-12-12):** depreciation starts after "nodots ekspluatācijā" or "iegādāts un nodots
ekspluatācijā" (P-2). Tax depreciation is not used, so the tax-only issues are Low. The sale value only lowers the
monthly amount; depreciation continuing after the planned life is corrected by the user with an event (P-3).
