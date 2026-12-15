# Database – Fixed assets (P_)

> Generated from `Klons2/DB/base/klons_00.sql` by `docs/tools/gen_dbdocs.py`; table and column descriptions are hand-written in `docs/tools/table_desc.py`. Regenerate after schema changes.

9 tables (0 report/scratch), 9 stored procedures.

## Relationships

```mermaid
erDiagram
    P_CATD ||--o{ P_CAT1 : "IDCD"
    P_CATT ||--o{ P_CAT1 : "IDCT"
    P_CAT1 ||--o{ P_ITEMS : "CAT1"
    P_CATD ||--o{ P_ITEMS : "CATD"
    P_CATT ||--o{ P_ITEMS : "CATT"
    P_DEPARTMENTS ||--o{ P_ITEMS : "DEPARTMENT"
    P_PLACES ||--o{ P_ITEMS : "PLACE"
    P_CAT1 ||--o{ P_ITEMS_EVENTS : "CAT1"
    P_CATD ||--o{ P_ITEMS_EVENTS : "CATD"
    P_CATT ||--o{ P_ITEMS_EVENTS : "CATT"
    P_DEPARTMENTS ||--o{ P_ITEMS_EVENTS : "DEPARTMENT"
    P_EVENTS ||--o{ P_ITEMS_EVENTS : ""EVENT""
    P_ITEMS ||--o{ P_ITEMS_EVENTS : "IDIT"
    P_PLACES ||--o{ P_ITEMS_EVENTS : "PLACE"
    P_CATT ||--o{ P_TAXDEPRECYEAR : "CATT"
```

## Tables

### P_CAT1

Accounting categories of assets.

- PK: `ID`
- 6 seed rows in the empty template DB
- FK `IDCD` → [P_CATD](#p_catd)
- FK `IDCT` → [P_CATT](#p_catt)
- Referenced by: [P_ITEMS](#p_items).CAT1, [P_ITEMS_EVENTS](#p_items_events).CAT1
- Triggers: `P_CAT1_BI` (before insert)
- Indices: `P_CAT1_CODE` unique (CODE)
- C# dataset table(s): `KlonsPDataSet.CAT1`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |
| KIND | INTEGER | NOT NULL | 0 |  |
| IDCD | INTEGER | NOT NULL |  |  |
| IDCT | INTEGER | NOT NULL |  |  |

### P_CATD

Depreciation categories (accounting) with rate.

- PK: `ID`
- 7 seed rows in the empty template DB
- Referenced by: [P_CAT1](#p_cat1).IDCD, [P_ITEMS](#p_items).CATD, [P_ITEMS_EVENTS](#p_items_events).CATD
- Triggers: `P_CATD_BI` (before insert)
- Indices: `P_CATD_CODE` unique (CODE)
- C# dataset table(s): `KlonsPDataSet.CATD`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |
| RATE | FLOAT | NOT NULL | 0 |  |

### P_CATT

Depreciation categories for tax purposes with rate and method.

- PK: `ID`
- 6 seed rows in the empty template DB
- Referenced by: [P_CAT1](#p_cat1).IDCT, [P_ITEMS](#p_items).CATT, [P_ITEMS_EVENTS](#p_items_events).CATT, [P_TAXDEPRECYEAR](#p_taxdeprecyear).CATT
- Triggers: `P_CATT_BI` (before insert)
- Indices: `P_CATT_CODE` unique (CODE)
- C# dataset table(s): `KlonsPDataSet.CATT`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |
| RATE | FLOAT | NOT NULL | 0 |  |
| KIND | INTEGER | NOT NULL | 0 |  |
| VALUE0 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |

### P_DEPARTMENTS

Structural units.

- PK: `ID`
- 2 seed rows in the empty template DB
- Referenced by: [P_ITEMS](#p_items).DEPARTMENT, [P_ITEMS_EVENTS](#p_items_events).DEPARTMENT
- Triggers: `P_DEPARTMENTS_BI` (before insert)
- Indices: `P_DEPARTMENTS_CODE` unique (CODE)
- C# dataset table(s): `KlonsPDataSet.DEPARTMENTS`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |

### P_EVENTS

Event type catalogue for assets.

- PK: `ID`
- 15 seed rows in the empty template DB
- Referenced by: [P_ITEMS_EVENTS](#p_items_events)."EVENT"
- Triggers: `P_EVENTS_BI` (before insert)
- Indices: `P_EVENTS_CODE` unique (CODE)
- C# dataset table(s): `KlonsPDataSet.EVENTS`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |
| SNR | INTEGER | NOT NULL | 0 |  |
| K1 | INTEGER | NOT NULL | 0 |  |

### P_ITEMS

Fixed assets register: current state (category, location, value, accumulated depreciation, value left).

- PK: `ID`
- FK `CAT1` → [P_CAT1](#p_cat1)
- FK `CATD` → [P_CATD](#p_catd)
- FK `CATT` → [P_CATT](#p_catt)
- FK `DEPARTMENT` → [P_DEPARTMENTS](#p_departments)
- FK `PLACE` → [P_PLACES](#p_places)
- Referenced by: [P_ITEMS_EVENTS](#p_items_events).IDIT
- Triggers: `P_ITEMS_BI` (before insert)
- C# dataset table(s): `KlonsPDataSet.ITEMS`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| REG_NR | VARCHAR(20) | NOT NULL |  |  |
| NAME | VARCHAR(150) |  |  |  |
| DATE1 | DATE |  |  |  |
| DATE2 | DATE |  |  |  |
| CAT1 | INTEGER | NOT NULL |  |  |
| CATD | INTEGER | NOT NULL |  |  |
| CATT | INTEGER | NOT NULL |  |  |
| PLACE | INTEGER | NOT NULL |  |  |
| DEPARTMENT | INTEGER | NOT NULL |  |  |
| VALUE0 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| DEPREC | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_LEFT | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| OPT | INTEGER | NOT NULL | 0 |  |
| STATE | INTEGER | NOT NULL | 1 |  |
| ZDT | TIMESTAMP |  |  |  |
| ZU | VARCHAR(15) |  |  |  |

### P_ITEMS_EVENTS

Asset events (acquisition, revaluation, capital expenditure, move, suspension, disposal) with accounting and tax value snapshots.

- PK: `ID`
- FK `CAT1` → [P_CAT1](#p_cat1)
- FK `CATD` → [P_CATD](#p_catd)
- FK `CATT` → [P_CATT](#p_catt)
- FK `DEPARTMENT` → [P_DEPARTMENTS](#p_departments)
- FK `"EVENT"` → [P_EVENTS](#p_events)
- FK `IDIT` → [P_ITEMS](#p_items)
- FK `PLACE` → [P_PLACES](#p_places)
- Triggers: `P_ITEMS_EVENTS_BI` (before insert)
- C# dataset table(s): `KlonsPDataSet.ITEMS_EVENTS`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDIT | INTEGER | NOT NULL |  |  |
| SNR | INTEGER | NOT NULL | -1 |  |
| DT | DATE | NOT NULL |  |  |
| DTREG | DATE | NOT NULL |  |  |
| DESCR | VARCHAR(200) |  |  |  |
| DOCNR | VARCHAR(50) |  |  |  |
| CAT1 | INTEGER | NOT NULL |  |  |
| CATD | INTEGER | NOT NULL |  |  |
| CATT | INTEGER | NOT NULL |  |  |
| PLACE | INTEGER | NOT NULL |  |  |
| DEPARTMENT | INTEGER | NOT NULL |  |  |
| VALUE_0 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| DEPREC_0 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_LEFT | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_C | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| DEPREC_C | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| SELL_VALUE | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| RATE_D | FLOAT | NOT NULL | 0 |  |
| RATE_D_MT | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| MT_TOTAL | INTEGER | NOT NULL | 0 |  |
| MT_USED | INTEGER | NOT NULL | 0 |  |
| TAX_VAL | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| TAX_VAL_LEFT | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| TAX_VAL_C | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| TAX_RATE | FLOAT | NOT NULL | 0 |  |
| TAX_EACH | INTEGER | NOT NULL | 1 |  |
| CHCOLSET | INTEGER | NOT NULL | 0 |  |
| ZDT | TIMESTAMP |  |  |  |
| ZU | VARCHAR(15) |  |  |  |

### P_PLACES

Asset locations.

- PK: `ID`
- 2 seed rows in the empty template DB
- Referenced by: [P_ITEMS](#p_items).PLACE, [P_ITEMS_EVENTS](#p_items_events).PLACE
- Triggers: `P_PLACES_BI` (before insert)
- C# dataset table(s): `KlonsPDataSet.PLACES`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL |  |  |
| DESCR | VARCHAR(150) |  |  |  |
| ADDR | VARCHAR(500) |  |  |  |

### P_TAXDEPRECYEAR

Yearly tax depreciation calculation per tax category (pool method).

- PK: `ID`
- FK `CATT` → [P_CATT](#p_catt)
- Triggers: `P_TAXDEPRECYEAR_BI` (before insert)
- Indices: `P_TAXDEPRECYEAR_CATT` (CATT), `P_TAXDEPRECYEAR_CATT_YR` unique (YR, CATT), `P_TAXDEPRECYEAR_YR` (YR)
- C# dataset table(s): `KlonsPDataSet.TAXDEPRECYEAR`
- Written by procedures (1): `SP_X_CLEAR_P`
- Read by procedures (1): `SP_X_GENIDS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| YR | INTEGER | NOT NULL | 0 |  |
| CATT | INTEGER | NOT NULL | 0 |  |
| RATE | FLOAT | NOT NULL | 0 |  |
| KIND | INTEGER | NOT NULL | 0 |  |
| VALUE0 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE1 | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUEC | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| DEPREC | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_NEW | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_ADD | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_REM | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_EXCL | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUE_COR | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |
| VALUED | DM_MONEY (DECIMAL(15,2)) | NOT NULL | 0 |  |

## Stored procedures

#### SP_P_GEN_CAT1_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_CATD_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_CATT_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_DEPARTMENTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_EVENTS_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_P_GEN_ITEMS_EVENTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_ITEMS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_PLACES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs

#### SP_P_GEN_TAXDEPRECYEAR_ID

- Out: `ID INTEGER`
- Used from C#: ClassesP/DataTasks.cs
