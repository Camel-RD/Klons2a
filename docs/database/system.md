# Database – System

> Generated from `Klons2/DB/base/klons_00.sql` by `docs/tools/gen_dbdocs.py`; table and column descriptions are hand-written in `docs/tools/table_desc.py`. Regenerate after schema changes.

2 tables (0 report/scratch), 10 stored procedures.

## Relationships

```mermaid
erDiagram
    USERS ||--o{ PARAMS : "USR"
```

## Tables

### PARAMS

Key/value **parameters per user** (company details, report defaults, posting-correction rules, UI state). Row with USR='SYSTEM', PNAME='version' holds the database schema version used by the upgrade mechanism.

- PK: `ID`
- 133 seed rows in the empty template DB
- FK `USR` → [USERS](#users) (on delete cascade on update cascade)
- Triggers: `TRIG_PARAMS_BI` (before insert)
- Indices: `PARAMS_ID` (ID), `PARAMS_PNAME` (PNAME), `USERSPARAMS` (USR)
- C# dataset table(s): `KlonsARepDataSet.PARAMS`, `KlonsPDataSet.PARAMS`, `klonsDataSet.Params`
- Read by procedures (1): `SP_PARAMS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| PNAME | VARCHAR(20) |  |  |  |
| PVALUE | DPARAMSVAL (VARCHAR(250)) |  |  |  |
| USR | VARCHAR(15) |  |  | Owner user; 'SYSTEM' for global values such as the DB version. |

### USERS

Application users: name, password (plain text), type (TP), number. Checked at login by SP_SYS_CHECK_USER.

- PK: `NM`
- 2 seed rows in the empty template DB
- Referenced by: [PARAMS](#params).USR
- C# dataset table(s): `klonsDataSet.TUsers`
- Read by procedures (1): `SP_SYS_CHECK_USER`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| NM | VARCHAR(15) | NOT NULL |  |  |
| PSW | VARCHAR(15) |  |  | Password stored in plain text (see ISSUES.md). |
| TP | CHAR(1) |  |  |  |
| NR | INTEGER | NOT NULL | 0 |  |

## Stored procedures

#### SP_GEN_PARAMS_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_PARAMS

- In: `USERNAME VARCHAR(20`
- Out: `ID TYPE OF COLUMN PARAMS.ID`; `PNAME TYPE OF COLUMN PARAMS.PNAME`; `PVALUE TYPE OF COLUMN PARAMS.PVALUE`; `USR TYPE OF COLUMN PARAMS.USR`
- Reads: PARAMS
- Used from C#: Classes/KlonsParams.cs

#### SP_SET_USERNAME

- In: `USERNAME VARCHAR(15`
- Used from C#: Classes/KlonsData.cs

#### SP_SYS_CHECK_USER

- In: `PUSR TYPE OF COLUMN USERS.NM`; `PPSW TYPE OF COLUMN USERS.PSW`
- Out: `RET VARCHAR(1`
- Reads: USERS
- Used from C#: Classes/KlonsData.cs

#### SP_X_CLEAR_A

- Writes: A_BANKS, A_DEPARTMENTS, A_EVENTS, A_EVENT_TYPES, A_EVENT_TYPES2, A_FP_PAYLISTS, A_FP_PAYLISTS_R, A_HOLIDAYS, A_INCOME_CODES, A_PASTDATA, A_PASTDATA_2, A_PAYLISTS, A_PAYLISTS_R, A_PAYLIST_TEMPL, A_PAYLIST_TEMPL_R, A_PERSONS, A_PERSONS_FIZ, A_PERSONS_R, A_PIECEWORK, A_PIECEWORK_CATALOG, A_PIECEWORK_CATSTRUCT, A_PLUSMINUS_FROM, A_PLUSMINUS_TYPES, A_POSITIONS, A_POSITIONS_PLUSMINUS, A_POSITIONS_R, A_RATES, A_REPORT_CODES, A_SALARY_PLUSMINUS, A_SALARY_SHEETS, A_SALARY_SHEETS_R, A_SALARY_SHEETS_R_HIST, A_SALARY_SHEET_TEMPL, A_SALARY_SHEET_TEMPL_R, A_TIMEPLAN_LIST, A_TIMESHEET, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R, A_TIMESHEET_TEMPL, A_TIMESHEET_TEMPL_R, A_UNTAXED_MIN
- Used from C#: Classes/DatasetImporter.cs

#### SP_X_CLEAR_F

- Writes: F_ACP1, F_ACP21, F_ACP211, F_ACP22, F_ACP23, F_ACP24, F_ACP25, F_ACP25A, F_ACP6, F_ACPLAN, F_ACPVN, F_BAL0, F_BALA1, F_BALA2, F_BALA3, F_BANKS, F_CURRENCY, F_DOCS0, F_DOCTYP, F_DOCTYPA, F_DOCTYPB, F_LOPS, F_LOPSD, F_OPS, F_OPSD, F_PERSONS, F_PERSONTYP
- Used from C#: Classes/DatasetImporter.cs

#### SP_X_CLEAR_P

- Writes: P_CAT1, P_CATD, P_CATT, P_DEPARTMENTS, P_EVENTS, P_ITEMS, P_ITEMS_EVENTS, P_PLACES, P_TAXDEPRECYEAR
- Used from C#: Classes/DatasetImporter.cs

#### SP_X_GENIDS_A

- Reads: A_BANKS, A_EVENTS, A_EVENT_TYPES, A_EVENT_TYPES2, A_FP_PAYLISTS, A_FP_PAYLISTS_R, A_PASTDATA, A_PASTDATA_2, A_PAYLISTS, A_PAYLISTS_R, A_PAYLIST_TEMPL, A_PAYLIST_TEMPL_R, A_PERSONS, A_PERSONS_FIZ, A_PERSONS_R, A_PIECEWORK, A_PIECEWORK_CATALOG, A_PIECEWORK_CATSTRUCT, A_PLUSMINUS_FROM, A_PLUSMINUS_TYPES, A_POSITIONS, A_POSITIONS_PLUSMINUS, A_POSITIONS_R, A_RATES, A_REPORT_CODES, A_SALARY_PLUSMINUS, A_SALARY_SHEETS, A_SALARY_SHEETS_R, A_SALARY_SHEETS_R_HIST, A_SALARY_SHEET_TEMPL, A_SALARY_SHEET_TEMPL_R, A_TIMEPLAN_LIST, A_TIMESHEET, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R, A_TIMESHEET_TEMPL, A_TIMESHEET_TEMPL_R, A_UNTAXED_MIN
- Used from C#: Classes/DatasetImporter.cs

#### SP_X_GENIDS_F

- Reads: F_BAL0, F_BALA2, F_BALA21, F_BALA3, F_DOCS0, F_LOGX, F_LOPS, F_LOPSD, F_LXOP, F_OPS, F_OPSD, F_PERSONTYP
- Calls: `SP_F_OPSD_GETNEXTNRFORYEARA_K`
- Used from C#: Classes/DatasetImporter.cs

#### SP_X_GENIDS_P

- Reads: P_CAT1, P_CATD, P_CATT, P_DEPARTMENTS, P_EVENTS, P_ITEMS, P_ITEMS_EVENTS, P_PLACES, P_TAXDEPRECYEAR
- Used from C#: Classes/DatasetImporter.cs
