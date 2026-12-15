# Klons2 – code map

Klons2 is a desktop accounting suite for Latvian small businesses, farms and sole traders. It is a C# WinForms
application (`net10.0-windows`) on top of a **Firebird** database, usually run embedded from the program folder.
The UI and much of the code use Latvian; [glossary.md](glossary.md) explains the terms.

The application has four business modules that share one database file per company ("saimniecība"):

| Module | Latvian | Table prefix | C# namespace | Purpose |
|---|---|---|---|---|
| Finance | Finanses | `F_` | `KlonsF.*` | Double-entry ledger, VAT returns, cash book, debtors/creditors, payment orders, financial statements |
| Salary | Algas | `A_` | `KlonsA.*` | Personnel, timesheets, payroll calculation, payouts, EDS tax reports |
| Fixed assets | Pamatlīdzekļi | `P_` | `KlonsP.*` | Asset register, asset events, accounting and tax depreciation |
| Warehouse | Noliktava | `M_` | `KlonsM.*` | Items, stores/partners, stock documents, pricing, invoices, e-invoices, automatic postings to finance |

## Solution layout

```mermaid
flowchart LR
    Klons2["Klons2 (WinExe)\nforms + business logic"]
    DS["Klons2.DataSets\ntyped DataSets + TableAdapters"]
    DO["DataObjects (DataObjectsA)\nPOCOs, Fody PropertyChanged"]
    NP["NotyfyProp\nINotifyPropertyChanged helpers"]
    LIB["KlonsLIB\nUI controls, DataSetHelper, ReportViewer"]
    REP["MyReportLib\nfunctions callable from .rdlc"]
    EI["XmlTools/EInvoiceLib\nUBL e-invoice, XSD validation"]
    DTO["KlonsChat/KlonsChatDto\nsupport-chat DTOs"]
    K1["Klons1.DataSets\nlegacy import only"]
    FB[("Firebird DB\nklons_NN.fdb")]
    Klons2 --> DS --> FB
    Klons2 --> DO --> NP
    Klons2 --> LIB
    Klons2 --> REP
    Klons2 --> EI
    Klons2 --> DTO
    Klons2 --> K1
```

| Project | Role | Documented here? |
|---|---|---|
| `Klons2` | Main executable: all forms, business logic, reports (`Reports/*.rdlc`), DB upgrade scripts (`SQL/`), empty template DB (`DB/base`), manual (`Apraksts/`) | Yes |
| `Klons2.DataSets` | 8 typed DataSets generated from the DB (finance, salary, fixed assets, warehouse + a `…Rep` report dataset for each). Hand-written partial classes add helpers | Yes (partials) |
| `DataObjects` | Plain data objects for salary, warehouse, assets and e-invoices; uses Fody `PropertyChanged` weaving, which is why it is a separate project | Yes |
| `MyReportLib` | Static helpers referenced from report expressions (amount in words, month names, dates) | Yes |
| `KlonsLIB` | Shared UI library: grids, combo boxes, `MyFormBase`, `DataSetHelper`, `ReportViewer` wrapper | Infrastructure only |
| `NotyfyProp` | Property-change notification helpers | No |
| `XmlTools/*` | Saxon XSLT wrapper, XML validation, UBL e-invoice library | No |
| `KlonsChat/*` | Support chat server, admin and DTOs | No |
| `Klons1.DataSets`, `MyUIEditors` | Legacy (import from older Klons databases, old editors) | No |

## Folder conventions in `Klons2/`

The folder suffix tells you the module: **F** finance, **A** salary (algas), **P** fixed assets (pamatlīdzekļi),
**M** warehouse (materiāli/noliktava), **EI** e-invoices, **`_rep`** report parameter forms, **`_sys`** system.

| Folder | Namespace | Contents |
|---|---|---|
| `Classes/` | `KlonsF.Classes` | Application core: `KlonsData` (singleton, connections, datasets), `KlonsParams` (per-user parameters), `KlonsSettings` (local XML settings), `MasterList` (list of company databases), `UpgradeHelper`, `BackupHelper`, `ReportHelperF`, Excel export (`Data2XLS`), legacy DB import (`DatasetImporter`) |
| `ClassesF/` | `KlonsF.ClassesF` | Finance data loading (`DataLoader`), finance helpers (`DataTasksF`), EDS transaction report parsing (`EDS_TP`) |
| `ClassesA/` | `KlonsA.Classes` | Payroll engine: calendar/period logic, salary, vacation, sick-pay, average-pay, bonus calculations, pay lists, EDS imports |
| `ClassesARep/` | `KlonsA.Classes` | Salary report builders |
| `ClassesP/` | `KlonsP.Classes` | Fixed-asset state reconstruction (`ItemInfo`, `EventInfo`) and movement/depreciation reports |
| `ClassesM/` | `KlonsM.Classes` | Warehouse logic (`DataTasks`), VAT calculation (`PVNCalc`), invoices, e-invoice export |
| `ClassesEI/` | `KlonsM.Classes` | E-invoice manager config, mail password encryption |
| `ClassesChat/` | `KlonsF.ClassesChat` | Support chat client (Refit) |
| `FormsF/` | `KlonsF.Forms` | Finance registers: document journal `Form_Docs`, posting filter `Form_OpsFilter`, chart of accounts, VAT codes, partners, opening balances, change logs |
| `FormsF_rep/` | `KlonsF.FormsReportParams` | Finance report parameter forms (turnover, balance, VAT return, cash book, …) |
| `FormsF_pmt/` | `KlonsF.FormsF_pmt` | Payment orders for internet bank import |
| `FormsA/`, `FormsA_rep/` | `KlonsA.Forms` | Salary forms and report forms |
| `FormsP/` | `KlonsP.Forms` | Fixed-asset forms |
| `FormsM/` | `KlonsM.FormsM` | Warehouse forms |
| `FormsEI/` | `KlonsM.FormsEI` | E-invoice manager |
| `Forms_sys/` | `KlonsF.Forms` | Main window, start-up/login, settings, users, import/export |
| `Reports/` | – | 97 RDLC report definitions (`Report_*` finance, `ReportA_*` salary, `ReportP_*` assets, `ReportM_*` warehouse) |
| `SQL/` | – | Embedded DB upgrade scripts `SQLVnnn.txt` |
| `DB/base/` | – | Template database `klons_00.fdb` and its SQL dump |
| `Apraksts/` | – | User manual (Latvian markdown), one file per module |

## Runtime architecture

```mermaid
flowchart TB
    P[Program.Main\nlv-LV culture, '.' decimal separator] --> M[Form_Main\nMDI shell + menus]
    M -->|OnShown| S[Form_StartUp\nchoose DB + login]
    S --> KD[KlonsData.St singleton]
    KD --> H[DataSetHelper ×8\none per typed DataSet]
    H --> FB[(Firebird)]
    M -->|menu click| F[MDI child forms\nMyFormBaseF]
    F --> KD
    F --> R[Report forms] --> RH[ReportHelperF / A] --> RV[Form_ReportViewer + .rdlc]
```

**`KlonsData.St`** is the process-wide singleton and the entry point to all data. It owns:

- one `DataSetHelper` per typed DataSet (`DataSetKlonsF`, `…FRep`, `…A`, `…ARep`, `…P`, `…PRep`, `…M`, `…MRep`). The
  helper creates the TableAdapters by reflection and points them at one connection string;
- `Settings` (local `Config/Settings.xml`: UI, paths, last DB), `MasterList` (`Config/MasterList.xml`: the list of company
  databases and connection-string templates), and `Params` (per-user values stored in the `PARAMS` table);
- `ReportHelperF` / `ReportHelperA` for report post-processing, and `ChatApi` for support chat.

**Data access pattern.** Master data and recent documents are loaded into in-memory typed DataTables. Forms bind to them
through `BindingSource`s, and edits are written back with the TableAdapter `Update`. For the main journal tables
(`F_OPSD`, `F_OPS`) the Insert, Update and Delete commands are stored procedures, which add optimistic concurrency and
audit logging. Reports call stored procedures that return result sets into the `…Rep` DataSets.

**Start-up and login** (`Form_StartUp.DoConnect`):

1. `GectSomeDbSysData` opens a short, unpooled connection and calls `SP_SYS_CHECK_USER` to get the user type and the
   DB version (`PARAMS` row `version`/`SYSTEM`). If an upgrade is pending, it backs up the file first.
2. `KlonsData.ConnectTo` builds the connection string from the `MasterList` template, points every DataSetHelper at it,
   and opens the connection. On each open, `SP_F_SET_USERNAME` stores the app user in the session context. The audit
   procedures read that value.
3. With the embedded server, the app checks the password against the `USERS` table (loaded on its own first). With a
   server connection, Firebird has already checked it through the template's placeholders: the user only needs a
   `USERS` row, and switching to another user reconnects (`KlonsData.IsEmbeddedServer`). Then it loads the user's `PARAMS`
   (`SP_PARAMS`: the user's rows plus the `SYSTEM` rows), and runs pending upgrades (`UpgradeHelper`, scripts
   `SQL/SQLVnnn.txt`).
4. **The finance master data is loaded automatically on every database open**: `KlonsData.FillBaseTables` →
   `ClassesF.DataLoader.LoadSomeData()` (`ClearAll` + `FillAll`). That loads 20 tables into `DataSetKlonsF`:
   - chart of accounts `AcP21`;
   - posting-dimension lists `Acp23`, `AcP24`, `Acp25`, `AcP25a`;
   - VAT catalogue `AcPVN`;
   - document types and groups `DocTyp`, `DocTypA`, `DocTypB`;
   - partners `Persons`, `PersonTyp`, banks `Banks`, rates `Currency`;
   - opening balances `Bal0`, unpaid invoices at start `DOCS0`;
   - balance-sheet layout `BalA1`, `BalA2`, `BalA21`, `BalA3`;
   - payment accounts `F_PMT_ACCOUNTS`.

   Finance forms and reports rely on these tables being in memory for look-ups, combo boxes and validation.
   The journal (`OPSd`/`OPS`), the change logs and payment batches are **not** loaded at open. They are filled on
   demand by filter (`Form_Docs`, `Form_OpsFilter`, `Form_PmtDocList`). *System → Reload data* reruns the same
   load.
5. The salary, fixed-asset and warehouse modules load their data lazily on first use:
   `Form_Main.ShowFormA/ShowFormP/ShowFormM` call each module's `DataLoader`/`DataMLoader` check.

**Forms.** Every business form derives from `MyFormBaseF`, which in turn derives from `KlonsLIB.MyFormBase`. The base
class gives access to `MyData` and `MyMainForm`, saves on Ctrl+S, and asks for confirmation on delete. `Form_Main`
opens forms as maximized MDI children through `ShowForm(typeof(...))`, or as dialogs in *selection mode* through
`ShowForm…Dialog(onselectedvalue)`, which lets code lists act as pickers.

**Business rules in DataTable events (design choice).** Data-entry rules are implemented in the typed
DataTables' `ColumnChanged`/`RowChanged`/`RowDeleted` events, not in grid or control events. This is deliberate,
because grid events are not a reliable basis for data rules:

- **Order and timing vary.** They depend on how the user leaves a cell or row. For example, `CellEndEdit` arrives
  after the BindingSource has already moved to the next row, as a comment in `Form_Docs` notes.
- **Values aren't committed yet.** The events fire while the edited value hasn't been written to the row.
- **Code changes are missed.** They don't fire at all for changes made by code: copy, paste, picker and
  linked-document fills, imports.

DataTable events fire whenever a value is actually written to the row, whatever its source, so no path can bypass the
rules. The consequences are:

- handlers check which column changed and guard against re-entrancy, for example `OPSd_Enable_SetDocSums` in
  `Form_Docs`;
- they can be suspended during bulk loads (`EnableDetailUpdate`);
- forms detach them on close, because the DataTables are shared application-wide.

**Reports.** A report parameter form follows four steps:

1. Validate the inputs and store them in `Params` (so they are remembered per user).
2. Fill a `…Rep` table through a stored-procedure-backed adapter.
3. Optionally post-process it in `ReportHelperF`, for example to add subtotal rows or balance carry-forwards.
4. Hand `ReportViewerData` (the `.rdlc` file name, data sources and parameters) to the viewer.

Most reports can also be shown as a grid (`cmTable`) and exported to Excel (`Data2XLS`).

**Culture.** The process culture is `lv-LV`, with the decimal separator forced to `.` and the group separator to a
space. Dates are entered as `dd.mm.yyyy`. Rounding of money uses `KlonsData.RoundA` (MidpointRounding.AwayFromZero).

## Module entry points

| Menu | Form | Module doc |
|---|---|---|
| Reģistri → Dokumenti | `FormsF/Form_Docs` (document journal: header grid + posting grid) | [modules/finance.md](modules/finance.md) |
| Reģistri → Ieraksti | `FormsF/Form_OpsFilter` (posting filter → select documents) | finance |
| Atskaites → PVN deklarācija | `FormsF_rep/FormRep_PVNDekl` | finance |
| Atskaites → Bilance | `FormsF_rep/FormRep_Bilance` + `Form_BilancesFormula` | finance |
| Algas → Algu lapas | `FormsA/FormA_SalarySheets` → `FormA_SalarySheet` | salary |
| Algas → Darba laiks | `FormsA/FormA_TimeSheets` → `FormA_TimeSheet` | salary |
| Pamatlīdzekļi → Pamatlīdzekļi | `FormsP/FormP_Items` | fixed assets |
| Noliktava → Dokumenti | `FormsM/FormM_DocList` → `FormM_Doc` | warehouse |

## Where to start reading

1. `Classes/KlonsData.cs`: what is loaded and how connections work.
2. `docs/database/finance.md`, sections `F_OPSD` and `F_OPS`: the core data model.
3. `FormsF/Form_Docs.cs`: document entry, where most of the interactive finance rules live (automatic posting
   correction in `OPS_ColumnChenged`, document total and VAT split in `OPSd_ColumnChenged`/`SetCalcDocPVN`,
   currency handling).
4. `ClassesA/SalaryCalcTInfo.cs` and `ClassesA/SalarySheetRowInfo.cs`: the payroll engine.
