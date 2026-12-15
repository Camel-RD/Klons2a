# Database – Salary / payroll (A_)

> Generated from `Klons2/DB/base/klons_00.sql` by `docs/tools/gen_dbdocs.py`; table and column descriptions are hand-written in `docs/tools/table_desc.py`. Regenerate after schema changes.

45 tables (2 report/scratch), 98 stored procedures.

## Relationships

```mermaid
erDiagram
    A_POSITIONS ||--o{ A_EVENTS : "IDA"
    A_EVENT_TYPES ||--o{ A_EVENTS : "IDN"
    A_EVENT_TYPES2 ||--o{ A_EVENTS : "IDN2"
    A_PERSONS ||--o{ A_EVENTS : "IDP"
    A_PERSONS_FIZ ||--o{ A_FP_PAYLISTS_R : "IDP"
    A_FP_PAYLISTS ||--o{ A_FP_PAYLISTS_R : "IDS"
    A_PERSONS ||--o{ A_PASTDATA : "IDP"
    A_PERSONS ||--o{ A_PASTDATA_2 : "IDP"
    A_DEPARTMENTS ||--o{ A_PAYLISTS : "DEP"
    A_POSITIONS ||--o{ A_PAYLISTS_R : "IDAM"
    A_PERSONS ||--o{ A_PAYLISTS_R : "IDP"
    A_PAYLISTS ||--o{ A_PAYLISTS_R : "IDS"
    A_DEPARTMENTS ||--o{ A_PAYLIST_TEMPL : "DEP"
    A_POSITIONS ||--o{ A_PAYLIST_TEMPL_R : "IDAM"
    A_PERSONS ||--o{ A_PAYLIST_TEMPL_R : "IDP"
    A_PAYLIST_TEMPL ||--o{ A_PAYLIST_TEMPL_R : "IDS"
    A_BANKS ||--o{ A_PERSONS : "BANK_ID"
    A_BANKS ||--o{ A_PERSONS_FIZ : "BANK_ID"
    A_PERSONS ||--o{ A_PERSONS_R : "IDP"
    A_POSITIONS ||--o{ A_PIECEWORK : "IDA"
    A_PIECEWORK_CATALOG ||--o{ A_PIECEWORK : "IDK"
    A_PERSONS ||--o{ A_PIECEWORK : "IDP"
    A_PIECEWORK_CATSTRUCT ||--o{ A_PIECEWORK_CATALOG : "IDS"
    A_DEPARTMENTS ||--o{ A_POSITIONS : "IDDEP"
    A_PERSONS ||--o{ A_POSITIONS : "IDP"
    A_POSITIONS ||--o{ A_POSITIONS_PLUSMINUS : "IDA"
    A_PLUSMINUS_FROM ||--o{ A_POSITIONS_PLUSMINUS : "IDNO"
    A_PERSONS ||--o{ A_POSITIONS_PLUSMINUS : "IDP"
    A_PLUSMINUS_TYPES ||--o{ A_POSITIONS_PLUSMINUS : "IDSV"
    A_POSITIONS ||--o{ A_POSITIONS_R : "IDA"
    A_DEPARTMENTS ||--o{ A_POSITIONS_R : "IDDEP"
    A_POSITIONS ||--o{ A_SALARY_PLUSMINUS : "IDA"
    A_POSITIONS_PLUSMINUS ||--o{ A_SALARY_PLUSMINUS : "IDAP"
    A_PLUSMINUS_FROM ||--o{ A_SALARY_PLUSMINUS : "IDNO"
    A_PERSONS ||--o{ A_SALARY_PLUSMINUS : "IDP"
    A_PLUSMINUS_TYPES ||--o{ A_SALARY_PLUSMINUS : "IDSV"
    A_SALARY_SHEETS_R ||--o{ A_SALARY_PLUSMINUS : "IDSX"
    A_DEPARTMENTS ||--o{ A_SALARY_SHEETS : "DEP"
    A_POSITIONS ||--o{ A_SALARY_SHEETS_R : "IDAM"
    A_PERSONS ||--o{ A_SALARY_SHEETS_R : "IDP"
    A_SALARY_SHEETS ||--o{ A_SALARY_SHEETS_R : "IDS"
    A_SALARY_SHEETS ||--o{ A_SALARY_SHEETS_R : "IDST"
    A_DEPARTMENTS ||--o{ A_SALARY_SHEET_TEMPL : "DEP"
    A_POSITIONS ||--o{ A_SALARY_SHEET_TEMPL_R : "IDAM"
    A_PERSONS ||--o{ A_SALARY_SHEET_TEMPL_R : "IDP"
    A_SALARY_SHEET_TEMPL ||--o{ A_SALARY_SHEET_TEMPL_R : "IDS"
    A_TIMESHEET_LISTS_R ||--o{ A_TIMESHEET : "IDL"
    A_TIMEPLAN_LIST ||--o{ A_TIMESHEET : "IDP"
    A_DEPARTMENTS ||--o{ A_TIMESHEET_LISTS : "DEP"
    A_POSITIONS ||--o{ A_TIMESHEET_LISTS_R : "IDAM"
    A_PERSONS ||--o{ A_TIMESHEET_LISTS_R : "IDP"
    A_TIMESHEET_LISTS ||--o{ A_TIMESHEET_LISTS_R : "IDS"
    A_DEPARTMENTS ||--o{ A_TIMESHEET_TEMPL : "DEP"
    A_POSITIONS ||--o{ A_TIMESHEET_TEMPL_R : "IDAM"
    A_PERSONS ||--o{ A_TIMESHEET_TEMPL_R : "IDP"
    A_TIMEPLAN_LIST ||--o{ A_TIMESHEET_TEMPL_R : "IDPL"
    A_TIMESHEET_TEMPL ||--o{ A_TIMESHEET_TEMPL_R : "IDS"
    A_PERSONS ||--o{ A_UNTAXED_MIN : "IDP"
```

## Tables

### A_BANKS

Banks for employee accounts.

- PK: `ID`
- 1 seed rows in the empty template DB
- Referenced by: [A_PERSONS](#a_persons).BANK_ID, [A_PERSONS_FIZ](#a_persons_fiz).BANK_ID
- Triggers: `A_BANKS_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.BANKS`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SID | VARCHAR(8) | NOT NULL |  |  |
| NAME | VARCHAR(50) | NOT NULL |  |  |

### A_DEPARTMENTS

Departments with default posting accounts (ACC1..ACC6).

- PK: `ID`
- 3 seed rows in the empty template DB
- Referenced by: [A_PAYLISTS](#a_paylists).DEP, [A_PAYLIST_TEMPL](#a_paylist_templ).DEP, [A_POSITIONS](#a_positions).IDDEP, [A_POSITIONS_R](#a_positions_r).IDDEP, [A_SALARY_SHEETS](#a_salary_sheets).DEP, [A_SALARY_SHEET_TEMPL](#a_salary_sheet_templ).DEP, [A_TIMESHEET_LISTS](#a_timesheet_lists).DEP, [A_TIMESHEET_TEMPL](#a_timesheet_templ).DEP
- C# dataset table(s): `KlonsADataSet.DEPARTMENTS`
- Written by procedures (1): `SP_X_CLEAR_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(15) | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| ACC1 | VARCHAR(15) |  |  |  |
| ACC2 | VARCHAR(15) |  |  |  |
| ACC3 | VARCHAR(15) |  |  |  |
| ACC4 | VARCHAR(15) |  |  |  |
| ACC5 | VARCHAR(15) |  |  |  |
| ACC6 | VARCHAR(15) |  |  |  |
| USED | SMALLINT | NOT NULL | 1 |  |
| USED_DT1 | DATE |  |  |  |
| USED_DT2 | DATE |  |  |  |

### A_EVENTS

Personnel events (hire, dismissal, vacation, sick leave…) with dates and day counts.

- PK: `ID`
- FK `IDA` → [A_POSITIONS](#a_positions)
- FK `IDN` → [A_EVENT_TYPES](#a_event_types)
- FK `IDN2` → [A_EVENT_TYPES2](#a_event_types2)
- FK `IDP` → [A_PERSONS](#a_persons)
- Triggers: `A_EVENTS_BI` (before insert)
- Indices: `A_EVENTS_IDA` (IDA), `A_EVENTS_IDN` (IDN), `A_EVENTS_IDN2` (IDN2), `A_EVENTS_IDP` (IDP)
- C# dataset table(s): `KlonsADataSet.EVENTS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (7): `SP_A_A`, `SP_A_REP_IINK_P1`, `SP_A_REP_IINK_P2`, `SP_A_REP_PDT`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDA | INTEGER |  |  |  |
| IDN | INTEGER | NOT NULL |  |  |
| IDN2 | INTEGER |  |  |  |
| DATE1 | DATE | NOT NULL |  |  |
| DATE2 | DATE |  |  |  |
| DATE3 | DATE |  |  |  |
| DESCR | VARCHAR(200) |  |  |  |
| DOCNR | VARCHAR(20) |  |  |  |
| SCODE | VARCHAR(5) |  |  |  |
| DAYS | FLOAT | NOT NULL | 0 |  |
| OCCUPATION_CODE | VARCHAR(7) |  |  |  |
| DAYS2 | FLOAT | NOT NULL | 0 |  |

### A_EVENT_TYPES

Event type catalogue.

- PK: `ID`
- 21 seed rows in the empty template DB
- Referenced by: [A_EVENTS](#a_events).IDN
- Triggers: `A_EVENT_TYPES_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.EVENT_TYPES`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DESCR | VARCHAR(100) |  |  |  |
| SN | INTEGER |  | 0 |  |
| IS_DATE_INT | SMALLINT |  | 0 |  |
| TP1 | INTEGER |  | 0 |  |
| TP2 | INTEGER | NOT NULL | 0 |  |
| SCODE | VARCHAR(5) |  |  |  |

### A_EVENT_TYPES2

Additional event codes.

- PK: `ID`
- 2 seed rows in the empty template DB
- Referenced by: [A_EVENTS](#a_events).IDN2
- Triggers: `A_EVENT_TYPES2_BI` (before insert)
- Indices: `A_EVENT_TYPES2_TAG` unique (TAG)
- C# dataset table(s): `KlonsADataSet.EVENT_TYPES2`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| TAG | VARCHAR(10) | NOT NULL |  |  |
| DESCR | VARCHAR(50) | NOT NULL |  |  |

### A_FP_PAYLISTS

Payment lists for natural persons (non-employees) – header.

- PK: `ID`
- Referenced by: [A_FP_PAYLISTS_R](#a_fp_paylists_r).IDS
- Triggers: `A_FP_PAYLISTS_BI` (before insert)
- Indices: `A_FP_PAYLISTS_MT` (MT), `A_FP_PAYLISTS_YR` (YR)
- C# dataset table(s): `KlonsADataSet.FP_PAYLISTS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (5): `SP_A_FP_PAYLISTS_PER_01`, `SP_A_FP_PAYLISTS_PER_R_01`, `SP_A_REP_IINK_21`, `SP_A_REP_IINK_22`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 1 |  |
| YR | INTEGER | NOT NULL |  |  |
| MT | INTEGER | NOT NULL |  |  |
| PAYDATE | DATE | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |

### A_FP_PAYLISTS_R

Payment list rows for natural persons with tax calculation.

- PK: `ID`
- FK `IDP` → [A_PERSONS_FIZ](#a_persons_fiz)
- FK `IDS` → [A_FP_PAYLISTS](#a_fp_paylists)
- Triggers: `A_FP_PAYLISTS_R_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.FP_PAYLISTS_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (4): `SP_A_FP_PAYLISTS_PER_R_01`, `SP_A_REP_IINK_21`, `SP_A_REP_IINK_22`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 1 |  |
| DATE1 | DATE | NOT NULL |  |  |
| DATE2 | DATE | NOT NULL |  |  |
| PAYDATE | DATE | NOT NULL |  |  |
| TAX_TP | SMALLINT | NOT NULL | 0 |  |
| INCOME_ID | VARCHAR(4) | NOT NULL | '1001' |  |
| DESCR | VARCHAR(50) |  |  |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| AUTHORS_FEE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SIRATETP | SMALLINT | NOT NULL | 0 |  |
| SIRATEDD | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SIRATEDN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SIDD | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SIDN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_PERC | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_FROM | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_RATE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| CASH | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_HOLIDAYS

Public holidays and transferred working days by date.

- PK: `DT`
- 195 seed rows in the empty template DB
- C# dataset table(s): `KlonsADataSet.HOLIDAYS`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_A_HOLIDAYS_01`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| DT | DATE | NOT NULL |  |  |
| TAG | SMALLINT |  | 0 |  |

### A_INCOME_CODES

Income type codes for FP pay lists / EDS reports.

- PK: `ID`
- 70 seed rows in the empty template DB
- C# dataset table(s): `KlonsADataSet.INCOME_CODES`
- Written by procedures (1): `SP_X_CLEAR_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(4) | NOT NULL |  |  |
| DESCR | VARCHAR(400) | NOT NULL |  |  |
| P1 | INTEGER | NOT NULL | 0 |  |
| P2 | INTEGER | NOT NULL | 0 |  |
| USED | INTEGER | NOT NULL | 1 |  |

### A_PASTDATA

Historical monthly pay/time data used for average-pay calculations (vacation, sick pay).

- PK: `ID`
- FK `IDP` → [A_PERSONS](#a_persons)
- Triggers: `A_PASTDATA_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PASTDATA`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_AVPAYCALC_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| YR | INTEGER | NOT NULL | 2015 |  |
| MT | INTEGER | NOT NULL | 1 |  |
| BRUTO | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| CALDAYS | INTEGER | NOT NULL | 0 |  |
| DAYSMT | INTEGER | NOT NULL | 0 |  |
| HOURSMT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| DAYS | INTEGER | NOT NULL | 0 |  |
| HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| PLANDAYS | INTEGER | NOT NULL | 0 |  |
| PLANHOURS | FLOAT | NOT NULL | 0 |  |
| BRUTO2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_PASTDATA_2

Historical payout/tax data.

- PK: `ID`
- FK `IDP` → [A_PERSONS](#a_persons)
- Triggers: `A_PASTDATA_2_BI` (before insert)
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| DT | DATE | NOT NULL |  |  |
| PAY_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| UNTAXED_MINIMUM | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_DEPENDANTS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_TP | SMALLINT | NOT NULL | 0 |  |
| PF_NT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| LI_NT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| HI_NT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_EXP | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| WITHHOLDINGS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAYT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_TAXED_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOSAI_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOTTAXED_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| UNTAXED_MINIMUM_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_DPENDANTS_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PF_NT_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| LI_NT_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| HI_NT_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_EXP_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| WITHHOLDINGS_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAYT_P | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_PAYLISTS

Payment list header (salary payout).

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_PAYLISTS_R](#a_paylists_r).IDS
- Triggers: `A_PAYLISTS_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PAYLISTS`
- Written by procedures (3): `SP_A_CLEAR`, `SP_A_PAYLISTS_SUM_TOTALS`, `SP_X_CLEAR_A`
- Read by procedures (24): `SP_A_PAYLISTS_PER_01`, `SP_A_PAYLISTS_R_PER_01`, `SP_A_PAY_MATCHLISTS_01`, `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_02A`, `SP_A_PAY_MATCHLISTS_04`, `SP_A_PAY_MATCHLISTS_11`, `SP_A_PAY_MATCHLISTS_14`, `SP_A_PAY_MATCHLISTS_21`, `SP_A_PAY_SALDO_01`, `SP_A_PAY_SALDO_02`, `SP_A_PAY_SALDO_03`, `SP_A_PAY_X_1`, `SP_A_REP_AGGREGATE_01`, `SP_A_REP_AGGREGATE_02`, `SP_A_REP_IINK_01`, `SP_A_REP_IINK_03`, `SP_A_REP_IINK_31`, `SP_A_REP_IINK_L1`, `SP_A_REP_IINK_L2`, `SP_A_REP_IINK_L3`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 0 |  |
| YR | INTEGER | NOT NULL | 0 |  |
| MT | INTEGER | NOT NULL | 0 |  |
| DT | DATE | NOT NULL |  |  |
| DEP | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(50) | NOT NULL | '?' |  |
| DOPAY | SMALLINT | NOT NULL | 1 |  |
| TOTAL_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TPPAY | INTEGER | NOT NULL | 0 |  |

### A_PAYLISTS_R

Payment list rows per person/position: pay, IIN, advance, withholdings.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDS` → [A_PAYLISTS](#a_paylists)
- Triggers: `A_PAYLISTS_R_BI` (before insert)
- Indices: `A_PAYLISTS_R_IDAM` (IDAM), `A_PAYLISTS_R_IDP` (IDP), `A_PAYLISTS_R_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.PAYLISTS_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (26): `SP_A_PAYLISTS_R_PER_01`, `SP_A_PAYLISTS_SUM_TOTALS`, `SP_A_PAY_MATCHLISTS_01`, `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_02A`, `SP_A_PAY_MATCHLISTS_03`, `SP_A_PAY_MATCHLISTS_04`, `SP_A_PAY_MATCHLISTS_11`, `SP_A_PAY_MATCHLISTS_13`, `SP_A_PAY_MATCHLISTS_14`, `SP_A_PAY_MATCHLISTS_21`, `SP_A_PAY_SALDO_01`, `SP_A_PAY_SALDO_02`, `SP_A_PAY_SALDO_03`, `SP_A_PAY_X_1`, `SP_A_REP_AGGREGATE_01`, `SP_A_REP_AGGREGATE_02`, `SP_A_REP_IINK_01`, `SP_A_REP_IINK_03`, `SP_A_REP_IINK_31`, `SP_A_REP_IINK_L1`, `SP_A_REP_IINK_L2`, `SP_A_REP_IINK_L3`, `SP_A_STATS_01`, `SP_A_STATS_02` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDAM | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 0 |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| WITHHOLDINGS0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TPAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| WITHHOLDINGS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TPAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| DT1 | DATE |  |  |  |
| DT2 | DATE |  |  |  |
| R1 | FLOAT | NOT NULL | 0 |  |
| R2 | FLOAT | NOT NULL | 0 |  |
| S0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| S1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| S2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ID_SHR_1 | INTEGER |  |  |  |
| ID_SHR_2 | INTEGER |  |  |  |
| PAY_TAXED_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOSAI_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOTTAXED_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| UNTAXED_MINIMUM_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_DEPENDANTS_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_TP_1 | SMALLINT | NOT NULL | 0 |  |
| DNSI_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PFNT_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| LINT_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| HINT_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_EXP_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_TAXED_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOSAI_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_NOTTAXED_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| UNTAXED_MINIMUM_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_DEPENDANTS_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX2_TP_2 | SMALLINT | NOT NULL | 0 |  |
| DNSI_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PFNT_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| LINT_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| HINT_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IINEX_EXP_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_PAYLIST_TEMPL

Payment list templates.

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_PAYLIST_TEMPL_R](#a_paylist_templ_r).IDS
- Triggers: `A_PAYLIST_TEMPL_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PAYLIST_TEMPL`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| CODE | VARCHAR(15) |  |  |  |
| DEP | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| USED | SMALLINT | NOT NULL | 1 |  |

### A_PAYLIST_TEMPL_R

Payment list template rows.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDS` → [A_PAYLIST_TEMPL](#a_paylist_templ)
- Triggers: `A_PAYLIST_TEMPL_R_BI` (before insert)
- Indices: `A_PAYLIST_TEMPL_R_IDAM` (IDAM), `A_PAYLIST_TEMPL_R_IDP` (IDP), `A_PAYLIST_TEMPL_R_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.PAYLIST_TEMPL_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (3): `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDAM | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 0 |  |

### A_PERSONS

Employees (personal data, bank account, defaults).

- PK: `ID`
- FK `BANK_ID` → [A_BANKS](#a_banks)
- Referenced by: [A_EVENTS](#a_events).IDP, [A_PASTDATA](#a_pastdata).IDP, [A_PASTDATA_2](#a_pastdata_2).IDP, [A_PAYLISTS_R](#a_paylists_r).IDP, [A_PAYLIST_TEMPL_R](#a_paylist_templ_r).IDP, [A_PERSONS_R](#a_persons_r).IDP, [A_PIECEWORK](#a_piecework).IDP, [A_POSITIONS](#a_positions).IDP, [A_POSITIONS_PLUSMINUS](#a_positions_plusminus).IDP, [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDP, [A_SALARY_SHEETS_R](#a_salary_sheets_r).IDP, [A_SALARY_SHEET_TEMPL_R](#a_salary_sheet_templ_r).IDP, [A_TIMESHEET_LISTS_R](#a_timesheet_lists_r).IDP, [A_TIMESHEET_TEMPL_R](#a_timesheet_templ_r).IDP, [A_UNTAXED_MIN](#a_untaxed_min).IDP
- Triggers: `A_PERSONS_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PERSONS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (3): `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| FNAME | VARCHAR(20) | NOT NULL |  |  |
| LNAME | VARCHAR(20) | NOT NULL |  |  |
| NAME_DATIVE | VARCHAR(40) |  |  |  |
| NAME_ACCUSATIVE | VARCHAR(40) |  |  |  |
| GENDER | SMALLINT | NOT NULL | 0 |  |
| BIRTH_DATE | DATE | NOT NULL |  |  |
| PK | VARCHAR(20) |  |  |  |
| ADDRESS | VARCHAR(200) |  |  |  |
| CITY | VARCHAR(20) |  |  |  |
| STATE | VARCHAR(20) |  |  |  |
| COUNTRY | VARCHAR(20) |  |  |  |
| POSTAL_CODE | VARCHAR(10) |  |  |  |
| TERRITORIAL_CODE | VARCHAR(10) |  |  |  |
| PASSPORT_NO | VARCHAR(20) |  |  |  |
| PASSPORT_ISSUER | VARCHAR(50) |  |  |  |
| PASSPORT_DATE | DATE |  |  |  |
| PHONE | VARCHAR(30) |  |  |  |
| EMAIL | VARCHAR(50) |  |  |  |
| BANK_ID | INTEGER |  |  |  |
| BANK_ACC | VARCHAR(50) |  |  |  |
| COMMENTS | VARCHAR(1000) |  |  |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_DAYS | FLOAT | NOT NULL | 0 |  |
| USED | SMALLINT | NOT NULL | 1 |  |
| USED_DT1 | DATE |  |  |  |
| USED_DT2 | DATE |  |  |  |

### A_PERSONS_FIZ

Natural persons paid outside employment (royalties, services) for the FP pay lists.

- PK: `ID`
- FK `BANK_ID` → [A_BANKS](#a_banks)
- Referenced by: [A_FP_PAYLISTS_R](#a_fp_paylists_r).IDP
- Triggers: `A_PERSONS_FIZ_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PERSONS_FIZ`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| FNAME | VARCHAR(20) | NOT NULL |  |  |
| LNAME | VARCHAR(20) | NOT NULL |  |  |
| NAME_DATIVE | VARCHAR(40) |  |  |  |
| NAME_ACCUSATIVE | VARCHAR(40) |  |  |  |
| GENDER | SMALLINT | NOT NULL | 0 |  |
| BIRTH_DATE | DATE | NOT NULL |  |  |
| PK | VARCHAR(20) |  |  |  |
| ADDRESS | VARCHAR(200) |  |  |  |
| CITY | VARCHAR(20) |  |  |  |
| STATE | VARCHAR(20) |  |  |  |
| COUNTRY | VARCHAR(20) |  |  |  |
| POSTAL_CODE | VARCHAR(10) |  |  |  |
| TERRITORIAL_CODE | VARCHAR(10) |  |  |  |
| PASSPORT_NO | VARCHAR(20) |  |  |  |
| PASSPORT_ISSUER | VARCHAR(50) |  |  |  |
| PASSPORT_DATE | DATE |  |  |  |
| PHONE | VARCHAR(30) |  |  |  |
| EMAIL | VARCHAR(50) |  |  |  |
| BANK_ID | INTEGER |  |  |  |
| BANK_ACC | VARCHAR(50) |  |  |  |
| TAXREG_NO | VARCHAR(20) |  |  |  |
| COMMENTS | VARCHAR(1000) |  |  |  |
| USED | SMALLINT | NOT NULL | 1 |  |
| USED_DT1 | DATE |  |  |  |
| USED_DT2 | DATE |  |  |  |

### A_PERSONS_R

Time-versioned employee tax data (EDIT_DATE): tax book, disability, pensioner status, dependants…

- PK: `ID`
- FK `IDP` → [A_PERSONS](#a_persons) (on delete cascade)
- Triggers: `A_PERSONS_R_BI` (before insert)
- Indices: `A_PERSONS_R_IDP` (IDP)
- C# dataset table(s): `KlonsADataSet.PERSONS_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| EDIT_DATE | DATE | NOT NULL |  |  |
| FNAME | VARCHAR(20) | NOT NULL |  |  |
| LNAME | VARCHAR(20) | NOT NULL |  |  |
| PERSON_CODE | VARCHAR(20) | NOT NULL |  |  |
| TERRITORIAL_CODE | VARCHAR(10) |  |  |  |
| TAXDOC_SERIAL | VARCHAR(10) |  |  |  |
| TAXDOC_NO | VARCHAR(20) |  |  |  |
| TAXDOC_ISSUER | VARCHAR(50) |  |  |  |
| TAXREG_NO | VARCHAR(20) |  |  |  |
| INVALID | SMALLINT | NOT NULL | 0 |  |
| PENSIONER | SMALLINT | NOT NULL | 0 |  |
| PRISONER | SMALLINT | NOT NULL | 0 |  |
| REPRES | SMALLINT | NOT NULL | 0 |  |
| PRET | SMALLINT | NOT NULL | 0 |  |
| APGAD_SK | SMALLINT | NOT NULL | 0 |  |
| PENSIONER_SP | SMALLINT | NOT NULL | 0 |  |
| NOT_OSA | SMALLINT | NOT NULL | 0 |  |

### A_PIECEWORK

Piecework records (quantity × rate).

- PK: `ID`
- FK `IDA` → [A_POSITIONS](#a_positions)
- FK `IDK` → [A_PIECEWORK_CATALOG](#a_piecework_catalog)
- FK `IDP` → [A_PERSONS](#a_persons)
- Triggers: `A_PIECEWORK_BI` (before insert)
- Indices: `A_PIECEWORK_IDA` (IDA), `A_PIECEWORK_IDK` (IDK), `A_PIECEWORK_IDP` (IDP)
- C# dataset table(s): `KlonsADataSet.PIECEWORK`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_PIECEWORK_PER_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDK | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDA | INTEGER | NOT NULL |  |  |
| DT | DATE | NOT NULL |  |  |
| UNIT | VARCHAR(10) | NOT NULL | '?' |  |
| QUANTITY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) |  |  |  |
| RATE | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) |  |  |  |
| BONUS | FLOAT | NOT NULL | 0 |  |
| PAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) |  |  |  |
| TIMEUNIT | INTEGER | NOT NULL | 0 |  |
| TIMEUSE | FLOAT | NOT NULL | 0 |  |
| TIMEUSEINHOURS | FLOAT | NOT NULL | 0 |  |

### A_PIECEWORK_CATALOG

Piecework catalogue with pay and time norms.

- PK: `ID`
- FK `IDS` → [A_PIECEWORK_CATSTRUCT](#a_piecework_catstruct)
- Referenced by: [A_PIECEWORK](#a_piecework).IDK
- Triggers: `A_PIECEWORK_CATALOG_BI` (before insert)
- Indices: `A_PIECEWORK_CATALOG_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.PIECEWORK_CATALOG`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(200) | NOT NULL | '?' |  |
| UNIT | VARCHAR(10) | NOT NULL | '?' |  |
| RATE | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| TIMEUNIT | INTEGER | NOT NULL | 0 |  |
| TIMEUSE | FLOAT | NOT NULL | 0 |  |
| TIMEUSEINHOURS | FLOAT | NOT NULL | 0 |  |
| USED | SMALLINT | NOT NULL | 1 |  |

### A_PIECEWORK_CATSTRUCT

Piecework catalogue grouping.

- PK: `ID`
- Referenced by: [A_PIECEWORK_CATALOG](#a_piecework_catalog).IDS
- Triggers: `A_PIECEWORK_CATSTRUCT_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PIECEWORK_CATSTRUCT`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(200) | NOT NULL | '?' |  |
| USED | SMALLINT | NOT NULL | 1 |  |

### A_PLUSMINUS_FROM

Bases from which additions/deductions are calculated.

- PK: `ID`
- 7 seed rows in the empty template DB
- Referenced by: [A_POSITIONS_PLUSMINUS](#a_positions_plusminus).IDNO, [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDNO
- Triggers: `A_PLUSMINUS_FROM_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PLUSMINUS_FROM`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| TP1 | INTEGER |  | 0 |  |
| TP2 | INTEGER |  | 0 |  |
| TP3 | INTEGER |  | 0 |  |
| SN | INTEGER |  | 0 |  |
| DESCR2 | VARCHAR(50) |  |  |  |

### A_PLUSMINUS_TYPES

Types of pay additions/deductions.

- PK: `ID`
- 13 seed rows in the empty template DB
- Referenced by: [A_POSITIONS_PLUSMINUS](#a_positions_plusminus).IDSV, [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDSV
- Triggers: `A_PLUSMINUS_TYPES_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.PLUSMINUS_TYPES`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| DESCR2 | VARCHAR(15) |  |  |  |
| SN | INTEGER |  | 0 |  |
| TP1 | INTEGER |  | 0 |  |
| TP2 | INTEGER |  | 0 |  |
| TP3 | INTEGER |  | 0 |  |

### A_POSITIONS

Employee positions (one person can hold several).

- PK: `ID`
- FK `IDDEP` → [A_DEPARTMENTS](#a_departments)
- FK `IDP` → [A_PERSONS](#a_persons)
- Referenced by: [A_EVENTS](#a_events).IDA, [A_PAYLISTS_R](#a_paylists_r).IDAM, [A_PAYLIST_TEMPL_R](#a_paylist_templ_r).IDAM, [A_PIECEWORK](#a_piecework).IDA, [A_POSITIONS_PLUSMINUS](#a_positions_plusminus).IDA, [A_POSITIONS_R](#a_positions_r).IDA, [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDA, [A_SALARY_SHEETS_R](#a_salary_sheets_r).IDAM, [A_SALARY_SHEET_TEMPL_R](#a_salary_sheet_templ_r).IDAM, [A_TIMESHEET_LISTS_R](#a_timesheet_lists_r).IDAM, [A_TIMESHEET_TEMPL_R](#a_timesheet_templ_r).IDAM
- Triggers: `A_POSITIONS_BI` (before insert)
- Indices: `A_POSITIONS_IDP` (IDP)
- C# dataset table(s): `KlonsADataSet.POSITIONS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (10): `SP_A_PAY_MATCHLISTS_01`, `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_02A`, `SP_A_PAY_MATCHLISTS_12`, `SP_A_PAY_SALDO_01`, `SP_A_PAY_SALDO_02`, `SP_A_PAY_SALDO_03`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDDEP | VARCHAR(15) |  |  |  |
| TITLE | VARCHAR(50) | NOT NULL | '?' |  |
| APPLY_IIN_EXEMPTIONS | SMALLINT | NOT NULL | 1 |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| USED | SMALLINT | NOT NULL | 1 |  |
| USED_DT1 | DATE |  |  |  |
| USED_DT2 | SMALLINT |  |  |  |

### A_POSITIONS_PLUSMINUS

Recurring additions/deductions attached to a position for a date range.

- PK: `ID`
- FK `IDA` → [A_POSITIONS](#a_positions)
- FK `IDNO` → [A_PLUSMINUS_FROM](#a_plusminus_from)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDSV` → [A_PLUSMINUS_TYPES](#a_plusminus_types)
- Referenced by: [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDAP
- Triggers: `A_POSITIONS_PLUSMINUS_BI` (before insert)
- Indices: `A_POSITIONS_PLUSMINUS_IDA` (IDA), `A_POSITIONS_PLUSMINUS_IDNO` (IDNO), `A_POSITIONS_PLUSMINUS_IDSV` (IDSV)
- C# dataset table(s): `KlonsADataSet.POSITIONS_PLUSMINUS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_POSITIONS_PLUSMINUS_PER_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDA | INTEGER |  |  |  |
| DATE1 | DATE |  |  |  |
| DATE2 | DATE |  |  |  |
| IDSV | INTEGER |  |  |  |
| IDNO | INTEGER |  |  |  |
| IDIE | INTEGER |  |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| RATE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| RATE_TYPE | SMALLINT |  | 0 |  |
| IS_INAVPAY | SMALLINT | NOT NULL | 1 |  |
| IS_PAID | SMALLINT | NOT NULL | 1 |  |

### A_POSITIONS_R

Time-versioned position terms: salary type, rates for night/overtime/holiday work, norms.

- PK: `ID`
- FK `IDA` → [A_POSITIONS](#a_positions)
- FK `IDDEP` → [A_DEPARTMENTS](#a_departments)
- Triggers: `A_POSITIONS_R_BI` (before insert)
- Indices: `A_POSITIONS_R_IDA` (IDA)
- C# dataset table(s): `KlonsADataSet.POSITIONS_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_REP_AGGREGATE_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDA | INTEGER | NOT NULL |  |  |
| IDDEP | VARCHAR(15) |  |  |  |
| TITLE | VARCHAR(50) | NOT NULL | '?' |  |
| TITLE_DATIVE | VARCHAR(50) | NOT NULL | '?' |  |
| TITLE_ACCUSATIVE | VARCHAR(50) | NOT NULL | '?' |  |
| SALARY_TYPE | SMALLINT | NOT NULL | 0 |  |
| SIXDAYWEEK | SMALLINT | NOT NULL | 0 |  |
| NORMAL_DAY_HOURS | INTEGER | NOT NULL | 8 |  |
| NORMAL_WEEK_HOURS | INTEGER | NOT NULL | 40 |  |
| RATE | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0.00 |  |
| RATE_NIGHT | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0.00 |  |
| RATE_NIGHT_TYPE | SMALLINT | NOT NULL | 0 |  |
| RATE_OVERTIME | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| RATE_OVERTIME_TYPE | SMALLINT | NOT NULL | 0 |  |
| RATE_HOLIDAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| RATE_HOLIDAY_TYPE | SMALLINT | NOT NULL | 0 |  |
| RATE_HOLIDAY_NIGHT | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| RATE_HOLIDAY_NIGHT_TYPE | SMALLINT | NOT NULL | 0 |  |
| RATE_HOLIDAY_OVERTIME | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| RATE_HOLIDAY_OVERTIME_TYPE | SMALLINT | NOT NULL | 0 |  |
| APPLY_IIN_EXEMPTIONS | SMALLINT | NOT NULL | 1 |  |
| ADVAMCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| OCCUPATION_CODE | VARCHAR(7) |  |  |  |
| USED | SMALLINT | NOT NULL | 1 |  |
| EDIT_DATE | DATE | NOT NULL |  |  |

### A_PROFESSIONS

Occupation classifier (profesiju klasifikators).

- PK: `ID`
- 4600 seed rows in the empty template DB
- C# dataset table(s): `KlonsADataSet.PROFESSIONS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(7) | NOT NULL |  |  |
| DESCR | VARCHAR(300) |  |  |  |
| CAT | SMALLINT |  | 0 |  |
| USED | SMALLINT |  | 0 |  |

### A_RATES

Statutory rates by effective date: IIN rate, social-insurance (VSAOI) employer/employee rates per category, untaxed minimum, allowances, minimum wage…

- PK: `ID`
- 14 seed rows in the empty template DB
- Triggers: `A_RATES_BI` (before insert)
- Indices: `A_RATES_ONDATE` unique (ONDATE)
- C# dataset table(s): `KlonsADataSet.RATES`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| ONDATE | DATE | NOT NULL |  |  |
| IIN_LIKME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDD_PAMATLIKME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDN_PAMATLIKME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDD_PENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDN_PENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDD_IZDPENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDN_IZDPENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDD_IESLODZ | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDN_IESLODZ | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDD_IESLODZ_PENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SIDN_IESLODZ_PENS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| NEPLIEK_MIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| APGAD | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| INVALID_12 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| INVALID_3 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| REPR | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| PRET | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| URN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| MIN_PAY_MONTH | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| MIN_PAY_HOUR | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_LIKME_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_LIKME_3 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_SLIEKSNIS_1 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_SLIEKSNIS_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_REPORT_CODES

Codes used in EDS employee reports.

- PK: `ID`
- 33 seed rows in the empty template DB
- Triggers: `A_REPORT_CODES_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.REPORT_CODES`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(5) | NOT NULL |  |  |
| DESCR | VARCHAR(700) |  |  |  |
| USED | INTEGER |  | 1 |  |
| TP1 | SMALLINT |  | 0 |  |
| TP2 | SMALLINT |  | 0 |  |

### A_SALARY_PLUSMINUS

Additions/deductions applied in a salary sheet row.

- PK: `ID`
- FK `IDA` → [A_POSITIONS](#a_positions)
- FK `IDAP` → [A_POSITIONS_PLUSMINUS](#a_positions_plusminus)
- FK `IDNO` → [A_PLUSMINUS_FROM](#a_plusminus_from)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDSV` → [A_PLUSMINUS_TYPES](#a_plusminus_types)
- FK `IDSX` → [A_SALARY_SHEETS_R](#a_salary_sheets_r)
- Triggers: `A_SALARY_PLUSMINUS_BI` (before insert)
- Indices: `A_SALARY_PLUSMINUS_IDA` (IDA), `A_SALARY_PLUSMINUS_IDAP` (IDP), `A_SALARY_PLUSMINUS_IDNO` (IDNO), `A_SALARY_PLUSMINUS_IDSV` (IDSV), `A_SALARY_PLUSMINUS_IDSX` (IDSX)
- C# dataset table(s): `KlonsADataSet.SALARY_PLUSMINUS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_SALARY_PLUSMINUS_PER_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDA | INTEGER |  |  |  |
| IDAP | INTEGER |  |  |  |
| IDSX | INTEGER | NOT NULL |  |  |
| IDSV | INTEGER |  |  |  |
| IDNO | INTEGER |  |  |  |
| IDIE | INTEGER |  |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| RATE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| RATE_TYPE | SMALLINT | NOT NULL | 0 |  |
| AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IS_INAVPAY | SMALLINT | NOT NULL | 1 |  |
| IS_PAID | SMALLINT | NOT NULL | 1 |  |

### A_SALARY_SHEETS

Salary calculation sheet (per month/department) header.

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_SALARY_SHEETS_R](#a_salary_sheets_r).IDS, [A_SALARY_SHEETS_R](#a_salary_sheets_r).IDST
- Triggers: `A_SALARY_SHEETS_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.SALARY_SHEETS`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (29): `SP_A_AVPAYCALC_01`, `SP_A_GET_MINMAX`, `SP_A_PAY_MATCHLISTS_01`, `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_02A`, `SP_A_PAY_MATCHLISTS_11`, `SP_A_PAY_MATCHLISTS_21`, `SP_A_PAY_SALDO_01`, `SP_A_PAY_SALDO_02`, `SP_A_PAY_SALDO_03`, `SP_A_PAY_X_1`, `SP_A_REP_AGGREGATE_01`, `SP_A_REP_AGGREGATE_02`, `SP_A_REP_IINK_01`, `SP_A_REP_IINK_02`, `SP_A_REP_IINK_03`, `SP_A_REP_IINK_11`, `SP_A_REP_IINK_12`, `SP_A_REP_IINK_13`, `SP_A_REP_IINK_31`, `SP_A_REP_IINK_L1`, `SP_A_REP_IINK_L2`, `SP_A_REP_IINK_L3`, `SP_A_SALARY_PLUSMINUS_PER_01`, `SP_A_SALARY_SHEETS_PER_01` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| YR | INTEGER | NOT NULL |  |  |
| MT | INTEGER | NOT NULL |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| DT1 | DATE |  |  |  |
| DT2 | DATE |  |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| DEP | VARCHAR(15) |  |  |  |
| KIND | SMALLINT | NOT NULL | 0 |  |
| IS_TEMP | SMALLINT | NOT NULL | 0 |  |

### A_SALARY_SHEETS_R

Salary sheet row: full calculation result for one person/position.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDS` → [A_SALARY_SHEETS](#a_salary_sheets)
- FK `IDST` → [A_SALARY_SHEETS](#a_salary_sheets)
- Referenced by: [A_SALARY_PLUSMINUS](#a_salary_plusminus).IDSX
- Triggers: `A_SALARY_SHEETS_R_BI` (before insert)
- Indices: `A_SALARY_SHEETS_R_IDAM` (IDAM), `A_SALARY_SHEETS_R_IDP` (IDP), `A_SALARY_SHEETS_R_IDS` (IDS), `A_SALARY_SHEETS_R_IDST` (IDST), `A_SALARY_SHEETS_R_IDSX` (IDSX)
- C# dataset table(s): `KlonsADataSet.SALARY_SHEETS_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (29): `SP_A_AVPAYCALC_01`, `SP_A_MAKE_SALARY_SHEET_R_HIST`, `SP_A_MAKE_SALARY_SHEET_R_HIST_2`, `SP_A_PAY_MATCHLISTS_01`, `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_02A`, `SP_A_PAY_MATCHLISTS_11`, `SP_A_PAY_MATCHLISTS_21`, `SP_A_PAY_SALDO_01`, `SP_A_PAY_SALDO_02`, `SP_A_PAY_SALDO_03`, `SP_A_PAY_X_1`, `SP_A_REP_AGGREGATE_01`, `SP_A_REP_AGGREGATE_02`, `SP_A_REP_IINK_01`, `SP_A_REP_IINK_02`, `SP_A_REP_IINK_03`, `SP_A_REP_IINK_11`, `SP_A_REP_IINK_12`, `SP_A_REP_IINK_13`, `SP_A_REP_IINK_31`, `SP_A_REP_IINK_L1`, `SP_A_REP_IINK_L2`, `SP_A_REP_IINK_L3`, `SP_A_SALARY_PLUSMINUS_PER_01` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER |  |  |  |
| IDSX | INTEGER |  |  |  |
| IDST | INTEGER |  |  |  |
| IS_TEMP | SMALLINT |  | 0 |  |
| TYPE_TAG | SMALLINT |  | 0 |  |
| IDP | INTEGER |  |  |  |
| IDAM | INTEGER |  |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| FNAME | VARCHAR(20) |  |  |  |
| LNAME | VARCHAR(20) |  |  |  |
| POSITION_TITLE | VARCHAR(50) |  |  |  |
| TERRITORIAL_CODE | VARCHAR(20) |  |  |  |
| CALENDAR_DAYS | INTEGER | NOT NULL | 0 |  |
| CALENDAR_DAYS_USE | INTEGER | NOT NULL | 0 |  |
| MONTH_WORKDAYS | INTEGER | NOT NULL | 0 |  |
| MONTH_WORKHOURS | FLOAT | NOT NULL | 0 |  |
| PLAN_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_WORK_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_WORK_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_HOLIDAYS_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_HOLIDAYS_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| SALARY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PAID_HOLIDAYS_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PAID_HOLIDAYS_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PIECEWORK | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SICKDAYS | INTEGER | NOT NULL | 0 |  |
| SICKDAYS_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| ACCIDENT_DAYS | INTEGER | NOT NULL | 0 |  |
| ACCIDENT_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AVERAGE_INCOME_DAYS | INTEGER | NOT NULL | 0 |  |
| AVERAGE_INCOME_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| FACT_AVPAY_FREE_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_FREE_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| FACT_AVPAY_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_WORKINHOLIDAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_HOURS | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOURS_OVERTIME | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOLIDAYS_HOURS | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOLIDAYS_HOURS_OVERT | FLOAT | NOT NULL | 0 |  |
| SALARY_AVPAY_FREE_DAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_WORK_DAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_WORK_DAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_HOLIDAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_HOLIDAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| BUSINESS_TRIP_DAYS | INTEGER | NOT NULL | 0 |  |
| BUSINESS_TRIP_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAID_HOLIDAYS | INTEGER | NOT NULL | 0 |  |
| PAID_HOLIDAYS_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DAYS_CURRENT | FLOAT | NOT NULL | 0 |  |
| VACATION_DAYS_NEXT | FLOAT | NOT NULL | 0 |  |
| VACATION_HOURS_CURRENT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| VACATION_HOURS_NEXT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| VACATION_PAY_CURRENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_PAY_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DNS_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DDS_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_REDUCE_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_CASH_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_PAY_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DNS_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DDS_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PLUS_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_AUTHORS_FEES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| MINUS_BEFORE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| MINUS_AFTER_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_PF_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_PF_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_LI_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_LI_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_HI_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_HI_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TOTAL_BEFORE_TAXES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADJUSTED_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_SN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_SN_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_DNSN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_DDSN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DNSN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DDSN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| DNSN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DDSN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SN_MAX_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_UNTAXED_MINIMUM0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_DEPENDANTS0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_RETALIATION0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_INVALIDITY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_NATIONAL_MOVEMENT0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_UNTAXED_MINIMUM | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_DEPENDANTS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_RETALIATION | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_INVALIDITY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.0 |  |
| IIN_EXEMPT_NATIONAL_MOVEMENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_EXPENSES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_2TP | SMALLINT | NOT NULL | 0 |  |
| IIN_EXEMPT_20 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| AMOUNT_BEFORE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_IIN_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_IIN2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| URVN_AMAOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PLUS_NOT_PAID | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_ADVANCE_CURRENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_ADVANCE_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_ADVANCE_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PAYT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_DATE | DATE |  |  |  |
| COMMENTS | VARCHAR(255) |  | 0.00 |  |
| WITHHOLD_FROM_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| FORAVPAYCALC_BRUTO | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| FORAVPAYCALC_PAYOUT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| FORAVPAYCALC_DAYS | INTEGER | NOT NULL | 0 |  |
| FORAVPAYCALC_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| AVPAYCALC_CALDAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| AVPAYCALC_DAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| AVPAYCALC_HOUR | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| DT_EDITED | TIMESTAMP |  |  |  |
| CALC_VER | INTEGER | NOT NULL | 0 |  |
| VACATION_DAYS_COMP | FLOAT | NOT NULL | 0 |  |
| VACATION_PAY_COMP | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_SALARY_SHEETS_R_HIST

History snapshots of salary sheet rows.

- PK: `IDH`
- Triggers: `A_SALARY_SHEETS_R_HIST_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.SALARY_SHEETS_R_HIST`
- Written by procedures (3): `SP_A_MAKE_SALARY_SHEET_R_HIST`, `SP_A_MAKE_SALARY_SHEET_R_HIST_2`, `SP_X_CLEAR_A`
- Read by procedures (3): `SP_A_SALARY_SHEETS_R_HIST_01`, `SP_A_SALARY_SHEETS_R_HIST_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDH | INTEGER | NOT NULL |  |  |
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER |  |  |  |
| IDSX | INTEGER |  |  |  |
| IDST | INTEGER |  |  |  |
| IS_TEMP | SMALLINT |  | 0 |  |
| TYPE_TAG | SMALLINT |  | 0 |  |
| IDP | INTEGER |  |  |  |
| IDAM | INTEGER |  |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| FNAME | VARCHAR(20) |  |  |  |
| LNAME | VARCHAR(20) |  |  |  |
| POSITION_TITLE | VARCHAR(50) |  |  |  |
| TERRITORIAL_CODE | VARCHAR(20) |  |  |  |
| CALENDAR_DAYS | INTEGER | NOT NULL | 0 |  |
| CALENDAR_DAYS_USE | INTEGER | NOT NULL | 0 |  |
| MONTH_WORKDAYS | INTEGER | NOT NULL | 0 |  |
| MONTH_WORKHOURS | FLOAT | NOT NULL | 0 |  |
| PLAN_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_WORK_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_WORK_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_WORK_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_WORK_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_DAYS | INTEGER | NOT NULL | 0 |  |
| PLAN_HOLIDAYS_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| PLAN_HOLIDAYS_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_HOLIDAYS_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| FACT_HOLIDAYS_HOURS_OVERTIME | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0.00 |  |
| SALARY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_HOLIDAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PAID_HOLIDAYS_DAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PAID_HOLIDAYS_NIGHT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SALARY_PIECEWORK | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SICKDAYS | INTEGER | NOT NULL | 0 |  |
| SICKDAYS_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| ACCIDENT_DAYS | INTEGER | NOT NULL | 0 |  |
| ACCIDENT_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AVERAGE_INCOME_DAYS | INTEGER | NOT NULL | 0 |  |
| AVERAGE_INCOME_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| FACT_AVPAY_FREE_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_FREE_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| FACT_AVPAY_WORK_DAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_WORKINHOLIDAYS | INTEGER | NOT NULL | 0 |  |
| FACT_AVPAY_HOURS | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOURS_OVERTIME | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOLIDAYS_HOURS | FLOAT | NOT NULL | 0 |  |
| FACT_AVPAY_HOLIDAYS_HOURS_OVERT | FLOAT | NOT NULL | 0 |  |
| SALARY_AVPAY_FREE_DAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_WORK_DAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_WORK_DAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_HOLIDAYS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| SALARY_AVPAY_HOLIDAYS_OVERTIME | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| BUSINESS_TRIP_DAYS | INTEGER | NOT NULL | 0 |  |
| BUSINESS_TRIP_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAID_HOLIDAYS | INTEGER | NOT NULL | 0 |  |
| PAID_HOLIDAYS_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DAYS_CURRENT | FLOAT | NOT NULL | 0 |  |
| VACATION_DAYS_NEXT | FLOAT | NOT NULL | 0 |  |
| VACATION_HOURS_CURRENT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| VACATION_HOURS_NEXT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| VACATION_PAY_CURRENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_PAY_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DNS_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DDS_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_REDUCE_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_CASH_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_PAY_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DNS_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_DDS_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_IIN_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PLUS_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_AUTHORS_FEES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| MINUS_BEFORE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| MINUS_AFTER_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_PF_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_PF_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_LI_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_LI_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_HI_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_HI_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_TAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_NOSAI | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PLUS_NP_NOTTAXED | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TOTAL_BEFORE_TAXES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADJUSTED_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_SN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_SN_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_DNSN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_DDSN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DNSN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DDSN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| DNSN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| DDSN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| SN_MAX_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_UNTAXED_MINIMUM0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_DEPENDANTS0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_RETALIATION0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_INVALIDITY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_NATIONAL_MOVEMENT0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_UNTAXED_MINIMUM | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_DEPENDANTS | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_RETALIATION | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_INVALIDITY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.0 |  |
| IIN_EXEMPT_NATIONAL_MOVEMENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_EXPENSES | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_EXEMPT_2TP | SMALLINT | NOT NULL | 0 |  |
| IIN_EXEMPT_20 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_EXEMPT_2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| AMOUNT_BEFORE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| AMOUNT_BEFORE_IIN_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_IIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| RATE_IIN2 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_AMOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| IIN_AMOUNT_REVERSE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| URVN_AMAOUNT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PLUS_NOT_PAID | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| VACATION_ADVANCE_CURRENT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_ADVANCE_NEXT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| VACATION_ADVANCE_PREV | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ADVANCE | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PAY0 | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| PAYT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| PAY_DATE | DATE |  |  |  |
| COMMENTS | VARCHAR(255) |  | 0.00 |  |
| WITHHOLD_FROM_PAY | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0.00 |  |
| FORAVPAYCALC_BRUTO | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| FORAVPAYCALC_PAYOUT | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| FORAVPAYCALC_DAYS | INTEGER | NOT NULL | 0 |  |
| FORAVPAYCALC_HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |
| AVPAYCALC_CALDAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| AVPAYCALC_DAY | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| AVPAYCALC_HOUR | DOM_MONEY4 (NUMERIC(13,4) DEFAULT 0 NOT NULL) | NOT NULL | 0 |  |
| DT_EDITED | TIMESTAMP |  |  |  |
| CALC_VER | INTEGER | NOT NULL | 0 |  |
| VACATION_DAYS_COMP | FLOAT | NOT NULL | 0 |  |
| VACATION_PAY_COMP | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### A_SALARY_SHEET_TEMPL

Salary sheet templates (header).

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_SALARY_SHEET_TEMPL_R](#a_salary_sheet_templ_r).IDS
- Triggers: `A_SALARY_SHEET_TEMPL_BI0` (before insert)
- C# dataset table(s): `KlonsADataSet.SALARY_SHEET_TEMPL`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(15) |  |  |  |
| DEP | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(50) | NOT NULL |  |  |
| USED | SMALLINT |  | 0 |  |
| SNR | SMALLINT | NOT NULL | 0 |  |

### A_SALARY_SHEET_TEMPL_R

Salary sheet template rows.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDS` → [A_SALARY_SHEET_TEMPL](#a_salary_sheet_templ)
- Triggers: `A_SALARY_SHEET_TEMPL_R_BI0` (before insert)
- Indices: `A_SALARY_SHEET_TEMPL_R_IDAM` (IDAM), `A_SALARY_SHEET_TEMPL_R_IDP` (IDP), `A_SALARY_SHEET_TEMPL_R_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.SALARY_SHEET_TEMPL_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (3): `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDAM | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | 0 |  |

### A_TERITORIAL_CODES

Administrative territory codes.

- PK: `ID`
- 683 seed rows in the empty template DB
- C# dataset table(s): `KlonsADataSet.TERITORIAL_CODES`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(10) | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |

### A_TIMEPLAN_LIST

Work-time plans (shift patterns, hours, night hours).

- PK: `ID`
- Referenced by: [A_TIMESHEET](#a_timesheet).IDP, [A_TIMESHEET_TEMPL_R](#a_timesheet_templ_r).IDPL
- Triggers: `A_TIMEPLAN_LIST_BI0` (before insert)
- C# dataset table(s): `KlonsADataSet.TIMEPLAN_LIST`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| KIND1 | SMALLINT |  | 0 |  |
| KIND2 | SMALLINT |  | 0 |  |
| HOURS | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 8 |  |
| USED | SMALLINT |  | 1 |  |
| NIGHT | SMALLINT |  | 0 |  |
| SNR | SMALLINT |  | 0 |  |
| HOURS_NIGHT | DOM_HOURS (FLOAT DEFAULT 0.0) | NOT NULL | 0 |  |

### A_TIMESHEET

Timesheet days: V1..V31 values and D1..D31 day codes per person/position/month.

- PK: `ID`
- FK `IDL` → [A_TIMESHEET_LISTS_R](#a_timesheet_lists_r)
- FK `IDP` → [A_TIMEPLAN_LIST](#a_timeplan_list)
- Triggers: `A_TIMESHEET_BI` (before insert)
- Indices: `A_TIMESHEET_AMID` (AMID), `A_TIMESHEET_IDL` (IDL), `A_TIMESHEET_IDP` (IDP), `A_TIMESHEET_PERID` (PERID)
- C# dataset table(s): `KlonsADataSet.TIMESHEET`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (4): `SP_A_PLANS_BY_YRMT`, `SP_A_TIMESHEET_01`, `SP_A_TIMESHEET_PER_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER |  |  |  |
| IDL | INTEGER |  |  |  |
| SNR | SMALLINT |  | 0 |  |
| PERID | INTEGER |  |  |  |
| AMID | INTEGER |  |  |  |
| YR | INTEGER |  |  |  |
| MT | INTEGER |  |  |  |
| KIND1 | SMALLINT |  |  |  |
| KIND2 | SMALLINT |  |  |  |
| V1 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V2 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V3 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V4 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V5 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V6 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V7 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V8 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V9 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V10 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V11 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V12 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V13 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V14 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V15 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V16 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V17 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V18 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V19 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V20 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V21 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V22 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V23 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V24 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V25 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V26 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V27 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V28 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V29 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V30 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| V31 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| K1 | DOM_HOURS (FLOAT DEFAULT 0.0) |  | 0 |  |
| D1 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D2 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D3 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D4 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D5 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D6 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D7 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D8 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D9 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D10 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D11 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D12 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D13 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D14 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D15 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D16 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D17 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D18 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D19 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D20 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D21 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D22 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D23 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D24 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D25 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D26 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D27 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D28 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D29 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D30 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |
| D31 | DOM_DAYCODE (SMALLINT DEFAULT 0 NOT NULL) |  | 0 |  |

### A_TIMESHEET_LISTS

Timesheet (per month) header.

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_TIMESHEET_LISTS_R](#a_timesheet_lists_r).IDS
- Triggers: `A_TIMESHEET_LISTS_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.TIMESHEET_LISTS`
- Written by procedures (3): `SP_A_CLEAR`, `SP_A_DL_LAPAS_INSERT_FROM_SH`, `SP_X_CLEAR_A`
- Read by procedures (7): `SP_A_A`, `SP_A_GET_MINMAX`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_A_TIMESHEET_LISTS_01`, `SP_A_TIMESHEET_LISTS_R_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| YR | INTEGER | NOT NULL |  |  |
| MT | INTEGER | NOT NULL |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| DESCR | VARCHAR(50) | NOT NULL |  |  |
| IDSH | INTEGER |  |  |  |
| DEP | VARCHAR(15) |  |  |  |

### A_TIMESHEET_LISTS_R

Persons/positions included in a timesheet.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDS` → [A_TIMESHEET_LISTS](#a_timesheet_lists)
- Referenced by: [A_TIMESHEET](#a_timesheet).IDL
- Triggers: `A_TIMESHEET_LISTS_R_BI` (before insert)
- Indices: `A_TIMESHEET_LISTS_R_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.TIMESHEET_LISTS_R`
- Written by procedures (3): `SP_A_CLEAR`, `SP_A_DL_LAPAS_INSERT_FROM_SH`, `SP_X_CLEAR_A`
- Read by procedures (5): `SP_A_A`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_A_TIMESHEET_LISTS_R_01`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER |  |  |  |
| IDP | INTEGER |  |  |  |
| IDAM | INTEGER |  |  |  |
| IDPL | INTEGER |  |  |  |
| SNR | SMALLINT |  | 0 |  |
| PLAN_TYPE | SMALLINT | NOT NULL | 0 |  |
| NIGHT | SMALLINT | NOT NULL | 0 |  |
| OVERTIME | SMALLINT | NOT NULL | 0 |  |

### A_TIMESHEET_TEMPL

Timesheet templates (header).

- PK: `ID`
- FK `DEP` → [A_DEPARTMENTS](#a_departments)
- Referenced by: [A_TIMESHEET_TEMPL_R](#a_timesheet_templ_r).IDS
- Triggers: `A_TIMESHEET_TEMPL_BI` (before insert)
- C# dataset table(s): `KlonsADataSet.TIMESHEET_TEMPL`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (2): `SP_A_DL_LAPAS_INSERT_FROM_SH`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(15) |  |  |  |
| DEP | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(50) | NOT NULL |  |  |
| USED | SMALLINT |  | 0 |  |
| SNR | SMALLINT | NOT NULL | 0 |  |

### A_TIMESHEET_TEMPL_R

Timesheet template rows.

- PK: `ID`
- FK `IDAM` → [A_POSITIONS](#a_positions)
- FK `IDP` → [A_PERSONS](#a_persons)
- FK `IDPL` → [A_TIMEPLAN_LIST](#a_timeplan_list)
- FK `IDS` → [A_TIMESHEET_TEMPL](#a_timesheet_templ)
- Triggers: `A_TIMESHEET_TEMPL_R_BI` (before insert)
- Indices: `A_TIMESHEET_TEMPL_R_IDS` (IDS)
- C# dataset table(s): `KlonsADataSet.TIMESHEET_TEMPL_R`
- Written by procedures (2): `SP_A_CLEAR`, `SP_X_CLEAR_A`
- Read by procedures (4): `SP_A_DL_LAPAS_INSERT_FROM_SH`, `SP_A_STATS_01`, `SP_A_STATS_02`, `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDS | INTEGER |  |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| IDAM | INTEGER | NOT NULL |  |  |
| IDPL | INTEGER | NOT NULL |  |  |
| SNR | SMALLINT | NOT NULL | 0 |  |
| PLAN_TYPE | SMALLINT | NOT NULL | 0 |  |

### A_UNTAXED_MIN

Per-employee differentiated untaxed minimum by date (imported from EDS).

- PK: `ID`
- FK `IDP` → [A_PERSONS](#a_persons)
- Triggers: `A_UNTAXED_MIN_BI` (before insert)
- Indices: `A_UNTAXED_MIN_IDP` (IDP), `A_UNTAXED_MIN_IDP_ONDATE` unique (IDP, ONDATE)
- C# dataset table(s): `KlonsADataSet.UNTAXED_MIN`
- Written by procedures (1): `SP_X_CLEAR_A`
- Read by procedures (1): `SP_X_GENIDS_A`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDP | INTEGER | NOT NULL |  |  |
| ONDATE | DATE | NOT NULL |  |  |
| UNTAXED_MIN | DOM_MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IIN_RATE_TYPE | INTEGER | NOT NULL | 0 |  |

## Report scratch and temporary tables

Report procedures write intermediate rows here keyed by `SPID` (= `CURRENT_CONNECTION`), so several users can run reports at once; global temporary tables are emptied at commit.

### A_TEMP_REP_INKP

Global temporary table for report calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `IDP`
- Written by procedures (5): `SP_A_A`, `SP_A_REP_IINK_02`, `SP_A_REP_IINK_03`, `SP_A_STATS_01`, `SP_A_STATS_02`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDP | INTEGER | NOT NULL |  |  |
| HDATE | DATE |  |  |  |
| FDATE | DATE |  |  |  |

### A_TEMP_REP_PDT

Global temporary table for report calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `IDP`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDP | INTEGER | NOT NULL |  |  |
| DATE1 | DATE |  |  |  |
| DATE2 | DATE |  |  |  |

## Stored procedures

#### SP_A_A

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `IDA INTEGER`; `IDR INTEGER`
- Writes: A_TEMP_REP_INKP
- Reads: A_EVENTS, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_AVPAYCALC_01

- In: `PIDP INTEGER`; `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS_R.ID`; `TYPE_TAG TYPE OF COLUMN A_SALARY_SHEETS_R.TYPE_TAG`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `YR TYPE OF COLUMN A_SALARY_SHEETS.YR`; `MT TYPE OF COLUMN A_SALARY_SHEETS.MT`; `CALENDAR_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.CALENDAR_DAYS_USE`; `MONTH_WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.MONTH_WORKDAYS`; `MONTH_WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R.MONTH_WORKHOURS`; `PLAN_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_DAYS`; `PLAN_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOURS`; `PLAN_WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_DAYS`; `PLAN_WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_HOURS`; `TOTAL_BEFORE_TAXES TYPE OF COLUMN A_SALARY_SHEETS_R.TOTAL_BEFORE_TAXES`; `FORAVPAYCALC_BRUTO TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_BRUTO`; `FORAVPAYCALC_PAYOUT TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_PAYOUT`; `FORAVPAYCALC_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_DAYS`; `FORAVPAYCALC_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_HOURS`; `AVPAYCALC_DAY TYPE OF COLUMN A_SALARY_SHEETS_R.AVPAYCALC_DAY`; `AVPAYCALC_HOUR TYPE OF COLUMN A_SALARY_SHEETS_R.AVPAYCALC_HOUR`
- Reads: A_PASTDATA, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/AvPayCalcInfo.cs

#### SP_A_CLEAR

- Writes: A_EVENTS, A_FP_PAYLISTS, A_FP_PAYLISTS_R, A_PASTDATA, A_PASTDATA_2, A_PAYLISTS, A_PAYLISTS_R, A_PAYLIST_TEMPL, A_PAYLIST_TEMPL_R, A_PERSONS, A_PERSONS_FIZ, A_PERSONS_R, A_PIECEWORK, A_PIECEWORK_CATALOG, A_PIECEWORK_CATSTRUCT, A_POSITIONS, A_POSITIONS_PLUSMINUS, A_POSITIONS_R, A_SALARY_PLUSMINUS, A_SALARY_SHEETS, A_SALARY_SHEETS_R, A_SALARY_SHEET_TEMPL, A_SALARY_SHEET_TEMPL_R, A_TIMEPLAN_LIST, A_TIMESHEET, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R, A_TIMESHEET_TEMPL, A_TIMESHEET_TEMPL_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_DL_LAPAS_INSERT_FROM_SH

- In: `PYR INTEGER`; `PMT INTEGER`
- Writes: A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R
- Reads: A_TIMESHEET_TEMPL, A_TIMESHEET_TEMPL_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_FP_PAYLISTS_PER_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_FP_PAYLISTS.ID`; `SNR TYPE OF COLUMN A_FP_PAYLISTS.SNR`; `YR TYPE OF COLUMN A_FP_PAYLISTS.YR`; `MT TYPE OF COLUMN A_FP_PAYLISTS.MT`; `PAYDATE TYPE OF COLUMN A_FP_PAYLISTS.PAYDATE`; `DESCR TYPE OF COLUMN A_FP_PAYLISTS.DESCR`
- Reads: A_FP_PAYLISTS
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_FP_PAYLISTS_PER_R_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_FP_PAYLISTS_R.ID`; `IDS TYPE OF COLUMN A_FP_PAYLISTS_R.IDS`; `IDP TYPE OF COLUMN A_FP_PAYLISTS_R.IDP`; `SNR TYPE OF COLUMN A_FP_PAYLISTS_R.SNR`; `DATE1 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE1`; `DATE2 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE2`; `PAYDATE TYPE OF COLUMN A_FP_PAYLISTS_R.PAYDATE`; `TAX_TP TYPE OF COLUMN A_FP_PAYLISTS_R.TAX_TP`; `INCOME_ID TYPE OF COLUMN A_FP_PAYLISTS_R.INCOME_ID`; `DESCR TYPE OF COLUMN A_FP_PAYLISTS_R.DESCR`; `PAY0 TYPE OF COLUMN A_FP_PAYLISTS_R.PAY0`; `TAXED TYPE OF COLUMN A_FP_PAYLISTS_R.TAXED`; `NOSAI TYPE OF COLUMN A_FP_PAYLISTS_R.NOSAI`; `NOTTAXED TYPE OF COLUMN A_FP_PAYLISTS_R.NOTTAXED`; `AUTHORS_FEE TYPE OF COLUMN A_FP_PAYLISTS_R.AUTHORS_FEE`; `SIRATETP TYPE OF COLUMN A_FP_PAYLISTS_R.SIRATETP`; `SIRATEDD TYPE OF COLUMN A_FP_PAYLISTS_R.SIRATEDD`; `SIRATEDN TYPE OF COLUMN A_FP_PAYLISTS_R.SIRATEDN`; `SIDD TYPE OF COLUMN A_FP_PAYLISTS_R.SIDD`; `SIDN TYPE OF COLUMN A_FP_PAYLISTS_R.SIDN`; `IINEX_PERC TYPE OF COLUMN A_FP_PAYLISTS_R.IINEX_PERC`; `IINEX TYPE OF COLUMN A_FP_PAYLISTS_R.IINEX`; `IIN_FROM TYPE OF COLUMN A_FP_PAYLISTS_R.IIN_FROM`; `IIN_RATE TYPE OF COLUMN A_FP_PAYLISTS_R.IIN_RATE`; `IIN TYPE OF COLUMN A_FP_PAYLISTS_R.IIN`; `CASH TYPE OF COLUMN A_FP_PAYLISTS_R.CASH`
- Reads: A_FP_PAYLISTS, A_FP_PAYLISTS_R
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_GEN_BANKS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs, FormsA/FormA_Banks.cs

#### SP_A_GEN_EVENTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_EVENT_TYPES2_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_EVENT_TYPES_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_FP_PAYLISTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_FP_PAYLISTS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PASTDATA_2_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_PASTDATA_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PAYLISTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PAYLISTS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PAYLIST_TEMPL_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PAYLIST_TEMPL_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PERSONS_FIZ_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PERSONS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PERSONS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PIECEWORK_CATALOG_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PIECEWORK_CATSTRUCT_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PIECEWORK_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_PLUSMINUS_FROM_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_PLUSMINUS_TYPES_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_POSITIONS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_POSITIONS_PLUSMINUS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_POSITIONS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_REPORT_CODES_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_SALARY_PLUSMINUS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_SALARY_SHEETS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_SALARY_SHEETS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs, ClassesA/SalarySheetInfo.cs, ClassesA/SalarySheetRowInfo.cs, ClassesA/SalarySheetRowSetInfo.cs

#### SP_A_GEN_SALARY_SHEET_TEMPL_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_SAL_SHEETS_R_HIST_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_GEN_SAL_SHEET_TEMPL_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_TIMEPLAN_LIST_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs, FormsA/FormA_PlanList.cs

#### SP_A_GEN_TIMESHEET_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_TIMESHEET_LISTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_TIMESHEET_LISTS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_TIMESHEET_TEMPL_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_TIMESHEET_TEMPL_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_GEN_UNTAXED_MIN_ID

- Out: `ID INTEGER`
- Used from C#: FormsA/FormA_UntaxedMinimum.cs, FormsA/FormA_UntaxedMinimumImport.cs

#### SP_A_GET_MINMAX

- Out: `RDLMINYR INTEGER`; `RDLMINMT INTEGER`; `RDLMAXYR INTEGER`; `RDLMAXMT INTEGER`; `RAMINYR INTEGER`; `RAMINMT INTEGER`; `RAMAXYR INTEGER`; `RAMAXMT INTEGER`
- Reads: A_SALARY_SHEETS, A_TIMESHEET_LISTS
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_HOLIDAYS_01

- In: `PSD DATE`; `PED DATE`
- Out: `DT TYPE OF COLUMN A_HOLIDAYS.DT`; `TAG TYPE OF COLUMN A_HOLIDAYS.TAG`
- Reads: A_HOLIDAYS
- Used from C#: ClassesA/CalendarMonthInfo.cs

### SP_A_MAKE_SALARY_SHEET_R_HIST*

#### SP_A_MAKE_SALARY_SHEET_R_HIST

- In: `PID INTEGER`; `PDTCUR TIMESTAMP`; `PSKIP_INTERVAL FLOAT`
- Writes: A_SALARY_SHEETS_R_HIST
- Reads: A_SALARY_SHEETS_R
- Used from C#: FormsA/FormA_SalarySheet.cs

#### SP_A_MAKE_SALARY_SHEET_R_HIST_2

- In: `PIDSX INTEGER`; `PDTCUR TIMESTAMP`; `PSKIP_INTERVAL FLOAT`
- Writes: A_SALARY_SHEETS_R_HIST
- Reads: A_SALARY_SHEETS_R
- Used from C#: FormsA/FormA_SalarySheet.cs

#### SP_A_PAYLISTS_PER_01

- In: `PDATE1 DATE`; `PDATE2 DATE`
- Out: `ID TYPE OF COLUMN A_PAYLISTS.ID`; `SNR TYPE OF COLUMN A_PAYLISTS.SNR`; `YR TYPE OF COLUMN A_PAYLISTS.YR`; `MT TYPE OF COLUMN A_PAYLISTS.MT`; `TPPAY TYPE OF COLUMN A_PAYLISTS.TPPAY`; `DT TYPE OF COLUMN A_PAYLISTS.DT`; `DEP TYPE OF COLUMN A_PAYLISTS.DEP`; `DESCR TYPE OF COLUMN A_PAYLISTS.DESCR`; `DOPAY TYPE OF COLUMN A_PAYLISTS.DOPAY`; `TOTAL_PAY TYPE OF COLUMN A_PAYLISTS.TOTAL_PAY`
- Reads: A_PAYLISTS
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_PAYLISTS_R_PER_01

- In: `PDATE1 DATE`; `PDATE2 DATE`
- Out: `ID TYPE OF COLUMN A_PAYLISTS_R.ID`; `IDS TYPE OF COLUMN A_PAYLISTS_R.IDS`; `IDP TYPE OF COLUMN A_PAYLISTS_R.IDP`; `IDAM TYPE OF COLUMN A_PAYLISTS_R.IDAM`; `SNR TYPE OF COLUMN A_PAYLISTS_R.SNR`; `PAY0 TYPE OF COLUMN A_PAYLISTS_R.PAY0`; `IIN0 TYPE OF COLUMN A_PAYLISTS_R.IIN0`; `ADVANCE0 TYPE OF COLUMN A_PAYLISTS_R.ADVANCE0`; `WITHHOLDINGS0 TYPE OF COLUMN A_PAYLISTS_R.WITHHOLDINGS0`; `TPAY0 TYPE OF COLUMN A_PAYLISTS_R.TPAY0`; `PAY TYPE OF COLUMN A_PAYLISTS_R.PAY`; `IIN TYPE OF COLUMN A_PAYLISTS_R.IIN`; `ADVANCE TYPE OF COLUMN A_PAYLISTS_R.ADVANCE`; `WITHHOLDINGS TYPE OF COLUMN A_PAYLISTS_R.WITHHOLDINGS`; `TPAY TYPE OF COLUMN A_PAYLISTS_R.TPAY`; `PAY_REVERSE TYPE OF COLUMN A_PAYLISTS_R.PAY_REVERSE`; `IIN_REVERSE TYPE OF COLUMN A_PAYLISTS_R.IIN_REVERSE`; `DT1 TYPE OF COLUMN A_PAYLISTS_R.DT1`; `DT2 TYPE OF COLUMN A_PAYLISTS_R.DT2`; `R1 TYPE OF COLUMN A_PAYLISTS_R.R1`; `R2 TYPE OF COLUMN A_PAYLISTS_R.R2`; `S0 TYPE OF COLUMN A_PAYLISTS_R.S0`; `S1 TYPE OF COLUMN A_PAYLISTS_R.S1`; `S2 TYPE OF COLUMN A_PAYLISTS_R.S2`; `ID_SHR_1 TYPE OF COLUMN A_PAYLISTS_R.ID_SHR_1`; `ID_SHR_2 TYPE OF COLUMN A_PAYLISTS_R.ID_SHR_2`; `PAY_TAXED_1 TYPE OF COLUMN A_PAYLISTS_R.PAY_TAXED_1`; `PAY_NOSAI_1 TYPE OF COLUMN A_PAYLISTS_R.PAY_NOSAI_1`; `PAY_NOTTAXED_1 TYPE OF COLUMN A_PAYLISTS_R.PAY_NOTTAXED_1`; `UNTAXED_MINIMUM_1 TYPE OF COLUMN A_PAYLISTS_R.UNTAXED_MINIMUM_1`; `IINEX_DEPENDANTS_1 TYPE OF COLUMN A_PAYLISTS_R.IINEX_DEPENDANTS_1`; `IINEX2_1 TYPE OF COLUMN A_PAYLISTS_R.IINEX2_1`; `IINEX2_TP_1 TYPE OF COLUMN A_PAYLISTS_R.IINEX2_TP_1`; `DNSI_1 TYPE OF COLUMN A_PAYLISTS_R.DNSI_1`; `PFNT_1 TYPE OF COLUMN A_PAYLISTS_R.PFNT_1`; `LINT_1 TYPE OF COLUMN A_PAYLISTS_R.LINT_1`; `HINT_1 TYPE OF COLUMN A_PAYLISTS_R.HINT_1`; `IINEX_EXP_1 TYPE OF COLUMN A_PAYLISTS_R.IINEX_EXP_1`; `IIN_1 TYPE OF COLUMN A_PAYLISTS_R.IIN_1`; `PAY_TAXED_2 TYPE OF COLUMN A_PAYLISTS_R.PAY_TAXED_2`; `PAY_NOSAI_2 TYPE OF COLUMN A_PAYLISTS_R.PAY_NOSAI_2`; `PAY_NOTTAXED_2 TYPE OF COLUMN A_PAYLISTS_R.PAY_NOTTAXED_2`; `UNTAXED_MINIMUM_2 TYPE OF COLUMN A_PAYLISTS_R.UNTAXED_MINIMUM_2`; `IINEX_DEPENDANTS_2 TYPE OF COLUMN A_PAYLISTS_R.IINEX_DEPENDANTS_2`; `IINEX2_2 TYPE OF COLUMN A_PAYLISTS_R.IINEX2_2`; `IINEX2_TP_2 TYPE OF COLUMN A_PAYLISTS_R.IINEX2_TP_2`; `DNSI_2 TYPE OF COLUMN A_PAYLISTS_R.DNSI_2`; `PFNT_2 TYPE OF COLUMN A_PAYLISTS_R.PFNT_2`; `LINT_2 TYPE OF COLUMN A_PAYLISTS_R.LINT_2`; `HINT_2 TYPE OF COLUMN A_PAYLISTS_R.HINT_2`; `IINEX_EXP_2 TYPE OF COLUMN A_PAYLISTS_R.IINEX_EXP_2`; `IIN_2 TYPE OF COLUMN A_PAYLISTS_R.IIN_2`
- Reads: A_PAYLISTS, A_PAYLISTS_R
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_PAYLISTS_SUM_TOTALS

- Writes: A_PAYLISTS
- Reads: A_PAYLISTS_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_A_PAY_MATCHLISTS*

#### SP_A_PAY_MATCHLISTS_01

- In: `PIDAM INTEGER`; `PPAY DOM_MONEY`; `PDATE DATE`; `PDATET DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `TP INTEGER`; `DT DATE`; `PAYT DOM_MONEY`; `PAY DOM_MONEY`; `IIN DOM_MONEY`; `ADVANCE DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_PAY_MATCHLISTS_02

- In: `PIDAM INTEGER`; `PPAY DOM_MONEY`; `PDATE DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Called by: `SP_A_PAY_MATCHLISTS_03`, `SP_A_PAY_MATCHLISTS_04`, `SP_A_PAY_MATCHLISTS_12`, `SP_A_PAY_MATCHLISTS_13`, `SP_A_PAY_MATCHLISTS_14`
- Used from C#: FormsA/FormA_PayLists.cs

#### SP_A_PAY_MATCHLISTS_02A

- In: `PIDAM INTEGER`; `PPAY DOM_MONEY`; `PDATE DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`; `PAY_TAXED_1 DOM_MONEY`; `PAY_NOSAI_1 DOM_MONEY`; `PAY_NOTTAXED_1 DOM_MONEY`; `UNTAXED_MINIMUM_1 DOM_MONEY`; `IINEX_DEPENDANTS_1 DOM_MONEY`; `IINEX2_1 DOM_MONEY`; `IINEX2_TP_1 SMALLINT`; `DNSI_1 DOM_MONEY`; `PFNT_1 DOM_MONEY`; `LINT_1 DOM_MONEY`; `HINT_1 DOM_MONEY`; `IINEX_EXP_1 DOM_MONEY`; `IIN_1 DOM_MONEY`; `PAY_TAXED_2 DOM_MONEY`; `PAY_NOSAI_2 DOM_MONEY`; `PAY_NOTTAXED_2 DOM_MONEY`; `UNTAXED_MINIMUM_2 DOM_MONEY`; `IINEX_DEPENDANTS_2 DOM_MONEY`; `IINEX2_2 DOM_MONEY`; `IINEX2_TP_2 SMALLINT`; `DNSI_2 DOM_MONEY`; `PFNT_2 DOM_MONEY`; `LINT_2 DOM_MONEY`; `HINT_2 DOM_MONEY`; `IINEX_EXP_2 DOM_MONEY`; `IIN_2 DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_PAY_X_1`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_PAY_MATCHLISTS_03

- In: `PIDS INTEGER`; `PDATE DATE`; `PDATET DATE`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`
- Reads: A_PAYLISTS_R
- Calls: `SP_A_PAY_MATCHLISTS_02`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_PAY_MATCHLISTS_04

- In: `PDATE DATE`; `PDATET DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R
- Calls: `SP_A_PAY_MATCHLISTS_02`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_PAY_MATCHLISTS_11

- In: `PIDAM INTEGER`; `PIDSHR INTEGER`; `PDT DATE`; `PIDPSH INTEGER`
- Out: `V_SHEET_DT1 DATE`; `V_SHEET_DT2 DATE`; `V_IIN_RATE DOM_MONEY`; `V_IIN_RATE2 DOM_MONEY`; `V_SI_RATE DOM_MONEY`; `V1_PAY_TAXED DOM_MONEY`; `V1_PAY_NOSAI DOM_MONEY`; `V1_PAY_NOTTAXED DOM_MONEY`; `V1_NOTPAID_TAXED DOM_MONEY`; `V1_NOTPAID_NOSAI DOM_MONEY`; `V1_NOTPAID_NOTTAXED DOM_MONEY`; `V1_DNSI DOM_MONEY`; `V1_UNTAXED_MINIMUM DOM_MONEY`; `V1_IINEX_DEPENDANTS DOM_MONEY`; `V1_IINEX2 DOM_MONEY`; `V1_IINEX2_TP SMALLINT`; `V1_PF_T DOM_MONEY`; `V1_LI_T DOM_MONEY`; `V1_HI_T DOM_MONEY`; `V1_PF_NT DOM_MONEY`; `V1_LI_NT DOM_MONEY`; `V1_HI_NT DOM_MONEY`; `V1_IINEX_EXP DOM_MONEY`; `V1_IIN DOM_MONEY`; `V1_PAY DOM_MONEY`; `V2_PAY_TAXED DOM_MONEY`; `V2_PAY_NOSAI DOM_MONEY`; `V2_PAY_NOTTAXED DOM_MONEY`; `V2_DNSI DOM_MONEY`; `V2_UNTAXED_MINIMUM DOM_MONEY`; `V2_IINEX_DEPENDANTS DOM_MONEY`; `V2_IINEX2 DOM_MONEY`; `V2_PF_NT DOM_MONEY`; `V2_LI_NT DOM_MONEY`; `V2_HI_NT DOM_MONEY`; `V2_IINEX_EXP DOM_MONEY`; `V2_IIN DOM_MONEY`; `V2_PAY DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Called by: `SP_A_PAY_MATCHLISTS_12`, `SP_A_PAY_MATCHLISTS_13`, `SP_A_PAY_MATCHLISTS_14`

#### SP_A_PAY_MATCHLISTS_12

- In: `PIDAM INTEGER`; `PPAY DOM_MONEY`; `PDATE DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`; `VA_SHEET_DT1 DATE`; `VA_SHEET_DT2 DATE`; `VA_IIN_RATE DOM_MONEY`; `VA_IIN_RATE2 DOM_MONEY`; `VA_SI_RATE DOM_MONEY`; `VA1_PAY_TAXED DOM_MONEY`; `VA1_PAY_NOSAI DOM_MONEY`; `VA1_PAY_NOTTAXED DOM_MONEY`; `VA1_NOTPAID_TAXED DOM_MONEY`; `VA1_NOTPAID_NOSAI DOM_MONEY`; `VA1_NOTPAID_NOTTAXED DOM_MONEY`; `VA1_DNSI DOM_MONEY`; `VA1_UNTAXED_MINIMUM DOM_MONEY`; `VA1_IINEX_DEPENDANTS DOM_MONEY`; `VA1_IINEX2 DOM_MONEY`; `VA1_IINEX2_TP SMALLINT`; `VA1_PF_T DOM_MONEY`; `VA1_LI_T DOM_MONEY`; `VA1_HI_T DOM_MONEY`; `VA1_PF_NT DOM_MONEY`; `VA1_LI_NT DOM_MONEY`; `VA1_HI_NT DOM_MONEY`; `VA1_IINEX_EXP DOM_MONEY`; `VA1_IIN DOM_MONEY`; `VA1_PAY DOM_MONEY`; `VA2_PAY_TAXED DOM_MONEY`; `VA2_PAY_NOSAI DOM_MONEY`; `VA2_PAY_NOTTAXED DOM_MONEY`; `VA2_DNSI DOM_MONEY`; `VA2_UNTAXED_MINIMUM DOM_MONEY`; `VA2_IINEX_DEPENDANTS DOM_MONEY`; `VA2_IINEX2 DOM_MONEY`; `VA2_PF_NT DOM_MONEY`; `VA2_LI_NT DOM_MONEY`; `VA2_HI_NT DOM_MONEY`; `VA2_IINEX_EXP DOM_MONEY`; `VA2_IIN DOM_MONEY`; `VA2_PAY DOM_MONEY`; `VB_SHEET_DT1 DATE`; `VB_SHEET_DT2 DATE`; `VB_IIN_RATE DOM_MONEY`; `VB_IIN_RATE2 DOM_MONEY`; `VB_SI_RATE DOM_MONEY`; `VB1_PAY_TAXED DOM_MONEY`; `VB1_PAY_NOSAI DOM_MONEY`; `VB1_PAY_NOTTAXED DOM_MONEY`; `VB1_NOTPAID_TAXED DOM_MONEY`; `VB1_NOTPAID_NOSAI DOM_MONEY`; `VB1_NOTPAID_NOTTAXED DOM_MONEY`; `VB1_DNSI DOM_MONEY`; `VB1_UNTAXED_MINIMUM DOM_MONEY`; `VB1_IINEX_DEPENDANTS DOM_MONEY`; `VB1_IINEX2 DOM_MONEY`; `VB1_IINEX2_TP SMALLINT`; `VB1_PF_T DOM_MONEY`; `VB1_LI_T DOM_MONEY`; `VB1_HI_T DOM_MONEY`; `VB1_PF_NT DOM_MONEY`; `VB1_LI_NT DOM_MONEY`; `VB1_HI_NT DOM_MONEY`; `VB1_IINEX_EXP DOM_MONEY`; `VB1_IIN DOM_MONEY`; `VB1_PAY DOM_MONEY`; `VB2_PAY_TAXED DOM_MONEY`; `VB2_PAY_NOSAI DOM_MONEY`; `VB2_PAY_NOTTAXED DOM_MONEY`; `VB2_DNSI DOM_MONEY`; `VB2_UNTAXED_MINIMUM DOM_MONEY`; `VB2_IINEX_DEPENDANTS DOM_MONEY`; `VB2_IINEX2 DOM_MONEY`; `VB2_PF_NT DOM_MONEY`; `VB2_LI_NT DOM_MONEY`; `VB2_HI_NT DOM_MONEY`; `VB2_IINEX_EXP DOM_MONEY`; `VB2_IIN DOM_MONEY`; `VB2_PAY DOM_MONEY`
- Reads: A_POSITIONS
- Calls: `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_11`
- Used from C#: ClassesA/DataTasks.cs, FormsA/FormA_PayLists.cs

#### SP_A_PAY_MATCHLISTS_13

- In: `PIDS INTEGER`; `PDATE DATE`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`; `VA_SHEET_DT1 DATE`; `VA_SHEET_DT2 DATE`; `VA_IIN_RATE DOM_MONEY`; `VA_IIN_RATE2 DOM_MONEY`; `VA_SI_RATE DOM_MONEY`; `VA1_PAY_TAXED DOM_MONEY`; `VA1_PAY_NOSAI DOM_MONEY`; `VA1_PAY_NOTTAXED DOM_MONEY`; `VA1_NOTPAID_TAXED DOM_MONEY`; `VA1_NOTPAID_NOSAI DOM_MONEY`; `VA1_NOTPAID_NOTTAXED DOM_MONEY`; `VA1_DNSI DOM_MONEY`; `VA1_UNTAXED_MINIMUM DOM_MONEY`; `VA1_IINEX_DEPENDANTS DOM_MONEY`; `VA1_IINEX2 DOM_MONEY`; `VA1_IINEX2_TP SMALLINT`; `VA1_PF_T DOM_MONEY`; `VA1_LI_T DOM_MONEY`; `VA1_HI_T DOM_MONEY`; `VA1_PF_NT DOM_MONEY`; `VA1_LI_NT DOM_MONEY`; `VA1_HI_NT DOM_MONEY`; `VA1_IINEX_EXP DOM_MONEY`; `VA1_IIN DOM_MONEY`; `VA1_PAY DOM_MONEY`; `VA2_PAY_TAXED DOM_MONEY`; `VA2_PAY_NOSAI DOM_MONEY`; `VA2_PAY_NOTTAXED DOM_MONEY`; `VA2_DNSI DOM_MONEY`; `VA2_UNTAXED_MINIMUM DOM_MONEY`; `VA2_IINEX_DEPENDANTS DOM_MONEY`; `VA2_IINEX2 DOM_MONEY`; `VA2_PF_NT DOM_MONEY`; `VA2_LI_NT DOM_MONEY`; `VA2_HI_NT DOM_MONEY`; `VA2_IINEX_EXP DOM_MONEY`; `VA2_IIN DOM_MONEY`; `VA2_PAY DOM_MONEY`; `VB_SHEET_DT1 DATE`; `VB_SHEET_DT2 DATE`; `VB_IIN_RATE DOM_MONEY`; `VB_IIN_RATE2 DOM_MONEY`; `VB_SI_RATE DOM_MONEY`; `VB1_PAY_TAXED DOM_MONEY`; `VB1_PAY_NOSAI DOM_MONEY`; `VB1_PAY_NOTTAXED DOM_MONEY`; `VB1_NOTPAID_TAXED DOM_MONEY`; `VB1_NOTPAID_NOSAI DOM_MONEY`; `VB1_NOTPAID_NOTTAXED DOM_MONEY`; `VB1_DNSI DOM_MONEY`; `VB1_UNTAXED_MINIMUM DOM_MONEY`; `VB1_IINEX_DEPENDANTS DOM_MONEY`; `VB1_IINEX2 DOM_MONEY`; `VB1_IINEX2_TP SMALLINT`; `VB1_PF_T DOM_MONEY`; `VB1_LI_T DOM_MONEY`; `VB1_HI_T DOM_MONEY`; `VB1_PF_NT DOM_MONEY`; `VB1_LI_NT DOM_MONEY`; `VB1_HI_NT DOM_MONEY`; `VB1_IINEX_EXP DOM_MONEY`; `VB1_IIN DOM_MONEY`; `VB1_PAY DOM_MONEY`; `VB2_PAY_TAXED DOM_MONEY`; `VB2_PAY_NOSAI DOM_MONEY`; `VB2_PAY_NOTTAXED DOM_MONEY`; `VB2_DNSI DOM_MONEY`; `VB2_UNTAXED_MINIMUM DOM_MONEY`; `VB2_IINEX_DEPENDANTS DOM_MONEY`; `VB2_IINEX2 DOM_MONEY`; `VB2_PF_NT DOM_MONEY`; `VB2_LI_NT DOM_MONEY`; `VB2_HI_NT DOM_MONEY`; `VB2_IINEX_EXP DOM_MONEY`; `VB2_IIN DOM_MONEY`; `VB2_PAY DOM_MONEY`
- Reads: A_PAYLISTS_R
- Calls: `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_11`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_PAY_MATCHLISTS_14

- In: `PDATE DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `DT1 DATE`; `DT2 DATE`; `IDSHR1 INTEGER`; `IDSHR2 INTEGER`; `PAY0 DOM_MONEY`; `PAY1 DOM_MONEY`; `PAY2 DOM_MONEY`; `R1 FLOAT`; `R2 FLOAT`; `IIN DOM_MONEY`; `VA_SHEET_DT1 DATE`; `VA_SHEET_DT2 DATE`; `VA_IIN_RATE DOM_MONEY`; `VA_IIN_RATE2 DOM_MONEY`; `VA_SI_RATE DOM_MONEY`; `VA1_PAY_TAXED DOM_MONEY`; `VA1_PAY_NOSAI DOM_MONEY`; `VA1_PAY_NOTTAXED DOM_MONEY`; `VA1_NOTPAID_TAXED DOM_MONEY`; `VA1_NOTPAID_NOSAI DOM_MONEY`; `VA1_NOTPAID_NOTTAXED DOM_MONEY`; `VA1_DNSI DOM_MONEY`; `VA1_UNTAXED_MINIMUM DOM_MONEY`; `VA1_IINEX_DEPENDANTS DOM_MONEY`; `VA1_IINEX2 DOM_MONEY`; `VA1_IINEX2_TP SMALLINT`; `VA1_PF_T DOM_MONEY`; `VA1_LI_T DOM_MONEY`; `VA1_HI_T DOM_MONEY`; `VA1_PF_NT DOM_MONEY`; `VA1_LI_NT DOM_MONEY`; `VA1_HI_NT DOM_MONEY`; `VA1_IINEX_EXP DOM_MONEY`; `VA1_IIN DOM_MONEY`; `VA1_PAY DOM_MONEY`; `VA2_PAY_TAXED DOM_MONEY`; `VA2_PAY_NOSAI DOM_MONEY`; `VA2_PAY_NOTTAXED DOM_MONEY`; `VA2_DNSI DOM_MONEY`; `VA2_UNTAXED_MINIMUM DOM_MONEY`; `VA2_IINEX_DEPENDANTS DOM_MONEY`; `VA2_IINEX2 DOM_MONEY`; `VA2_PF_NT DOM_MONEY`; `VA2_LI_NT DOM_MONEY`; `VA2_HI_NT DOM_MONEY`; `VA2_IINEX_EXP DOM_MONEY`; `VA2_IIN DOM_MONEY`; `VA2_PAY DOM_MONEY`; `VB_SHEET_DT1 DATE`; `VB_SHEET_DT2 DATE`; `VB_IIN_RATE DOM_MONEY`; `VB_IIN_RATE2 DOM_MONEY`; `VB_SI_RATE DOM_MONEY`; `VB1_PAY_TAXED DOM_MONEY`; `VB1_PAY_NOSAI DOM_MONEY`; `VB1_PAY_NOTTAXED DOM_MONEY`; `VB1_NOTPAID_TAXED DOM_MONEY`; `VB1_NOTPAID_NOSAI DOM_MONEY`; `VB1_NOTPAID_NOTTAXED DOM_MONEY`; `VB1_DNSI DOM_MONEY`; `VB1_UNTAXED_MINIMUM DOM_MONEY`; `VB1_IINEX_DEPENDANTS DOM_MONEY`; `VB1_IINEX2 DOM_MONEY`; `VB1_IINEX2_TP SMALLINT`; `VB1_PF_T DOM_MONEY`; `VB1_LI_T DOM_MONEY`; `VB1_HI_T DOM_MONEY`; `VB1_PF_NT DOM_MONEY`; `VB1_LI_NT DOM_MONEY`; `VB1_HI_NT DOM_MONEY`; `VB1_IINEX_EXP DOM_MONEY`; `VB1_IIN DOM_MONEY`; `VB1_PAY DOM_MONEY`; `VB2_PAY_TAXED DOM_MONEY`; `VB2_PAY_NOSAI DOM_MONEY`; `VB2_PAY_NOTTAXED DOM_MONEY`; `VB2_DNSI DOM_MONEY`; `VB2_UNTAXED_MINIMUM DOM_MONEY`; `VB2_IINEX_DEPENDANTS DOM_MONEY`; `VB2_IINEX2 DOM_MONEY`; `VB2_PF_NT DOM_MONEY`; `VB2_LI_NT DOM_MONEY`; `VB2_HI_NT DOM_MONEY`; `VB2_IINEX_EXP DOM_MONEY`; `VB2_IIN DOM_MONEY`; `VB2_PAY DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R
- Calls: `SP_A_PAY_MATCHLISTS_02`, `SP_A_PAY_MATCHLISTS_11`
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_PAY_MATCHLISTS_21

- In: `PID INTEGER`
- Out: `ID_SHR INTEGER`; `DT1 DATE`; `DT2 DATE`; `IIN_RATE DOM_MONEY`; `IIN_RATE2 DOM_MONEY`; `SI_RATE DOM_MONEY`; `PAY_TAXED DOM_MONEY`; `PAY_NOSAI DOM_MONEY`; `PAY_NOTTAXED DOM_MONEY`; `NOTPAID_TAXED DOM_MONEY`; `NOTPAID_NOSAI DOM_MONEY`; `NOTPAID_NOTTAXED DOM_MONEY`; `DNSI DOM_MONEY`; `UNTAXED_MINIMUM DOM_MONEY`; `IINEX_DEPENDANTS DOM_MONEY`; `IINEX2 DOM_MONEY`; `IINEX2_TP SMALLINT`; `PF_T DOM_MONEY`; `LI_T DOM_MONEY`; `HI_T DOM_MONEY`; `PF_NT DOM_MONEY`; `LI_NT DOM_MONEY`; `HI_NT DOM_MONEY`; `IINEX_EXP DOM_MONEY`; `IIN DOM_MONEY`; `PAY DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/PayListCalcInfo.cs

### SP_A_PAY_SALDO*

#### SP_A_PAY_SALDO_01

- In: `PIDAM INTEGER`; `PDATE DATE`; `PDATET DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `PAY0 DOM_MONEY`; `IIN0 DOM_MONEY`; `ADVANCE DOM_MONEY`; `WITHHOLDINGS DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_PAY_SALDO_02

- In: `PIDS INTEGER`; `PDATE DATE`; `PDATET DATE`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `PAY0 DOM_MONEY`; `IIN0 DOM_MONEY`; `ADVANCE DOM_MONEY`; `WITHHOLDINGS DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_PAY_SALDO_03

- In: `PDATE DATE`; `PDATET DATE`; `PIDPSH INTEGER`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `PAY0 DOM_MONEY`; `IIN0 DOM_MONEY`; `ADVANCE DOM_MONEY`; `WITHHOLDINGS DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/DataTasks.cs

#### SP_A_PAY_X_1

- In: `PIDAM INTEGER`; `PIDPSH INTEGER`; `PIDSHR INTEGER`; `PDT DATE`; `PPAY DOM_MONEY`
- Out: `PAY_TAXED DOM_MONEY`; `PAY_NOSAI DOM_MONEY`; `PAY_NOTTAXED DOM_MONEY`; `DNSI DOM_MONEY`; `UNTAXED_MINIMUM DOM_MONEY`; `IINEX_DEPENDANTS DOM_MONEY`; `IINEX2 DOM_MONEY`; `IINEX2_TP SMALLINT`; `PF_NT DOM_MONEY`; `LI_NT DOM_MONEY`; `HI_NT DOM_MONEY`; `IINEX_EXP DOM_MONEY`; `IIN DOM_MONEY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Called by: `SP_A_PAY_MATCHLISTS_02A`

#### SP_A_PIECEWORK_PER_01

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `ID TYPE OF COLUMN A_PIECEWORK.ID`; `IDK TYPE OF COLUMN A_PIECEWORK.IDK`; `IDP TYPE OF COLUMN A_PIECEWORK.IDP`; `IDA TYPE OF COLUMN A_PIECEWORK.IDA`; `DT TYPE OF COLUMN A_PIECEWORK.DT`; `UNIT TYPE OF COLUMN A_PIECEWORK.UNIT`; `QUANTITY TYPE OF COLUMN A_PIECEWORK.QUANTITY`; `RATE TYPE OF COLUMN A_PIECEWORK.RATE`; `BONUS TYPE OF COLUMN A_PIECEWORK.BONUS`; `PAY TYPE OF COLUMN A_PIECEWORK.PAY`; `TIMEUNIT TYPE OF COLUMN A_PIECEWORK.TIMEUNIT`; `TIMEUSE TYPE OF COLUMN A_PIECEWORK.TIMEUSE`; `TIMEUSEINHOURS TYPE OF COLUMN A_PIECEWORK.TIMEUSEINHOURS`
- Reads: A_PIECEWORK
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_PLANS_BY_YRMT

- In: `PYR INTEGER`; `PMT INTEGER`
- Out: `ID TYPE OF COLUMN A_TIMESHEET.ID`; `IDP TYPE OF COLUMN A_TIMESHEET.IDP`; `IDL TYPE OF COLUMN A_TIMESHEET.IDL`; `SNR TYPE OF COLUMN A_TIMESHEET.SNR`; `PERID TYPE OF COLUMN A_TIMESHEET.PERID`; `AMID TYPE OF COLUMN A_TIMESHEET.AMID`; `YR TYPE OF COLUMN A_TIMESHEET.YR`; `MT TYPE OF COLUMN A_TIMESHEET.MT`; `KIND1 TYPE OF COLUMN A_TIMESHEET.KIND1`; `KIND2 TYPE OF COLUMN A_TIMESHEET.KIND2`; `V1 TYPE OF COLUMN A_TIMESHEET.V1`; `V2 TYPE OF COLUMN A_TIMESHEET.V2`; `V3 TYPE OF COLUMN A_TIMESHEET.V3`; `V4 TYPE OF COLUMN A_TIMESHEET.V4`; `V5 TYPE OF COLUMN A_TIMESHEET.V5`; `V6 TYPE OF COLUMN A_TIMESHEET.V6`; `V7 TYPE OF COLUMN A_TIMESHEET.V7`; `V8 TYPE OF COLUMN A_TIMESHEET.V8`; `V9 TYPE OF COLUMN A_TIMESHEET.V9`; `V10 TYPE OF COLUMN A_TIMESHEET.V10`; `V11 TYPE OF COLUMN A_TIMESHEET.V11`; `V12 TYPE OF COLUMN A_TIMESHEET.V12`; `V13 TYPE OF COLUMN A_TIMESHEET.V13`; `V14 TYPE OF COLUMN A_TIMESHEET.V14`; `V15 TYPE OF COLUMN A_TIMESHEET.V15`; `V16 TYPE OF COLUMN A_TIMESHEET.V16`; `V17 TYPE OF COLUMN A_TIMESHEET.V17`; `V18 TYPE OF COLUMN A_TIMESHEET.V18`; `V19 TYPE OF COLUMN A_TIMESHEET.V19`; `V20 TYPE OF COLUMN A_TIMESHEET.V20`; `V21 TYPE OF COLUMN A_TIMESHEET.V21`; `V22 TYPE OF COLUMN A_TIMESHEET.V22`; `V23 TYPE OF COLUMN A_TIMESHEET.V23`; `V24 TYPE OF COLUMN A_TIMESHEET.V24`; `V25 TYPE OF COLUMN A_TIMESHEET.V25`; `V26 TYPE OF COLUMN A_TIMESHEET.V26`; `V27 TYPE OF COLUMN A_TIMESHEET.V27`; `V28 TYPE OF COLUMN A_TIMESHEET.V28`; `V29 TYPE OF COLUMN A_TIMESHEET.V29`; `V30 TYPE OF COLUMN A_TIMESHEET.V30`; `V31 TYPE OF COLUMN A_TIMESHEET.V31`; `K1 TYPE OF COLUMN A_TIMESHEET.K1`; `D1 TYPE OF COLUMN A_TIMESHEET.D1`; `D2 TYPE OF COLUMN A_TIMESHEET.D2`; `D3 TYPE OF COLUMN A_TIMESHEET.D3`; `D4 TYPE OF COLUMN A_TIMESHEET.D4`; `D5 TYPE OF COLUMN A_TIMESHEET.D5`; `D6 TYPE OF COLUMN A_TIMESHEET.D6`; `D7 TYPE OF COLUMN A_TIMESHEET.D7`; `D8 TYPE OF COLUMN A_TIMESHEET.D8`; `D9 TYPE OF COLUMN A_TIMESHEET.D9`; `D10 TYPE OF COLUMN A_TIMESHEET.D10`; `D11 TYPE OF COLUMN A_TIMESHEET.D11`; `D12 TYPE OF COLUMN A_TIMESHEET.D12`; `D13 TYPE OF COLUMN A_TIMESHEET.D13`; `D14 TYPE OF COLUMN A_TIMESHEET.D14`; `D15 TYPE OF COLUMN A_TIMESHEET.D15`; `D16 TYPE OF COLUMN A_TIMESHEET.D16`; `D17 TYPE OF COLUMN A_TIMESHEET.D17`; `D18 TYPE OF COLUMN A_TIMESHEET.D18`; `D19 TYPE OF COLUMN A_TIMESHEET.D19`; `D20 TYPE OF COLUMN A_TIMESHEET.D20`; `D21 TYPE OF COLUMN A_TIMESHEET.D21`; `D22 TYPE OF COLUMN A_TIMESHEET.D22`; `D23 TYPE OF COLUMN A_TIMESHEET.D23`; `D24 TYPE OF COLUMN A_TIMESHEET.D24`; `D25 TYPE OF COLUMN A_TIMESHEET.D25`; `D26 TYPE OF COLUMN A_TIMESHEET.D26`; `D27 TYPE OF COLUMN A_TIMESHEET.D27`; `D28 TYPE OF COLUMN A_TIMESHEET.D28`; `D29 TYPE OF COLUMN A_TIMESHEET.D29`; `D30 TYPE OF COLUMN A_TIMESHEET.D30`; `D31 TYPE OF COLUMN A_TIMESHEET.D31`
- Reads: A_TIMESHEET
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_POSITIONS_PLUSMINUS_PER_01

- In: `PDATE1 DATE`; `PDATE2 DATE`
- Out: `ID TYPE OF COLUMN A_POSITIONS_PLUSMINUS.ID`; `IDP TYPE OF COLUMN A_POSITIONS_PLUSMINUS.IDP`; `IDA TYPE OF COLUMN A_POSITIONS_PLUSMINUS.IDA`; `DATE1 TYPE OF COLUMN A_POSITIONS_PLUSMINUS.DATE1`; `DATE2 TYPE OF COLUMN A_POSITIONS_PLUSMINUS.DATE2`; `IDSV TYPE OF COLUMN A_POSITIONS_PLUSMINUS.IDSV`; `IDNO TYPE OF COLUMN A_POSITIONS_PLUSMINUS.IDNO`; `IDIE TYPE OF COLUMN A_POSITIONS_PLUSMINUS.IDIE`; `DESCR TYPE OF COLUMN A_POSITIONS_PLUSMINUS.DESCR`; `RATE TYPE OF COLUMN A_POSITIONS_PLUSMINUS.RATE`; `RATE_TYPE TYPE OF COLUMN A_POSITIONS_PLUSMINUS.RATE_TYPE`; `IS_INAVPAY TYPE OF COLUMN A_SALARY_PLUSMINUS.IS_INAVPAY`; `IS_PAID TYPE OF COLUMN A_SALARY_PLUSMINUS.IS_PAID`
- Reads: A_POSITIONS_PLUSMINUS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_RATES_ID

- Out: `NEXTID INTEGER`
- Used from C#: FormsA/FormA_Rates.cs

### SP_A_REP_AGGREGATE*

#### SP_A_REP_AGGREGATE_01

- In: `PDT1 DATE`; `PDT2 DATE`; `PIDP INTEGER`; `PIDAM INTEGER`; `PRETYRMT INTEGER`; `PRETIDP INTEGER`; `PRETIDAM INTEGER`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `IDDEP TYPE OF COLUMN A_DEPARTMENTS.ID`; `YR TYPE OF COLUMN A_SALARY_SHEETS.YR`; `MT TYPE OF COLUMN A_SALARY_SHEETS.MT`; `WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOURS`; `WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `FREEAVPAYDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `VACATIONDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_CURRENT`; `VACATIONDAYSCOMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_COMP`; `SICKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `WORKPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `SICKPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `VACATIONPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `VACATIONPAYCOMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_COMP`; `FREEAVPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `WORKAVPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_TAXED`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `PLUS_AUTHORS_FEES TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_AUTHORS_FEES`; `PLUS_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOSAI`; `TOTALPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `FORSAI TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_SN`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `DDSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DDSN_AMOUNT`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_INVALIDITY TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_INVALIDITY`; `IIN_EXEMPT_NATIONAL_MOVEMENT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_NATIONAL_MOVEMENT`; `IIN_EXEMPT_RETALIATION TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_RETALIATION`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `MINUS_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_BEFORE_IIN`; `MINUS_AFTER_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_AFTER_IIN`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`; `PAYT TYPE OF COLUMN A_SALARY_SHEETS_R.PAYT`; `PAID TYPE OF COLUMN A_PAYLISTS_R.TPAY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesARep/Report_Salary2.cs

#### SP_A_REP_AGGREGATE_02

- In: `PDT1 DATE`; `PDT2 DATE`; `PIDDEP TYPE OF COLUMN A_DEPARTMENTS.ID`; `PRETYRMT INTEGER`; `PRETIDP INTEGER`; `PRETIDAM INTEGER`; `PRETIDDEP INTEGER`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `IDDEP TYPE OF COLUMN A_DEPARTMENTS.ID`; `YR TYPE OF COLUMN A_SALARY_SHEETS.YR`; `MT TYPE OF COLUMN A_SALARY_SHEETS.MT`; `WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOURS`; `WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `FREEAVPAYDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `VACATIONDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_CURRENT`; `VACATIONDAYSCOMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_COMP`; `SICKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `WORKPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `SICKPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `VACATIONPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `VACATIONPAYCOMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_COMP`; `FREEAVPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `WORKAVPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_TAXED`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `PLUS_AUTHORS_FEES TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_AUTHORS_FEES`; `PLUS_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOSAI`; `TOTALPAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `FORSAI TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_SN`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `DDSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DDSN_AMOUNT`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_INVALIDITY TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_INVALIDITY`; `IIN_EXEMPT_NATIONAL_MOVEMENT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_NATIONAL_MOVEMENT`; `IIN_EXEMPT_RETALIATION TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_RETALIATION`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `MINUS_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_BEFORE_IIN`; `MINUS_AFTER_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_AFTER_IIN`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`; `PAYT TYPE OF COLUMN A_SALARY_SHEETS_R.PAYT`; `PAID TYPE OF COLUMN A_PAYLISTS_R.TPAY`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_POSITIONS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesARep/Report_Salary2.cs

### SP_A_REP_IINK*

#### SP_A_REP_IINK_01

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_REP_IINK_02

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTY DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Writes: A_TEMP_REP_INKP
- Reads: A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_P1`
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_03

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Writes: A_TEMP_REP_INKP
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_P2`
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_11

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Reads: A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_L1`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_REP_IINK_12

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Reads: A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_L2`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_REP_IINK_13

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Reads: A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_L3`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_REP_IINK_21

- In: `PYR INTEGER`; `PMT INTEGER`; `PDT1 DATE`; `PDT2 DATE`
- Out: `IDP TYPE OF COLUMN A_FP_PAYLISTS_R.IDP`; `DATE1 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE1`; `DATE2 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE2`; `PAYMONTH INTEGER`; `INCOME_ID TYPE OF COLUMN A_FP_PAYLISTS_R.INCOME_ID`; `PAY TYPE OF COLUMN A_FP_PAYLISTS_R.PAY0`; `TAXED TYPE OF COLUMN A_FP_PAYLISTS_R.TAXED`; `NOSAI TYPE OF COLUMN A_FP_PAYLISTS_R.NOSAI`; `NOTTAXED TYPE OF COLUMN A_FP_PAYLISTS_R.NOTTAXED`; `AUTHORS_FEE TYPE OF COLUMN A_FP_PAYLISTS_R.AUTHORS_FEE`; `SIDD TYPE OF COLUMN A_FP_PAYLISTS_R.SIDD`; `SIDN TYPE OF COLUMN A_FP_PAYLISTS_R.SIDN`; `IINEX TYPE OF COLUMN A_FP_PAYLISTS_R.IINEX`; `IIN_FROM TYPE OF COLUMN A_FP_PAYLISTS_R.IIN_FROM`; `IIN TYPE OF COLUMN A_FP_PAYLISTS_R.IIN`; `CASH TYPE OF COLUMN A_FP_PAYLISTS_R.CASH`
- Reads: A_FP_PAYLISTS, A_FP_PAYLISTS_R
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_22

- In: `PYR INTEGER`; `PDT1 DATE`; `PDT2 DATE`
- Out: `IDP TYPE OF COLUMN A_FP_PAYLISTS_R.IDP`; `DATE1 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE1`; `DATE2 TYPE OF COLUMN A_FP_PAYLISTS_R.DATE2`; `PAYMONTH INTEGER`; `INCOME_ID TYPE OF COLUMN A_FP_PAYLISTS_R.INCOME_ID`; `PAY TYPE OF COLUMN A_FP_PAYLISTS_R.PAY0`; `TAXED TYPE OF COLUMN A_FP_PAYLISTS_R.TAXED`; `NOSAI TYPE OF COLUMN A_FP_PAYLISTS_R.NOSAI`; `NOTTAXED TYPE OF COLUMN A_FP_PAYLISTS_R.NOTTAXED`; `AUTHORS_FEE TYPE OF COLUMN A_FP_PAYLISTS_R.AUTHORS_FEE`; `SIDD TYPE OF COLUMN A_FP_PAYLISTS_R.SIDD`; `SIDN TYPE OF COLUMN A_FP_PAYLISTS_R.SIDN`; `IINEX TYPE OF COLUMN A_FP_PAYLISTS_R.IINEX`; `IIN_FROM TYPE OF COLUMN A_FP_PAYLISTS_R.IIN_FROM`; `IIN TYPE OF COLUMN A_FP_PAYLISTS_R.IIN`; `CASH TYPE OF COLUMN A_FP_PAYLISTS_R.CASH`
- Reads: A_FP_PAYLISTS, A_FP_PAYLISTS_R
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_31

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP INTEGER`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Called by: `SP_A_REP_IINK_32`, `SP_A_REP_IINK_33`

#### SP_A_REP_IINK_32

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP INTEGER`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Calls: `SP_A_REP_IINK_31`, `SP_A_REP_IINK_P1`
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_33

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `IDP INTEGER`; `DT1 DATE`; `DT2 DATE`; `INCOME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAY2 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`
- Calls: `SP_A_REP_IINK_31`, `SP_A_REP_IINK_P2`
- Used from C#: ClassesARep/Report_IINk.cs

#### SP_A_REP_IINK_L1

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS_R.ID`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `R DOUBLE PRECISION`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Called by: `SP_A_REP_IINK_11`

#### SP_A_REP_IINK_L2

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`; `PDTY DATE`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS_R.ID`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `R DOUBLE PRECISION`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_P1`
- Called by: `SP_A_REP_IINK_12`

#### SP_A_REP_IINK_L3

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTX DATE`; `PDTY DATE`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS_R.ID`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `R DOUBLE PRECISION`
- Reads: A_PAYLISTS, A_PAYLISTS_R, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Calls: `SP_A_REP_IINK_P2`
- Called by: `SP_A_REP_IINK_13`

#### SP_A_REP_IINK_P1

- In: `PDT1 DATE`; `PDT2 DATE`; `PDTY DATE`
- Out: `IDP INTEGER`; `HDATE DATE`; `FDATE DATE`
- Reads: A_EVENTS
- Called by: `SP_A_REP_IINK_02`, `SP_A_REP_IINK_32`, `SP_A_REP_IINK_L2`

#### SP_A_REP_IINK_P2

- In: `PDTY1 DATE`; `PDTY2 DATE`
- Out: `IDP INTEGER`; `HDATE DATE`; `FDATE DATE`
- Reads: A_EVENTS
- Called by: `SP_A_REP_IINK_03`, `SP_A_REP_IINK_33`, `SP_A_REP_IINK_L3`

#### SP_A_REP_PDT

- In: `PDT DATE`
- Out: `IDP INTEGER`; `DATE1 DATE`; `DATE2 DATE`
- Reads: A_EVENTS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_SALARY_PLUSMINUS_PER_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_SALARY_PLUSMINUS.ID`; `IDP TYPE OF COLUMN A_SALARY_PLUSMINUS.IDP`; `IDA TYPE OF COLUMN A_SALARY_PLUSMINUS.IDA`; `IDAP TYPE OF COLUMN A_SALARY_PLUSMINUS.IDAP`; `IDSX TYPE OF COLUMN A_SALARY_PLUSMINUS.IDSX`; `IDSV TYPE OF COLUMN A_SALARY_PLUSMINUS.IDSV`; `IDNO TYPE OF COLUMN A_SALARY_PLUSMINUS.IDNO`; `IDIE TYPE OF COLUMN A_SALARY_PLUSMINUS.IDIE`; `DESCR TYPE OF COLUMN A_SALARY_PLUSMINUS.DESCR`; `RATE TYPE OF COLUMN A_SALARY_PLUSMINUS.RATE`; `RATE_TYPE TYPE OF COLUMN A_SALARY_PLUSMINUS.RATE_TYPE`; `AMOUNT TYPE OF COLUMN A_SALARY_PLUSMINUS.AMOUNT`; `IS_INAVPAY TYPE OF COLUMN A_SALARY_PLUSMINUS.IS_INAVPAY`; `IS_PAID TYPE OF COLUMN A_SALARY_PLUSMINUS.IS_PAID`
- Reads: A_SALARY_PLUSMINUS, A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_SALARY_SHEETS_PER_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS.ID`; `YR TYPE OF COLUMN A_SALARY_SHEETS.YR`; `MT TYPE OF COLUMN A_SALARY_SHEETS.MT`; `SNR TYPE OF COLUMN A_SALARY_SHEETS.SNR`; `DT1 TYPE OF COLUMN A_SALARY_SHEETS.DT1`; `DT2 TYPE OF COLUMN A_SALARY_SHEETS.DT2`; `DESCR TYPE OF COLUMN A_SALARY_SHEETS.DESCR`; `DEP TYPE OF COLUMN A_SALARY_SHEETS.DEP`; `KIND TYPE OF COLUMN A_SALARY_SHEETS.KIND`; `IS_TEMP TYPE OF COLUMN A_SALARY_SHEETS.IS_TEMP`
- Reads: A_SALARY_SHEETS
- Used from C#: ClassesA/DataLoader.cs

### SP_A_SALARY_SHEETS_R_HIST*

#### SP_A_SALARY_SHEETS_R_HIST_01

- In: `PID INTEGER`
- Out: `IDH TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ID`; `ID TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ID`; `IDS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDS`; `IDSX TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDSX`; `IDST TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDST`; `IS_TEMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IS_TEMP`; `TYPE_TAG TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TYPE_TAG`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDAM`; `SNR TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SNR`; `FNAME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FNAME`; `LNAME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.LNAME`; `POSITION_TITLE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.POSITION_TITLE`; `TERRITORIAL_CODE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TERRITORIAL_CODE`; `CALENDAR_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALENDAR_DAYS`; `CALENDAR_DAYS_USE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALENDAR_DAYS_USE`; `MONTH_WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MONTH_WORKDAYS`; `MONTH_WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MONTH_WORKHOURS`; `PLAN_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_DAYS`; `PLAN_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS`; `PLAN_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS_NIGHT`; `PLAN_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS_OVERTIME`; `FACT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_DAYS`; `FACT_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS`; `FACT_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS_NIGHT`; `FACT_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS_OVERTIME`; `PLAN_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_DAYS`; `PLAN_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS`; `PLAN_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS_NIGHT`; `PLAN_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS_OVERTIME`; `FACT_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_DAYS`; `FACT_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS`; `FACT_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS_NIGHT`; `FACT_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS_OVERTIME`; `PLAN_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_DAYS`; `PLAN_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS`; `PLAN_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS_NIGHT`; `PLAN_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS_OVERTIME`; `FACT_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_DAYS`; `FACT_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS`; `FACT_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS_NIGHT`; `FACT_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS_OVERTIME`; `SALARY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY`; `SALARY_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_DAY`; `SALARY_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_NIGHT`; `SALARY_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_OVERTIME`; `SALARY_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_DAY`; `SALARY_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_NIGHT`; `SALARY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_OVERTIME`; `SALARY_PAID_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PAID_HOLIDAYS_DAY`; `SALARY_PAID_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PAID_HOLIDAYS_NIGHT`; `SALARY_PIECEWORK TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PIECEWORK`; `SICKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SICKDAYS`; `SICKDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SICKDAYS_PAY`; `ACCIDENT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ACCIDENT_DAYS`; `ACCIDENT_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ACCIDENT_PAY`; `AVERAGE_INCOME_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVERAGE_INCOME_DAYS`; `AVERAGE_INCOME_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVERAGE_INCOME_PAY`; `FACT_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_FREE_DAYS`; `FACT_AVPAY_FREE_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_FREE_HOURS`; `FACT_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_WORK_DAYS`; `FACT_AVPAY_WORKINHOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_WORKINHOLIDAYS`; `FACT_AVPAY_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOURS`; `FACT_AVPAY_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOURS_OVERTIME`; `FACT_AVPAY_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOLIDAYS_HOURS`; `FACT_AVPAY_HOLIDAYS_HOURS_OVERT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOLIDAYS_HOURS_OVERT`; `SALARY_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_FREE_DAYS`; `SALARY_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_WORK_DAYS`; `SALARY_AVPAY_WORK_DAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_WORK_DAYS_OVERTIME`; `SALARY_AVPAY_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_HOLIDAYS`; `SALARY_AVPAY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_HOLIDAYS_OVERTIME`; `BUSINESS_TRIP_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.BUSINESS_TRIP_DAYS`; `BUSINESS_TRIP_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.BUSINESS_TRIP_PAY`; `PAID_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAID_HOLIDAYS`; `PAID_HOLIDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAID_HOLIDAYS_PAY`; `VACATION_DAYS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_CURRENT`; `VACATION_DAYS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_NEXT`; `VACATION_HOURS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_HOURS_CURRENT`; `VACATION_HOURS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_HOURS_NEXT`; `VACATION_PAY_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_CURRENT`; `VACATION_PAY_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_NEXT`; `VACATION_DNS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DNS_NEXT`; `VACATION_DDS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DDS_NEXT`; `VACATION_IIN_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_NEXT`; `VACATION_IIN_REDUCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_REDUCE_NEXT`; `VACATION_CASH_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_CASH_NEXT`; `VACATION_PAY_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_PREV`; `VACATION_DNS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DNS_PREV`; `VACATION_DDS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DDS_PREV`; `VACATION_IIN_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_PREV`; `VACATION_DAYS_COMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_COMP`; `VACATION_PAY_COMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_COMP`; `PLUS_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_TAXED`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOTTAXED`; `PLUS_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOSAI`; `PLUS_AUTHORS_FEES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_AUTHORS_FEES`; `MINUS_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MINUS_BEFORE_IIN`; `MINUS_AFTER_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MINUS_AFTER_IIN`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_PF_NOTTAXED`; `PLUS_PF_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_PF_TAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_LI_NOTTAXED`; `PLUS_LI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_LI_TAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_HI_NOTTAXED`; `PLUS_HI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_HI_TAXED`; `PLUS_NP_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_TAXED`; `PLUS_NP_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_NOTTAXED`; `PLUS_NP_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_NOSAI`; `TOTAL_BEFORE_TAXES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TOTAL_BEFORE_TAXES`; `ADJUSTED_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ADJUSTED_AMOUNT`; `AMOUNT_BEFORE_SN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_SN`; `AMOUNT_BEFORE_SN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_SN_REVERSE`; `RATE_DNSN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_DNSN`; `RATE_DDSN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_DDSN`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DNSN_AMOUNT`; `DDSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DDSN_AMOUNT`; `SN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SN_AMOUNT`; `DNSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DNSN_AMOUNT_REVERSE`; `DDSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DDSN_AMOUNT_REVERSE`; `SN_MAX_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SN_MAX_AMOUNT`; `IIN_EXEMPT_UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_RETALIATION0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_RETALIATION0`; `IIN_EXEMPT_INVALIDITY0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_INVALIDITY0`; `IIN_EXEMPT_NATIONAL_MOVEMENT0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_NATIONAL_MOVEMENT0`; `IIN_EXEMPT_UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_RETALIATION TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_RETALIATION`; `IIN_EXEMPT_INVALIDITY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_INVALIDITY`; `IIN_EXEMPT_NATIONAL_MOVEMENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_NATIONAL_MOVEMENT`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_EXPENSES`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_2TP`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_20`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_2`; `AMOUNT_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_IIN`; `AMOUNT_BEFORE_IIN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_IIN_REVERSE`; `RATE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_IIN`; `RATE_IIN2 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_IIN2`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_AMOUNT`; `IIN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_AMOUNT_REVERSE`; `URVN_AMAOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.URVN_AMAOUNT`; `PLUS_NOT_PAID TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOT_PAID`; `VACATION_ADVANCE_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_CURRENT`; `VACATION_ADVANCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_NEXT`; `VACATION_ADVANCE_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_PREV`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ADVANCE`; `PAY0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY0`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY`; `PAYT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAYT`; `PAY_DATE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY_DATE`; `COMMENTS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.COMMENTS`; `WITHHOLD_FROM_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.WITHHOLD_FROM_PAY`; `FORAVPAYCALC_BRUTO TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_BRUTO`; `FORAVPAYCALC_PAYOUT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_PAYOUT`; `FORAVPAYCALC_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_DAYS`; `FORAVPAYCALC_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_HOURS`; `AVPAYCALC_CALDAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_CALDAY`; `AVPAYCALC_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_DAY`; `AVPAYCALC_HOUR TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_HOUR`; `DT_EDITED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DT_EDITED`; `CALC_VER TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALC_VER`
- Reads: A_SALARY_SHEETS_R_HIST
- Used from C#: FormsA/FormA_SalarySheet.cs

#### SP_A_SALARY_SHEETS_R_HIST_02

- In: `PIDSX INTEGER`; `PTIME1 TIMESTAMP`; `PTIME2 TIMESTAMP`
- Out: `IDH TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ID`; `ID TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ID`; `IDS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDS`; `IDSX TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDSX`; `IDST TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDST`; `IS_TEMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IS_TEMP`; `TYPE_TAG TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TYPE_TAG`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IDAM`; `SNR TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SNR`; `FNAME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FNAME`; `LNAME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.LNAME`; `POSITION_TITLE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.POSITION_TITLE`; `TERRITORIAL_CODE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TERRITORIAL_CODE`; `CALENDAR_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALENDAR_DAYS`; `CALENDAR_DAYS_USE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALENDAR_DAYS_USE`; `MONTH_WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MONTH_WORKDAYS`; `MONTH_WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MONTH_WORKHOURS`; `PLAN_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_DAYS`; `PLAN_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS`; `PLAN_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS_NIGHT`; `PLAN_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOURS_OVERTIME`; `FACT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_DAYS`; `FACT_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS`; `FACT_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS_NIGHT`; `FACT_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOURS_OVERTIME`; `PLAN_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_DAYS`; `PLAN_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS`; `PLAN_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS_NIGHT`; `PLAN_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_WORK_HOURS_OVERTIME`; `FACT_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_DAYS`; `FACT_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS`; `FACT_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS_NIGHT`; `FACT_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_WORK_HOURS_OVERTIME`; `PLAN_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_DAYS`; `PLAN_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS`; `PLAN_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS_NIGHT`; `PLAN_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLAN_HOLIDAYS_HOURS_OVERTIME`; `FACT_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_DAYS`; `FACT_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS`; `FACT_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS_NIGHT`; `FACT_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_HOLIDAYS_HOURS_OVERTIME`; `SALARY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY`; `SALARY_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_DAY`; `SALARY_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_NIGHT`; `SALARY_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_OVERTIME`; `SALARY_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_DAY`; `SALARY_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_NIGHT`; `SALARY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_HOLIDAYS_OVERTIME`; `SALARY_PAID_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PAID_HOLIDAYS_DAY`; `SALARY_PAID_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PAID_HOLIDAYS_NIGHT`; `SALARY_PIECEWORK TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_PIECEWORK`; `SICKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SICKDAYS`; `SICKDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SICKDAYS_PAY`; `ACCIDENT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ACCIDENT_DAYS`; `ACCIDENT_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ACCIDENT_PAY`; `AVERAGE_INCOME_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVERAGE_INCOME_DAYS`; `AVERAGE_INCOME_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVERAGE_INCOME_PAY`; `FACT_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_FREE_DAYS`; `FACT_AVPAY_FREE_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_FREE_HOURS`; `FACT_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_WORK_DAYS`; `FACT_AVPAY_WORKINHOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_WORKINHOLIDAYS`; `FACT_AVPAY_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOURS`; `FACT_AVPAY_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOURS_OVERTIME`; `FACT_AVPAY_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOLIDAYS_HOURS`; `FACT_AVPAY_HOLIDAYS_HOURS_OVERT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FACT_AVPAY_HOLIDAYS_HOURS_OVERT`; `SALARY_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_FREE_DAYS`; `SALARY_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_WORK_DAYS`; `SALARY_AVPAY_WORK_DAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_WORK_DAYS_OVERTIME`; `SALARY_AVPAY_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_HOLIDAYS`; `SALARY_AVPAY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SALARY_AVPAY_HOLIDAYS_OVERTIME`; `BUSINESS_TRIP_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.BUSINESS_TRIP_DAYS`; `BUSINESS_TRIP_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.BUSINESS_TRIP_PAY`; `PAID_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAID_HOLIDAYS`; `PAID_HOLIDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAID_HOLIDAYS_PAY`; `VACATION_DAYS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_CURRENT`; `VACATION_DAYS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_NEXT`; `VACATION_HOURS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_HOURS_CURRENT`; `VACATION_HOURS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_HOURS_NEXT`; `VACATION_PAY_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_CURRENT`; `VACATION_PAY_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_NEXT`; `VACATION_DNS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DNS_NEXT`; `VACATION_DDS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DDS_NEXT`; `VACATION_IIN_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_NEXT`; `VACATION_IIN_REDUCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_REDUCE_NEXT`; `VACATION_CASH_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_CASH_NEXT`; `VACATION_PAY_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_PREV`; `VACATION_DNS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DNS_PREV`; `VACATION_DDS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DDS_PREV`; `VACATION_IIN_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_IIN_PREV`; `VACATION_DAYS_COMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_DAYS_COMP`; `VACATION_PAY_COMP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_PAY_COMP`; `PLUS_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_TAXED`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOTTAXED`; `PLUS_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOSAI`; `PLUS_AUTHORS_FEES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_AUTHORS_FEES`; `MINUS_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MINUS_BEFORE_IIN`; `MINUS_AFTER_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.MINUS_AFTER_IIN`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_PF_NOTTAXED`; `PLUS_PF_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_PF_TAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_LI_NOTTAXED`; `PLUS_LI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_LI_TAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_HI_NOTTAXED`; `PLUS_HI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_HI_TAXED`; `PLUS_NP_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_TAXED`; `PLUS_NP_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_NOTTAXED`; `PLUS_NP_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NP_NOSAI`; `TOTAL_BEFORE_TAXES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.TOTAL_BEFORE_TAXES`; `ADJUSTED_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ADJUSTED_AMOUNT`; `AMOUNT_BEFORE_SN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_SN`; `AMOUNT_BEFORE_SN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_SN_REVERSE`; `RATE_DNSN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_DNSN`; `RATE_DDSN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_DDSN`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DNSN_AMOUNT`; `DDSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DDSN_AMOUNT`; `SN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SN_AMOUNT`; `DNSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DNSN_AMOUNT_REVERSE`; `DDSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DDSN_AMOUNT_REVERSE`; `SN_MAX_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.SN_MAX_AMOUNT`; `IIN_EXEMPT_UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_RETALIATION0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_RETALIATION0`; `IIN_EXEMPT_INVALIDITY0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_INVALIDITY0`; `IIN_EXEMPT_NATIONAL_MOVEMENT0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_NATIONAL_MOVEMENT0`; `IIN_EXEMPT_UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_RETALIATION TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_RETALIATION`; `IIN_EXEMPT_INVALIDITY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_INVALIDITY`; `IIN_EXEMPT_NATIONAL_MOVEMENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_NATIONAL_MOVEMENT`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_EXPENSES`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_2TP`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_20`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_EXEMPT_2`; `AMOUNT_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_IIN`; `AMOUNT_BEFORE_IIN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AMOUNT_BEFORE_IIN_REVERSE`; `RATE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_IIN`; `RATE_IIN2 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.RATE_IIN2`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_AMOUNT`; `IIN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.IIN_AMOUNT_REVERSE`; `URVN_AMAOUNT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.URVN_AMAOUNT`; `PLUS_NOT_PAID TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PLUS_NOT_PAID`; `VACATION_ADVANCE_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_CURRENT`; `VACATION_ADVANCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_NEXT`; `VACATION_ADVANCE_PREV TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.VACATION_ADVANCE_PREV`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.ADVANCE`; `PAY0 TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY0`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY`; `PAYT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAYT`; `PAY_DATE TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.PAY_DATE`; `COMMENTS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.COMMENTS`; `WITHHOLD_FROM_PAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.WITHHOLD_FROM_PAY`; `FORAVPAYCALC_BRUTO TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_BRUTO`; `FORAVPAYCALC_PAYOUT TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_PAYOUT`; `FORAVPAYCALC_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_DAYS`; `FORAVPAYCALC_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.FORAVPAYCALC_HOURS`; `AVPAYCALC_CALDAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_CALDAY`; `AVPAYCALC_DAY TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_DAY`; `AVPAYCALC_HOUR TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.AVPAYCALC_HOUR`; `DT_EDITED TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.DT_EDITED`; `CALC_VER TYPE OF COLUMN A_SALARY_SHEETS_R_HIST.CALC_VER`
- Reads: A_SALARY_SHEETS_R_HIST
- Used from C#: FormsA/FormA_SalarySheet.cs

#### SP_A_SALARY_SHEETS_R_PER_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_SALARY_SHEETS_R.ID`; `IDS TYPE OF COLUMN A_SALARY_SHEETS_R.IDS`; `IDSX TYPE OF COLUMN A_SALARY_SHEETS_R.IDSX`; `IDST TYPE OF COLUMN A_SALARY_SHEETS_R.IDST`; `IS_TEMP TYPE OF COLUMN A_SALARY_SHEETS_R.IS_TEMP`; `TYPE_TAG TYPE OF COLUMN A_SALARY_SHEETS_R.TYPE_TAG`; `IDP TYPE OF COLUMN A_SALARY_SHEETS_R.IDP`; `IDAM TYPE OF COLUMN A_SALARY_SHEETS_R.IDAM`; `SNR TYPE OF COLUMN A_SALARY_SHEETS_R.SNR`; `FNAME TYPE OF COLUMN A_SALARY_SHEETS_R.FNAME`; `LNAME TYPE OF COLUMN A_SALARY_SHEETS_R.LNAME`; `POSITION_TITLE TYPE OF COLUMN A_SALARY_SHEETS_R.POSITION_TITLE`; `TERRITORIAL_CODE TYPE OF COLUMN A_SALARY_SHEETS_R.TERRITORIAL_CODE`; `CALENDAR_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.CALENDAR_DAYS`; `CALENDAR_DAYS_USE TYPE OF COLUMN A_SALARY_SHEETS_R.CALENDAR_DAYS_USE`; `MONTH_WORKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.MONTH_WORKDAYS`; `MONTH_WORKHOURS TYPE OF COLUMN A_SALARY_SHEETS_R.MONTH_WORKHOURS`; `PLAN_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_DAYS`; `PLAN_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOURS`; `PLAN_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOURS_NIGHT`; `PLAN_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOURS_OVERTIME`; `FACT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_DAYS`; `FACT_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOURS`; `FACT_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOURS_NIGHT`; `FACT_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOURS_OVERTIME`; `PLAN_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_DAYS`; `PLAN_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_HOURS`; `PLAN_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_HOURS_NIGHT`; `PLAN_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_WORK_HOURS_OVERTIME`; `FACT_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_WORK_DAYS`; `FACT_WORK_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_WORK_HOURS`; `FACT_WORK_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_WORK_HOURS_NIGHT`; `FACT_WORK_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_WORK_HOURS_OVERTIME`; `PLAN_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOLIDAYS_DAYS`; `PLAN_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOLIDAYS_HOURS`; `PLAN_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOLIDAYS_HOURS_NIGHT`; `PLAN_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.PLAN_HOLIDAYS_HOURS_OVERTIME`; `FACT_HOLIDAYS_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOLIDAYS_DAYS`; `FACT_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOLIDAYS_HOURS`; `FACT_HOLIDAYS_HOURS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOLIDAYS_HOURS_NIGHT`; `FACT_HOLIDAYS_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_HOLIDAYS_HOURS_OVERTIME`; `SALARY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY`; `SALARY_DAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_DAY`; `SALARY_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_NIGHT`; `SALARY_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_OVERTIME`; `SALARY_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_HOLIDAYS_DAY`; `SALARY_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_HOLIDAYS_NIGHT`; `SALARY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_HOLIDAYS_OVERTIME`; `SALARY_PAID_HOLIDAYS_DAY TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_PAID_HOLIDAYS_DAY`; `SALARY_PAID_HOLIDAYS_NIGHT TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_PAID_HOLIDAYS_NIGHT`; `SALARY_PIECEWORK TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_PIECEWORK`; `SICKDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.SICKDAYS`; `SICKDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.SICKDAYS_PAY`; `ACCIDENT_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.ACCIDENT_DAYS`; `ACCIDENT_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.ACCIDENT_PAY`; `AVERAGE_INCOME_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.AVERAGE_INCOME_DAYS`; `AVERAGE_INCOME_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.AVERAGE_INCOME_PAY`; `FACT_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_FREE_DAYS`; `FACT_AVPAY_FREE_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_FREE_HOURS`; `FACT_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_WORK_DAYS`; `FACT_AVPAY_WORKINHOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_WORKINHOLIDAYS`; `FACT_AVPAY_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_HOURS`; `FACT_AVPAY_HOURS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_HOURS_OVERTIME`; `FACT_AVPAY_HOLIDAYS_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_HOLIDAYS_HOURS`; `FACT_AVPAY_HOLIDAYS_HOURS_OVERT TYPE OF COLUMN A_SALARY_SHEETS_R.FACT_AVPAY_HOLIDAYS_HOURS_OVERT`; `SALARY_AVPAY_FREE_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_AVPAY_FREE_DAYS`; `SALARY_AVPAY_WORK_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_AVPAY_WORK_DAYS`; `SALARY_AVPAY_WORK_DAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_AVPAY_WORK_DAYS_OVERTIME`; `SALARY_AVPAY_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_AVPAY_HOLIDAYS`; `SALARY_AVPAY_HOLIDAYS_OVERTIME TYPE OF COLUMN A_SALARY_SHEETS_R.SALARY_AVPAY_HOLIDAYS_OVERTIME`; `BUSINESS_TRIP_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.BUSINESS_TRIP_DAYS`; `BUSINESS_TRIP_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.BUSINESS_TRIP_PAY`; `PAID_HOLIDAYS TYPE OF COLUMN A_SALARY_SHEETS_R.PAID_HOLIDAYS`; `PAID_HOLIDAYS_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAID_HOLIDAYS_PAY`; `VACATION_DAYS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_CURRENT`; `VACATION_DAYS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_NEXT`; `VACATION_HOURS_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_HOURS_CURRENT`; `VACATION_HOURS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_HOURS_NEXT`; `VACATION_PAY_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_CURRENT`; `VACATION_PAY_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_NEXT`; `VACATION_DNS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DNS_NEXT`; `VACATION_DDS_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DDS_NEXT`; `VACATION_IIN_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_IIN_NEXT`; `VACATION_IIN_REDUCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_IIN_REDUCE_NEXT`; `VACATION_CASH_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_CASH_NEXT`; `VACATION_PAY_PREV TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_PREV`; `VACATION_DNS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DNS_PREV`; `VACATION_DDS_PREV TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DDS_PREV`; `VACATION_IIN_PREV TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_IIN_PREV`; `VACATION_DAYS_COMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_DAYS_COMP`; `VACATION_PAY_COMP TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_PAY_COMP`; `PLUS_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_TAXED`; `PLUS_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOTTAXED`; `PLUS_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOSAI`; `PLUS_AUTHORS_FEES TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_AUTHORS_FEES`; `MINUS_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_BEFORE_IIN`; `MINUS_AFTER_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.MINUS_AFTER_IIN`; `PLUS_PF_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_NOTTAXED`; `PLUS_PF_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_PF_TAXED`; `PLUS_LI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_NOTTAXED`; `PLUS_LI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_LI_TAXED`; `PLUS_HI_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_NOTTAXED`; `PLUS_HI_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_HI_TAXED`; `PLUS_NP_TAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NP_TAXED`; `PLUS_NP_NOTTAXED TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NP_NOTTAXED`; `PLUS_NP_NOSAI TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NP_NOSAI`; `TOTAL_BEFORE_TAXES TYPE OF COLUMN A_SALARY_SHEETS_R.TOTAL_BEFORE_TAXES`; `ADJUSTED_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.ADJUSTED_AMOUNT`; `AMOUNT_BEFORE_SN TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_SN`; `AMOUNT_BEFORE_SN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_SN_REVERSE`; `RATE_DNSN TYPE OF COLUMN A_SALARY_SHEETS_R.RATE_DNSN`; `RATE_DDSN TYPE OF COLUMN A_SALARY_SHEETS_R.RATE_DDSN`; `DNSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT`; `DDSN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.DDSN_AMOUNT`; `SN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.SN_AMOUNT`; `DNSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R.DNSN_AMOUNT_REVERSE`; `DDSN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R.DDSN_AMOUNT_REVERSE`; `SN_MAX_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.SN_MAX_AMOUNT`; `IIN_EXEMPT_UNTAXED_MINIMUM0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM0`; `IIN_EXEMPT_DEPENDANTS0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS0`; `IIN_EXEMPT_RETALIATION0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_RETALIATION0`; `IIN_EXEMPT_INVALIDITY0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_INVALIDITY0`; `IIN_EXEMPT_NATIONAL_MOVEMENT0 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_NATIONAL_MOVEMENT0`; `IIN_EXEMPT_UNTAXED_MINIMUM TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_UNTAXED_MINIMUM`; `IIN_EXEMPT_DEPENDANTS TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_DEPENDANTS`; `IIN_EXEMPT_RETALIATION TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_RETALIATION`; `IIN_EXEMPT_INVALIDITY TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_INVALIDITY`; `IIN_EXEMPT_NATIONAL_MOVEMENT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_NATIONAL_MOVEMENT`; `IIN_EXEMPT_EXPENSES TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_EXPENSES`; `IIN_EXEMPT_2TP TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2TP`; `IIN_EXEMPT_20 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_20`; `IIN_EXEMPT_2 TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_EXEMPT_2`; `AMOUNT_BEFORE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_IIN`; `AMOUNT_BEFORE_IIN_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R.AMOUNT_BEFORE_IIN_REVERSE`; `RATE_IIN TYPE OF COLUMN A_SALARY_SHEETS_R.RATE_IIN`; `RATE_IIN2 TYPE OF COLUMN A_SALARY_SHEETS_R.RATE_IIN2`; `IIN_AMOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT`; `IIN_AMOUNT_REVERSE TYPE OF COLUMN A_SALARY_SHEETS_R.IIN_AMOUNT_REVERSE`; `URVN_AMAOUNT TYPE OF COLUMN A_SALARY_SHEETS_R.URVN_AMAOUNT`; `PLUS_NOT_PAID TYPE OF COLUMN A_SALARY_SHEETS_R.PLUS_NOT_PAID`; `VACATION_ADVANCE_CURRENT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_ADVANCE_CURRENT`; `VACATION_ADVANCE_NEXT TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_ADVANCE_NEXT`; `VACATION_ADVANCE_PREV TYPE OF COLUMN A_SALARY_SHEETS_R.VACATION_ADVANCE_PREV`; `ADVANCE TYPE OF COLUMN A_SALARY_SHEETS_R.ADVANCE`; `PAY0 TYPE OF COLUMN A_SALARY_SHEETS_R.PAY0`; `PAY TYPE OF COLUMN A_SALARY_SHEETS_R.PAY`; `PAYT TYPE OF COLUMN A_SALARY_SHEETS_R.PAYT`; `PAY_DATE TYPE OF COLUMN A_SALARY_SHEETS_R.PAY_DATE`; `COMMENTS TYPE OF COLUMN A_SALARY_SHEETS_R.COMMENTS`; `WITHHOLD_FROM_PAY TYPE OF COLUMN A_SALARY_SHEETS_R.WITHHOLD_FROM_PAY`; `FORAVPAYCALC_BRUTO TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_BRUTO`; `FORAVPAYCALC_PAYOUT TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_PAYOUT`; `FORAVPAYCALC_DAYS TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_DAYS`; `FORAVPAYCALC_HOURS TYPE OF COLUMN A_SALARY_SHEETS_R.FORAVPAYCALC_HOURS`; `AVPAYCALC_CALDAY TYPE OF COLUMN A_SALARY_SHEETS_R.AVPAYCALC_CALDAY`; `AVPAYCALC_DAY TYPE OF COLUMN A_SALARY_SHEETS_R.AVPAYCALC_DAY`; `AVPAYCALC_HOUR TYPE OF COLUMN A_SALARY_SHEETS_R.AVPAYCALC_HOUR`; `DT_EDITED TYPE OF COLUMN A_SALARY_SHEETS_R.DT_EDITED`; `CALC_VER TYPE OF COLUMN A_SALARY_SHEETS_R.CALC_VER`
- Reads: A_SALARY_SHEETS, A_SALARY_SHEETS_R
- Used from C#: ClassesA/DataLoader.cs

### SP_A_STATS*

#### SP_A_STATS_01

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `HIRED INTEGER`; `FIRED INTEGER`; `WORKING INTEGER`; `POS_ADDED INTEGER`; `POS_REMOVED INTEGER`; `POS_NO_TIME_TEMPL INTEGER`; `POS_NO_TIME INTEGER`; `POS_NO_SALARY_TEMPL INTEGER`; `POS_NO_SALARY INTEGER`; `POS_NO_PAY_TEMPL INTEGER`; `POS_NO_PAY INTEGER`; `SALARY_PAY DOM_MONEY`; `PAID DOM_MONEY`; `SALARY_PAY_PAID DOM_MONEY`
- Writes: A_TEMP_REP_INKP
- Reads: A_EVENTS, A_PAYLISTS, A_PAYLISTS_R, A_PAYLIST_TEMPL_R, A_PERSONS, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R, A_SALARY_SHEET_TEMPL_R, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R, A_TIMESHEET_TEMPL_R
- Used from C#: FormsA/FormA_Stats.cs

#### SP_A_STATS_02

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `IDP INTEGER`; `IDAM INTEGER`; `FNAME VARCHAR(20)`; `LNAME VARCHAR(20)`; `POSTITLE VARCHAR(50)`; `TAG INTEGER`
- Writes: A_TEMP_REP_INKP
- Reads: A_EVENTS, A_PAYLISTS, A_PAYLISTS_R, A_PAYLIST_TEMPL_R, A_PERSONS, A_POSITIONS, A_SALARY_SHEETS, A_SALARY_SHEETS_R, A_SALARY_SHEET_TEMPL_R, A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R, A_TIMESHEET_TEMPL_R
- Used from C#: FormsA/FormA_Stats.cs

#### SP_A_TIMESHEET_01

- In: `PID INTEGER`
- Out: `ID TYPE OF COLUMN A_TIMESHEET.ID`; `IDP TYPE OF COLUMN A_TIMESHEET.IDP`; `IDL TYPE OF COLUMN A_TIMESHEET.IDL`; `SNR TYPE OF COLUMN A_TIMESHEET.SNR`; `PERID TYPE OF COLUMN A_TIMESHEET.PERID`; `AMID TYPE OF COLUMN A_TIMESHEET.AMID`; `YR TYPE OF COLUMN A_TIMESHEET.YR`; `MT TYPE OF COLUMN A_TIMESHEET.MT`; `KIND1 TYPE OF COLUMN A_TIMESHEET.KIND1`; `KIND2 TYPE OF COLUMN A_TIMESHEET.KIND2`; `V1 TYPE OF COLUMN A_TIMESHEET.V1`; `V2 TYPE OF COLUMN A_TIMESHEET.V2`; `V3 TYPE OF COLUMN A_TIMESHEET.V3`; `V4 TYPE OF COLUMN A_TIMESHEET.V4`; `V5 TYPE OF COLUMN A_TIMESHEET.V5`; `V6 TYPE OF COLUMN A_TIMESHEET.V6`; `V7 TYPE OF COLUMN A_TIMESHEET.V7`; `V8 TYPE OF COLUMN A_TIMESHEET.V8`; `V9 TYPE OF COLUMN A_TIMESHEET.V9`; `V10 TYPE OF COLUMN A_TIMESHEET.V10`; `V11 TYPE OF COLUMN A_TIMESHEET.V11`; `V12 TYPE OF COLUMN A_TIMESHEET.V12`; `V13 TYPE OF COLUMN A_TIMESHEET.V13`; `V14 TYPE OF COLUMN A_TIMESHEET.V14`; `V15 TYPE OF COLUMN A_TIMESHEET.V15`; `V16 TYPE OF COLUMN A_TIMESHEET.V16`; `V17 TYPE OF COLUMN A_TIMESHEET.V17`; `V18 TYPE OF COLUMN A_TIMESHEET.V18`; `V19 TYPE OF COLUMN A_TIMESHEET.V19`; `V20 TYPE OF COLUMN A_TIMESHEET.V20`; `V21 TYPE OF COLUMN A_TIMESHEET.V21`; `V22 TYPE OF COLUMN A_TIMESHEET.V22`; `V23 TYPE OF COLUMN A_TIMESHEET.V23`; `V24 TYPE OF COLUMN A_TIMESHEET.V24`; `V25 TYPE OF COLUMN A_TIMESHEET.V25`; `V26 TYPE OF COLUMN A_TIMESHEET.V26`; `V27 TYPE OF COLUMN A_TIMESHEET.V27`; `V28 TYPE OF COLUMN A_TIMESHEET.V28`; `V29 TYPE OF COLUMN A_TIMESHEET.V29`; `V30 TYPE OF COLUMN A_TIMESHEET.V30`; `V31 TYPE OF COLUMN A_TIMESHEET.V31`; `K1 TYPE OF COLUMN A_TIMESHEET.K1`; `D1 TYPE OF COLUMN A_TIMESHEET.D1`; `D2 TYPE OF COLUMN A_TIMESHEET.D2`; `D3 TYPE OF COLUMN A_TIMESHEET.D3`; `D4 TYPE OF COLUMN A_TIMESHEET.D4`; `D5 TYPE OF COLUMN A_TIMESHEET.D5`; `D6 TYPE OF COLUMN A_TIMESHEET.D6`; `D7 TYPE OF COLUMN A_TIMESHEET.D7`; `D8 TYPE OF COLUMN A_TIMESHEET.D8`; `D9 TYPE OF COLUMN A_TIMESHEET.D9`; `D10 TYPE OF COLUMN A_TIMESHEET.D10`; `D11 TYPE OF COLUMN A_TIMESHEET.D11`; `D12 TYPE OF COLUMN A_TIMESHEET.D12`; `D13 TYPE OF COLUMN A_TIMESHEET.D13`; `D14 TYPE OF COLUMN A_TIMESHEET.D14`; `D15 TYPE OF COLUMN A_TIMESHEET.D15`; `D16 TYPE OF COLUMN A_TIMESHEET.D16`; `D17 TYPE OF COLUMN A_TIMESHEET.D17`; `D18 TYPE OF COLUMN A_TIMESHEET.D18`; `D19 TYPE OF COLUMN A_TIMESHEET.D19`; `D20 TYPE OF COLUMN A_TIMESHEET.D20`; `D21 TYPE OF COLUMN A_TIMESHEET.D21`; `D22 TYPE OF COLUMN A_TIMESHEET.D22`; `D23 TYPE OF COLUMN A_TIMESHEET.D23`; `D24 TYPE OF COLUMN A_TIMESHEET.D24`; `D25 TYPE OF COLUMN A_TIMESHEET.D25`; `D26 TYPE OF COLUMN A_TIMESHEET.D26`; `D27 TYPE OF COLUMN A_TIMESHEET.D27`; `D28 TYPE OF COLUMN A_TIMESHEET.D28`; `D29 TYPE OF COLUMN A_TIMESHEET.D29`; `D30 TYPE OF COLUMN A_TIMESHEET.D30`; `D31 TYPE OF COLUMN A_TIMESHEET.D31`
- Reads: A_TIMESHEET
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_A_TIMESHEET_LISTS_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_TIMESHEET_LISTS.ID`; `YR TYPE OF COLUMN A_TIMESHEET_LISTS.YR`; `MT TYPE OF COLUMN A_TIMESHEET_LISTS.MT`; `SNR TYPE OF COLUMN A_TIMESHEET_LISTS.SNR`; `DESCR TYPE OF COLUMN A_TIMESHEET_LISTS.DESCR`; `IDSH TYPE OF COLUMN A_TIMESHEET_LISTS.IDSH`; `DEP TYPE OF COLUMN A_TIMESHEET_LISTS.DEP`
- Reads: A_TIMESHEET_LISTS
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_TIMESHEET_LISTS_R_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_TIMESHEET_LISTS_R.ID`; `IDS TYPE OF COLUMN A_TIMESHEET_LISTS_R.IDS`; `IDP TYPE OF COLUMN A_TIMESHEET_LISTS_R.IDP`; `IDAM TYPE OF COLUMN A_TIMESHEET_LISTS_R.IDAM`; `IDPL TYPE OF COLUMN A_TIMESHEET_LISTS_R.IDPL`; `SNR TYPE OF COLUMN A_TIMESHEET_LISTS_R.SNR`; `PLAN_TYPE TYPE OF COLUMN A_TIMESHEET_LISTS_R.PLAN_TYPE`; `NIGHT TYPE OF COLUMN A_TIMESHEET_LISTS_R.NIGHT`; `OVERTIME TYPE OF COLUMN A_TIMESHEET_LISTS_R.OVERTIME`
- Reads: A_TIMESHEET_LISTS, A_TIMESHEET_LISTS_R
- Used from C#: ClassesA/DataLoader.cs

#### SP_A_TIMESHEET_PER_01

- In: `PYR1 INTEGER`; `PMT1 INTEGER`; `PYR2 INTEGER`; `PMT2 INTEGER`
- Out: `ID TYPE OF COLUMN A_TIMESHEET.ID`; `IDP TYPE OF COLUMN A_TIMESHEET.IDP`; `IDL TYPE OF COLUMN A_TIMESHEET.IDL`; `SNR TYPE OF COLUMN A_TIMESHEET.SNR`; `PERID TYPE OF COLUMN A_TIMESHEET.PERID`; `AMID TYPE OF COLUMN A_TIMESHEET.AMID`; `YR TYPE OF COLUMN A_TIMESHEET.YR`; `MT TYPE OF COLUMN A_TIMESHEET.MT`; `KIND1 TYPE OF COLUMN A_TIMESHEET.KIND1`; `KIND2 TYPE OF COLUMN A_TIMESHEET.KIND2`; `V1 TYPE OF COLUMN A_TIMESHEET.V1`; `V2 TYPE OF COLUMN A_TIMESHEET.V2`; `V3 TYPE OF COLUMN A_TIMESHEET.V3`; `V4 TYPE OF COLUMN A_TIMESHEET.V4`; `V5 TYPE OF COLUMN A_TIMESHEET.V5`; `V6 TYPE OF COLUMN A_TIMESHEET.V6`; `V7 TYPE OF COLUMN A_TIMESHEET.V7`; `V8 TYPE OF COLUMN A_TIMESHEET.V8`; `V9 TYPE OF COLUMN A_TIMESHEET.V9`; `V10 TYPE OF COLUMN A_TIMESHEET.V10`; `V11 TYPE OF COLUMN A_TIMESHEET.V11`; `V12 TYPE OF COLUMN A_TIMESHEET.V12`; `V13 TYPE OF COLUMN A_TIMESHEET.V13`; `V14 TYPE OF COLUMN A_TIMESHEET.V14`; `V15 TYPE OF COLUMN A_TIMESHEET.V15`; `V16 TYPE OF COLUMN A_TIMESHEET.V16`; `V17 TYPE OF COLUMN A_TIMESHEET.V17`; `V18 TYPE OF COLUMN A_TIMESHEET.V18`; `V19 TYPE OF COLUMN A_TIMESHEET.V19`; `V20 TYPE OF COLUMN A_TIMESHEET.V20`; `V21 TYPE OF COLUMN A_TIMESHEET.V21`; `V22 TYPE OF COLUMN A_TIMESHEET.V22`; `V23 TYPE OF COLUMN A_TIMESHEET.V23`; `V24 TYPE OF COLUMN A_TIMESHEET.V24`; `V25 TYPE OF COLUMN A_TIMESHEET.V25`; `V26 TYPE OF COLUMN A_TIMESHEET.V26`; `V27 TYPE OF COLUMN A_TIMESHEET.V27`; `V28 TYPE OF COLUMN A_TIMESHEET.V28`; `V29 TYPE OF COLUMN A_TIMESHEET.V29`; `V30 TYPE OF COLUMN A_TIMESHEET.V30`; `V31 TYPE OF COLUMN A_TIMESHEET.V31`; `K1 TYPE OF COLUMN A_TIMESHEET.K1`; `D1 TYPE OF COLUMN A_TIMESHEET.D1`; `D2 TYPE OF COLUMN A_TIMESHEET.D2`; `D3 TYPE OF COLUMN A_TIMESHEET.D3`; `D4 TYPE OF COLUMN A_TIMESHEET.D4`; `D5 TYPE OF COLUMN A_TIMESHEET.D5`; `D6 TYPE OF COLUMN A_TIMESHEET.D6`; `D7 TYPE OF COLUMN A_TIMESHEET.D7`; `D8 TYPE OF COLUMN A_TIMESHEET.D8`; `D9 TYPE OF COLUMN A_TIMESHEET.D9`; `D10 TYPE OF COLUMN A_TIMESHEET.D10`; `D11 TYPE OF COLUMN A_TIMESHEET.D11`; `D12 TYPE OF COLUMN A_TIMESHEET.D12`; `D13 TYPE OF COLUMN A_TIMESHEET.D13`; `D14 TYPE OF COLUMN A_TIMESHEET.D14`; `D15 TYPE OF COLUMN A_TIMESHEET.D15`; `D16 TYPE OF COLUMN A_TIMESHEET.D16`; `D17 TYPE OF COLUMN A_TIMESHEET.D17`; `D18 TYPE OF COLUMN A_TIMESHEET.D18`; `D19 TYPE OF COLUMN A_TIMESHEET.D19`; `D20 TYPE OF COLUMN A_TIMESHEET.D20`; `D21 TYPE OF COLUMN A_TIMESHEET.D21`; `D22 TYPE OF COLUMN A_TIMESHEET.D22`; `D23 TYPE OF COLUMN A_TIMESHEET.D23`; `D24 TYPE OF COLUMN A_TIMESHEET.D24`; `D25 TYPE OF COLUMN A_TIMESHEET.D25`; `D26 TYPE OF COLUMN A_TIMESHEET.D26`; `D27 TYPE OF COLUMN A_TIMESHEET.D27`; `D28 TYPE OF COLUMN A_TIMESHEET.D28`; `D29 TYPE OF COLUMN A_TIMESHEET.D29`; `D30 TYPE OF COLUMN A_TIMESHEET.D30`; `D31 TYPE OF COLUMN A_TIMESHEET.D31`
- Reads: A_TIMESHEET
- Used from C#: ClassesA/DataLoader.cs
