# Database overview

Klons2 stores each company ("saimniecība") in its own **Firebird** database file (`klons_NN.fdb`). A new company is
created by copying the empty template `Klons2/DB/base/klons_00.fdb`. Its full DDL and seed data are in
`klons_00.sql`, which is the source these pages are generated from.

| Module | Page | Tables | Procedures |
|---|---|---|---|
| Finance | [finance.md](finance.md) | 64 (29 report/scratch) | 127 |
| Salary | [salary.md](salary.md) | 45 | 98 |
| Warehouse | [warehouse.md](warehouse.md) | 34 | 99 |
| Fixed assets | [fixed-assets.md](fixed-assets.md) | 9 | 9 |
| System | [system.md](system.md) | 2 (`PARAMS`, `USERS`) | 10 |

Totals: 154 tables (9 of them global temporary), 343 stored procedures, 116 triggers, 154 foreign keys, 151 generators.

## Connection and server types

`Config/MasterList.xml` lists the company databases and named connection-string templates. A template has `{0}`
(file path), `{1}` (user) and `{2}` (password) placeholders. A database can be opened three ways:

- **Embedded Firebird 2.5** (`fbembed.dll` from `FbEmbed25[x64]`): used for importing legacy databases.
- **Embedded Firebird 4** (`fbclient.dll` from `FbEmbed4[x64]`).
- **A Firebird server.**

`KlonsData.CheckConnectionString` rewrites a bare client-library name to the bundled folder.

## Naming and structural conventions

- **Prefixes** `F_`, `A_`, `P_`, `M_` give the module. Stored procedures follow the same pattern
  (`SP_F_…`, `SP_A_…`). `SP_X_…` are maintenance procedures: clear module data, reset ID generators.
- **Surrogate keys.** Most tables have an `ID INTEGER` filled from a generator (`GEN_<table>_ID` or
  `<table>_ID`). New rows get negative temporary IDs in the DataSet (AutoIncrement seed −1, step −1). Just before
  saving, `DataTasksF.SetNewIDs` replaces each negative ID with a real one from a small `SP_…_ID` procedure that calls
  `GEN_ID`, so child rows can be re-pointed before the batch is written. The `BEFORE INSERT` triggers fill the ID only
  when it arrives NULL (some salary/warehouse triggers also when it is negative), as a safety net for inserts from
  other paths. Code lists in finance use natural keys instead: account code `AC`, partner code `CLID`, VAT code `IDX`.
- **Posting numbers.** `F_OPSD.ZNR` is taken from `SP_F_OPSD_GETNEXTNRFORYEARA(year)` (generator `F_YEARnn` of that year, 2010–2040; −1 otherwise, which the program refuses to save) for
  new documents, and again when an existing document's date moves to another year. Numbers of deleted documents and
  of saves that fail are not reused.
- **Money.** The domain `MONEY` is `NUMERIC(15,2) DEFAULT 0`, so amounts are stored to the cent. Procedure parameters
  often use `NUMERIC(15,4)`. Quantities and some rates are `FLOAT`. In C# the typed datasets map MONEY to `decimal`.
- **Change tracking.** `ZDT` (timestamp of last change) and `ZU` (user) on journal and asset tables. The app user name
  is put into the session context by `SP_F_SET_USERNAME` (`rdb$set_context('USER_SESSION','UserName', …)`) on every
  connection open. The audit procedures read it back and fall back to the Firebird `USER`.
- **Report scratch tables** (`F_ROPS*`, `F_TREP*`, salary/warehouse equivalents) hold intermediate report rows keyed
  by `SPID = CURRENT_CONNECTION`, so concurrent users don't overwrite each other. Global temporary tables
  (`F_TTEMP_*`, `A_TEMP_*`) are emptied automatically at commit.
- **Optimistic concurrency.** For `F_OPSD`/`F_OPS` the dataset's Update and Delete commands are stored procedures
  (`SP_F_OPS_UPDATE`, `SP_F_OPS_DELETE`, …). They take every column's original value plus `IsNull_x` flags, and only
  touch the row if nothing has changed since it was read. This is the standard Visual Studio TableAdapter pattern,
  moved into procedures so they can also write the audit log.

## Audit log of journal changes

```mermaid
sequenceDiagram
    participant UI as Form_Docs (DataSet)
    participant SP as SP_F_OPS_UPDATE
    participant L as SP_F_OPS_UPDATE_LOG
    participant DB as F_OPS / F_LOPS
    UI->>SP: new values + Original_* values
    SP->>DB: UPDATE F_OPS … WHERE all originals match; ZDT = now
    SP->>L: original values, user, original ZDT
    alt original ZDT is NULL or older than 1 hour
        L->>DB: INSERT old values into F_LOPS
    else changed within the last hour
        L-->>SP: nothing logged (fresh entry still being corrected)
    end
    SP-->>UI: re-read row
```

Deletes work the same way (`SP_F_OPS_DELETE` → `SP_F_OPS_DELETE_LOG`, which also sets `F_LOPS.DTLD`), and so do
document headers (`F_OPSD` → `F_LOPSD`). The *Datu labojumu reģistri* windows (`Form_LOPS`, `Form_LOPSd`,
`Form_LogDiff`) read these logs.

## Schema versioning and upgrades

- The current DB version is stored in `PARAMS` (`PNAME='version'`, `USR='SYSTEM'`), and the app version in
  `KlonsData.Version` (e.g. `"051"`).
- `UpgradeHelper.dbversions` lists the versions that have an upgrade script. At login, if the DB is older, the app
  backs up the file and runs every script in `SQL/SQLVnnn.txt` above the DB version, in order, using
  `FbBatchExecution`. Versions listed in `dbversions_silentupgrade` run without asking the user.
- Versions are compared as **strings**. This works only while they stay three-digit, zero-padded.
