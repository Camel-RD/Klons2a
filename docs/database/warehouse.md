# Database – Warehouse / stock (M_)

> Generated from `Klons2/DB/base/klons_00.sql` by `docs/tools/gen_dbdocs.py`; table and column descriptions are hand-written in `docs/tools/table_desc.py`. Regenerate after schema changes.

34 tables (0 report/scratch), 99 stored procedures.

## Relationships

```mermaid
erDiagram
    M_ACCOUNTTYPE ||--o{ M_ACCOUNTS : "TP"
    M_COUNTRIES ||--o{ M_ADDRESSSES : "IDCOUNTRY"
    M_STORES ||--o{ M_ADDRESSSES : "IDSTORE"
    M_BANKS ||--o{ M_BANKACCOUNTS : "IDBANK"
    M_STORES ||--o{ M_BANKACCOUNTS : "IDSTORE"
    M_STORES ||--o{ M_CONTACTS : "IDSTORE"
    M_DISC_LISTS ||--o{ M_DISC_LISTS_P : "IDL"
    M_STORES ||--o{ M_DISC_LISTS_P : "IDSTORE"
    M_STORES_CAT ||--o{ M_DISC_LISTS_P : "IDSTORESCAT"
    M_ITEMS ||--o{ M_DISC_LISTS_R : "IDITEM"
    M_ITEMS_CAT ||--o{ M_DISC_LISTS_R : "IDITEMSCAT"
    M_DISC_LISTS ||--o{ M_DISC_LISTS_R : "IDL"
    M_ADDRESSSES ||--o{ M_DOCS : "IDADDRESSIN"
    M_ADDRESSSES ||--o{ M_DOCS : "IDADDRESSOUT"
    M_STORES ||--o{ M_DOCS : "IDCARRIER"
    M_CONTACTS ||--o{ M_DOCS : "IDDRIVER"
    M_PAYMENTTYPE ||--o{ M_DOCS : "IDPAYMENTTYPE"
    M_STORES ||--o{ M_DOCS : "IDSTOREIN"
    M_STORES ||--o{ M_DOCS : "IDSTOREOUT"
    M_TRANSACTIONTYPE ||--o{ M_DOCS : "IDTRANSACTIONTYPE"
    M_VEHICLES ||--o{ M_DOCS : "IDVEHICLE"
    M_DOCTYPES ||--o{ M_DOCS : "TP"
    M_STORES ||--o{ M_INV_DOCS : "IDSTORE"
    M_INV_DOCS ||--o{ M_INV_ROWS : "IDDOC"
    M_ITEMS ||--o{ M_INV_ROWS : "IDITEM"
    M_UNITS ||--o{ M_INV_ROWS : "IDUNITS"
    M_ITEMS_CAT ||--o{ M_ITEMS : "CAT"
    M_PVNRATES ||--o{ M_ITEMS : "PVNRATE"
    M_STORES ||--o{ M_ITEMS : "STORE1"
    M_UNITS ||--o{ M_ITEMS : "UNITS"
    M_ITEMS ||--o{ M_ITEMS_PER_STORE : "IDITEM"
    M_STORES ||--o{ M_ITEMS_PER_STORE : "IDSTORE"
    M_ITEMS ||--o{ M_ITEMS_TEXTS : "IDITEM"
    M_ROWS ||--o{ M_LINKS : "ID1"
    M_ROWS ||--o{ M_LINKS : "ID2"
    M_PRICE_LISTS ||--o{ M_PRICE_LISTS_P : "IDL"
    M_STORES ||--o{ M_PRICE_LISTS_P : "IDSTORE"
    M_STORES_CAT ||--o{ M_PRICE_LISTS_P : "IDSTORESCAT"
    M_ITEMS ||--o{ M_PRICE_LISTS_R : "IDITEM"
    M_PRICE_LISTS ||--o{ M_PRICE_LISTS_R : "IDL"
    M_PVNRATES ||--o{ M_PVNRATES2 : "IDRATE"
    M_PVNTYPE ||--o{ M_PVNRATES2 : "IDTP"
    M_DOCS ||--o{ M_ROWS : "IDDOC"
    M_ITEMS ||--o{ M_ROWS : "IDITEM"
    M_ITEMS_TEXTS ||--o{ M_ROWS : "IDITEMTEXT"
    M_PVNRATES ||--o{ M_ROWS : "IDPVNRATE"
    M_UNITS ||--o{ M_ROWS : "UNITS"
    M_STORES_CAT ||--o{ M_STORES : "IDCAT"
    M_COUNTRIES ||--o{ M_STORES : "IDCOUNTRY"
    M_PVNTYPE ||--o{ M_STORES : "PVNTP"
    M_STORETYPE ||--o{ M_STORES : "TP"
    M_STORES ||--o{ M_VEHICLES : "IDSTORE"
```

## Tables

### M_ACCOUNTS

Account list for warehouse postings.

- PK: `ID`
- 12 seed rows in the empty template DB
- FK `TP` → [M_ACCOUNTTYPE](#m_accounttype)
- C# dataset table(s): `KlonsMDataSet.M_ACCOUNTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | DMAC1 (VARCHAR(8)) | NOT NULL |  |  |
| NAME | VARCHAR(100) |  |  |  |
| TP | INTEGER |  |  |  |

### M_ACCOUNTTYPE

Account types.

- PK: `ID`
- 6 seed rows in the empty template DB
- Referenced by: [M_ACCOUNTS](#m_accounts).TP
- C# dataset table(s): `KlonsMDataSet.M_ACCOUNTTYPE`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(20) |  |  |  |

### M_ADDRESSSES

Addresses of stores/partners.

- PK: `ID`
- FK `IDCOUNTRY` → [M_COUNTRIES](#m_countries)
- FK `IDSTORE` → [M_STORES](#m_stores)
- Referenced by: [M_DOCS](#m_docs).IDADDRESSIN, [M_DOCS](#m_docs).IDADDRESSOUT
- Triggers: `M_ADDRESSSES_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_ADDRESSSES`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDSTORE | INTEGER |  |  |  |
| IDCOUNTRY | INTEGER |  |  |  |
| NAME | VARCHAR(300) | NOT NULL |  |  |
| ADDRESS | VARCHAR(300) | NOT NULL |  |  |
| STREET | VARCHAR(50) |  |  |  |
| CITY | VARCHAR(50) |  |  |  |
| STATE | VARCHAR(50) |  |  |  |
| PARISH | VARCHAR(50) |  |  |  |
| POSTALCODE | VARCHAR(20) |  |  |  |
| COMMENTS | VARCHAR(250) |  |  |  |

### M_BANKACCOUNTS

Partner bank accounts.

- PK: `ID`
- FK `IDBANK` → [M_BANKS](#m_banks)
- FK `IDSTORE` → [M_STORES](#m_stores)
- Triggers: `M_BANKACCOUNTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_BANKACCOUNTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDBANK | INTEGER | NOT NULL |  |  |
| IDSTORE | INTEGER |  |  |  |
| ACCOUNT | VARCHAR(30) | NOT NULL | '?''' |  |

### M_BANKS

Banks.

- PK: `ID`
- 3 seed rows in the empty template DB
- Referenced by: [M_BANKACCOUNTS](#m_bankaccounts).IDBANK
- Triggers: `M_BANKS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_BANKS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(10) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |

### M_CONTACTS

Contact persons.

- PK: `ID`
- FK `IDSTORE` → [M_STORES](#m_stores)
- Referenced by: [M_DOCS](#m_docs).IDDRIVER
- Triggers: `M_CONTACTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_CONTACTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDSTORE | INTEGER |  |  |  |
| NAME | VARCHAR(50) | NOT NULL |  |  |
| DESCR | VARCHAR(200) |  |  |  |
| PHONE | VARCHAR(20) |  |  |  |
| EMAIL | VARCHAR(50) |  |  |  |

### M_COUNTRIES

Countries (ISO codes).

- PK: `ID`
- 249 seed rows in the empty template DB
- Referenced by: [M_ADDRESSSES](#m_addressses).IDCOUNTRY, [M_STORES](#m_stores).IDCOUNTRY
- Triggers: `M_COUNTRIES_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_COUNTRIES`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(50) | NOT NULL |  |  |
| CODE3 | VARCHAR(5) | NOT NULL |  |  |
| CODE2 | VARCHAR(5) | NOT NULL |  |  |

### M_DISC_LISTS

Discount lists.

- PK: `ID`
- Referenced by: [M_DISC_LISTS_P](#m_disc_lists_p).IDL, [M_DISC_LISTS_R](#m_disc_lists_r).IDL
- Triggers: `M_DISC_LISTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_DISC_LISTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(200) | NOT NULL | '?' |  |
| NAME | VARCHAR(300) | NOT NULL | '?' |  |

### M_DISC_LISTS_P

Which stores/partner categories a discount list applies to.

- PK: `ID`
- FK `IDL` → [M_DISC_LISTS](#m_disc_lists)
- FK `IDSTORE` → [M_STORES](#m_stores)
- FK `IDSTORESCAT` → [M_STORES_CAT](#m_stores_cat)
- Triggers: `M_DISC_LISTS_P_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_DISC_LISTS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDL | INTEGER | NOT NULL |  |  |
| IDSTORESCAT | INTEGER |  |  |  |
| IDSTORE | INTEGER |  |  |  |

### M_DISC_LISTS_R

Discount per item/category.

- PK: `ID`
- FK `IDITEM` → [M_ITEMS](#m_items)
- FK `IDITEMSCAT` → [M_ITEMS_CAT](#m_items_cat)
- FK `IDL` → [M_DISC_LISTS](#m_disc_lists)
- Triggers: `M_DISC_LISTS_R_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_DISC_LISTS_R`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDL | INTEGER | NOT NULL |  |  |
| IDITEMSCAT | INTEGER |  |  |  |
| IDITEM | INTEGER |  |  |  |
| DISCOUNT | FLOAT | NOT NULL | 0 |  |

### M_DOCS

Warehouse document header (receipt, sale, transfer, write-off…): stores in/out, VAT type, state, transport data, accounting flags.

- PK: `ID`
- FK `IDADDRESSIN` → [M_ADDRESSSES](#m_addressses)
- FK `IDADDRESSOUT` → [M_ADDRESSSES](#m_addressses)
- FK `IDCARRIER` → [M_STORES](#m_stores)
- FK `IDDRIVER` → [M_CONTACTS](#m_contacts)
- FK `IDPAYMENTTYPE` → [M_PAYMENTTYPE](#m_paymenttype)
- FK `IDSTOREIN` → [M_STORES](#m_stores)
- FK `IDSTOREOUT` → [M_STORES](#m_stores)
- FK `IDTRANSACTIONTYPE` → [M_TRANSACTIONTYPE](#m_transactiontype)
- FK `IDVEHICLE` → [M_VEHICLES](#m_vehicles)
- FK `TP` → [M_DOCTYPES](#m_doctypes)
- Referenced by: [M_ROWS](#m_rows).IDDOC
- Triggers: `M_DOCS_BI` (before insert)
- Indices: `M_DOCS_DT` (DT), `M_DOCS_IDSEQ` (IDSEQ), `M_DOCS_STATE` (STATE)
- C# dataset table(s): `KlonsMDataSet.M_DOCS`
- Written by procedures (13): `SP_M_CLEARDATA`, `SP_M_MAKELINKS_01B`, `SP_M_MAKELINKS_11`, `SP_M_MAKELINKS_13`, `SP_M_MAKELINKS_14B`, `SP_M_MAKELINKS_21B`, `SP_M_MAKELINKS_31B`, `SP_M_MAKELINKS_41`, `SP_M_MAKELINKS_51B`, `SP_M_MAKELINKS_61B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_REMOVELINKS_01`
- Read by procedures (43): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_FILTER_DOCS_01`, `SP_M_FILTER_DOCS_02`, `SP_M_ITEMMOVEMENT_01`, `SP_M_MAKELINKS_01A`, `SP_M_MAKELINKS_02A`, `SP_M_MAKELINKS_02B`, `SP_M_MAKELINKS_12`, `SP_M_MAKELINKS_14A`, `SP_M_MAKELINKS_21A`, `SP_M_MAKELINKS_22A`, `SP_M_MAKELINKS_22B`, `SP_M_MAKELINKS_23A`, `SP_M_MAKELINKS_23B`, `SP_M_MAKELINKS_31A`, `SP_M_MAKELINKS_32A`, `SP_M_MAKELINKS_32B`, `SP_M_MAKELINKS_33A`, `SP_M_MAKELINKS_33B`, `SP_M_MAKELINKS_51A`, `SP_M_MAKELINKS_52`, `SP_M_MAKELINKS_61A`, `SP_M_MAKELINKS_62`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DT | DATE | NOT NULL |  |  |
| SR | VARCHAR(10) |  |  |  |
| NR | VARCHAR(20) |  |  |  |
| TP | INTEGER | NOT NULL | 1 |  |
| PVNTYPE | INTEGER | NOT NULL | 1 |  |
| STATE | INTEGER | NOT NULL | 0 |  |
| IDSTOREIN | INTEGER | NOT NULL | 1 |  |
| IDSTOREOUT | INTEGER | NOT NULL | 1 |  |
| IDCREDDOC | INTEGER |  |  |  |
| CREDDOCDT | DATE |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IDSEQ | BIGINT | NOT NULL | -1 |  |
| ACCIN | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ACCOUT | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| CREDDOCSR | VARCHAR(10) |  |  |  |
| CREDDOCNR | VARCHAR(20) |  |  |  |
| IDCARRIER | INTEGER |  |  |  |
| IDADDRESSOUT | INTEGER |  |  |  |
| IDADDRESSIN | INTEGER |  |  |  |
| IDVEHICLE | INTEGER |  |  |  |
| IDTRANSACTIONTYPE | INTEGER | NOT NULL | 1 |  |
| IDPAYMENTTYPE | INTEGER |  |  |  |
| IDDRIVER | INTEGER |  |  |  |
| ACCOUNTINGTP | SMALLINT | NOT NULL | 0 |  |
| ACCTP1 | SMALLINT | NOT NULL | 1 |  |
| ACCTP2 | SMALLINT | NOT NULL | 1 |  |
| WEVATPAYER | SMALLINT | NOT NULL | 1 |  |
| DUEDATE | DATE |  |  |  |

### M_DOCTYPES

Warehouse document types and their operation type.

- PK: `ID`
- 19 seed rows in the empty template DB
- Referenced by: [M_DOCS](#m_docs).TP
- Triggers: `M_DOCTYPES_BI` (before insert)
- Indices: `IDX_M_DOCTYPES_OPTYPE` (OPTYPE)
- C# dataset table(s): `KlonsMDataSet.M_DOCTYPES`
- Read by procedures (8): `SP_M_MAKELINKS_01A`, `SP_M_MAKELINKS_02A`, `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_REP_ITEMLINKS_1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(50) |  |  |  |
| NAME | VARCHAR(200) |  |  |  |
| OPTYPE | INTEGER | NOT NULL | 0 |  |

### M_INV_DOCS

Inventory count documents.

- PK: `ID`
- FK `IDSTORE` → [M_STORES](#m_stores)
- Referenced by: [M_INV_ROWS](#m_inv_rows).IDDOC
- Triggers: `M_INV_DOCS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_INV_DOCS`
- Read by procedures (1): `SP_M_FILTER_INVDOCS_1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DT | DATE | NOT NULL |  |  |
| NR | VARCHAR(10) |  |  |  |
| IDSTORE | INTEGER | NOT NULL |  |  |
| STATE | INTEGER | NOT NULL | 0 |  |
| PERSONS | VARCHAR(200) |  |  |  |

### M_INV_ROWS

Inventory count rows (counted vs calculated, difference).

- PK: `ID`
- FK `IDDOC` → [M_INV_DOCS](#m_inv_docs)
- FK `IDITEM` → [M_ITEMS](#m_items)
- FK `IDUNITS` → [M_UNITS](#m_units)
- Triggers: `M_INV_ROWS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_INV_ROWS`
- Read by procedures (1): `SP_M_FILTER_INVROWS_1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDDOC | INTEGER | NOT NULL |  |  |
| IDITEM | INTEGER | NOT NULL |  |  |
| IDUNITS | INTEGER | NOT NULL | 0 |  |
| AM_COUNTED_1 | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |
| AM_COUNTED_2 | DAMOUNT (NUMERIC(12,4)) |  | 0 |  |
| AM_CALC | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |
| AM_DIFF | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |

### M_ITEMS

Items (articles): barcode, category, unit, VAT rate, prices, stock quantity, last dates.

- PK: `ID`
- 1 seed rows in the empty template DB
- FK `CAT` → [M_ITEMS_CAT](#m_items_cat)
- FK `PVNRATE` → [M_PVNRATES](#m_pvnrates)
- FK `STORE1` → [M_STORES](#m_stores)
- FK `UNITS` → [M_UNITS](#m_units)
- Referenced by: [M_DISC_LISTS_R](#m_disc_lists_r).IDITEM, [M_INV_ROWS](#m_inv_rows).IDITEM, [M_ITEMS_PER_STORE](#m_items_per_store).IDITEM, [M_ITEMS_TEXTS](#m_items_texts).IDITEM, [M_PRICE_LISTS_R](#m_price_lists_r).IDITEM, [M_ROWS](#m_rows).IDITEM
- Triggers: `M_ITEMS_BI` (before insert)
- Indices: `M_ITEMS_ISSERVICE` (ISSERVICE)
- C# dataset table(s): `KlonsMDataSet.M_ITEMS`
- Written by procedures (5): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_CLEARDATA`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2`, `SP_M_RECALCLASTDATES_1`
- Read by procedures (33): `SP_M_FILTER_ITEMS_01`, `SP_M_MAKELINKS_01B`, `SP_M_MAKELINKS_02A`, `SP_M_MAKELINKS_02B`, `SP_M_MAKELINKS_14A`, `SP_M_MAKELINKS_14B`, `SP_M_MAKELINKS_21B`, `SP_M_MAKELINKS_22A`, `SP_M_MAKELINKS_22B`, `SP_M_MAKELINKS_23A`, `SP_M_MAKELINKS_23B`, `SP_M_MAKELINKS_31B`, `SP_M_MAKELINKS_32B`, `SP_M_MAKELINKS_33B`, `SP_M_MAKELINKS_51B`, `SP_M_MAKELINKS_52`, `SP_M_MAKELINKS_61B`, `SP_M_MAKELINKS_62`, `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_REMOVELINKS_01`, `SP_M_REP_COSTACC_1` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| BARCODE | VARCHAR(30) | NOT NULL | '?''' |  |
| NAME | VARCHAR(300) | NOT NULL | '?''' |  |
| CAT | INTEGER | NOT NULL | 1 |  |
| UNITS | INTEGER | NOT NULL | 1 |  |
| STORE1 | INTEGER | NOT NULL | 1 |  |
| PVNRATE | INTEGER | NOT NULL | 2 |  |
| ISSERVICE | INTEGER | NOT NULL | 0 |  |
| ISPRODUCED | INTEGER | NOT NULL | 0 |  |
| SELLPRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| BUYPRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| PRODCOST | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| LASTBUYPRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| AMOUNTINSTORE | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |
| LASTSALEDATE | DATE |  |  |  |
| LASTBUYDATE | DATE |  |  |  |

### M_ITEMS_CAT

Item categories with costing method and income/expense accounts.

- PK: `ID`
- 11 seed rows in the empty template DB
- Referenced by: [M_DISC_LISTS_R](#m_disc_lists_r).IDITEMSCAT, [M_ITEMS](#m_items).CAT
- Triggers: `M_ITEMS_CAT_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_ITEMS_CAT`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(300) | NOT NULL | '?''' |  |
| CODE | VARCHAR(200) | NOT NULL |  |  |
| ISGROUP | INTEGER | NOT NULL | 0 |  |
| METHOD | INTEGER | NOT NULL | 0 |  |
| ISSERVICES | INTEGER | NOT NULL | 0 |  |
| ISPRODUCED | INTEGER | NOT NULL | 0 |  |
| ACC6 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ACC7 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |

### M_ITEMS_PER_STORE

Stock quantity per item per store.

- PK: `IDITEM, IDSTORE`
- FK `IDITEM` → [M_ITEMS](#m_items)
- FK `IDSTORE` → [M_STORES](#m_stores)
- C# dataset table(s): `KlonsMDataSet.M_ITEMS_PER_STORE`
- Written by procedures (4): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_CLEARDATA`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2`
- Read by procedures (6): `SP_M_CURRENTSTOCK_01`, `SP_M_CURRENTSTOCK_02`, `SP_M_FILTER_ITEMS_PER_STORE_01`, `SP_M_MAKELINKS_02A`, `SP_M_MAKELINKS_22A`, `SP_M_MAKELINKS_62`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDITEM | INTEGER | NOT NULL |  |  |
| IDSTORE | INTEGER | NOT NULL |  |  |
| AMOUNT | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |

### M_ITEMS_TEXTS

Alternative item texts for printing.

- PK: `ID`
- FK `IDITEM` → [M_ITEMS](#m_items)
- Referenced by: [M_ROWS](#m_rows).IDITEMTEXT
- Triggers: `M_ITEMS_TEXTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_ITEMS_TEXTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDITEM | INTEGER | NOT NULL | 1 |  |
| TEXT | VARCHAR(300) |  |  |  |

### M_LINKS

Stock movement links: which outgoing row consumed how much of which incoming row (cost tracing).

- PK: `ID1, ID2`
- FK `ID1` → [M_ROWS](#m_rows)
- FK `ID2` → [M_ROWS](#m_rows)
- Indices: `M_LINKS_IDITEM` (IDITEM)
- Written by procedures (16): `SP_M_CLEARDATA`, `SP_M_MAKELINKS_01A`, `SP_M_MAKELINKS_21A`, `SP_M_MAKELINKS_31A`, `SP_M_MAKELINKS_51A`, `SP_M_MAKELINKS_61A`, `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_REMOVELINKS_01`
- Read by procedures (12): `SP_M_MAKELINKS_02A`, `SP_M_MAKELINKS_22A`, `SP_M_MAKELINKS_23A`, `SP_M_MAKELINKS_32A`, `SP_M_MAKELINKS_33A`, `SP_M_MAKELINKS_52`, `SP_M_RECALCLASTDATES_1`, `SP_M_RECALC_ROWSISGONE_1`, `SP_M_RECALC_ROWSISGONE_2`, `SP_M_REP_ITEMLINKS_1`, `SP_M_REP_ITEMSAMOUNTS_4`, `SP_M_REP_ITEMSAMOUNTS_6`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID1 | INTEGER | NOT NULL |  |  |
| ID2 | INTEGER | NOT NULL |  |  |
| IDITEM | INTEGER | NOT NULL |  |  |
| AMOUNT | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |

### M_PAYMENTTYPE

Payment methods.

- PK: `ID`
- 3 seed rows in the empty template DB
- Referenced by: [M_DOCS](#m_docs).IDPAYMENTTYPE
- Triggers: `M_PAYMENTTYPE_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PAYMENTTYPE`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(200) |  |  |  |

### M_PRICE_LISTS

Price lists.

- PK: `ID`
- Referenced by: [M_PRICE_LISTS_P](#m_price_lists_p).IDL, [M_PRICE_LISTS_R](#m_price_lists_r).IDL
- Triggers: `M_PRICE_LISTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PRICE_LISTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(200) | NOT NULL | '?' |  |
| NAME | VARCHAR(300) | NOT NULL | '?' |  |

### M_PRICE_LISTS_P

Which stores/partner categories a price list applies to.

- PK: `ID`
- FK `IDL` → [M_PRICE_LISTS](#m_price_lists)
- FK `IDSTORE` → [M_STORES](#m_stores)
- FK `IDSTORESCAT` → [M_STORES_CAT](#m_stores_cat)
- Triggers: `M_PRICE_LISTS_P_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PRICE_LISTS_P`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDL | INTEGER | NOT NULL |  |  |
| IDSTORESCAT | INTEGER |  |  |  |
| IDSTORE | INTEGER |  |  |  |

### M_PRICE_LISTS_R

Price list item prices.

- PK: `ID`
- FK `IDITEM` → [M_ITEMS](#m_items)
- FK `IDL` → [M_PRICE_LISTS](#m_price_lists)
- Triggers: `M_PRICE_LISTS_R_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PRICE_LISTS_R`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDL | INTEGER | NOT NULL |  |  |
| IDITEM | INTEGER | NOT NULL |  |  |
| PRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |

### M_PVNRATES

VAT rates (incl. reverse-charge flag).

- PK: `ID`
- 8 seed rows in the empty template DB
- Referenced by: [M_ITEMS](#m_items).PVNRATE, [M_PVNRATES2](#m_pvnrates2).IDRATE, [M_ROWS](#m_rows).IDPVNRATE
- Triggers: `M_PVNRATES_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PVNRATES`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(10) | NOT NULL | '?''' |  |
| NAME | VARCHAR(300) |  |  |  |
| RATE | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| ISREVERSE | INTEGER | NOT NULL | 0 |  |

### M_PVNRATES2

Mapping of VAT rate × partner VAT type × transaction type to finance VAT codes for automatic postings.

- PK: `ID`
- 141 seed rows in the empty template DB
- FK `IDRATE` → [M_PVNRATES](#m_pvnrates)
- FK `IDTP` → [M_PVNTYPE](#m_pvntype)
- Triggers: `M_PVNRATES2_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PVNRATES2`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDRATE | INTEGER | NOT NULL | 1 |  |
| IDTP | INTEGER | NOT NULL | 0 |  |
| IDTRTP | INTEGER | NOT NULL | 0 |  |
| INCURMT | INTEGER | NOT NULL | 0 |  |
| CHANGESIGN | INTEGER | NOT NULL | 0 |  |
| BASE_DEB_FIN | INTEGER | NOT NULL |  |  |
| BASE_DEB_PVN | VARCHAR(10) |  |  |  |
| BASE_CRED_FIN | INTEGER | NOT NULL |  |  |
| BASE_CRED_PVN | VARCHAR(10) |  |  |  |
| PVN_DEB_FIN | INTEGER | NOT NULL |  |  |
| PVN_DEB_PVN | VARCHAR(10) |  |  |  |
| PVN_CRED_FIN | INTEGER | NOT NULL |  |  |
| PVN_CRED_PVN | VARCHAR(10) |  |  |  |
| IDPVNTEXT | INTEGER |  |  |  |

### M_PVNTEXTS

VAT legal texts printed on invoices.

- PK: `ID`
- 11 seed rows in the empty template DB
- Triggers: `M_PVNTEXTS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_PVNTEXTS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(10) | NOT NULL | '?''' |  |
| TAG1 | VARCHAR(300) |  |  |  |
| TAG2 | VARCHAR(300) |  |  |  |

### M_PVNTYPE

Partner VAT types (domestic payer, non-payer, EU, third country…).

- PK: `ID`
- 7 seed rows in the empty template DB
- Referenced by: [M_PVNRATES2](#m_pvnrates2).IDTP, [M_STORES](#m_stores).PVNTP
- C# dataset table(s): `KlonsMDataSet.M_PVNTYPE`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(15) |  |  |  |
| NAME | VARCHAR(200) |  |  |  |

### M_ROWS

Warehouse document rows: item, quantity, prices (sale, purchase, old), discount, VAT rate, accounts.

- PK: `ID`
- FK `IDDOC` → [M_DOCS](#m_docs)
- FK `IDITEM` → [M_ITEMS](#m_items)
- FK `IDITEMTEXT` → [M_ITEMS_TEXTS](#m_items_texts)
- FK `IDPVNRATE` → [M_PVNRATES](#m_pvnrates)
- FK `UNITS` → [M_UNITS](#m_units)
- Referenced by: [M_LINKS](#m_links).ID1, [M_LINKS](#m_links).ID2
- Triggers: `M_ROWS_BI` (before insert)
- Indices: `IDX_M_ROWS_IDSEQ` (IDSEQ), `M_ROWS_ISGONE` (ISGONE)
- C# dataset table(s): `KlonsMDataSet.M_ROWS`
- Written by procedures (27): `SP_M_CLEARDATA`, `SP_M_MAKELINKS_01A`, `SP_M_MAKELINKS_01B`, `SP_M_MAKELINKS_11`, `SP_M_MAKELINKS_13`, `SP_M_MAKELINKS_14B`, `SP_M_MAKELINKS_21A`, `SP_M_MAKELINKS_21B`, `SP_M_MAKELINKS_31A`, `SP_M_MAKELINKS_31B`, `SP_M_MAKELINKS_41`, `SP_M_MAKELINKS_51A`, `SP_M_MAKELINKS_51B`, `SP_M_MAKELINKS_61A`, `SP_M_MAKELINKS_61B`, `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_1` …
- Read by procedures (33): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_FILTER_ITEMS_01`, `SP_M_FILTER_ITEMS_PER_STORE_01`, `SP_M_FILTER_ROWS_01`, `SP_M_GETCOUNTSFOREVENTS`, `SP_M_ITEMMOVEMENT_01`, `SP_M_MAKELINKS_02A`, `SP_M_MAKELINKS_02B`, `SP_M_MAKELINKS_12`, `SP_M_MAKELINKS_14A`, `SP_M_MAKELINKS_22A`, `SP_M_MAKELINKS_22B`, `SP_M_MAKELINKS_23A`, `SP_M_MAKELINKS_23B`, `SP_M_MAKELINKS_32A`, `SP_M_MAKELINKS_32B`, `SP_M_MAKELINKS_33A`, `SP_M_MAKELINKS_33B`, `SP_M_MAKELINKS_52`, `SP_M_MAKELINKS_62`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2`, `SP_M_RECALCLASTDATES_1`, `SP_M_REP_COSTACC_1`, `SP_M_REP_COSTACC_2` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDDOC | INTEGER | NOT NULL |  |  |
| IDITEM | INTEGER | NOT NULL | 1 |  |
| IDPVNRATE | INTEGER | NOT NULL |  |  |
| UNITS | INTEGER | NOT NULL | 1 |  |
| IDCREDROW | INTEGER |  |  |  |
| AMOUNT | DAMOUNT (NUMERIC(12,4)) | NOT NULL | 0 |  |
| DISCOUNT | FLOAT | NOT NULL | 0 |  |
| PRICE0 | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| PRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| BUYPRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| OLDPRICE | DPRICEX (NUMERIC(15,6)) | NOT NULL | 0 |  |
| TOLDPRICE | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| TPRICE | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| TBUYPRICE | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| IDSEQ | BIGINT | NOT NULL | -1 |  |
| ACC6 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ACC7 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ISGONE | INTEGER | NOT NULL | 0 |  |
| IDITEMTEXT | INTEGER |  |  |  |

### M_STORES

Stores *and* partners (warehouses, customers, suppliers) with accounts and VAT type.

- PK: `ID`
- 2 seed rows in the empty template DB
- FK `IDCAT` → [M_STORES_CAT](#m_stores_cat)
- FK `IDCOUNTRY` → [M_COUNTRIES](#m_countries)
- FK `PVNTP` → [M_PVNTYPE](#m_pvntype)
- FK `TP` → [M_STORETYPE](#m_storetype)
- Referenced by: [M_ADDRESSSES](#m_addressses).IDSTORE, [M_BANKACCOUNTS](#m_bankaccounts).IDSTORE, [M_CONTACTS](#m_contacts).IDSTORE, [M_DISC_LISTS_P](#m_disc_lists_p).IDSTORE, [M_DOCS](#m_docs).IDCARRIER, [M_DOCS](#m_docs).IDSTOREIN, [M_DOCS](#m_docs).IDSTOREOUT, [M_INV_DOCS](#m_inv_docs).IDSTORE, [M_ITEMS](#m_items).STORE1, [M_ITEMS_PER_STORE](#m_items_per_store).IDSTORE, [M_PRICE_LISTS_P](#m_price_lists_p).IDSTORE, [M_VEHICLES](#m_vehicles).IDSTORE
- Triggers: `M_STORES_BI` (before insert)
- Indices: `M_STORES_CODE` unique (CODE)
- C# dataset table(s): `KlonsMDataSet.M_STORES`
- Read by procedures (12): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_ITEMMOVEMENT_01`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2`, `SP_M_REP_COSTACC_1`, `SP_M_REP_COSTACC_2`, `SP_M_REP_ITEMSAMOUNTS_1`, `SP_M_REP_ITEMSAMOUNTS_2`, `SP_M_REP_ITEMSAMOUNTS_3`, `SP_M_REP_ITEMSAMOUNTS_4`, `SP_M_REP_ITEMSAMOUNTS_5`, `SP_M_REP_ITEMSAMOUNTS_6`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| TP | INTEGER | NOT NULL | 1 |  |
| IDCAT | INTEGER | NOT NULL | 1 |  |
| PVNTP | INTEGER | NOT NULL | 1 |  |
| CODE | VARCHAR(20) |  |  |  |
| NAME | VARCHAR(200) |  |  |  |
| REGNR | VARCHAR(20) |  |  |  |
| PVNREGNR | VARCHAR(20) |  |  |  |
| ADDR | VARCHAR(500) |  |  |  |
| ACC21 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ACC23 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| ACC53 | DMAC1 (VARCHAR(8)) | NOT NULL | '.?' |  |
| IDCOUNTRY | INTEGER |  |  |  |
| STREET | VARCHAR(50) |  |  |  |
| CITY | VARCHAR(50) |  |  |  |
| STATE | VARCHAR(50) |  |  |  |
| PARISH | VARCHAR(50) |  |  |  |
| POSTALCODE | VARCHAR(20) |  |  |  |
| EMAIL | VARCHAR(256) |  |  |  |

### M_STORES_CAT

Store/partner categories with default price and discount lists.

- PK: `ID`
- 5 seed rows in the empty template DB
- Referenced by: [M_DISC_LISTS_P](#m_disc_lists_p).IDSTORESCAT, [M_PRICE_LISTS_P](#m_price_lists_p).IDSTORESCAT, [M_STORES](#m_stores).IDCAT
- Triggers: `M_STORES_CAT_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_STORES_CAT`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(200) | NOT NULL | '?' |  |
| NAME | VARCHAR(300) | NOT NULL | '?' |  |
| ISGROUP | INTEGER | NOT NULL | 0 |  |
| IDPRICES | INTEGER |  |  |  |
| IDDISCOUNTS | INTEGER |  |  |  |

### M_STORETYPE

Store type (whether stock is tracked).

- PK: `ID`
- 9 seed rows in the empty template DB
- Referenced by: [M_STORES](#m_stores).TP
- Triggers: `M_STORETYPE_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_STORETYPE`
- Read by procedures (12): `SP_M_CALC_DOC_AMOUNTS`, `SP_M_ITEMMOVEMENT_01`, `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCAMOUNTS_2`, `SP_M_REP_COSTACC_1`, `SP_M_REP_COSTACC_2`, `SP_M_REP_ITEMSAMOUNTS_1`, `SP_M_REP_ITEMSAMOUNTS_2`, `SP_M_REP_ITEMSAMOUNTS_3`, `SP_M_REP_ITEMSAMOUNTS_4`, `SP_M_REP_ITEMSAMOUNTS_5`, `SP_M_REP_ITEMSAMOUNTS_6`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(200) |  |  |  |
| TRACKSTOCK | INTEGER | NOT NULL | 1 |  |

### M_TRANSACTIONTYPE

Transaction types.

- PK: `ID`
- 6 seed rows in the empty template DB
- Referenced by: [M_DOCS](#m_docs).IDTRANSACTIONTYPE
- Triggers: `M_TRANSACTIONTYPE_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_TRANSACTIONTYPE`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(200) |  |  |  |

### M_UNITS

Units of measure.

- PK: `ID`
- 14 seed rows in the empty template DB
- Referenced by: [M_INV_ROWS](#m_inv_rows).IDUNITS, [M_ITEMS](#m_items).UNITS, [M_ROWS](#m_rows).UNITS
- Triggers: `M_UNITS_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_UNITS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| CODE | VARCHAR(20) | NOT NULL | '?' |  |
| NAME | VARCHAR(100) |  |  |  |
| CODE2 | VARCHAR(5) |  |  |  |

### M_VEHICLES

Vehicles (for waybills).

- PK: `ID`
- FK `IDSTORE` → [M_STORES](#m_stores)
- Referenced by: [M_DOCS](#m_docs).IDVEHICLE
- Triggers: `M_VEHICLES_BI` (before insert)
- C# dataset table(s): `KlonsMDataSet.M_VEHICLES`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDSTORE | INTEGER |  |  |  |
| NAME | VARCHAR(20) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |

## Stored procedures

#### SP_M_CALC_DOC_AMOUNTS

- In: `PIDDOC INTEGER`; `PISREVERSED INTEGER`
- Writes: M_ITEMS, M_ITEMS_PER_STORE
- Reads: M_DOCS, M_ROWS, M_STORES, M_STORETYPE
- Called by: `SP_M_MAKELINKS_01B`, `SP_M_MAKELINKS_11`, `SP_M_MAKELINKS_13`, `SP_M_MAKELINKS_14B`, `SP_M_MAKELINKS_21B`, `SP_M_MAKELINKS_31B`, `SP_M_MAKELINKS_41`, `SP_M_MAKELINKS_51B`, `SP_M_MAKELINKS_61B`, `SP_M_REMOVELINKS_01`

#### SP_M_CLEARDATA

- Writes: M_DOCS, M_ITEMS, M_ITEMS_PER_STORE, M_LINKS, M_ROWS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_M_CURRENTSTOCK*

#### SP_M_CURRENTSTOCK_01

- In: `PIDITEM INTEGER`
- Out: `IDITEM INTEGER`; `IDSTORE INTEGER`; `AMOUNT DAMOUNT`
- Reads: M_ITEMS_PER_STORE
- Used from C#: FormsM/FormM_ItemCurrentStock.cs

#### SP_M_CURRENTSTOCK_02

- In: `PIDSTORE INTEGER`
- Out: `IDITEM INTEGER`; `IDSTORE INTEGER`; `AMOUNT DAMOUNT`
- Reads: M_ITEMS_PER_STORE
- Used from C#: FormsM/FormM_StoreCurrentStock.cs

#### SP_M_DEL_FINDOC

- In: `PIDDOCM INTEGER`
- Writes: F_OPS, F_OPSD
- Called by: `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`, `SP_M_REMOVELINKS_01`
- Used from C#: ClassesM/DataTasks.cs, FormsM/FormM_Doc.cs, FormsM/FormM_DocFin.cs

### SP_M_FILTER_DOCS*

#### SP_M_FILTER_DOCS_01

- In: `PDT1 DATE`; `PDT2 DATE`; `PTP INTEGER`; `PSTATE INTEGER`; `PIDSTOREOUT INTEGER`; `PIDSTOREIN INTEGER`; `PIDSTOREOUTORIN INTEGER`
- Out: `ID TYPE OF COLUMN M_DOCS.ID`; `DT TYPE OF COLUMN M_DOCS.DT`; `SR TYPE OF COLUMN M_DOCS.SR`; `NR TYPE OF COLUMN M_DOCS.NR`; `TP TYPE OF COLUMN M_DOCS.TP`; `PVNTYPE TYPE OF COLUMN M_DOCS.PVNTYPE`; `STATE TYPE OF COLUMN M_DOCS.STATE`; `IDSTOREIN TYPE OF COLUMN M_DOCS.IDSTOREIN`; `IDSTOREOUT TYPE OF COLUMN M_DOCS.IDSTOREOUT`; `IDCREDDOC TYPE OF COLUMN M_DOCS.IDCREDDOC`; `CREDDOCDT TYPE OF COLUMN M_DOCS.CREDDOCDT`; `SUMM TYPE OF COLUMN M_DOCS.SUMM`; `IDSEQ TYPE OF COLUMN M_DOCS.IDSEQ`; `ACCIN TYPE OF COLUMN M_DOCS.ACCIN`; `ACCOUT TYPE OF COLUMN M_DOCS.ACCOUT`; `CREDDOCSR TYPE OF COLUMN M_DOCS.CREDDOCSR`; `CREDDOCNR TYPE OF COLUMN M_DOCS.CREDDOCNR`; `IDCARRIER TYPE OF COLUMN M_DOCS.IDCARRIER`; `IDADDRESSOUT TYPE OF COLUMN M_DOCS.IDADDRESSOUT`; `IDADDRESSIN TYPE OF COLUMN M_DOCS.IDADDRESSIN`; `IDVEHICLE TYPE OF COLUMN M_DOCS.IDVEHICLE`; `IDTRANSACTIONTYPE TYPE OF COLUMN M_DOCS.IDTRANSACTIONTYPE`; `IDPAYMENTTYPE TYPE OF COLUMN M_DOCS.IDPAYMENTTYPE`; `IDDRIVER TYPE OF COLUMN M_DOCS.IDDRIVER`; `ACCOUNTINGTP TYPE OF COLUMN M_DOCS.ACCOUNTINGTP`; `ACCTP1 TYPE OF COLUMN M_DOCS.ACCTP1`; `ACCTP2 TYPE OF COLUMN M_DOCS.ACCTP2`; `WEVATPAYER TYPE OF COLUMN M_DOCS.WEVATPAYER`; `DUEDATE TYPE OF COLUMN M_DOCS.DUEDATE`
- Reads: M_DOCS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_DOCS_02

- In: `PIDDOC INTEGER`
- Out: `ID TYPE OF COLUMN M_DOCS.ID`; `DT TYPE OF COLUMN M_DOCS.DT`; `SR TYPE OF COLUMN M_DOCS.SR`; `NR TYPE OF COLUMN M_DOCS.NR`; `TP TYPE OF COLUMN M_DOCS.TP`; `PVNTYPE TYPE OF COLUMN M_DOCS.PVNTYPE`; `STATE TYPE OF COLUMN M_DOCS.STATE`; `IDSTOREIN TYPE OF COLUMN M_DOCS.IDSTOREIN`; `IDSTOREOUT TYPE OF COLUMN M_DOCS.IDSTOREOUT`; `IDCREDDOC TYPE OF COLUMN M_DOCS.IDCREDDOC`; `CREDDOCDT TYPE OF COLUMN M_DOCS.CREDDOCDT`; `SUMM TYPE OF COLUMN M_DOCS.SUMM`; `IDSEQ TYPE OF COLUMN M_DOCS.IDSEQ`; `ACCIN TYPE OF COLUMN M_DOCS.ACCIN`; `ACCOUT TYPE OF COLUMN M_DOCS.ACCOUT`; `CREDDOCSR TYPE OF COLUMN M_DOCS.CREDDOCSR`; `CREDDOCNR TYPE OF COLUMN M_DOCS.CREDDOCNR`; `IDCARRIER TYPE OF COLUMN M_DOCS.IDCARRIER`; `IDADDRESSOUT TYPE OF COLUMN M_DOCS.IDADDRESSOUT`; `IDADDRESSIN TYPE OF COLUMN M_DOCS.IDADDRESSIN`; `IDVEHICLE TYPE OF COLUMN M_DOCS.IDVEHICLE`; `IDTRANSACTIONTYPE TYPE OF COLUMN M_DOCS.IDTRANSACTIONTYPE`; `IDPAYMENTTYPE TYPE OF COLUMN M_DOCS.IDPAYMENTTYPE`; `IDDRIVER TYPE OF COLUMN M_DOCS.IDDRIVER`; `ACCOUNTINGTP TYPE OF COLUMN M_DOCS.ACCOUNTINGTP`; `ACCTP1 TYPE OF COLUMN M_DOCS.ACCTP1`; `ACCTP2 TYPE OF COLUMN M_DOCS.ACCTP2`; `WEVATPAYER TYPE OF COLUMN M_DOCS.WEVATPAYER`; `DUEDATE TYPE OF COLUMN M_DOCS.DUEDATE`
- Reads: M_DOCS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_INVDOCS_1

- In: `PDT1 DATE`; `PDT2 DATE`; `PSTATE INTEGER`; `PIDSTORE INTEGER`
- Out: `ID TYPE OF COLUMN M_INV_DOCS.ID`; `DT TYPE OF COLUMN M_INV_DOCS.DT`; `NR TYPE OF COLUMN M_INV_DOCS.NR`; `STATE TYPE OF COLUMN M_INV_DOCS.STATE`; `IDSTORE TYPE OF COLUMN M_INV_DOCS.IDSTORE`; `PERSONS TYPE OF COLUMN M_INV_DOCS.PERSONS`
- Reads: M_INV_DOCS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_INVROWS_1

- In: `PIDDOC INTEGER`
- Out: `ID TYPE OF COLUMN M_INV_ROWS.ID`; `IDDOC TYPE OF COLUMN M_INV_ROWS.IDDOC`; `IDITEM TYPE OF COLUMN M_INV_ROWS.IDITEM`; `IDUNITS TYPE OF COLUMN M_INV_ROWS.IDUNITS`; `AM_COUNTED_1 TYPE OF COLUMN M_INV_ROWS.AM_COUNTED_1`; `AM_COUNTED_2 TYPE OF COLUMN M_INV_ROWS.AM_COUNTED_2`; `AM_CALC TYPE OF COLUMN M_INV_ROWS.AM_CALC`; `AM_DIFF TYPE OF COLUMN M_INV_ROWS.AM_DIFF`
- Reads: M_INV_ROWS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_ITEMS_01

- In: `PIDDOC INTEGER`
- Out: `ID TYPE OF COLUMN M_ITEMS.ID`; `BARCODE TYPE OF COLUMN M_ITEMS.BARCODE`; `NAME TYPE OF COLUMN M_ITEMS.NAME`; `CAT TYPE OF COLUMN M_ITEMS.CAT`; `UNITS TYPE OF COLUMN M_ITEMS.UNITS`; `STORE1 TYPE OF COLUMN M_ITEMS.STORE1`; `PVNRATE TYPE OF COLUMN M_ITEMS.PVNRATE`; `ISSERVICE TYPE OF COLUMN M_ITEMS.ISSERVICE`; `ISPRODUCED TYPE OF COLUMN M_ITEMS.ISPRODUCED`; `SELLPRICE TYPE OF COLUMN M_ITEMS.SELLPRICE`; `BUYPRICE TYPE OF COLUMN M_ITEMS.BUYPRICE`; `PRODCOST TYPE OF COLUMN M_ITEMS.PRODCOST`; `LASTBUYPRICE TYPE OF COLUMN M_ITEMS.LASTBUYPRICE`; `AMOUNTINSTORE TYPE OF COLUMN M_ITEMS.AMOUNTINSTORE`; `LASTSALEDATE TYPE OF COLUMN M_ITEMS.LASTSALEDATE`; `LASTBUYDATE TYPE OF COLUMN M_ITEMS.LASTBUYDATE`
- Reads: M_ITEMS, M_ROWS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_ITEMS_PER_STORE_01

- In: `PIDDOC INTEGER`
- Out: `IDITEM TYPE OF COLUMN M_ITEMS_PER_STORE.IDITEM`; `IDSTORE TYPE OF COLUMN M_ITEMS_PER_STORE.IDSTORE`; `AMOUNT TYPE OF COLUMN M_ITEMS_PER_STORE.AMOUNT`
- Reads: M_ITEMS_PER_STORE, M_ROWS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_FILTER_ROWS_01

- In: `PIDDOC INTEGER`
- Out: `ID TYPE OF COLUMN M_ROWS.ID`; `IDDOC TYPE OF COLUMN M_ROWS.IDDOC`; `IDITEM TYPE OF COLUMN M_ROWS.IDITEM`; `IDITEMTEXT TYPE OF COLUMN M_ROWS.IDITEMTEXT`; `IDPVNRATE TYPE OF COLUMN M_ROWS.IDPVNRATE`; `UNITS TYPE OF COLUMN M_ROWS.UNITS`; `IDCREDROW TYPE OF COLUMN M_ROWS.IDCREDROW`; `AMOUNT TYPE OF COLUMN M_ROWS.AMOUNT`; `DISCOUNT TYPE OF COLUMN M_ROWS.DISCOUNT`; `PRICE0 TYPE OF COLUMN M_ROWS.PRICE0`; `PRICE TYPE OF COLUMN M_ROWS.PRICE`; `BUYPRICE TYPE OF COLUMN M_ROWS.BUYPRICE`; `OLDPRICE TYPE OF COLUMN M_ROWS.OLDPRICE`; `TOLDPRICE TYPE OF COLUMN M_ROWS.TOLDPRICE`; `TPRICE TYPE OF COLUMN M_ROWS.TPRICE`; `TBUYPRICE TYPE OF COLUMN M_ROWS.TBUYPRICE`; `IDSEQ TYPE OF COLUMN M_ROWS.IDSEQ`; `ACC6 TYPE OF COLUMN M_ROWS.ACC6`; `ACC7 TYPE OF COLUMN M_ROWS.ACC7`
- Reads: M_ROWS
- Used from C#: ClassesM/DataMLoader.cs

#### SP_M_GEN_ADDRESSSES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_AUX_ID

- Out: `ID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_GEN_BANKACCOUNTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_BANKS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_CONTACTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_COUNTRIES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DISC_LISTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DISC_LISTS_P_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DISC_LISTS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DOCSEQ

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DOCSEQ2

- In: `CT INTEGER`
- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DOCS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_DOCTYPES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_INV_DOCS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_INV_ROWS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_ITEMS_CAT_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_ITEMS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_ITEMS_TEXTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PAYMENTTYPE_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PRICE_LISTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PRICE_LISTS_P_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PRICE_LISTS_R_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PVNRATES2_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PVNRATES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_PVNTEXTS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_ROWS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_STORES_CAT_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_STORES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_STORETYPE_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_TRANSACTIONTYPE_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_UNITS_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GEN_VEHICLES_ID

- Out: `ID INTEGER`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_GETCOUNTSFOREVENTS

- In: `PTP INTEGER`; `PID INTEGER`
- Out: `RCOUNT INTEGER`
- Reads: M_ROWS
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_ITEMMOVEMENT_01

- In: `PIDITEM INTEGER`; `PDATE1 DATE`; `PDATE2 DATE`
- Out: `GTP INTEGER`; `DT DATE`; `SR TYPE OF COLUMN M_DOCS.SR`; `NR TYPE OF COLUMN M_DOCS.NR`; `TP TYPE OF COLUMN M_DOCS.TP`; `IDSTOREOUT INTEGER`; `IDSTOREIN INTEGER`; `AMOUNT DAMOUNT`
- Reads: M_DOCS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_ItemMovement.cs

### SP_M_MAKELINKS*

#### SP_M_MAKELINKS_01A

- In: `PIDROW INTEGER`; `PSTARTDATE DATE`
- Out: `RESULT VARCHAR(300`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS, M_DOCTYPES
- Called by: `SP_M_MAKELINKS_01B`

#### SP_M_MAKELINKS_01B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_MAKELINKS_01A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_02A

- In: `PIDROW INTEGER`
- Out: `BUYPRICE DPRICEX`; `TBUYPRICE DPRICEX`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_DOCTYPES, M_ITEMS, M_ITEMS_PER_STORE, M_LINKS, M_ROWS
- Called by: `SP_M_MAKELINKS_02B`

#### SP_M_MAKELINKS_02B

- In: `PIDDOC INTEGER`
- Out: `IDROW INTEGER`; `BUYPRICE DPRICEX`; `TBUYPRICE DPRICEX`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Calls: `SP_M_MAKELINKS_02A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_11

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Calls: `SP_M_CALC_DOC_AMOUNTS`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_12

- In: `PIDDOC INTEGER`
- Out: `IDITEM INTEGER`; `LASTBUYPRICE DPRICEX`
- Reads: M_DOCS, M_ROWS
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_13

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Calls: `SP_M_CALC_DOC_AMOUNTS`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_14A

- In: `PIDDOC INTEGER`
- Out: `IDITEM INTEGER`; `PRODCOST DPRICEX`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_14B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_MAKELINKS_21A

- In: `PIDROW INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_MAKELINKS_21B`

#### SP_M_MAKELINKS_21B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_MAKELINKS_21A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_22A

- In: `PIDROW INTEGER`
- Out: `BUYPRICE DPRICEX`; `TBUYPRICE MONEY`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_ITEMS_PER_STORE, M_LINKS, M_ROWS
- Called by: `SP_M_MAKELINKS_22B`

#### SP_M_MAKELINKS_22B

- In: `PIDDOC INTEGER`
- Out: `IDROW INTEGER`; `BUYPRICE DPRICEX`; `TBUYPRICE MONEY`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Calls: `SP_M_MAKELINKS_22A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_23A

- In: `PIDROW INTEGER`
- Out: `CREDDOCID INTEGER`; `CREDROWID INTEGER`; `IDITEM INTEGER`; `AMOUNT DAMOUNT`; `BUYPRICE DPRICEX`; `TBUYPRICE MONEY`
- Reads: M_DOCS, M_ITEMS, M_LINKS, M_ROWS
- Called by: `SP_M_MAKELINKS_23B`

#### SP_M_MAKELINKS_23B

- In: `PIDDOC INTEGER`
- Out: `IDROW INTEGER`; `CREDDOCID INTEGER`; `CREDROWID INTEGER`; `IDITEM INTEGER`; `AMOUNT DAMOUNT`; `BUYPRICE DPRICEX`; `TBUYPRICE MONEY`; `CREDDOCDT DATE`; `CREDDOCSR TYPE OF COLUMN M_DOCS.SR`; `CREDDOCNR TYPE OF COLUMN M_DOCS.NR`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Calls: `SP_M_MAKELINKS_23A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_31A

- In: `PIDROW INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_MAKELINKS_31B`

#### SP_M_MAKELINKS_31B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_MAKELINKS_31A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_32A

- In: `PIDROW INTEGER`
- Out: `CREDDOCID INTEGER`; `CREDROWID INTEGER`; `IDITEM INTEGER`; `AMOUNT DAMOUNT`; `PRICE DPRICEX`; `TPRICE MONEY`
- Reads: M_DOCS, M_LINKS, M_ROWS
- Called by: `SP_M_MAKELINKS_32B`

#### SP_M_MAKELINKS_32B

- In: `PIDDOC INTEGER`
- Out: `IDROW INTEGER`; `CREDDOCID INTEGER`; `CREDROWID INTEGER`; `IDITEM INTEGER`; `AMOUNT DAMOUNT`; `PRICE DPRICEX`; `TPRICE MONEY`; `CREDDOCDT DATE`; `CREDDOCSR TYPE OF COLUMN M_DOCS.SR`; `CREDDOCNR TYPE OF COLUMN M_DOCS.NR`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Calls: `SP_M_MAKELINKS_32A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_33A

- In: `PIDROW INTEGER`
- Out: `SELLPRICE DPRICEX`; `SELLTOTALPRICE DPRICEX`; `BUYPRICE DPRICEX`; `BUYTOTALPRICE DPRICEX`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_LINKS, M_ROWS
- Called by: `SP_M_MAKELINKS_33B`

#### SP_M_MAKELINKS_33B

- In: `PIDDOC INTEGER`
- Out: `IDROW INTEGER`; `SELLPRICE DPRICEX`; `SELLTOTALPRICE DPRICEX`; `BUYPRICE DPRICEX`; `BUYTOTALPRICE DPRICEX`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Calls: `SP_M_MAKELINKS_33A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_41

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Calls: `SP_M_CALC_DOC_AMOUNTS`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_51A

- In: `PIDROW INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_MAKELINKS_51B`

#### SP_M_MAKELINKS_51B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_MAKELINKS_51A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_52

- In: `PIDDOC INTEGER`
- Out: `RIDROW INTEGER`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_LINKS, M_ROWS
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_61A

- In: `PIDROW INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_MAKELINKS_61B`

#### SP_M_MAKELINKS_61B

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_MAKELINKS_61A`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_MAKELINKS_62

- In: `PIDDOC INTEGER`
- Out: `RIDROW INTEGER`; `RESULT VARCHAR(300`
- Reads: M_DOCS, M_ITEMS, M_ITEMS_PER_STORE, M_ROWS
- Used from C#: ClassesM/DataTasks.cs

### SP_M_RECALCAMOUNTS*

#### SP_M_RECALCAMOUNTS_1

- Out: `RET INTEGER`
- Writes: M_ITEMS, M_ITEMS_PER_STORE
- Reads: M_DOCS, M_ROWS, M_STORES, M_STORETYPE
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_RECALCAMOUNTS_2

- In: `PIDDOC INTEGER`
- Out: `RET INTEGER`
- Writes: M_ITEMS, M_ITEMS_PER_STORE
- Reads: M_DOCS, M_ROWS, M_STORES, M_STORETYPE
- Called by: `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

### SP_M_RECALCITEM*

#### SP_M_RECALCITEM_01A

- In: `PSTARTDATE DATE`; `PPROGRESSTEP INTEGER`
- Out: `RET INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS, M_DOCTYPES, M_ITEMS
- Calls: `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_1`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_RECALCITEM_01A_1

- In: `PSTARTDATE DATE`; `PPROGRESSTEP INTEGER`
- Out: `RET INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS, M_DOCTYPES, M_ITEMS
- Calls: `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_1`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_RECALCITEM_01B

- In: `PSTARTDATE DATE`; `PPROGRESSTEP INTEGER`
- Out: `RET INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS, M_DOCTYPES, M_ITEMS
- Calls: `SP_M_RECALCAMOUNTS_1`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_1`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_RECALCITEM_01C

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`; `PPROGRESSTEP INTEGER`
- Out: `RET INTEGER`
- Writes: M_DOCS, M_LINKS, M_ROWS
- Reads: M_DOCTYPES, M_ITEMS
- Calls: `SP_M_DEL_FINDOC`, `SP_M_RECALCAMOUNTS_2`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_2`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_RECALCITEM_01C_1

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`; `PPROGRESSTEP INTEGER`
- Out: `RET INTEGER`
- Writes: M_DOCS, M_LINKS, M_ROWS
- Reads: M_DOCTYPES, M_ITEMS
- Calls: `SP_M_DEL_FINDOC`, `SP_M_RECALCAMOUNTS_2`, `SP_M_RECALCITEM_04`, `SP_M_RECALCITEM_05`, `SP_M_RECALCITEM_06`, `SP_M_RECALCITEM_07`, `SP_M_RECALC_ROWSISGONE_2`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_RECALCITEM_04

- In: `PIDROW INTEGER`; `PCURIDROW1 INTEGER`
- Out: `RCURAMOUNTUSED DAMOUNT`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

#### SP_M_RECALCITEM_05

- In: `PIDROW INTEGER`; `PCURIDROW1 INTEGER`
- Out: `RCURAMOUNTUSED INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

#### SP_M_RECALCITEM_06

- In: `PIDROW INTEGER`; `PCURIDROW1 INTEGER`
- Out: `RCURAMOUNTUSED INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

#### SP_M_RECALCITEM_07

- In: `PIDROW INTEGER`; `PCURIDROW1 INTEGER`
- Out: `RCURAMOUNTUSED INTEGER`
- Writes: M_LINKS, M_ROWS
- Reads: M_DOCS
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`, `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

#### SP_M_RECALCLASTDATES_1

- Writes: M_ITEMS
- Reads: M_DOCS, M_LINKS, M_ROWS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_M_RECALC_ROWSISGONE*

#### SP_M_RECALC_ROWSISGONE_1

- Out: `RET INTEGER`
- Writes: M_ROWS
- Reads: M_LINKS
- Called by: `SP_M_RECALCITEM_01A`, `SP_M_RECALCITEM_01A_1`, `SP_M_RECALCITEM_01B`
- Used from C#: ClassesM/DataTasks.cs

#### SP_M_RECALC_ROWSISGONE_2

- In: `PIDDOC INTEGER`
- Writes: M_ROWS
- Reads: M_LINKS
- Called by: `SP_M_RECALCITEM_01C`, `SP_M_RECALCITEM_01C_1`

#### SP_M_REMOVELINKS_01

- In: `PIDDOC INTEGER`; `PNEWDOCSTATE INTEGER`
- Out: `RESULT VARCHAR(300`
- Writes: M_DOCS, M_LINKS, M_ROWS
- Reads: M_ITEMS
- Calls: `SP_M_CALC_DOC_AMOUNTS`, `SP_M_DEL_FINDOC`
- Used from C#: ClassesM/DataTasks.cs

### SP_M_REP_COSTACC*

#### SP_M_REP_COSTACC_1

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `TP INTEGER`; `ACC1 TYPE OF COLUMN M_DOCS.ACCIN`; `ACC2 TYPE OF COLUMN M_DOCS.ACCIN`; `COST MONEY`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepAccCosts.cs

#### SP_M_REP_COSTACC_2

- In: `PDT1 DATE`; `PDT2 DATE`
- Out: `ID TYPE OF COLUMN M_DOCS.ID`; `DT TYPE OF COLUMN M_DOCS.DT`; `SR TYPE OF COLUMN M_DOCS.SR`; `NR TYPE OF COLUMN M_DOCS.NR`; `TP TYPE OF COLUMN M_DOCS.TP`; `IDSTOREOUT TYPE OF COLUMN M_DOCS.IDSTOREOUT`; `IDSTOREIN TYPE OF COLUMN M_DOCS.IDSTOREIN`; `ACC1 TYPE OF COLUMN M_DOCS.ACCIN`; `ACC2 TYPE OF COLUMN M_DOCS.ACCIN`; `COST MONEY`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepAccCostsPerDoc.cs

#### SP_M_REP_ITEMLINKS_1

- In: `PIDITEM INTEGER`; `PDT1 DATE`; `PDT2 DATE`
- Out: `AIDD TYPE OF COLUMN M_ROWS.ID`; `AIDR TYPE OF COLUMN M_DOCS.ID`; `ADT TYPE OF COLUMN M_DOCS.DT`; `ASR TYPE OF COLUMN M_DOCS.SR`; `ANR TYPE OF COLUMN M_DOCS.NR`; `ATP TYPE OF COLUMN M_DOCS.TP`; `AIDSTOREIN TYPE OF COLUMN M_DOCS.IDSTOREIN`; `AIDSTOREOUT TYPE OF COLUMN M_DOCS.IDSTOREOUT`; `AAMOUNT TYPE OF COLUMN M_ROWS.AMOUNT`; `ABUYPRICE TYPE OF COLUMN M_ROWS.BUYPRICE`; `BIDD TYPE OF COLUMN M_ROWS.ID`; `BIDR TYPE OF COLUMN M_DOCS.ID`; `BDT TYPE OF COLUMN M_DOCS.DT`; `BSR TYPE OF COLUMN M_DOCS.SR`; `BNR TYPE OF COLUMN M_DOCS.NR`; `BTP TYPE OF COLUMN M_DOCS.TP`; `BIDSTOREIN TYPE OF COLUMN M_DOCS.IDSTOREIN`; `BIDSTOREOUT TYPE OF COLUMN M_DOCS.IDSTOREOUT`; `BAMOUNT TYPE OF COLUMN M_ROWS.AMOUNT`; `BBUYPRICE TYPE OF COLUMN M_ROWS.BUYPRICE`; `AMOUNTLINKED TYPE OF COLUMN M_ROWS.AMOUNT`
- Reads: M_DOCS, M_DOCTYPES, M_LINKS, M_ROWS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_M_REP_ITEMSAMOUNTS*

#### SP_M_REP_ITEMSAMOUNTS_1

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`
- Out: `IDITEM INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_REP_ITEMSAMOUNTS_2

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`
- Out: `IDITEM INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`; `TBUYPRICE MONEY`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_M_REP_ITEMSAMOUNTS_3

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`
- Out: `IDITEM INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`; `TSELLPRICE MONEY`; `TBUYPRICE MONEY`; `ITEMPRICE DPRICEX`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepMovementPerItem.cs

#### SP_M_REP_ITEMSAMOUNTS_4

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`
- Out: `IDSTORE INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`; `TSELLPRICE MONEY`; `TBUYPRICE MONEY`
- Reads: M_DOCS, M_ITEMS, M_LINKS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepMovementPerSupplier.cs

#### SP_M_REP_ITEMSAMOUNTS_5

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`
- Out: `IDCAT INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`; `TSELLPRICE MONEY`; `TBUYPRICE MONEY`
- Reads: M_DOCS, M_ITEMS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepMovementPerItemsCat.cs

#### SP_M_REP_ITEMSAMOUNTS_6

- In: `PDT1 DATE`; `PDT2 DATE`; `PCAT INTEGER`; `PIDSTORE INTEGER`
- Out: `IDITEM INTEGER`; `TP INTEGER`; `AMOUNT DAMOUNT`; `TSELLPRICE MONEY`; `TBUYPRICE MONEY`; `ITEMPRICE DPRICEX`
- Reads: M_DOCS, M_ITEMS, M_LINKS, M_ROWS, M_STORES, M_STORETYPE
- Used from C#: FormsM/FormM_RepMovementPerItem.cs

#### SP_M_REP_ITEMSINSTORE_1

- In: `PIDSTORE INTEGER`
- Out: `IDITEM INTEGER`; `ITEMCODE TYPE OF COLUMN M_ITEMS.BARCODE`; `AMOUNT DAMOUNT`
- Reads: M_DOCS, M_ITEMS, M_ROWS
- Used from C#: FormsM/FormM_InvDoc.cs
