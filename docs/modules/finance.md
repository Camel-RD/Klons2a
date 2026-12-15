# Finance module (KlonsF)

The finance module is a double-entry general ledger built for Latvian small businesses. Besides the usual ledger,
balance sheet and P&L, it covers:

- the **VAT return** and its annexes;
- the **income/expense journal** that natural-person taxpayers (farms, sole traders) must keep;
- the cash book and cash orders;
- debtor/creditor settlement;
- payment orders for internet banking.

Tables: see [database/finance.md](../database/finance.md). Terms: see [glossary.md](../glossary.md).

## Core idea: a document with balanced five-dimensional postings

```mermaid
erDiagram
    F_OPSD ||--o{ F_OPS : "DOCID"
    F_OPSD }o--|| F_DOCTYP : "type"
    F_OPSD }o--o| F_PERSONS : "partner CLID / settlement person CLID2"
    F_OPS }o--|| F_ACP21 : "AC11/AC21 balance, AC12/AC22 cash flow"
    F_OPS }o--o| F_ACP23 : "AC13/AC23 IIN code"
    F_OPS }o--o| F_ACP24 : "AC14/AC24 product"
    F_OPS }o--o| F_ACP25 : "AC15/AC25 VAT code"
```

- A **document** (`F_OPSD`) is one source document: an invoice, a receipt, a bank statement line, a cash order. It
  has a date, type, series/number, partner (`CLID`) and settlement person (`CLID2`). Its total (`SUMM`) and VAT
  (`PVN`) are *derived* from its postings.
- A **posting** (`F_OPS`) is a complete debit/credit pair for one amount. A document is therefore always balanced,
  and the ledger cannot go out of balance. Splitting a transaction means adding postings, not unbalanced lines.
- Each side of a posting has **five independent dimensions**:

| # | Debit / credit | Dimension | Used by |
|---|---|---|---|
| 1 | AC11 / AC21 | Balance account (chart `F_ACP21`) | Ledger, turnover, balance sheet, P&L |
| 2 | AC12 / AC22 | Cash-flow account (same chart) | Direct-method cash flow; income/expense journal |
| 3 | AC13 / AC23 | IIN journal code | Income/expense journal (IIN/MUN payers) |
| 4 | AC14 / AC24 | Product / sector (with unit, price) | Turnover by product, quantities, waybills |
| 5 | AC15 / AC25 | VAT code | **All** VAT reports: return, annexes, journal |

Two consequences matter throughout the code.

**The dimensions are independent.** The VAT reports never look at the balance account, only at the VAT code. The cash
flow never looks at the balance account either, only at the cash-flow account. That's why a supplier payment
`D 5310 / K 2620` is entered as two postings:

```
D 5310, cash flow 7111       K 2620, 2620, BA     100.00   (expense part)
D 5310, cash flow 5731, 505  K 2620, 2620, BA      21.00   (VAT part, aux VAT code 505)
```

On the balance sheet this is still just a creditor payment. In the cash flow and the income/expense journal it shows
up as a 100.00 expense plus 21.00 VAT.

**The order of postings matters.** The total-split functions expect "net first, VAT second".

## Workflow 1: entering documents (`Form_Docs`)

The entry rules are deliberately implemented as **DataTable event handlers** (`OPS.ColumnChanged`,
`OPSd.ColumnChanged`, …) rather than grid events. Grid events are unreliable for data rules: their timing depends on how a cell or row is
left, they see uncommitted values, and code changes never raise them. DataTable events fire for every actual change
of a document or posting, however it is made (typing, paste, copy, linked-document fill, code). See
[code-map.md](../code-map.md#runtime-architecture).

```mermaid
sequenceDiagram
    actor U as Accountant
    participant G as Form_Docs grids
    participant R as DataTable events (rules)
    participant D as DataSet (OPSd/OPS)
    participant DB as Firebird
    U->>G: new / copy document (Ctrl+Ins), date "28"
    U->>G: posting: balance accounts D / K
    G->>R: OPS.ColumnChanged
    R->>D: fill cash flow, IIN code, VAT code (UPR* rules)
    U->>G: type document total 121.00
    G->>R: OPSd.ColumnChanged(Summ)
    R->>D: split 100.00 net + 21.00 VAT, recompute totals
    U->>G: leave posting row
    G->>R: RowValidating: errors block, warnings shown
    U->>G: Ctrl+S
    G->>DB: SetNewIDs (generator IDs, yearly ZNR)
    G->>DB: SP_F_OPSD_INSERT/UPDATE, SP_F_OPS_INSERT/UPDATE/DELETE
    DB->>DB: audit log if row older than 1 h
```

1. **Load.** The journal is never loaded in full. `Form_Docs` uses the last filter saved in PARAMS (`O*` keys).
   `Form_OpsFilter` ("Ieraksti") edits that filter and reloads the shared `OPSd`/`OPS` tables. A typical use is
   "credit 2380 + partner X" to show one employee's advance report.
2. **Fast entry.** Copying a similar document (`CopyDocsRow`), typing only the day of the date (`dgvDocs_CellParsing`),
   picking codes from linked lists (F5 / double-click), finding linked invoices (`DoLinkedDocs`), and seeing the sum
   of selected documents.
3. **Automatic posting correction** (`OPS_ColumnChenged`, rules switched on in *Reģistri → Grāmatojumu korekcijas*,
   `Form_OpsRules`):
   - **Money postings** (either balance account marked KA/BA/CN in the chart) get cash-flow accounts and IIN codes.
     Non-money postings get them cleared.
   - **Settlement accounts** (2xxx/5xxx) may keep a different cash-flow account. This is how a payment is attributed
     to an expense or income account.
   - **VAT codes** are suggested from the account: 6\* income → 104, 7\* expense → 401, D 5731 → 305, K 5731 → 204,
     and a payment's VAT part → aux 5xx.
   - **Typed values and the rules.** Typing an IIN code or VAT code runs no rule that would replace it (except
     that a money side always gets its KA/BA/CN code). But every later change of a balance or cash-flow account
     re-derives both VAT codes of the posting and replaces typed ones, with null where no default applies (F-25).
4. **Totals and split** (`OPSd_ColumnChenged`, `SetDocSums1..4`, `GetDocSums2`):
   - **Document total = sum of postings.** Self-assessed VAT (type 2) is excluded, because it is booked on both sides.
   - **Typing the total splits it.** Ordinary VAT: `net = total / (1 + rate)`. Self-assessed VAT: the total is the
     net amount and VAT is added on top. The 50%-non-deductible pattern takes three postings, and two equal halves
     are also supported.
   - **Typing the VAT fixes a 1-cent difference** against the receipt. F12 on the VAT cell computes VAT from the net
     postings.
   - **VAT behaviour comes from the VAT catalogue** `F_ACPVN`: `pz5` 0 = not a VAT amount, 1 = VAT at the code's own
     rate, 2 = self-assessed VAT at the standard rate, 3 = VAT at the standard rate.
5. **Currency.** A posting can carry a currency amount (`SUMMC`, `CUR`). The EUR amount is
   `SUMMC × rate on document date` (`F_CURRENCY`, EUR per unit). If the rate is missing, the user is prompted.
   Document totals are always in EUR.
6. **Validation** (`dgvOps_RowValidating`) applies the same rules as hard errors or soft warnings.
7. **Saving** (`SaveData` → `DataTasksF.SetNewIDs` → `MyAdapterManager.UpdateAll`):
   - **Real IDs** come from generators.
   - **Yearly posting number** `ZNR` comes from the per-year generators `F_YEAR00` … `F_YEAR30` (2010–2040, through
     `SP_F_OPSD_GETNEXTNRFORYEARA`; other years can't be saved: the save stops with an error). It restarts each year and leaves gaps on deletes and
     failed saves. The table `F_OPSD_YEAR_SEQ` is not used for it.
   - **Writes go through stored procedures** with optimistic concurrency. Changes to rows last touched more than an
     hour ago are copied to `F_LOPS`/`F_LOPSD`, and are visible in *Sistēma → Datu labojumu reģistri*.

## Workflow 2: opening a company database

When a database is opened, the 20 finance master tables are loaded automatically (`ClassesF.DataLoader.LoadSomeData`):

- the chart of accounts and every posting-dimension list;
- the VAT catalogue;
- document types and groups;
- partners, banks and currency rates;
- opening balances and unpaid invoices at start;
- the balance-sheet layout;
- payment accounts.

Finance code relies on these tables being in memory for look-ups (`DataTasksF.Get*Name`, `FindBy…`) and for the
correction rules. See [code-map.md](../code-map.md#runtime-architecture).

## Workflow 3: starting balances

I found no year-end closing step in the code or the manual. Reports take any date range: an account's balance at a
date is its `F_BAL0` opening balance plus all postings before that date. When accounting starts in a database, the
previous system's (or year's) closing balances are entered as opening balances:

- **Opening balances** for the first accounting day go in `F_BAL0` (*Sākuma atlikumi*). They can be split by
  partner, so debtors and creditors are correct from day one, and entered in currency with a rate.
- **Unpaid invoices** that already exist at that day go in `F_DOCS0` (*Neapmaksātie rēķini*). The unpaid-invoice
  report uses them.

## Workflow 4: reports

All finance reports follow the same pipeline (see [code-map.md](../code-map.md#runtime-architecture)):

1. A parameter form in `FormsF_rep/FormRep_*` validates the inputs and stores them in PARAMS (`R*` keys).
2. It calls a report procedure `SP_F_REP_*` through a `klonsRepDataSet` adapter.
3. Optionally, `ReportHelperF` post-processes the result (balance carry-forward, subtotal rows).
4. The result is shown as an `.rdlc` report (`Reports/Report_*`), or as a grid that can be exported to Excel.

The procedures write intermediate rows into `F_ROPS*`/`F_TREP*` tables keyed by `SPID = CURRENT_CONNECTION`.

| Report | Form | Procedures | Driven by |
|---|---|---|---|
| Account turnover (bilances apgrozījums) | `FormRep_Apgr1` | `SP_F_REP_APGR_11/21` | AC11/AC21, `F_BAL0` |
| Turnover by month | `FormRep_ApgrMT` | `SP_F_REP_APGR_MT_*` | AC11/AC21 |
| Cash-flow turnover | `FormRep_ApgrNP` | `SP_F_REP_APGR_NP_*` | AC12/AC22 |
| Income/expense journal turnover | `FormRep_ApgrDZ`, `FormRep_Darz1` | `SP_F_REP_APGR_DZ_*`, `SP_F_REP_DARZ_*` | AC13/AC23 |
| Full turnover (all dimensions, quantities) | `FormRep_ApgrFull` | `SP_F_REP_APGR_FULL_*` | all |
| Account correspondence | `FormRep_Koresp` | `SP_F_REP_KORESP_*` | AC11 ↔ AC21 |
| Cash flow by month | `FormRep_NPMT` | `SP_F_REP_NPMT_*` | AC12/AC22 |
| Cash book, cash orders | `FormRep_KasesGr`, `Form_Docs` | `SP_F_REP_KG_11`, `SP_F_REP_KIEO_1/21`, `SP_F_REP_KIZO_21` | money accounts KA |
| Partners (settlements, unpaid invoices, balance confirmation) | `FormRep_Persons`, `FormRep_SalAkts` | `SP_F_REP_PERS_*` | CLID, `F_DOCS0` |
| Advance reports | `FormRep_AvNor` | – | CLID2 + account 2380 |
| Balance sheet / P&L | `FormRep_Bilance`, `Form_BilancesFormula` | `SP_F_REP_BAL_*` | `F_BALA*` layout + account balances |
| VAT return, annexes, VAT journal, VAT check | `FormRep_PVNDekl`, `FormRep_PVNZ1`, `FormRep_PVNKops`, `FormRep_PVNCheck` | `SP_F_REP_PVN_*`, `SP_F_REP_PVNZ_01`, `SP_F_REP_PVN_CHECK_*` | AC15/AC25 + `F_ACPVN`, `DT2` |
| Currency accounts, FX differences | `FormRep_Currency` | `SP_F_REP_APGR_CUR_*`, `SP_F_REP_CURRDIFF_01` | CUR/SUMMC, `F_CURRENCY` |
| Cash-transaction declaration | `FormRep_SkaidraNauda` | `SP_F_REP_SKAIDRA_*` | money postings by partner |
| EDS tax-account statement | `FormRep_EdsTp` | – (XML file) | `ClassesF/EDS_TP` |

### VAT reporting essentials

- **Only the VAT code (AC15/AC25) decides** whether and where an amount appears. The code's row in `F_ACPVN` maps it
  to a return line or annex type (`PZ1`), a VAT-journal column (`PZ2`) and report groups (`PZ3`, …). The annexes
  and the VAT journal use this mapping; the return itself is built from fixed code lists per line in
  `DoCalc2018` (by design, owner).
- **0 %, export and exempt supplies** (owner): the code goes on the credit side of the income posting, with no VAT
  posting; the posting check accepts it (codes flagged `PZ6` = 1, fixed F-21).
- **The side matters.** Supply/output codes (1xx, 2xx) are expected on the credit side, purchase/input codes (3xx,
  4xx) on the debit side.
- **Codes 5xx and Axx are auxiliary.** They count towards the document's VAT total, but not towards the return.
- **Input-VAT annex date.** The annex lists input-VAT documents with the document's **VAT date** (`F_OPSD.DT2`), which
  is the date the deduction right arose. If that is empty, it uses the document date.
- **Annex grouping.** Document types flagged in `F_DOCTYP.PVNPAZ` are grouped in the annexes.
- **Reverse-charge purchase VAT** (owner, 2026-12-12) is one posting **D 5731, code M12 (B12, D12, …) / K 5731,
  code "0"**. The return adds the debit amount to output VAT (line 52) and to input VAT (line 62), so it nets to zero.
  The credit side must stay "0": the VAT-code rule suggests 204 there, which has to be overwritten (F-27, F-25).

## Workflow 5: payment orders (`FormsF_pmt`)

1. The company's bank accounts are kept in `F_PMT_ACCOUNTS` (*Bankas konti*).
2. A payment batch (`F_PMT_MSG`) collects transfers to partners (`F_PMT_TRFTRX`) and is exported as an XML file for
   import into the internet bank.
3. Message and transaction numbers are running counters in PARAMS (`PmtLastMsgId`, `PmtLastTrxId`). A new or
   copied batch takes the next number after the larger of the counter and the loaded batches; the counters are
   advanced only when a file is actually saved.
4. **Export** (`Form_PmtDoc.ExportPMT`): renumbers the transfers TRX001…, sets the batch date (also the requested
   execution date) to now, checks the payees (in the finance partner list: name, bank code, IBAN, positive amount)
   and writes ISO 20022 `pain.001.001.09`: one payment block, service level SEPA, purpose `SALA` for salary batches
   (`TP` = 1), debtor = company and payer account, one credit transfer per row with the payee's name and IBAN and the
   details as unstructured remittance text. The payee's bank code is checked but not written (BIC is optional in
   SEPA).
5. Copying a batch gives new message and end-to-end numbers and keeps the salary flag.

## Key classes

| Class | Role |
|---|---|
| `Forms_sys/Form_StartUp` | Choose database, log in, upgrade, load finance master data |
| `ClassesF/DataLoader` | Load/clear finance master data; payment batches |
| `ClassesF/DataTasksF` | Name look-ups, VAT code properties and rates, unit-in-description, ID and posting-number assignment |
| `Classes/KlonsParams` | Per-user parameters, including the correction rules (`UPR*`) and filter (`O*`) |
| `FormsF/Form_Docs` | Document journal, with all entry-time rules |
| `FormsF/Form_OpsFilter` | Posting filter; selects the documents loaded into the journal |
| `FormsF/Form_OpsRules` | Edits the automatic posting-correction rules |
| `FormsF/Form_AcPlan`, `Form_AcP3/4`, `Form_AcPVN`, `Form_DocTyp`, `Form_Persons` | Code lists; also used as pickers (`ShowForm…Dialog`) |
| `FormsF/Form_Bal0`, `Form_Docs0` | Opening balances, unpaid invoices at start |
| `FormsF/Form_LOPS`, `Form_LOPSd`, `Form_LogDiff` | Change logs |
| `Classes/ReportHelperF` | Report post-processing |

## Understanding notes (Tier A)

**`DataTasksF.cs`.** Look-ups in the code lists loaded at login, the VAT catalogue properties and the save-time
numbering. `F_ACPVN` columns: `T` rate in % (1 = placeholder for date-dependent codes), `PZ1` return line or annex
type, `PZ3` report group (1 supplies net, 2 output VAT, 4 input VAT, 5 reverse-charge purchase VAT, 6 EU input VAT,
8 purchases net, 9 non-VAT and aux 5xx, 10 budget payments, 12 EU acquisitions net, 13 VAT on EU acquisitions,
71/72 EU supplies, 0 the rest, among them 0 %, exempt and export supplies), `PZ4` = 1 always itemised in the annexes,
`PZ5` VAT-amount type (0 none, 1 own rate, 2 self-assessed, 3 standard rate), `PZ6` net-amount kind (1 sales/income,
2 purchases/expenses, 0 neither; DB version 052). `GetPVNRateA` gives types 2 and 3 their own rate when it is a real
one (`T` > 1), otherwise the standard rate of the date (22 % from 2011 to 30 June 2012). `SetNewIDs` replaces the DataSet's negative temporary keys with generator values
just before saving (relation OPSd→OPS cascades the key); `ZNR` comes from the generator of the document's year (`F_YEARnn`), also
for a saved document moved to another year.

**`Form_Docs.cs`.** Reads and writes `F_OPSD` (date `DETE`, VAT date `DT2`, type, series/number, partner `CLID`,
settlement person `CLID2`, `SUMM`, `PVN`, `ZNR`, `ZU`/`ZDT`) and `F_OPS` (`AC11–15`, `AC21–25`, `SUMMC`/`CUR`,
`SUMM` EUR, `QV`, text). Invariants kept by the DataTable handlers: header `SUMM` = Σ posting `SUMM` except
self-assessed VAT (type 2), header `PVN` = Σ VAT-amount postings; posting `SUMM` = round(`SUMMC` × rate of the
document date, 2) with the rate in EUR per unit, EUR when no currency. A typed total is kept only when a split
pattern matches (one or two postings with exactly one VAT-amount code; three postings with a code-0 half; two equal
expense halves); otherwise the header snaps back to the sum of postings. Rounding in the split, the currency and
quantity × price is half away from zero (`KlonsData.RoundA`). Correction rules run on `ColumnChanged` of an account column, not on rows loaded
in bulk (a copied document keeps its postings' dimensions, its partner and its VAT date). Row validation turns the
rules into errors (missing accounts, missing cash-flow/IIN code on money postings, a net-amount code on 5731 or a
non-sales code on an income account, by `PZ6`; both sides of a posting) and warnings (IIN code plausibility, aux 5xx on a payment's VAT part).

**`FormRep_PVNDekl.cs`.** `SP_F_REP_PVN_10` sums `F_OPS.SUMM` per VAT code for documents dated in the period
(document date, not `DT2`), debit side (`AC15`) and credit side (`AC25`) apart. `DoCalc2018` maps fixed code lists to
the lines: supplies from the credit side, input VAT from the debit side; output VAT 52/53/531 is computed at 21/12/5 %
from lines 41/42/421 (rounded half away from zero) and compared with the booked 2xx VAT, and the user chooses which to report
(the booked figures include the timber VAT K102/K103/K106); reverse-charge purchase VAT comes only from the VAT codes (K101, B12, M12 …, debit) into both 52 and 62
(M-22); 80 = 59 − 69 when positive, else 70. Exports (116) go to line 481, customs warehouses and free zones (117) to line 46 (owner). Codes outside the lists
are ignored (251, 351; F-22). The annexes
come from `SP_F_REP_PVN_22/52/32` (PVN1-I/II/III) and `_42/_41` (PVN2): documents of the period by document date,
shown with `DT2` when set; below the threshold (150 EUR) they are summed per partner or into one total, unless the
code has `PZ4` = 1. The XML (`DokPVNv6`, `DokPVNv7` from Oct 2022) writes the non-zero lines and the annex rows; the
period kind (month, quarter, half-year, year) comes from the dates (F-19).

**Demoted to Tier B after reading:** `KlonsData.cs` (application context and connection set-up, no accounting
logic; `RoundA` is the only calculation) and `Form_Docs0.cs` (a grid editor for `F_DOCS0`; new rows get IDs from `SP_DOCS0_ID`).

## Reports, settings and data exchange (Tier B)

- **VAT check** (`FormRep_PVNCheck`): sales or purchases from the VAT return data where |net × rate| and |VAT|
  differ by at least the threshold; one rate for all documents, so run it per rate.
- **VAT journal** (`FormRep_PVNZ1`): one line per document of the month, amounts in columns by `F_ACPVN.PZ2`; supply
  columns count credit minus debit, purchase columns the other way. Code 110 is a heading with `PZ2` 0 (upgrade 052).
- **VAT summary** (`FormRep_PVNKops`): posted amounts per VAT code, debit-side and credit-side codes apart.
- **Partner reports** (`FormRep_Persons`): turnover, invoice lists and unpaid invoices (with `F_DOCS0`), and the
  balance confirmation (turnover plus open invoices since 1.1.2000).
- **Balance sheet / P&L** (`FormRep_Bilance`): statements, by-month movement and balance, accounts per statement
  line. The by-month variants reload the layout tables only when the formula editor has no unsaved edits in them.
- **Parameters** (`KlonsParams`): rows owned by "SYSTEM" (company details and other seeded keys) are shared; other
  keys are per user. **Settings** (`KlonsSettings`): `Config\Settings.xml` per installation.
- **Excel export/import** (`Data2XLS`, `Form_Export`, `Form_Import`): eight sheets (postings with their document
  fields, accounts, IIN codes, dimension codes, VAT codes, partners, document types, currency rates). Import adds
  new code-list rows (or also overwrites changed ones), skips the IIN code sheet, and adds every posting row as new;
  documents get new IDs and yearly numbers. A cancel saves nothing (the save runs in one transaction).

## Known issues in this module

See [ISSUES.md](../ISSUES.md) (F-n; fixed ones are marked there, branch `fixes`), especially:

- **F-27:** a reverse-charge VAT code left on the credit side overstates the tax (the booking is D 5731 M12 / K 5731 "0").
