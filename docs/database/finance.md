# Database – Finance (F_)

> Generated from `Klons2/DB/base/klons_00.sql` by `docs/tools/gen_dbdocs.py`; table and column descriptions are hand-written in `docs/tools/table_desc.py`. Regenerate after schema changes.

64 tables (29 report/scratch), 127 stored procedures.

## Relationships

```mermaid
erDiagram
    F_ACP21 ||--o{ F_BAL0 : "AC11"
    F_ACP24 ||--o{ F_BAL0 : "AC24"
    F_PERSONS ||--o{ F_BAL0 : "CLID"
    F_BALA1 ||--o{ F_BALA2 : "BALID"
    F_BALA2 ||--o{ F_BALA3 : "ID2"
    F_ACP21 ||--o{ F_DOCS0 : "AC"
    F_PERSONS ||--o{ F_DOCS0 : "CLID"
    F_DOCTYP ||--o{ F_DOCS0 : "DOCTYP"
    F_DOCTYPA ||--o{ F_DOCTYPB : "IDA"
    F_DOCTYP ||--o{ F_DOCTYPB : "ID"
    F_ACP21 ||--o{ F_OPS : "AC11"
    F_ACP21 ||--o{ F_OPS : "AC12"
    F_ACP23 ||--o{ F_OPS : "AC13"
    F_ACP24 ||--o{ F_OPS : "AC14"
    F_ACP25 ||--o{ F_OPS : "AC15"
    F_ACP21 ||--o{ F_OPS : "AC21"
    F_ACP21 ||--o{ F_OPS : "AC22"
    F_ACP23 ||--o{ F_OPS : "AC23"
    F_ACP24 ||--o{ F_OPS : "AC24"
    F_ACP25 ||--o{ F_OPS : "AC25"
    F_OPSD ||--o{ F_OPS : "DOCID"
    F_PERSONS ||--o{ F_OPSD : "CLID2"
    F_PERSONS ||--o{ F_OPSD : "CLID"
    F_DOCTYP ||--o{ F_OPSD : "DOCTYP"
    F_BANKS ||--o{ F_PMT_ACCOUNTS : "BANK"
    F_PMT_ACCOUNTS ||--o{ F_PMT_MSG : "ACCOUNT"
    F_PERSONS ||--o{ F_PMT_TRFTRX : "CLID"
    F_PMT_MSG ||--o{ F_PMT_TRFTRX : "IDMSG"
```

## Tables

### F_ACP1

Legacy one-letter code list. No current use found.

- PK: `ACPID`
- Indices: `F_ACP1_ACPID` (ACPID)
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ACPID | CHAR(1) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_ACP21

**Chart of accounts** (kontu plāns). Used for both the balance account (AC11/AC21) and the cash-flow account (AC12/AC22) of a posting. Rows with short codes (e.g. '12') are group headers used for roll-ups in reports and are normally not posted to.

- PK: `AC`
- 148 seed rows in the empty template DB
- Referenced by: [F_BAL0](#f_bal0).AC11, [F_DOCS0](#f_docs0).AC, [F_OPS](#f_ops).AC11, [F_OPS](#f_ops).AC12, [F_OPS](#f_ops).AC21, [F_OPS](#f_ops).AC22
- Indices: `F_ACP21_AC` unique (AC), `F_ACP21_ID1` (ID1), `F_ACP21_ID2` (ID2)
- C# dataset table(s): `klonsDataSet.AcP21`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (48): `SP_F_LINKEDDOCS_1`, `SP_F_REP_APGR_01`, `SP_F_REP_APGR_01_CLID`, `SP_F_REP_APGR_01_CLID2`, `SP_F_REP_APGR_02`, `SP_F_REP_APGR_02_CLID`, `SP_F_REP_APGR_10`, `SP_F_REP_APGR_10_CLID`, `SP_F_REP_APGR_11`, `SP_F_REP_APGR_21`, `SP_F_REP_APGR_CUR_01`, `SP_F_REP_APGR_CUR_01_CLID`, `SP_F_REP_APGR_DZ_12`, `SP_F_REP_APGR_MT_11`, `SP_F_REP_APGR_MT_12`, `SP_F_REP_APGR_MT_21`, `SP_F_REP_APGR_MT_22`, `SP_F_REP_APGR_NP_11`, `SP_F_REP_APGR_NP_12`, `SP_F_REP_BAL_13`, `SP_F_REP_CURRDIFF_01`, `SP_F_REP_DARZ_2`, `SP_F_REP_DARZ_4`, `SP_F_REP_KG_11`, `SP_F_REP_KIEO_1` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| AC | VARCHAR(8) | NOT NULL |  | Account code, up to 8 characters. |
| NAME | VARCHAR(100) |  |  |  |
| ID1 | VARCHAR(15) |  |  | Attribute 1: money-account marker KA (cash) / BA (bank) / CN (other money, barter clearing). Drives automatic cash-flow and IIN code filling. |
| ID2 | VARCHAR(15) |  |  | Attribute 2: debtor/creditor account marker. |

### F_ACP211

Legacy sub-account list. No current use found.

- PK: `IDX`
- Indices: `F_ACP211_ID1` (ID1), `F_ACP211_IDX` unique (IDX)
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(15) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |
| ID1 | CHAR(2) |  |  |  |

### F_ACP22

Legacy code list (cash-flow items). Cash flow now uses F_ACP21.

- PK: `IDX`
- Indices: `F_ACP22_IDX` unique (IDX)
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(15) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_ACP23

**IIN journal codes** (3rd posting dimension) for the income/expense journal of natural-person taxpayers (farms, sole traders): BA/KA/CN money; LIE/NIE/SUB/ZIE/CIE income; LIZ/NIZ/PIZ/CIZ/DIZ/MIZ expense.

- PK: `IDX`
- 17 seed rows in the empty template DB
- Referenced by: [F_OPS](#f_ops).AC13, [F_OPS](#f_ops).AC23
- Indices: `F_ACP23_ID1` (ID1), `F_ACP23_IDX` unique (IDX)
- C# dataset table(s): `klonsDataSet.Acp23`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (6): `SP_F_REP_APGR_DZ_11`, `SP_F_REP_APGR_DZ_12`, `SP_F_REP_NPMT_31`, `SP_F_REP_NPMT_41`, `SP_F_REP_NPMT_42`, `SP_F_REP_NPMT_43`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(5) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |
| ID1 | CHAR(2) |  |  |  |
| ID2 | INTEGER |  |  |  |

### F_ACP24

**Products / sectors** (4th posting dimension). Optional UNIT and PRICE let the entry grid compute posting amount = quantity × price and prefill the description as 'unit~name'.

- PK: `IDX`
- 6 seed rows in the empty template DB
- Referenced by: [F_BAL0](#f_bal0).AC24, [F_OPS](#f_ops).AC14, [F_OPS](#f_ops).AC24
- Indices: `F_ACP24_IDX` unique (IDX)
- C# dataset table(s): `klonsDataSet.AcP24`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (5): `SP_F_REP_APGR_MT_12`, `SP_F_REP_APGR_MT_21`, `SP_F_REP_APGR_MT_22`, `SP_F_REP_NPMT_21`, `SP_F_REP_NPMT_22`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(8) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |
| UNIT | VARCHAR(10) |  |  | Unit of measure used to prefill posting description. |
| PRICE | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0.0 | Unit price: posting amount = quantity × price. |

### F_ACP25

**VAT codes in use** (5th posting dimension) – the subset of the full VAT code list (F_ACPVN) the company has enabled. VAT reports are driven solely by this code.

- PK: `IDX`
- 28 seed rows in the empty template DB
- Referenced by: [F_OPS](#f_ops).AC15, [F_OPS](#f_ops).AC25
- Indices: `F_ACP25_ID1` (ID1), `F_ACP25_IDX` unique (IDX)
- C# dataset table(s): `klonsDataSet.Acp25`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (1): `SP_F_REP_PVN_10`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(5) | NOT NULL |  |  |
| NAME | VARCHAR(150) |  |  |  |
| ID1 | CHAR(2) |  |  |  |

### F_ACP25A

Small auxiliary code list shown in the VAT codes window (two seed rows).

- PK: `IDX`
- 2 seed rows in the empty template DB
- Indices: `F_ACP25A_IDX` unique (IDX)
- C# dataset table(s): `klonsDataSet.AcP25a`
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(5) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_ACP6

Legacy code list.

- PK: `IDX`
- Indices: `F_ACP6_IDX` unique (IDX)
- C# dataset table(s): `klonsDataSet.AcP6`
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDX | VARCHAR(15) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_ACPLAN

Legacy chart-of-accounts shape (opening balance B0, five attribute columns). Only referenced by the clear-all procedure; F_ACP21 is the live chart.

- PK: `AC`
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| AC | VARCHAR(8) | NOT NULL |  |  |
| NAME | VARCHAR(90) |  |  |  |
| B0 | NUMERIC(15,4) |  |  |  |
| AP1 | VARCHAR(15) |  |  |  |
| AP2 | VARCHAR(15) |  |  |  |
| AP3 | VARCHAR(15) |  |  |  |
| AP4 | VARCHAR(15) |  |  |  |
| AP5 | VARCHAR(15) |  |  |  |

### F_ACPVN

**Full VAT code catalogue** with the rules that place each code into the VAT return, its annexes and the VAT journal (PZ1…PZ5 flags, T = rate). Codes: 1xx taxable supplies, 2xx output VAT, 3xx input VAT, 4xx net amounts of purchases, 5xx auxiliary ('again VAT' – fill document VAT total without entering the return), A0x budget payments, Bxx construction reverse charge, Dxx electronics reverse charge, Kxxx timber.

- PK: `ID`
- 127 seed rows in the empty template DB
- Indices: `F_ACPVN_ID` (ID)
- C# dataset table(s): `klonsDataSet.AcPVN`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (6): `SP_F_REP_PVNZ_01`, `SP_F_REP_PVN_21`, `SP_F_REP_PVN_31`, `SP_F_REP_PVN_41`, `SP_F_REP_PVN_42`, `SP_F_REP_PVN_51`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(8) | NOT NULL |  |  |
| NM | VARCHAR(250) |  |  |  |
| T | FLOAT |  |  | VAT rate (as a fraction/percent). |
| PZ1 | VARCHAR(5) |  |  | VAT return line or annex transaction-type code the amount belongs to (e.g. '41', '42.1', 'G'). |
| PZ2 | INTEGER | NOT NULL |  | Internal category that places the amount into a VAT-journal column (SP_F_REP_PVNZ_01); e.g. 8 = standard-rate supplies, 9 = reduced-rate supplies. |
| PZ2A | INTEGER | NOT NULL |  | Secondary grouping used by VAT reports. |
| PZ3 | INTEGER | NOT NULL |  | Annex grouping used by VAT reports. |
| PZ4 | INTEGER | NOT NULL |  | Grouping flag used by VAT reports. |
| PZ5 | INTEGER | NOT NULL |  | Grouping flag used by VAT reports. |

### F_BAL0

**Opening balances** at the start of accounting in this database, per account and optionally per partner (debtor/creditor breakdown) and product. Debit and credit columns; may be in foreign currency with the rate at period start. Sum of debits should equal sum of credits.

- PK: `ID`
- FK `AC11` → [F_ACP21](#f_acp21)
- FK `AC24` → [F_ACP24](#f_acp24)
- FK `CLID` → [F_PERSONS](#f_persons)
- Triggers: `TRIG_F_BAL0_BI` (before insert)
- Indices: `F_BAL0_AC11` (AC11), `F_BAL0_AC24` (AC24), `F_BAL0_CLID` (CLID)
- C# dataset table(s): `klonsDataSet.Bal0`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (22): `SP_F_REP_APGR_01`, `SP_F_REP_APGR_01_CLID`, `SP_F_REP_APGR_01_CLID2`, `SP_F_REP_APGR_02`, `SP_F_REP_APGR_02_CLID`, `SP_F_REP_APGR_10`, `SP_F_REP_APGR_10_CLID`, `SP_F_REP_APGR_11`, `SP_F_REP_APGR_21`, `SP_F_REP_APGR_CUR_01`, `SP_F_REP_APGR_CUR_01_CLID`, `SP_F_REP_APGR_DZ_12`, `SP_F_REP_BAL_11`, `SP_F_REP_BAL_21`, `SP_F_REP_CURRDIFF_01`, `SP_F_REP_DARZ_2`, `SP_F_REP_DARZ_4`, `SP_F_REP_NPMT_13`, `SP_F_REP_NPMT_43`, `SP_F_REP_PERS_11`, `SP_F_REP_PERS_12`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| AC11 | VARCHAR(8) | NOT NULL |  |  |
| AC24 | VARCHAR(8) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| SUMMDC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Debit balance in currency. |
| SUMMCC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Credit balance in currency. |
| CUR | VARCHAR(3) | NOT NULL |  |  |
| CURRATE | NUMERIC(15,4) | NOT NULL |  | Rate at accounting start. |
| SUMMD | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Debit balance EUR. |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Credit balance EUR. |

### F_BALA1

**Financial statement layouts** (balance sheet, P&L). One row per statement.

- PK: `BALID`
- 2 seed rows in the empty template DB
- Referenced by: [F_BALA2](#f_bala2).BALID
- Indices: `F_BALA1_ID` (BALID)
- C# dataset table(s): `klonsDataSet.BalA1`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (3): `SP_F_REP_BAL_12`, `SP_F_REP_BAL_13`, `SP_F_REP_BAL_22`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| BALID | VARCHAR(10) | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| TA | VARCHAR(50) |  |  |  |
| TP | VARCHAR(50) |  |  |  |

### F_BALA2

Lines of a statement layout. TP: 'S' = sum of the account balances listed in F_BALA3, 'K' = total of the S-lines numbered NR1..NR2, 'V' = heading without amount.

- PK: `ID`
- 165 seed rows in the empty template DB
- FK `BALID` → [F_BALA1](#f_bala1) (on delete cascade on update cascade)
- Referenced by: [F_BALA3](#f_bala3).ID2
- Triggers: `TRIG_F_BALA2_BI` (before insert)
- Indices: `F_BALA2_BALID` (BALID), `F_BALA2_ID` (ID)
- C# dataset table(s): `klonsDataSet.BalA2`, `klonsDataSet.BalA22`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (4): `SP_F_REP_BAL_12`, `SP_F_REP_BAL_13`, `SP_F_REP_BAL_22`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NR | VARCHAR(5) |  |  |  |
| BALID | VARCHAR(10) |  |  |  |
| DC | DMV2 (VARCHAR(2)) |  |  |  |
| TP | DMV2 (VARCHAR(2)) |  | 'V' |  |
| DESCR | VARCHAR(150) |  |  |  |
| NR1 | VARCHAR(5) |  |  |  |
| NR2 | VARCHAR(5) |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_BALA3

Accounts of an S-type statement line. AC may end with '*' (prefix match). TP 'Db' takes the balance as debit−credit, 'Kr' as credit−debit (so expense classes listed with Kr become negative).

- PK: `ID`
- 123 seed rows in the empty template DB
- FK `ID2` → [F_BALA2](#f_bala2) (on delete cascade)
- Triggers: `TRIG_F_BALA3_BI` (before insert)
- Indices: `F_BALA3_ID` (ID), `F_BALA3_ID2` (ID2)
- C# dataset table(s): `klonsDataSet.BalA3`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (4): `SP_F_REP_BAL_12`, `SP_F_REP_BAL_13`, `SP_F_REP_BAL_22`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| ID2 | INTEGER |  |  |  |
| TP | DMV2 (VARCHAR(2)) |  | 'Db' |  |
| AC | VARCHAR(8) |  |  |  |

### F_BANKS

Bank code list (BIC/name) for partner and company accounts.

- PK: `ID`
- 1 seed rows in the empty template DB
- Referenced by: [F_PMT_ACCOUNTS](#f_pmt_accounts).BANK
- C# dataset table(s): `klonsDataSet.Banks`
- Written by procedures (1): `SP_X_CLEAR_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(8) | NOT NULL |  |  |
| NAME | VARCHAR(50) | NOT NULL |  |  |

### F_CURRENCY

Currency **exchange rates** by date. A rate must exist on each foreign-currency document date and on the end date of any FX revaluation report period.

- PK: `ID, DETE`
- C# dataset table(s): `klonsDataSet.Currency`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (2): `SP_F_CURRCHECK_01`, `SP_F_REP_CURCHECK_01`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(3) | NOT NULL |  |  |
| DETE | DATE | NOT NULL |  |  |
| RATE | NUMERIC(15,4) | NOT NULL |  |  |

### F_DOCS0

**Unpaid invoices** existing at the accounting start date (account, partner, document, amount, VAT). Credit-side balances entered as negative. Feeds the unpaid-invoice report so it is correct from day one.

- PK: `ID`
- FK `AC` → [F_ACP21](#f_acp21)
- FK `CLID` → [F_PERSONS](#f_persons)
- FK `DOCTYP` → [F_DOCTYP](#f_doctyp)
- Triggers: `TRIG_F_DOCS0_BI` (before insert)
- Indices: `F_FK_DOCS0_AC` (AC)
- C# dataset table(s): `klonsDataSet.DOCS0`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (5): `SP_F_LINKEDDOCS_1`, `SP_F_REP_PERS_13`, `SP_F_REP_PERS_16`, `SP_F_REP_PERS_17`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DETE | DATE | NOT NULL |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| AC | VARCHAR(8) | NOT NULL |  |  |

### F_DOCTYP

**Document types** (PPR, KV, Rēķ…). ID is the code typed in the journal; ID1 ('kods 2') is the base form type used to group sub-types (e.g. PPRdi/PPRdm/PPRdu → PPR); PVNPAZ marks types that go into VAT annex reports.

- PK: `ID`
- 18 seed rows in the empty template DB
- Referenced by: [F_DOCS0](#f_docs0).DOCTYP, [F_DOCTYPB](#f_doctypb).ID, [F_OPSD](#f_opsd).DOCTYP
- Indices: `F_DOCTYP_ID` (ID), `F_DOCTYP_ID1` (ID1)
- C# dataset table(s): `klonsDataSet.DocTyp`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (22): `SP_F_CURRCHECK_01`, `SP_F_REP_CURCHECK_01`, `SP_F_REP_DARZ_1`, `SP_F_REP_DARZ_3`, `SP_F_REP_DOKS_11`, `SP_F_REP_KG_11`, `SP_F_REP_KIEO_1`, `SP_F_REP_KIEO_21`, `SP_F_REP_KIZO_21`, `SP_F_REP_KORESP_11`, `SP_F_REP_KORESP_11_CLID`, `SP_F_REP_KORESP_11_CLID2`, `SP_F_REP_KORESP_11_CUR`, `SP_F_REP_PVNZ_01`, `SP_F_REP_PVN_22`, `SP_F_REP_PVN_31`, `SP_F_REP_PVN_41`, `SP_F_REP_PVN_52`, `SP_F_REP_PVN_CHECK_01`, `SP_F_REP_PVN_CHECK_02`, `SP_F_VWOPS_FILTER_AND`, `SP_F_VWOPS_FILTER_OR`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(10) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |
| ID1 | VARCHAR(10) |  |  |  |
| NAME1 | VARCHAR(50) |  |  |  |
| TPZ | VARCHAR(10) |  |  |  |
| PVNPAZ | VARCHAR(10) |  |  |  |

### F_DOCTYPA

**Document groups** (e.g. IZRPZ issued waybills, SANPZ received waybills, FPAZ4 payments to individuals without tax). Used for filtering and for strict-accounting form reports.

- PK: `ID`
- 17 seed rows in the empty template DB
- Referenced by: [F_DOCTYPB](#f_doctypb).IDA
- Indices: `F_DOCTYPA_ID` (ID)
- C# dataset table(s): `klonsDataSet.DocTypA`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (7): `SP_F_OPSD_FILTER_AND`, `SP_F_OPSD_FILTER_OR`, `SP_F_OPS_FILTER_AND`, `SP_F_OPS_FILTER_OR`, `SP_F_REP_DOKS_11`, `SP_F_VWOPS_FILTER_AND`, `SP_F_VWOPS_FILTER_OR`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(10) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_DOCTYPB

Many-to-many link: which document types belong to which group.

- PK: `IDA, ID`
- 25 seed rows in the empty template DB
- FK `IDA` → [F_DOCTYPA](#f_doctypa) (on update cascade)
- FK `ID` → [F_DOCTYP](#f_doctyp) (on update cascade)
- Indices: `F_DOCTYPB_ID` (ID), `F_DOCTYPB_IDA` (IDA)
- C# dataset table(s): `klonsDataSet.DocTypB`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (7): `SP_F_OPSD_FILTER_AND`, `SP_F_OPSD_FILTER_OR`, `SP_F_OPS_FILTER_AND`, `SP_F_OPS_FILTER_OR`, `SP_F_REP_DOKS_11`, `SP_F_VWOPS_FILTER_AND`, `SP_F_VWOPS_FILTER_OR`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDA | VARCHAR(10) | NOT NULL |  |  |
| ID | VARCHAR(10) | NOT NULL |  |  |

### F_LOGX

Legacy event log (LID code, timestamp, user). No current writer found in C# or procedures; only cleared on data reload.

- PK: `ID`
- Triggers: `TRIG_F_LOGX_BI` (before insert)
- Indices: `F_LOGX_ID` (ID), `F_LOGX_LID` (LID)
- C# dataset table(s): `klonsDataSet.LogX`
- Read by procedures (1): `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| LID | VARCHAR(5) |  |  |  |
| DT | TIMESTAMP |  |  |  |
| USR | VARCHAR(15) |  |  |  |

### F_LOPS

Audit log of **changed/deleted postings**. Stores the *old* values of an F_OPS row. Written by SP_F_OPS_UPDATE_LOG / SP_F_OPS_DELETE_LOG only when the row's last change (ZDT) is older than one hour – fresh entries can be corrected freely without creating log noise.

- PK: `IDL`
- Triggers: `TRIG_F_LOPS_BI` (before insert)
- Indices: `F_LOPS_DOCID` (DOCID), `F_LOPS_DTL` (DTL), `F_LOPS_DTLD` (DTLD), `F_LOPS_ID` (ID), `F_LOPS_IDL` unique (IDL)
- C# dataset table(s): `klonsDataSet.LOPS`
- Written by procedures (4): `SP_F_FIXLOPSODT`, `SP_F_OPS_DELETE_LOG`, `SP_F_OPS_UPDATE_LOG`, `SP_X_CLEAR_F`
- Read by procedures (4): `SP_F_DIFF_02`, `SP_F_DIFF_11`, `SP_F_DIFF_12`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDL | INTEGER | NOT NULL |  | Log row id. |
| ID | INTEGER |  |  | Logged F_OPS.ID. |
| DTL | TIMESTAMP |  |  | When the change was logged. |
| DTLD | TIMESTAMP |  |  | Set when the change was a delete. |
| USL | VARCHAR(15) |  |  | User who changed. |
| TPL | INTEGER |  |  |  |
| DOCID | INTEGER |  |  |  |
| AC11 | VARCHAR(8) | NOT NULL |  |  |
| AC12 | VARCHAR(8) |  |  |  |
| AC13 | VARCHAR(5) |  |  |  |
| AC14 | VARCHAR(8) |  |  |  |
| AC15 | VARCHAR(5) |  |  |  |
| AC21 | VARCHAR(8) | NOT NULL |  |  |
| AC22 | VARCHAR(8) |  |  |  |
| AC23 | VARCHAR(5) |  |  |  |
| AC24 | VARCHAR(8) |  |  |  |
| AC25 | VARCHAR(5) |  |  |  |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| CUR | VARCHAR(3) | NOT NULL |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| QV | FLOAT |  |  |  |
| NL | SMALLINT |  |  |  |
| ODT | TIMESTAMP |  |  | Original ZDT of the logged row. |

### F_LOPSD

Audit log of changed/deleted document headers (old values of F_OPSD), same one-hour rule as F_LOPS.

- PK: `IDL`
- Triggers: `TRIG_F_LOPSD_BI` (before insert)
- Indices: `F_LOPSD_CLID` (CLID), `F_LOPSD_CLID2` (CLID2), `F_LOPSD_DATE` (DETE), `F_LOPSD_ID` (ID), `F_LOPSD_IDL` unique (IDL), `F_LOPSD_ZDT` (ZDT), `F_LOPSD_ZNR` (ZNR)
- C# dataset table(s): `klonsDataSet.LOPSD`
- Written by procedures (4): `SP_F_FIXLOPSODT`, `SP_F_OPSD_DELETE_LOG`, `SP_F_OPSD_UPDATE_LOG`, `SP_X_CLEAR_F`
- Read by procedures (4): `SP_F_DIFF_01`, `SP_F_DIFF_11`, `SP_F_DIFF_12`, `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDL | INTEGER | NOT NULL |  |  |
| ID | INTEGER |  |  |  |
| DTLD | TIMESTAMP |  |  |  |
| USL | VARCHAR(15) |  |  |  |
| TPL | INTEGER |  |  |  |
| DETE | DATE |  |  |  |
| NRX | VARCHAR(5) |  |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| CLID2 | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| OPT | INTEGER |  |  |  |
| ZNR | INTEGER | NOT NULL |  |  |
| ZU | VARCHAR(20) |  |  |  |
| ZDT | TIMESTAMP |  |  |  |
| NL | SMALLINT |  |  |  |
| ODT | TIMESTAMP |  |  |  |

### F_LXOP

Legacy link table (AD, AR). No current writer found; only cleared on data reload.

- PK: `ID`
- Triggers: `TRIG_F_LXOP_BI` (before insert)
- Indices: `F_LXOP_AD` (AD), `F_LXOP_AR` (AR), `F_LXOP_ID` (ID)
- C# dataset table(s): `klonsDataSet.LXOP`
- Read by procedures (1): `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| AD | INTEGER |  |  |  |
| AR | INTEGER |  |  |  |

### F_OPS

**Posting** (kontējums) belonging to a document. Each row is a complete double entry: one debit side (AC11–AC15) and one credit side (AC21–AC25) for the same amount, so every row is balanced by construction and the ledger can never be out of balance. Each side carries five independent dimensions: balance account, cash-flow account, IIN journal code, product/sector, VAT code.

- PK: `ID`
- FK `AC11` → [F_ACP21](#f_acp21)
- FK `AC12` → [F_ACP21](#f_acp21)
- FK `AC13` → [F_ACP23](#f_acp23)
- FK `AC14` → [F_ACP24](#f_acp24)
- FK `AC15` → [F_ACP25](#f_acp25)
- FK `AC21` → [F_ACP21](#f_acp21)
- FK `AC22` → [F_ACP21](#f_acp21)
- FK `AC23` → [F_ACP23](#f_acp23)
- FK `AC24` → [F_ACP24](#f_acp24)
- FK `AC25` → [F_ACP25](#f_acp25)
- FK `DOCID` → [F_OPSD](#f_opsd) (on delete cascade)
- Triggers: `TRIG_F_OPS_BI` (before insert)
- Indices: `F_OPS_AC11` (AC11), `F_OPS_AC12` (AC12), `F_OPS_AC13` (AC13), `F_OPS_AC14` (AC14), `F_OPS_AC15` (AC15), `F_OPS_AC21` (AC21), `F_OPS_AC22` (AC22), `F_OPS_AC23` (AC23), `F_OPS_AC24` (AC24), `F_OPS_AC25` (AC25), `F_OPS_DOCID` (DOCID)
- C# dataset table(s): `klonsDataSet.OPS`
- Written by procedures (7): `SP_F_FIXOPSDATES`, `SP_F_OPS_DELETE`, `SP_F_OPS_INSERT`, `SP_F_OPS_UPDATE`, `SP_F_ZDT_OPS_SET`, `SP_M_DEL_FINDOC`, `SP_X_CLEAR_F`
- Read by procedures (85): `SP_F_CURRCHECK_01`, `SP_F_DIFF_02`, `SP_F_DIFF_11`, `SP_F_DIFF_12`, `SP_F_LINKEDDOCS_1`, `SP_F_LINKEDDOCS_2`, `SP_F_OPSD_FILTER_AND`, `SP_F_OPSD_FILTER_OR`, `SP_F_OPS_FILTER_AND`, `SP_F_OPS_FILTER_OR`, `SP_F_REKINS_11`, `SP_F_REP_APGR_01`, `SP_F_REP_APGR_01_CLID`, `SP_F_REP_APGR_01_CLID2`, `SP_F_REP_APGR_02`, `SP_F_REP_APGR_02_CLID`, `SP_F_REP_APGR_10`, `SP_F_REP_APGR_10_CLID`, `SP_F_REP_APGR_11`, `SP_F_REP_APGR_21`, `SP_F_REP_APGR_CUR_01`, `SP_F_REP_APGR_CUR_01_CLID`, `SP_F_REP_APGR_DZ_11`, `SP_F_REP_APGR_DZ_12`, `SP_F_REP_APGR_FULL_11` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DOCID | INTEGER | NOT NULL |  | Owning document → F_OPSD.ID (ON DELETE CASCADE). |
| DESCR | VARCHAR(50) |  |  | Posting text. For product postings 'unit~product name' (unit before '~'). |
| AC11 | VARCHAR(8) | NOT NULL |  | Debit balance account → F_ACP21. |
| AC12 | VARCHAR(8) |  |  | Debit cash-flow account → F_ACP21. Filled only for real money movement/barter; equals AC11 when AC11 is a money account. |
| AC13 | VARCHAR(5) |  |  | Debit IIN journal code → F_ACP23. |
| AC14 | VARCHAR(8) |  |  | Debit product/sector → F_ACP24. |
| AC15 | VARCHAR(5) |  |  | Debit VAT code → F_ACP25. Expense/input codes (3xx/4xx) normally sit on the debit side. |
| AC21 | VARCHAR(8) | NOT NULL |  | Credit balance account → F_ACP21. |
| AC22 | VARCHAR(8) |  |  | Credit cash-flow account → F_ACP21. |
| AC23 | VARCHAR(5) |  |  | Credit IIN journal code → F_ACP23. |
| AC24 | VARCHAR(8) |  |  | Credit product/sector → F_ACP24. |
| AC25 | VARCHAR(5) |  |  | Credit VAT code → F_ACP25. Income/output codes (1xx/2xx) normally sit on the credit side. |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Amount in the posting currency CUR. |
| CUR | VARCHAR(3) | NOT NULL | 'EUR' | Currency code (3 letters, default EUR). |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Amount in EUR (= SUMMC × rate on document date). All ledger reports use this. |
| QV | FLOAT |  | 0.0 | Quantity (used with product dimension: amount = QV × product price). |
| NL | SMALLINT |  | 0 |  |
| ZDT | TIMESTAMP |  |  | Last change timestamp; drives the one-hour audit-log grace period. |

### F_OPSD

Accounting **document** (journal entry header). One row per source document (invoice, receipt, bank statement line, cash order…). Totals SUMM/PVN are *derived* from the document's postings (F_OPS) and kept in the header for fast listing; the 'Pārsummēt dokumentus' operation recomputes them.

- PK: `ID`
- FK `CLID2` → [F_PERSONS](#f_persons)
- FK `CLID` → [F_PERSONS](#f_persons)
- FK `DOCTYP` → [F_DOCTYP](#f_doctyp)
- Referenced by: [F_OPS](#f_ops).DOCID
- Triggers: `TRIG_F_OPSD_BI` (before insert)
- Indices: `F_DOCS0_CLID` (CLID), `F_DOCS0_DOCTYP` (DOCTYP), `F_OPSD_CLID` (CLID), `F_OPSD_CLID1` (CLID2), `F_OPSD_DOCTYP` (DOCTYP), `F_OPSD_ZNR` (ZNR)
- C# dataset table(s): `klonsDataSet.OPSd`
- Written by procedures (8): `SP_F_OPSD_DELETE`, `SP_F_OPSD_INSERT`, `SP_F_OPSD_UPDATE`, `SP_F_SET_KIEONR`, `SP_F_SET_KIZONR`, `SP_F_ZDT_OPSD_SET`, `SP_M_DEL_FINDOC`, `SP_X_CLEAR_F`
- Read by procedures (88): `SP_F_CURRCHECK_01`, `SP_F_DIFF_01`, `SP_F_DIFF_12`, `SP_F_FIXLOPSODT`, `SP_F_FIXOPSDATES`, `SP_F_LINKEDDOCS_1`, `SP_F_LINKEDDOCS_2`, `SP_F_OPSD_FILTER_AND`, `SP_F_OPSD_FILTER_OR`, `SP_F_OPS_FILTER_AND`, `SP_F_OPS_FILTER_OR`, `SP_F_REP_APGR_01`, `SP_F_REP_APGR_01_CLID`, `SP_F_REP_APGR_01_CLID2`, `SP_F_REP_APGR_02`, `SP_F_REP_APGR_02_CLID`, `SP_F_REP_APGR_10`, `SP_F_REP_APGR_10_CLID`, `SP_F_REP_APGR_11`, `SP_F_REP_APGR_21`, `SP_F_REP_APGR_CUR_01`, `SP_F_REP_APGR_CUR_01_CLID`, `SP_F_REP_APGR_DZ_11`, `SP_F_REP_APGR_DZ_12`, `SP_F_REP_APGR_FULL_11` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  | Surrogate key (generator GEN_F_OPSD_ID via BI trigger). |
| DETE | DATE | NOT NULL |  | Document / transaction date. Determines period and year (YR). |
| NRX | VARCHAR(5) |  |  | 'Document number 2': cash receipt/payment order (KIeO/KIzO) or advance-report number; can be auto-renumbered by the cash book report (SP_F_SET_KIEONR/KIZONR). |
| DOCTYP | VARCHAR(10) |  |  | Document type code → F_DOCTYP.ID. |
| DOCST | VARCHAR(6) |  |  | Document series. |
| DOCNR | VARCHAR(15) |  |  | Document number. Used by linked-document search together with the partner. |
| CLID | VARCHAR(15) |  |  | Business partner → F_PERSONS. |
| CLID2 | VARCHAR(15) |  |  | Settlement person (norēķinu persona): who received/paid cash, or whose advance report this is. |
| DESCR | VARCHAR(80) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | Document total in EUR = sum of its postings (maintained by the application). |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  | VAT total in EUR = sum of postings that carry output/input/auxiliary VAT codes. |
| OPT | INTEGER | NOT NULL | 0 |  |
| ZNR | INTEGER | NOT NULL | 0 | Posting number (grāmatojuma nr.), sequential per year from F_OPSD_YEAR_SEQ. |
| ZU | VARCHAR(20) |  |  | User who last changed the document. |
| ZDT | TIMESTAMP | NOT NULL | LOCALTIMESTAMP(0) | Last change timestamp; drives the one-hour audit-log grace period. |
| DT2 | DATE |  |  | 'VAT date': when the right to deduct input VAT arose. If set, used instead of DETE in the input-VAT annex of the return. |
| NL | SMALLINT |  | 0 |  |
| YR | computed: `(extract(year from dete))` |  |  | Computed: year of DETE. |
| IDDOCM | INTEGER |  |  | Warehouse document (M_DOCS.ID) that generated this finance document by automatic posting. |

### F_OPSD_YEAR_SEQ

Meant as the next free posting number (ZNR) per calendar year, but no procedure the program calls uses it: ZNR comes from the generators `F_YEAR00` … `F_YEAR30` (`SP_F_OPSD_GETNEXTNRFORYEARA_K`).

- PK: `YR`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| YR | INTEGER | NOT NULL |  |  |
| NEXTNR | INTEGER | NOT NULL |  |  |

### F_PERSONS

**Business partners** (customers, suppliers, employees for advance reports). CLID is a short user-chosen code. TP2 legal form (JP legal person / FP natural person).

- PK: `CLID`
- Referenced by: [F_BAL0](#f_bal0).CLID, [F_DOCS0](#f_docs0).CLID, [F_OPSD](#f_opsd).CLID, [F_OPSD](#f_opsd).CLID2, [F_PMT_TRFTRX](#f_pmt_trftrx).CLID
- Indices: `F_PERSONS_CLID` (CLID)
- C# dataset table(s): `klonsDataSet.Persons`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (39): `SP_F_CURRCHECK_01`, `SP_F_REP_APGR_01_CLID`, `SP_F_REP_APGR_01_CLID2`, `SP_F_REP_APGR_02_CLID`, `SP_F_REP_APGR_10_CLID`, `SP_F_REP_APGR_CUR_01_CLID`, `SP_F_REP_CURCHECK_01`, `SP_F_REP_CURRDIFF_01`, `SP_F_REP_DARZ_1`, `SP_F_REP_DARZ_3`, `SP_F_REP_DOKS_11`, `SP_F_REP_KG_11`, `SP_F_REP_KIEO_1`, `SP_F_REP_KIEO_21`, `SP_F_REP_KIZO_21`, `SP_F_REP_KORESP_11`, `SP_F_REP_KORESP_11_CLID`, `SP_F_REP_KORESP_11_CLID2`, `SP_F_REP_KORESP_11_CUR`, `SP_F_REP_PERS_11`, `SP_F_REP_PERS_12`, `SP_F_REP_PERS_13`, `SP_F_REP_PERS_14`, `SP_F_REP_PERS_15`, `SP_F_REP_PERS_16` …

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| CLID | VARCHAR(15) | NOT NULL |  |  |
| NAME | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| PVNREGNR | VARCHAR(15) |  |  |  |
| TP | VARCHAR(15) |  | 'KR' |  |
| TP2 | VARCHAR(5) |  | 'JP' |  |
| TP3 | VARCHAR(5) |  | 'Ir' |  |
| ADDR | VARCHAR(100) |  |  |  |
| ADDR2 | VARCHAR(100) |  |  |  |
| BANKID | VARCHAR(8) |  |  |  |
| BANK | VARCHAR(50) |  |  |  |
| BANKACC | VARCHAR(25) |  |  |  |
| PHONE | VARCHAR(10) |  |  |  |
| ATK | VARCHAR(6) |  |  |  |
| ACT | INTEGER |  | 1 |  |

### F_PERSONTYP

Partner categories.

- PK: `ID`
- 2 seed rows in the empty template DB
- Triggers: `TRIG_F_PERSONTYP_BI` (before insert)
- Indices: `F_PERSONTYP_ID` (ID), `F_PERSONTYP_IDX` (IDX)
- C# dataset table(s): `klonsDataSet.PersonTyp`
- Written by procedures (1): `SP_X_CLEAR_F`
- Read by procedures (1): `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDX | VARCHAR(15) | NOT NULL |  |  |
| NAME | VARCHAR(50) |  |  |  |

### F_PMT_ACCOUNTS

Company's own bank accounts used as payer accounts in payment orders.

- PK: `ID`
- FK `BANK` → [F_BANKS](#f_banks)
- Referenced by: [F_PMT_MSG](#f_pmt_msg).ACCOUNT
- Triggers: `F_PMT_ACCOUNTS_BI` (before insert)
- C# dataset table(s): `klonsDataSet.F_PMT_ACCOUNTS`
- Read by procedures (1): `SP_F_GEN_PMT_ACCOUNTS_ID`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| NAME | VARCHAR(50) | NOT NULL | '?' |  |
| BANK | VARCHAR(8) | NOT NULL |  |  |
| ACCOUNT | VARCHAR(21) | NOT NULL | '?' |  |

### F_PMT_MSG

Payment order **batch** (one file for internet-bank import): message id, payer account, count, total.

- PK: `ID`
- FK `ACCOUNT` → [F_PMT_ACCOUNTS](#f_pmt_accounts)
- Referenced by: [F_PMT_TRFTRX](#f_pmt_trftrx).IDMSG
- Triggers: `F_PMT_MSG_BI` (before insert)
- C# dataset table(s): `klonsDataSet.F_PMT_MSG`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| MSGID | INTEGER | NOT NULL |  | Running message number (from PARAMS PmtLastMsgId). |
| MSGIDSTR | VARCHAR(15) | NOT NULL |  | Formatted message id. |
| DT | TIMESTAMP | NOT NULL | LOCALTIMESTAMP |  |
| ACCOUNT | INTEGER | NOT NULL |  |  |
| CT | INTEGER | NOT NULL | 0 | Number of transfers. |
| TP | INTEGER | NOT NULL | 0 |  |
| AMOUNT | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 | Batch total. |
| DESCR | VARCHAR(200) |  |  |  |

### F_PMT_TRFTRX

Individual **credit transfers** inside a payment batch: payee partner, amount, details text.

- PK: `ID`
- FK `CLID` → [F_PERSONS](#f_persons)
- FK `IDMSG` → [F_PMT_MSG](#f_pmt_msg)
- Triggers: `F_PMT_TRFTRX_BI` (before insert)
- C# dataset table(s): `klonsDataSet.F_PMT_TRFTRX`
- Read by procedures (1): `SP_F_PMT_TRFTRX_SEL`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| IDMSG | INTEGER | NOT NULL |  |  |
| ID1 | INTEGER | NOT NULL | 0 |  |
| ID2 | INTEGER | NOT NULL | 0 |  |
| ID1STR | VARCHAR(15) |  |  |  |
| ID2STR | VARCHAR(15) |  |  |  |
| CLID | VARCHAR(15) | NOT NULL |  |  |
| AMOUNT | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| DETAILS | VARCHAR(70) | NOT NULL |  |  |

### F_TREM

Free-text notes keyed by AID (BLOB). Dataset adapter exists but no current C# use found.

- PK: `ID`
- Triggers: `TRIG_F_TREM_BI` (before insert)
- Indices: `F_TREM_ID` (ID), `F_TREM_IDA` (AID)
- C# dataset table(s): `klonsDataSet.TRem`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| AID | VARCHAR(20) |  |  |  |
| TEXT | BLOB |  |  |  |

### F_VW_OPS

Despite the VW_ prefix this is a *table* shape used as the result type of the posting-list filter procedures (SP_F_VWOPS_FILTER_*): F_OPS joined with document header and partner names. Not written by the application.

- C# dataset table(s): `klonsDataSet.vw_OPS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DOCID | INTEGER | NOT NULL |  |  |
| DETE | DATE | NOT NULL |  |  |
| NRX | VARCHAR(5) |  |  |  |
| ZNR | INTEGER | NOT NULL |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| DOCTYP2 | VARCHAR(10) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| CLID2 | VARCHAR(15) |  |  |  |
| NAME2 | VARCHAR(100) |  |  |  |
| REGNR2 | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| AC11 | VARCHAR(8) | NOT NULL |  |  |
| AC12 | VARCHAR(8) |  |  |  |
| AC13 | VARCHAR(5) |  |  |  |
| AC14 | VARCHAR(8) |  |  |  |
| AC15 | VARCHAR(5) |  |  |  |
| AC21 | VARCHAR(8) | NOT NULL |  |  |
| AC22 | VARCHAR(8) |  |  |  |
| AC23 | VARCHAR(5) |  |  |  |
| AC24 | VARCHAR(8) |  |  |  |
| AC25 | VARCHAR(5) |  |  |  |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| CUR | VARCHAR(3) | NOT NULL |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| QV | FLOAT |  |  |  |
| DESCR2 | VARCHAR(80) |  |  |  |

## Report scratch and temporary tables

Report procedures write intermediate rows here keyed by `SPID` (= `CURRENT_CONNECTION`), so several users can run reports at once; global temporary tables are emptied at commit.

### F_BALA21

Report scratch rows for computed statement line values (SPID-keyed).

- PK: `ID`
- Triggers: `TRIG_F_BALA21_BI` (before insert)
- Indices: `F_BALA21_BID` (BID), `F_BALA21_ID` (ID)
- C# dataset table(s): `klonsDataSet.BalA21`
- Read by procedures (1): `SP_X_GENIDS_F`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| BID | INTEGER |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_ROPS1A

Report scratch: document/posting lines for account statements and correspondence reports (SPID-keyed).

- PK: `ID`
- Triggers: `TRIG_F_ROPS1A_BI` (before insert)
- Indices: `F_ROPS1A_CLID` (CLID), `F_ROPS1A_CLID1` (CLID2), `F_ROPS1A_DID` (DID), `F_ROPS1A_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.ROps1a`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| DID | INTEGER |  |  |  |
| DETE | DATE |  |  |  |
| NRX | VARCHAR(5) |  |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCTYP1 | VARCHAR(10) |  |  |  |
| DOCTYP2 | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| CLID2 | VARCHAR(15) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| NAME2 | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| REGNR2 | VARCHAR(15) |  |  |  |
| B0 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| DESCR2 | VARCHAR(80) |  |  |  |
| AC1 | VARCHAR(8) |  |  |  |
| AC2 | VARCHAR(8) |  |  |  |
| SAC1 | VARCHAR(100) |  |  |  |
| SAC2 | VARCHAR(100) |  |  |  |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| CUR | VARCHAR(3) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| RAC | VARCHAR(8) |  |  |  |
| SDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| RAC2 | VARCHAR(8) |  |  |  |
| RAC3 | VARCHAR(5) |  |  |  |
| RAC4 | VARCHAR(8) |  |  |  |
| RAC5 | VARCHAR(5) |  |  |  |
| QV | FLOAT |  |  |  |
| ZNR | INTEGER |  |  |  |

### F_ROPS2A

Report scratch: per-account turnover with partner breakdown (opening B0, turnover SDB/SCR, totals).

- PK: `ID`
- Triggers: `TRIG_F_ROPS2A_BI` (before insert)
- Indices: `F_ROPS2A_AC` (AC), `F_ROPS2A_ID` (ID), `F_ROPS2A_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.ROps2a`, `klonsRepDataSet.ROps2a1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| AC | VARCHAR(8) |  |  |  |
| RAC | VARCHAR(8) |  |  |  |
| NAME | VARCHAR(150) |  |  |  |
| B0 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| TDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| TCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| NAME1 | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| RNAME | VARCHAR(150) |  |  |  |

### F_ROPS2B

Report scratch: per-account turnover without partner breakdown.

- PK: `ID`
- Triggers: `TRIG_F_ROPS2B_BI` (before insert)
- Indices: `F_ROPS2B_AC` (AC), `F_ROPS2B_ID` (ID), `F_ROPS2B_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.ROps2b`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| AC | VARCHAR(8) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| B0 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| TDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| TCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_ROPS3A

Report scratch: correspondence totals (account ↔ corresponding account).

- PK: `ID`
- Triggers: `TRIG_F_ROPS3A_BI` (before insert)
- Indices: `F_ROPS3A_ID` (ID)
- C# dataset table(s): `klonsRepDataSet.ROps3a`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| RAC | VARCHAR(8) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| SDB | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| SCR | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| AC1 | VARCHAR(8) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |

### F_TABLE1

Generic scratch table with untyped FIELDn columns.

- PK: `ID`
- Triggers: `TRIG_F_TABLE1_BI` (before insert)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| FIELD1 | VARCHAR(27) |  |  |  |
| FIELD2 | INTEGER |  |  |  |
| FIELD3 | VARCHAR(100) |  |  |  |
| FIELD4 | VARCHAR(100) |  |  |  |
| FIELD5 | INTEGER |  |  |  |
| FIELD6 | VARCHAR(100) |  |  |  |
| FIELD7 | VARCHAR(100) |  |  |  |
| FIELD8 | INTEGER |  |  |  |
| FIELD9 | VARCHAR(100) |  |  |  |
| FIELD10 | INTEGER |  |  |  |
| FIELD11 | INTEGER |  |  |  |
| FIELD12 | INTEGER |  |  |  |
| FIELD13 | FLOAT |  |  |  |
| FIELD14 | FLOAT |  |  |  |

### F_TREPA1

Report scratch: partner document balances (unpaid invoices / settlements).

- PK: `ID`
- Triggers: `TRIG_F_TREPA1_BI` (before insert)
- Indices: `F_TREPA1_ID` (ID), `F_TREPA1_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepA1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| I1 | VARCHAR(15) |  |  |  |
| NM | VARCHAR(100) |  |  |  |
| DT | DATE |  |  |  |
| ST | VARCHAR(6) |  |  |  |
| NR | VARCHAR(15) |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPAPAN

Report scratch: multi-dimension turnover (accounts, product, partner).

- PK: `ID`
- Triggers: `TRIG_F_TREPAPAN_BI` (before insert)
- Indices: `F_TREPAPAN_ID` (ID), `F_TREPAPAN_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepApAn`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| AC1 | VARCHAR(8) |  |  |  |
| AC2 | VARCHAR(8) |  |  |  |
| AC3 | VARCHAR(15) |  |  |  |
| AC4 | VARCHAR(15) |  |  |  |
| AC5 | VARCHAR(15) |  |  |  |
| CL | VARCHAR(15) |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPDARZ1

Report scratch: income/expense journal (darījumu žurnāls) lines with up to 18 amount columns.

- PK: `ID`
- Triggers: `TRIG_F_TREPDARZ1_BI` (before insert)
- Indices: `F_TREPDARZ1_AC1` (AC1), `F_TREPDARZ1_AC2` (AC2), `F_TREPDARZ1_CLID` (CLID), `F_TREPDARZ1_DID` (DID), `F_TREPDARZ1_ID` (ID), `F_TREPDARZ1_RID` (RID), `F_TREPDARZ1_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepDarz1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| DID | INTEGER |  |  |  |
| RID | INTEGER |  |  |  |
| DETE | DATE |  |  |  |
| NRX | VARCHAR(5) |  |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| DOCSTR | VARCHAR(200) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| AC1 | VARCHAR(8) |  |  |  |
| AC2 | VARCHAR(8) |  |  |  |
| AA | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A5 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A6 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A7 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A8 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A9 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A10 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A11 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A12 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A13 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A14 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A15 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A16 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A17 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A18 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPDARZ2

Report scratch: income/expense journal totals.

- PK: `ID`
- Triggers: `TRIG_F_TREPDARZ2_BI` (before insert)
- Indices: `F_TREPDARZ2_ID` (ID), `F_TREPDARZ2_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepDarz2`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| RID0 | INTEGER |  |  |  |
| A1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A5 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A6 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A7 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A8 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A9 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A10 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A11 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A12 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A13 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A14 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A15 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A16 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A17 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A18 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A19 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A20 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A21 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPDOCS1

Report scratch: strict-accounting forms used (series/number).

- PK: `ID`
- Triggers: `TRIG_F_TREPDOCS1_BI` (before insert)
- Indices: `F_TREPDOCS1_ID` (ID), `F_TREPDOCS1_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepDocs1`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| SR | VARCHAR(6) |  |  |  |
| NR | VARCHAR(9) |  |  |  |
| S1 | NUMERIC(15,4) |  |  |  |
| S2 | NUMERIC(15,4) |  |  |  |

### F_TREPDOCS2

Report scratch: strict-accounting forms ranges.

- PK: `ID`
- Triggers: `TRIG_F_TREPDOCS2_BI` (before insert)
- Indices: `F_TREPDOCS2_ID` (ID), `F_TREPDOCS2_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepDocs2`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| SR | VARCHAR(6) |  |  |  |
| NR1 | VARCHAR(9) |  |  |  |
| NR2 | VARCHAR(9) |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| VX | CHAR(1) |  |  |  |

### F_TREPDOCSS

Report scratch: document sums.

- PK: `ID`
- Triggers: `TRIG_F_TREPDOCSS_BI` (before insert)
- Indices: `F_TREPDOCSS_DID` (DID), `F_TREPDOCSS_ID` (ID), `F_TREPDOCSS_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepDocSS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| DID | INTEGER |  |  |  |
| S1 | NUMERIC(15,4) |  |  |  |
| S2 | NUMERIC(15,4) |  |  |  |
| S3 | NUMERIC(15,4) |  |  |  |

### F_TREPMT

Report scratch: turnover by month (12 debit + 12 credit columns).

- PK: `ID`
- Triggers: `TRIG_F_TREPMT_BI` (before insert)
- Indices: `F_TREPMT_ID` (ID), `F_TREPMT_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TRepMT`
- Written by procedures (3): `SP_F_REP_NPMT_14`, `SP_F_REP_NPMT_24`, `SP_F_REP_NPMT_44`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| AD | VARCHAR(3) |  |  |  |
| AC1 | VARCHAR(15) |  |  |  |
| AC2 | VARCHAR(15) |  |  |  |
| ACN1 | VARCHAR(100) |  |  |  |
| ACN2 | VARCHAR(100) |  |  |  |
| M1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M5 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M6 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M7 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M8 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M9 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M10 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M11 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| M12 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N3 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N4 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N5 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N6 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N7 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N8 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N9 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N10 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N11 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| N12 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| MT | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| NT | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPOPS

Report scratch copy of F_OPS shape.

- PK: `ID`
- C# dataset table(s): `klonsRepDataSet.TRepOPS`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DOCID | INTEGER | NOT NULL |  |  |
| DESCR | VARCHAR(50) |  |  |  |
| AC11 | VARCHAR(8) | NOT NULL |  |  |
| AC12 | VARCHAR(8) |  |  |  |
| AC13 | VARCHAR(5) |  |  |  |
| AC14 | VARCHAR(8) |  |  |  |
| AC15 | VARCHAR(5) |  |  |  |
| AC21 | VARCHAR(8) | NOT NULL |  |  |
| AC22 | VARCHAR(8) |  |  |  |
| AC23 | VARCHAR(5) |  |  |  |
| AC24 | VARCHAR(8) |  |  |  |
| AC25 | VARCHAR(5) |  |  |  |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| CUR | VARCHAR(3) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| QV | FLOAT |  |  |  |
| NL | SMALLINT |  |  |  |
| ZDT | TIMESTAMP |  |  |  |

### F_TREPOPSD

Report scratch copy of F_OPSD shape.

- PK: `ID`
- C# dataset table(s): `klonsRepDataSet.TRepOPSd`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DETE | DATE | NOT NULL |  |  |
| NRX | VARCHAR(5) |  |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| CLID2 | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL |  |  |
| OPT | INTEGER |  |  |  |
| ZNR | INTEGER |  |  |  |
| ZU | VARCHAR(20) |  |  |  |
| ZDT | TIMESTAMP |  |  |  |
| DT2 | DATE |  |  |  |
| NL | SMALLINT |  |  |  |
| YR | INTEGER |  |  |  |

### F_TREPPVNZ1

Report scratch: VAT journal lines.

- PK: `ID`
- Triggers: `TRIG_F_TREPPVNZ1_BI` (before insert)
- Indices: `F_TREPPVNZ1_CLID` (CLID), `F_TREPPVNZ1_DID` (DID), `F_TREPPVNZ1_ID` (ID), `F_TREPPVNZ1_SPID` (SPID)
- C# dataset table(s): `klonsRepDataSet.TREPPVNZ1`
- Read by procedures (1): `SP_F_REP_PVNZ_01`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| DID | INTEGER |  |  |  |
| RID | INTEGER |  |  |  |
| DETE | DATE |  |  |  |
| NRX | VARCHAR(5) |  |  |  |
| DOCTYP | VARCHAR(10) |  |  |  |
| DOCST | VARCHAR(6) |  |  |  |
| DOCNR | VARCHAR(15) |  |  |  |
| DOCSTR | VARCHAR(200) |  |  |  |
| CLID | VARCHAR(15) |  |  |  |
| NAME | VARCHAR(100) |  |  |  |
| REGNR | VARCHAR(15) |  |  |  |
| DESCR | VARCHAR(80) |  |  |  |
| AA | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A8 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A9 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A10 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A11 | VARCHAR(8) |  |  |  |
| A12 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A13 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A14 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A15 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A16 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A17 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A18 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A19 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A20 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A21 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A22 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A23 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A24 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A25 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A26 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A27 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A28 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A29 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A30 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |
| A31 | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TREPUDOCS

Report scratch: strict-accounting forms report.

- PK: `ID`
- Triggers: `TRIG_F_TREPUDOCS_BI` (before insert)
- Indices: `F_TREPUDOCS_ID` (ID), `F_TREPUDOCS_SPID` (SPID)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| LD | INTEGER |  |  |  |
| T0 | INTEGER |  |  |  |
| TT | VARCHAR(100) |  |  |  |
| T1 | CHAR(1) |  |  |  |
| T2 | CHAR(1) |  |  |  |
| T3 | CHAR(2) |  |  |  |
| DT1 | VARCHAR(27) |  |  |  |
| SR | VARCHAR(6) |  |  |  |
| CT | SMALLINT |  |  |  |
| N1 | VARCHAR(9) |  |  |  |
| N2 | VARCHAR(9) |  |  |  |
| S1 | FLOAT |  |  |  |
| S2 | FLOAT |  |  |  |

### F_TTEMP_BALA21

Global temporary table (rows vanish at commit): statement line values during calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `ID`
- Triggers: `TTEMP_BALA21_BI0` (before insert)
- Written by procedures (1): `SP_F_REP_BAL_12`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| AC | VARCHAR(8) |  |  |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| BID | INTEGER |  | 0 |  |
| SPID | computed: `(CURRENT_CONNECTION)` |  |  |  |

### F_TTEMP_BALAC

Global temporary table: account balances during statement calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `ID`
- Triggers: `TTEMP_BALAC_BI0` (before insert)
- Written by procedures (1): `SP_F_REP_BAL_12`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| BID | INTEGER |  | 0 |  |
| S1 | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| S2 | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| AC | VARCHAR(8) |  |  |  |
| SPID | computed: `(CURRENT_CONNECTION)` |  |  |  |

### F_TTEMP_BALMT1

Global temporary table: monthly balance calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `ID`
- Triggers: `TTEMP_BALMT1_BI` (before insert)
- Written by procedures (1): `SP_F_REP_BAL_22`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  | 0 |  |
| AC | VARCHAR(8) | NOT NULL |  |  |
| M0 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M1 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M2 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M3 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M4 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M5 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M6 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M7 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M8 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M9 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M10 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M11 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M12 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### F_TTEMP_BALMT2

Global temporary table: monthly balance calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `ID`
- Triggers: `TTEMP_BALMT2_BI` (before insert)
- Written by procedures (1): `SP_F_REP_BAL_22`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| SPID | INTEGER |  |  |  |
| BID | INTEGER | NOT NULL | 0 |  |
| M0 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M1 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M2 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M3 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M4 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M5 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M6 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M7 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M8 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M9 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M10 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M11 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |
| M12 | MONEY (NUMERIC(15,2) DEFAULT 0) | NOT NULL | 0 |  |

### F_TTEMP_DIFF2

Global temporary table: change-search comparison.

- Global temporary table (ON COMMIT DELETE ROWS)
- Written by procedures (1): `SP_F_DIFF_12`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| IDL1 | INTEGER |  |  |  |
| IDL2 | INTEGER |  |  |  |
| DOCID | INTEGER |  |  |  |
| ROWID | INTEGER |  |  |  |

### F_TTEMP_PVN1

Global temporary table: VAT declaration calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `ID`
- Triggers: `TTEMP_PVN1_BI` (before insert)
- Indices: `F_TTEMP_PVN1_IDX_DID` (DID)
- Written by procedures (3): `SP_F_REP_PVN_22`, `SP_F_REP_PVN_32`, `SP_F_REP_PVN_52`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| DID | INTEGER | NOT NULL |  |  |
| CLID | VARCHAR(15) |  |  |  |
| DOCTYP1 | VARCHAR(10) |  |  |  |
| DOCTYP2 | VARCHAR(10) |  |  |  |
| DOCTYPC | INTEGER |  |  |  |
| RAC5 | VARCHAR(8) |  |  |  |
| SUMM | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| PVN | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| SUMMC | MONEY (NUMERIC(15,2) DEFAULT 0) |  | 0 |  |
| CUR | VARCHAR(3) |  |  |  |
| ID | INTEGER | NOT NULL |  |  |
| SUMMDOC | MONEY (NUMERIC(15,2) DEFAULT 0) |  |  |  |

### F_TTEMP_PVN2

Global temporary table: VAT declaration calculation.

- Global temporary table (ON COMMIT DELETE ROWS)
- PK: `CLID`
- Written by procedures (2): `SP_F_REP_PVN_22`, `SP_F_REP_PVN_32`

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| CLID | VARCHAR(15) | NOT NULL |  |  |

### F_TUDOCLISTS

Strict-accounting form lists (header).

- PK: `ID`
- Triggers: `TRIG_F_TUDOCLISTS_BI` (before insert)
- Indices: `F_TUDOCLISTS_ID` (ID)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| T1 | CHAR(1) |  |  |  |
| DT1 | VARCHAR(27) |  |  |  |
| DT2 | VARCHAR(27) |  |  |  |

### F_TUDOCS

Strict-accounting forms register (series, numbers, counts).

- PK: `ID`
- Triggers: `TRIG_F_TUDOCS_BI` (before insert)
- Indices: `F_TUDOCLISTSTUDOCS` (LD), `F_TUDOCS_ID` (ID)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| LD | INTEGER |  |  |  |
| T1 | CHAR(1) |  |  |  |
| T2 | CHAR(1) |  |  |  |
| T3 | CHAR(1) |  |  |  |
| DT1 | VARCHAR(27) |  |  |  |
| SR | VARCHAR(6) |  |  |  |
| CT | SMALLINT |  |  |  |
| N1 | VARCHAR(9) |  |  |  |
| N2 | VARCHAR(9) |  |  |  |
| S1 | FLOAT |  |  |  |
| S2 | FLOAT |  |  |  |

### F_TUPDFIELDS

Field captions for update tools.

- PK: `ID`
- Indices: `F_TUPDFIELDS_ID` (ID)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | VARCHAR(20) | NOT NULL |  |  |
| TEXT | VARCHAR(50) |  |  |  |
| N | VARCHAR(3) |  |  |  |

### F_TUPVN1

VAT report scratch amounts per document.

- PK: `ID`
- Triggers: `TRIG_F_TUPVN1_BI` (before insert)
- Indices: `F_TUPVN1_DID` (DID), `F_TUPVN1_ID` (ID)

| Column | Type | Null | Default | Notes |
|---|---|---|---|---|
| ID | INTEGER | NOT NULL |  |  |
| DID | INTEGER |  |  |  |
| S | NUMERIC(15,4) |  |  |  |
| S1 | NUMERIC(15,4) |  |  |  |
| S2 | NUMERIC(15,4) |  |  |  |

## Stored procedures

#### SP_F_BAL0_IDA

- Out: `NEXTID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs

#### SP_F_BAL0_ID

- Out: `NEXTID INTEGER`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_BALA2_ID

- Out: `NEXTID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs, FormsF/Form_BilancesFormula.cs

#### SP_F_BALA3_ID

- Out: `NEXTID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs, FormsF/Form_BilancesFormula.cs

#### SP_F_CURRCHECK_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_CURRENCY, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Currency.cs

### SP_F_DIFF*

#### SP_F_DIFF_01

- In: `PDOCID INTEGER`
- Out: `IDL TYPE OF COLUMN F_LOPSD.IDL`; `ID TYPE OF COLUMN F_LOPSD.ID`; `ZDT TYPE OF COLUMN F_LOPSD.ZDT`; `DTLD TYPE OF COLUMN F_LOPSD.DTLD`; `ODT TYPE OF COLUMN F_LOPSD.ODT`; `USL TYPE OF COLUMN F_LOPSD.USL`; `DETE TYPE OF COLUMN F_LOPSD.DETE`; `NRX TYPE OF COLUMN F_LOPSD.NRX`; `ZNR TYPE OF COLUMN F_LOPSD.ZNR`; `DOCTYP TYPE OF COLUMN F_LOPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_LOPSD.DOCST`; `DOCNR TYPE OF COLUMN F_LOPSD.DOCNR`; `CLID TYPE OF COLUMN F_LOPSD.CLID`; `CLID2 TYPE OF COLUMN F_LOPSD.CLID2`; `DESCR TYPE OF COLUMN F_LOPSD.DESCR`; `SUMM TYPE OF COLUMN F_LOPSD.SUMM`; `PVN TYPE OF COLUMN F_LOPSD.PVN`; `ZU TYPE OF COLUMN F_LOPSD.ZU`; `TPL INTEGER`
- Reads: F_LOPSD, F_OPSD
- Used from C#: FormsF/Form_LogDoc.cs

#### SP_F_DIFF_02

- In: `PDOCID INTEGER`
- Out: `IDL TYPE OF COLUMN F_LOPS.IDL`; `DOCID TYPE OF COLUMN F_LOPS.DOCID`; `ID TYPE OF COLUMN F_LOPS.ID`; `DTL TYPE OF COLUMN F_LOPS.DTL`; `DTLD TYPE OF COLUMN F_LOPS.DTLD`; `ODT TYPE OF COLUMN F_LOPS.ODT`; `USL TYPE OF COLUMN F_LOPS.USL`; `AC11 TYPE OF COLUMN F_LOPS.AC11`; `AC12 TYPE OF COLUMN F_LOPS.AC12`; `AC13 TYPE OF COLUMN F_LOPS.AC13`; `AC14 TYPE OF COLUMN F_LOPS.AC14`; `AC15 TYPE OF COLUMN F_LOPS.AC15`; `AC21 TYPE OF COLUMN F_LOPS.AC21`; `AC22 TYPE OF COLUMN F_LOPS.AC22`; `AC23 TYPE OF COLUMN F_LOPS.AC23`; `AC24 TYPE OF COLUMN F_LOPS.AC24`; `AC25 TYPE OF COLUMN F_LOPS.AC25`; `SUMMC TYPE OF COLUMN F_LOPS.SUMMC`; `CUR TYPE OF COLUMN F_LOPS.CUR`; `SUMM TYPE OF COLUMN F_LOPS.SUMM`; `QV TYPE OF COLUMN F_LOPS.QV`; `TPL INTEGER`
- Reads: F_LOPS, F_OPS
- Used from C#: FormsF/Form_LogDoc.cs

#### SP_F_DIFF_11

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PDATE3 DATE`
- Out: `IDL1 TYPE OF COLUMN F_LOPSD.IDL`; `IDL2 TYPE OF COLUMN F_LOPS.IDL`; `DOCID TYPE OF COLUMN F_LOPSD.ID`; `ROWID TYPE OF COLUMN F_LOPS.ID`
- Reads: F_LOPS, F_LOPSD, F_OPS
- Called by: `SP_F_DIFF_12`

#### SP_F_DIFF_12

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PDATE3 DATE`; `PCLID VARCHAR(15)`; `PAC1 VARCHAR(8)`; `PAC2 VARCHAR(8)`; `PAC3 VARCHAR(5)`; `PAC4 VARCHAR(8)`; `PAC5 VARCHAR(5`
- Out: `TP INTEGER`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `ROWID TYPE OF COLUMN F_OPS.ID`; `DOCDTL TIMESTAMP`; `DOCDTLD TIMESTAMP`; `DOCODT TIMESTAMP`; `ROWDTL TIMESTAMP`; `ROWDTLD TIMESTAMP`; `ROWODT TIMESTAMP`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `DOCTYP2 TYPE OF COLUMN F_DOCTYP.ID1`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `DOCSUMM TYPE OF COLUMN F_OPSD.SUMM`; `DOCPVN TYPE OF COLUMN F_OPSD.PVN`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `DESCR2 TYPE OF COLUMN F_OPS.DESCR`
- Writes: F_TTEMP_DIFF2
- Reads: F_LOPS, F_LOPSD, F_OPS, F_OPSD
- Calls: `SP_F_DIFF_11`
- Used from C#: FormsF/Form_LogDiff.cs

#### SP_F_DOCS0_ID

- Out: `NEXTID INTEGER`
- Used from C#: FormsF/Form_Docs0.cs

#### SP_F_FIXLOPSODT

- Writes: F_LOPS, F_LOPSD
- Reads: F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_FIXOPSDATES

- Writes: F_OPS
- Reads: F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_GEN_PMT_ACCOUNTS_ID

- Out: `ID INTEGER`
- Reads: F_PMT_ACCOUNTS
- Used from C#: ClassesF/DataTasksF.cs

#### SP_F_GEN_PMT_MSG_ID

- Out: `ID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs

#### SP_F_GEN_PMT_TRFTRX_ID

- Out: `ID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs

### SP_F_LINKEDDOCS*

#### SP_F_LINKEDDOCS_1

- In: `PSD DATE`; `PED DATE`; `PCLID VARCHAR(15)`; `PDOCNR VARCHAR(15`
- Out: `ID INTEGER`; `DETE DATE`; `CLID VARCHAR(15)`; `DOCTYP VARCHAR(10)`; `DOCST VARCHAR(6)`; `DOCNR VARCHAR(15)`; `DESCR VARCHAR(80)`; `SUMM NUMERIC(15,4)`; `PVN NUMERIC(15,4`
- Reads: F_ACP21, F_DOCS0, F_OPS, F_OPSD
- Used from C#: FormsF/Form_LinkedDocs.cs

#### SP_F_LINKEDDOCS_2

- In: `PSD DATE`; `PED DATE`; `PCLID VARCHAR(15)`; `PDOCNR VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Reads: F_OPS, F_OPSD
- Used from C#: FormsF/Form_LinkedDocs.cs

#### SP_F_OPS_IDK

- In: `PK INTEGER`
- Out: `NEXTID INTEGER`
- Used from C#: Forms_sys/Form_Import.cs

#### SP_F_OPSD_IDK

- In: `PK INTEGER`
- Out: `NEXTID INTEGER`
- Used from C#: Forms_sys/Form_Import.cs

#### SP_F_OPSD_DELETE

- In: `ORIGINAL_ID INTEGER`; `ORIGINAL_DATE DATE`; `ISNULL_NRX INTEGER`; `ORIGINAL_NRX VARCHAR(5)`; `ISNULL_DOCTYP INTEGER`; `ORIGINAL_DOCTYP VARCHAR(10)`; `ISNULL_DOCST INTEGER`; `ORIGINAL_DOCST VARCHAR(6)`; `ISNULL_DOCNR INTEGER`; `ORIGINAL_DOCNR VARCHAR(15)`; `ISNULL_CLID INTEGER`; `ORIGINAL_CLID VARCHAR(15)`; `ISNULL_CLID2 INTEGER`; `ORIGINAL_CLID2 VARCHAR(15)`; `ISNULL_DESCR INTEGER`; `ORIGINAL_DESCR VARCHAR(80)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_PVN NUMERIC(15,4)`; `ORIGINAL_ZNR INTEGER`; `ISNULL_ZU INTEGER`; `ORIGINAL_ZU VARCHAR(20)`; `ISNULL_ZDT INTEGER`; `ORIGINAL_ZDT TIMESTAMP`; `ISNULL_DT2 INTEGER`; `ORIGINAL_DT2 DATE`
- Writes: F_OPSD
- Calls: `SP_F_OPSD_DELETE_LOG`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPSD_DELETE_LOG

- In: `ID INTEGER`; `USR VARCHAR(15)`; `ORIGINAL_DATE DATE`; `ORIGINAL_NRX VARCHAR(5)`; `ORIGINAL_DOCTYP VARCHAR(10)`; `ORIGINAL_DOCST VARCHAR(6)`; `ORIGINAL_DOCNR VARCHAR(15)`; `ORIGINAL_CLID VARCHAR(15)`; `ORIGINAL_CLID2 VARCHAR(15)`; `ORIGINAL_DESCR VARCHAR(80)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_PVN NUMERIC(15,4)`; `ORIGINAL_ZNR INTEGER`; `ORIGINAL_ZDT TIMESTAMP`
- Writes: F_LOPSD
- Called by: `SP_F_OPSD_DELETE`

#### SP_F_OPSD_FILTER_AND

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPSD.ID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `SUMM TYPE OF COLUMN F_OPSD.SUMM`; `PVN TYPE OF COLUMN F_OPSD.PVN`; `OPT TYPE OF COLUMN F_OPSD.OPT`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `ZU TYPE OF COLUMN F_OPSD.ZU`; `ZDT TYPE OF COLUMN F_OPSD.ZDT`; `DT2 TYPE OF COLUMN F_OPSD.DT2`; `YR TYPE OF COLUMN F_OPSD.YR`; `NL TYPE OF COLUMN F_OPSD.NL`; `IDDOCM TYPE OF COLUMN F_OPSD.IDDOCM`
- Reads: F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

#### SP_F_OPSD_FILTER_OR

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPSD.ID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `SUMM TYPE OF COLUMN F_OPSD.SUMM`; `PVN TYPE OF COLUMN F_OPSD.PVN`; `OPT TYPE OF COLUMN F_OPSD.OPT`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `ZU TYPE OF COLUMN F_OPSD.ZU`; `ZDT TYPE OF COLUMN F_OPSD.ZDT`; `DT2 TYPE OF COLUMN F_OPSD.DT2`; `YR TYPE OF COLUMN F_OPSD.YR`; `NL TYPE OF COLUMN F_OPSD.NL`; `IDDOCM TYPE OF COLUMN F_OPSD.IDDOCM`
- Reads: F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

### SP_F_OPSD_GETNEXTNRFORYEARA*

#### SP_F_OPSD_GETNEXTNRFORYEARA

- In: `YR INTEGER`
- Out: `NEXTNR INTEGER`
- Calls: `SP_F_OPSD_GETNEXTNRFORYEARA_K`
- Used from C#: ClassesF/DataTasksF.cs, FormsM/FormM_DocFin.cs

#### SP_F_OPSD_GETNEXTNRFORYEARA_K

- In: `YR INTEGER`; `PK INTEGER`
- Out: `NEXTNR INTEGER`
- Called by: `SP_F_OPSD_GETNEXTNRFORYEARA`, `SP_X_GENIDS_F`
- Used from C#: Forms_sys/Form_Import.cs

#### SP_F_OPSD_ID

- Out: `NEXTID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs, FormsM/FormM_DocFin.cs

#### SP_F_OPSD_INSERT

- In: `PID INTEGER`; `PDETE DATE`; `PNRX VARCHAR(5)`; `PDOCTYP VARCHAR(10)`; `PDOCST VARCHAR(6)`; `PDOCNR VARCHAR(15)`; `PCLID VARCHAR(15)`; `PCLID2 VARCHAR(15)`; `PDESCR VARCHAR(80)`; `PSUMM NUMERIC(15,4)`; `PPVN NUMERIC(15,4)`; `POPT INTEGER`; `PZNR INTEGER`; `PZU VARCHAR(20)`; `PZDT TIMESTAMP`; `PDT2 DATE`; `PNL SMALLINT`; `PIDDOCM INTEGER`
- Out: `ID TYPE OF COLUMN F_OPSD.ID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `SUMM TYPE OF COLUMN F_OPSD.SUMM`; `PVN TYPE OF COLUMN F_OPSD.PVN`; `OPT TYPE OF COLUMN F_OPSD.OPT`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `ZU TYPE OF COLUMN F_OPSD.ZU`; `ZDT TYPE OF COLUMN F_OPSD.ZDT`; `DT2 TYPE OF COLUMN F_OPSD.DT2`; `YR TYPE OF COLUMN F_OPSD.YR`; `NL TYPE OF COLUMN F_OPSD.NL`; `IDDOCM TYPE OF COLUMN F_OPSD.IDDOCM`
- Writes: F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPSD_UPDATE

- In: `PDETE DATE`; `PNRX VARCHAR(5)`; `PDOCTYP VARCHAR(10)`; `PDOCST VARCHAR(6)`; `PDOCNR VARCHAR(15)`; `PCLID VARCHAR(15)`; `PCLID2 VARCHAR(15)`; `PDESCR VARCHAR(80)`; `PSUMM NUMERIC(15,4)`; `PPVN NUMERIC(15,4)`; `POPT INTEGER`; `PZNR INTEGER`; `PZU VARCHAR(20)`; `PZDT TIMESTAMP`; `PDT2 DATE`; `PNL SMALLINT`; `ORIGINAL_ID INTEGER`; `ORIGINAL_DATE DATE`; `ISNULL_NRX INTEGER`; `ORIGINAL_NRX VARCHAR(5)`; `ISNULL_DOCTYP INTEGER`; `ORIGINAL_DOCTYP VARCHAR(10)`; `ISNULL_DOCST INTEGER`; `ORIGINAL_DOCST VARCHAR(6)`; `ISNULL_DOCNR INTEGER`; `ORIGINAL_DOCNR VARCHAR(15)`; `ISNULL_CLID INTEGER`; `ORIGINAL_CLID VARCHAR(15)`; `ISNULL_CLID2 INTEGER`; `ORIGINAL_CLID2 VARCHAR(15)`; `ISNULL_DESCR INTEGER`; `ORIGINAL_DESCR VARCHAR(80)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_PVN NUMERIC(15,4)`; `ISNULL_OPT INTEGER`; `ORIGINAL_OPT INTEGER`; `ORIGINAL_ZNR INTEGER`; `ISNULL_ZU INTEGER`; `ORIGINAL_ZU VARCHAR(20)`; `ISNULL_ZDT INTEGER`; `ORIGINAL_ZDT TIMESTAMP`; `ISNULL_DT2 INTEGER`; `ORIGINAL_DT2 DATE`; `ISNULL_NL INTEGER`; `ORIGINAL_NL SMALLINT`; `ISNULL_YR INTEGER`; `ORIGINAL_YR INTEGER`; `PID INTEGER`
- Out: `ID TYPE OF COLUMN F_OPSD.ID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `SUMM TYPE OF COLUMN F_OPSD.SUMM`; `PVN TYPE OF COLUMN F_OPSD.PVN`; `OPT TYPE OF COLUMN F_OPSD.OPT`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `ZU TYPE OF COLUMN F_OPSD.ZU`; `ZDT TYPE OF COLUMN F_OPSD.ZDT`; `DT2 TYPE OF COLUMN F_OPSD.DT2`; `YR TYPE OF COLUMN F_OPSD.YR`; `NL TYPE OF COLUMN F_OPSD.NL`
- Writes: F_OPSD
- Calls: `SP_F_OPSD_UPDATE_LOG`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPSD_UPDATE_LOG

- In: `ID INTEGER`; `USR VARCHAR(15)`; `ORIGINAL_DATE DATE`; `ORIGINAL_NRX VARCHAR(5)`; `ORIGINAL_DOCTYP VARCHAR(10)`; `ORIGINAL_DOCST VARCHAR(6)`; `ORIGINAL_DOCNR VARCHAR(15)`; `ORIGINAL_CLID VARCHAR(15)`; `ORIGINAL_CLID2 VARCHAR(15)`; `ORIGINAL_DESCR VARCHAR(80)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_PVN NUMERIC(15,4)`; `ORIGINAL_ZNR INTEGER`; `ORIGINAL_ZDT TIMESTAMP`
- Writes: F_LOPSD
- Called by: `SP_F_OPSD_UPDATE`

#### SP_F_OPS_DELETE

- In: `ORIGINAL_ID INTEGER`; `ORIGINAL_DOCID INTEGER`; `ISNULL_DESCR INTEGER`; `ORIGINAL_DESCR VARCHAR(50)`; `ORIGINAL_AC11 VARCHAR(8)`; `ISNULL_AC12 INTEGER`; `ORIGINAL_AC12 VARCHAR(8)`; `ISNULL_AC13 INTEGER`; `ORIGINAL_AC13 VARCHAR(5)`; `ISNULL_AC14 INTEGER`; `ORIGINAL_AC14 VARCHAR(8)`; `ISNULL_AC15 INTEGER`; `ORIGINAL_AC15 VARCHAR(5)`; `ORIGINAL_AC21 VARCHAR(8)`; `ISNULL_AC22 INTEGER`; `ORIGINAL_AC22 VARCHAR(8)`; `ISNULL_AC23 INTEGER`; `ORIGINAL_AC23 VARCHAR(5)`; `ISNULL_AC24 INTEGER`; `ORIGINAL_AC24 VARCHAR(8)`; `ISNULL_AC25 INTEGER`; `ORIGINAL_AC25 VARCHAR(5)`; `ORIGINAL_SUMMC NUMERIC(15,4)`; `ORIGINAL_CUR VARCHAR(3)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ISNULL_QV INTEGER`; `ORIGINAL_QV FLOAT`; `ISNULL_ZDT INTEGER`; `ORIGINAL_ZDT TIMESTAMP`
- Writes: F_OPS
- Calls: `SP_F_OPS_DELETE_LOG`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPS_DELETE_LOG

- In: `ID INTEGER`; `USR VARCHAR(15)`; `ORIGINAL_DOCID INTEGER`; `ORIGINAL_AC11 VARCHAR(8)`; `ORIGINAL_AC12 VARCHAR(8)`; `ORIGINAL_AC13 VARCHAR(5)`; `ORIGINAL_AC14 VARCHAR(8)`; `ORIGINAL_AC15 VARCHAR(5)`; `ORIGINAL_AC21 VARCHAR(8)`; `ORIGINAL_AC22 VARCHAR(8)`; `ORIGINAL_AC23 VARCHAR(5)`; `ORIGINAL_AC24 VARCHAR(8)`; `ORIGINAL_AC25 VARCHAR(5)`; `ORIGINAL_SUMMC NUMERIC(15,4)`; `ORIGINAL_CUR VARCHAR(3)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_QV FLOAT`; `ORIGINAL_ZDT TIMESTAMP`
- Writes: F_LOPS
- Called by: `SP_F_OPS_DELETE`

#### SP_F_OPS_FILTER_AND

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Reads: F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

#### SP_F_OPS_FILTER_OR

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Reads: F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

#### SP_F_OPS_ID

- Out: `NEXTID INTEGER`
- Used from C#: ClassesF/DataTasksF.cs, FormsF/Form_Bal0.cs, FormsM/FormM_DocFin.cs

#### SP_F_OPS_INSERT

- In: `PID INTEGER`; `PDOCID INTEGER`; `PDESCR VARCHAR(50)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PSUMMC NUMERIC(15,4)`; `PCUR VARCHAR(3)`; `PSUMM NUMERIC(15,4)`; `PQV FLOAT`; `PNL SMALLINT`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Writes: F_OPS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPS_UPDATE

- In: `PDOCID INTEGER`; `PDESCR VARCHAR(50)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PSUMMC NUMERIC(15,4)`; `PCUR VARCHAR(3)`; `PSUMM NUMERIC(15,4)`; `PQV FLOAT`; `PNL SMALLINT`; `ORIGINAL_ID INTEGER`; `ORIGINAL_DOCID INTEGER`; `ISNULL_DESCR INTEGER`; `ORIGINAL_DESCR VARCHAR(50)`; `ORIGINAL_AC11 VARCHAR(8)`; `ISNULL_AC12 INTEGER`; `ORIGINAL_AC12 VARCHAR(8)`; `ISNULL_AC13 INTEGER`; `ORIGINAL_AC13 VARCHAR(5)`; `ISNULL_AC14 INTEGER`; `ORIGINAL_AC14 VARCHAR(8)`; `ISNULL_AC15 INTEGER`; `ORIGINAL_AC15 VARCHAR(5)`; `ORIGINAL_AC21 VARCHAR(8)`; `ISNULL_AC22 INTEGER`; `ORIGINAL_AC22 VARCHAR(8)`; `ISNULL_AC23 INTEGER`; `ORIGINAL_AC23 VARCHAR(5)`; `ISNULL_AC24 INTEGER`; `ORIGINAL_AC24 VARCHAR(8)`; `ISNULL_AC25 INTEGER`; `ORIGINAL_AC25 VARCHAR(5)`; `ORIGINAL_SUMMC NUMERIC(15,4)`; `ORIGINAL_CUR VARCHAR(3)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ISNULL_QV INTEGER`; `ORIGINAL_QV FLOAT`; `ISNULL_NL INTEGER`; `ORIGINAL_NL SMALLINT`; `ISNULL_ZDT INTEGER`; `ORIGINAL_ZDT TIMESTAMP`; `PID INTEGER`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Writes: F_OPS
- Calls: `SP_F_OPS_UPDATE_LOG`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_OPS_UPDATE_LOG

- In: `ID INTEGER`; `USR VARCHAR(15)`; `ORIGINAL_DOCID INTEGER`; `ORIGINAL_AC11 VARCHAR(8)`; `ORIGINAL_AC12 VARCHAR(8)`; `ORIGINAL_AC13 VARCHAR(5)`; `ORIGINAL_AC14 VARCHAR(8)`; `ORIGINAL_AC15 VARCHAR(5)`; `ORIGINAL_AC21 VARCHAR(8)`; `ORIGINAL_AC22 VARCHAR(8)`; `ORIGINAL_AC23 VARCHAR(5)`; `ORIGINAL_AC24 VARCHAR(8)`; `ORIGINAL_AC25 VARCHAR(5)`; `ORIGINAL_SUMMC NUMERIC(15,4)`; `ORIGINAL_CUR VARCHAR(3)`; `ORIGINAL_SUMM NUMERIC(15,4)`; `ORIGINAL_QV FLOAT`; `ORIGINAL_ZDT TIMESTAMP`
- Writes: F_LOPS
- Called by: `SP_F_OPS_UPDATE`

#### SP_F_PMT_TRFTRX_SEL

- In: `PIDMSG INTEGER`
- Out: `ID INTEGER`; `IDMSG INTEGER`; `ID1 INTEGER`; `ID2 INTEGER`; `ID1STR VARCHAR(15)`; `ID2STR VARCHAR(15)`; `CLID VARCHAR(15)`; `AMOUNT NUMERIC(15,2)`; `DETAILS VARCHAR(70`
- Reads: F_PMT_TRFTRX
- Used from C#: ClassesF/DataLoader.cs

#### SP_F_REKINS_11

- In: `PDID INTEGER`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DESCR TYPE OF COLUMN F_OPS.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `NL TYPE OF COLUMN F_OPS.NL`; `ZDT TYPE OF COLUMN F_OPS.ZDT`
- Reads: F_OPS
- Used from C#: FormsF_rep/FormRep_Rekins2.cs, FormsF_rep/FormRep_RekinsPZ1.cs

### SP_F_REP_APGR*

#### SP_F_REP_APGR_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: Classes/ReportHelper.cs, FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_APGR_02

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_APGR_10

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_REP_APGR_11

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Apgr1.cs, FormsF_rep/FormRep_Bilance.cs

#### SP_F_REP_APGR_21

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PACLEN INTEGER`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Apgr1.cs

#### SP_F_REP_APGR_CUR_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_F_REP_APGR_01*

#### SP_F_REP_APGR_01_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_APGR_01_CLID2

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_AvNor.cs

#### SP_F_REP_APGR_02_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_APGR_10_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_REP_APGR_CUR_01_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(8)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Currency.cs

### SP_F_REP_APGR_DZ*

#### SP_F_REP_APGR_DZ_11

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP23, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrDZ.cs

#### SP_F_REP_APGR_DZ_12

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_ACP23, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrDZ.cs

### SP_F_REP_APGR_FULL*

#### SP_F_REP_APGR_FULL_11

- In: `SDT DATE`; `EDT DATE`; `PAC1 VARCHAR(8)`; `PAC2 VARCHAR(8)`; `PAC3 VARCHAR(5)`; `PAC4 VARCHAR(8)`; `PAC5 VARCHAR(5)`; `PCLID VARCHAR(15)`; `PXAC1 INTEGER`; `PXAC2 INTEGER`; `PXAC3 INTEGER`; `PXAC4 INTEGER`; `PXAC5 INTEGER`; `PXCLID INTEGER`
- Out: `ID TYPE OF COLUMN F_TREPAPAN.ID`; `SPID TYPE OF COLUMN F_TREPAPAN.SPID`; `AC1 TYPE OF COLUMN F_TREPAPAN.AC1`; `AC2 TYPE OF COLUMN F_TREPAPAN.AC2`; `AC3 TYPE OF COLUMN F_TREPAPAN.AC3`; `AC4 TYPE OF COLUMN F_TREPAPAN.AC4`; `AC5 TYPE OF COLUMN F_TREPAPAN.AC5`; `CL TYPE OF COLUMN F_TREPAPAN.CL`; `S1 TYPE OF COLUMN F_TREPAPAN.S1`; `S2 TYPE OF COLUMN F_TREPAPAN.S2`; `S3 TYPE OF COLUMN F_TREPAPAN.S3`; `S4 TYPE OF COLUMN F_TREPAPAN.S4`
- Reads: F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrFull.cs

#### SP_F_REP_APGR_FULL_12

- In: `SDT DATE`; `EDT DATE`; `PAC1 VARCHAR(8)`; `PAC2 VARCHAR(8)`; `PAC3 VARCHAR(5)`; `PAC4 VARCHAR(8)`; `PAC5 VARCHAR(5)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPAPAN.ID`; `SPID TYPE OF COLUMN F_TREPAPAN.SPID`; `AC1 TYPE OF COLUMN F_TREPAPAN.AC1`; `AC2 TYPE OF COLUMN F_TREPAPAN.AC2`; `AC3 TYPE OF COLUMN F_TREPAPAN.AC3`; `AC4 TYPE OF COLUMN F_TREPAPAN.AC4`; `AC5 TYPE OF COLUMN F_TREPAPAN.AC5`; `CL TYPE OF COLUMN F_TREPAPAN.CL`; `S1 TYPE OF COLUMN F_TREPAPAN.S1`; `S2 TYPE OF COLUMN F_TREPAPAN.S2`; `S3 TYPE OF COLUMN F_TREPAPAN.S3`; `S4 TYPE OF COLUMN F_TREPAPAN.S4`
- Reads: F_OPS, F_OPSD
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

### SP_F_REP_APGR_MT*

#### SP_F_REP_APGR_MT_11

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrMT.cs

#### SP_F_REP_APGR_MT_12

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP24, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrMT.cs

#### SP_F_REP_APGR_MT_21

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP24, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrMT.cs

#### SP_F_REP_APGR_MT_22

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP24, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrMT.cs

### SP_F_REP_APGR_NP*

#### SP_F_REP_APGR_NP_11

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrNP.cs

#### SP_F_REP_APGR_NP_12

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PACLEN INTEGER`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_ApgrNP.cs

### SP_F_REP_BAL*

#### SP_F_REP_BAL_11

- In: `SDT DATE`; `EDT DATE`
- Out: `AC VARCHAR(8)`; `S1 MONEY`; `S2 MONEY`
- Reads: F_BAL0, F_OPS, F_OPSD
- Called by: `SP_F_REP_BAL_12`

#### SP_F_REP_BAL_12

- In: `SDT DATE`; `EDT DATE`; `PBALID VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_BALA21.ID`; `SPID TYPE OF COLUMN F_BALA21.SPID`; `BID TYPE OF COLUMN F_BALA21.BID`; `S1 TYPE OF COLUMN F_BALA21.S1`; `S2 TYPE OF COLUMN F_BALA21.S2`
- Writes: F_TTEMP_BALA21, F_TTEMP_BALAC
- Reads: F_BALA1, F_BALA2, F_BALA3
- Calls: `SP_F_REP_BAL_11`
- Used from C#: FormsF_rep/FormRep_Bilance.cs

#### SP_F_REP_BAL_13

- In: `PBALID VARCHAR(10`
- Out: `AC TYPE OF COLUMN F_ACP21.AC`; `NAME TYPE OF COLUMN F_ACP21.NAME`; `ID1 TYPE OF COLUMN F_ACP21.ID1`; `ID2 TYPE OF COLUMN F_ACP21.ID2`
- Reads: F_ACP21, F_BALA1, F_BALA2, F_BALA3
- Used from C#: FormsF/Form_BilancesFormula.cs

#### SP_F_REP_BAL_21

- In: `SDT DATE`; `EDT DATE`
- Out: `AC VARCHAR(8)`; `M0 MONEY`; `M1 MONEY`; `M2 MONEY`; `M3 MONEY`; `M4 MONEY`; `M5 MONEY`; `M6 MONEY`; `M7 MONEY`; `M8 MONEY`; `M9 MONEY`; `M10 MONEY`; `M11 MONEY`; `M12 MONEY`
- Reads: F_BAL0, F_OPS, F_OPSD
- Called by: `SP_F_REP_BAL_22`

#### SP_F_REP_BAL_22

- In: `SDT DATE`; `EDT DATE`; `PBALID VARCHAR(10`
- Out: `ID INTEGER`; `SPID INTEGER`; `BID INTEGER`; `M0 MONEY`; `M1 MONEY`; `M2 MONEY`; `M3 MONEY`; `M4 MONEY`; `M5 MONEY`; `M6 MONEY`; `M7 MONEY`; `M8 MONEY`; `M9 MONEY`; `M10 MONEY`; `M11 MONEY`; `M12 MONEY`
- Writes: F_TTEMP_BALMT1, F_TTEMP_BALMT2
- Reads: F_BALA1, F_BALA2, F_BALA3
- Calls: `SP_F_REP_BAL_21`
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_REP_CURCHECK_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(8)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_CURRENCY, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_REP_CURRDIFF_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(8)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Currency.cs

### SP_F_REP_DARZ*

#### SP_F_REP_DARZ_1

- In: `SDT DATE`; `EDT DATE`; `PAC1 TYPE OF COLUMN F_OPS.AC11`; `PAC3 TYPE OF COLUMN F_OPS.AC13`
- Out: `ID TYPE OF COLUMN F_TREPDARZ1.ID`; `SPID TYPE OF COLUMN F_TREPDARZ1.SPID`; `DID TYPE OF COLUMN F_TREPDARZ1.DID`; `RID TYPE OF COLUMN F_TREPDARZ1.RID`; `DETE TYPE OF COLUMN F_TREPDARZ1.DETE`; `NRX TYPE OF COLUMN F_TREPDARZ1.NRX`; `DOCTYP TYPE OF COLUMN F_TREPDARZ1.DOCTYP`; `DOCST TYPE OF COLUMN F_TREPDARZ1.DOCST`; `DOCNR TYPE OF COLUMN F_TREPDARZ1.DOCNR`; `CLID TYPE OF COLUMN F_TREPDARZ1.CLID`; `NAME TYPE OF COLUMN F_TREPDARZ1.NAME`; `REGNR TYPE OF COLUMN F_TREPDARZ1.REGNR`; `DESCR TYPE OF COLUMN F_TREPDARZ1.DESCR`; `AC1 TYPE OF COLUMN F_TREPDARZ1.AC1`; `AC2 TYPE OF COLUMN F_TREPDARZ1.AC2`; `AA TYPE OF COLUMN F_TREPDARZ1.AA`; `A1 TYPE OF COLUMN F_TREPDARZ1.A1`; `A2 TYPE OF COLUMN F_TREPDARZ1.A2`; `A3 TYPE OF COLUMN F_TREPDARZ1.A3`; `A4 TYPE OF COLUMN F_TREPDARZ1.A4`; `A5 TYPE OF COLUMN F_TREPDARZ1.A5`; `A6 TYPE OF COLUMN F_TREPDARZ1.A6`; `A7 TYPE OF COLUMN F_TREPDARZ1.A7`; `A8 TYPE OF COLUMN F_TREPDARZ1.A8`; `A9 TYPE OF COLUMN F_TREPDARZ1.A9`; `A10 TYPE OF COLUMN F_TREPDARZ1.A10`; `A11 TYPE OF COLUMN F_TREPDARZ1.A11`; `A12 TYPE OF COLUMN F_TREPDARZ1.A12`; `A13 TYPE OF COLUMN F_TREPDARZ1.A13`; `A14 TYPE OF COLUMN F_TREPDARZ1.A14`; `A15 TYPE OF COLUMN F_TREPDARZ1.A15`; `A16 TYPE OF COLUMN F_TREPDARZ1.A16`; `A17 TYPE OF COLUMN F_TREPDARZ1.A17`; `A18 TYPE OF COLUMN F_TREPDARZ1.A18`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Darz1.cs

#### SP_F_REP_DARZ_2

- In: `SDT DATE`; `EDT DATE`; `PAC1 TYPE OF COLUMN F_OPS.AC11`; `PAC3 TYPE OF COLUMN F_OPS.AC13`
- Out: `ID TYPE OF COLUMN F_TREPDARZ2.ID`; `SPID TYPE OF COLUMN F_TREPDARZ2.SPID`; `RID0 TYPE OF COLUMN F_TREPDARZ2.RID0`; `A1 TYPE OF COLUMN F_TREPDARZ2.A1`; `A2 TYPE OF COLUMN F_TREPDARZ2.A2`; `A3 TYPE OF COLUMN F_TREPDARZ2.A3`; `A4 TYPE OF COLUMN F_TREPDARZ2.A4`; `A5 TYPE OF COLUMN F_TREPDARZ2.A5`; `A6 TYPE OF COLUMN F_TREPDARZ2.A6`; `A7 TYPE OF COLUMN F_TREPDARZ2.A7`; `A8 TYPE OF COLUMN F_TREPDARZ2.A8`; `A9 TYPE OF COLUMN F_TREPDARZ2.A9`; `A10 TYPE OF COLUMN F_TREPDARZ2.A10`; `A11 TYPE OF COLUMN F_TREPDARZ2.A11`; `A12 TYPE OF COLUMN F_TREPDARZ2.A12`; `A13 TYPE OF COLUMN F_TREPDARZ2.A13`; `A14 TYPE OF COLUMN F_TREPDARZ2.A14`; `A15 TYPE OF COLUMN F_TREPDARZ2.A15`; `A16 TYPE OF COLUMN F_TREPDARZ2.A16`; `A17 TYPE OF COLUMN F_TREPDARZ2.A17`; `A18 TYPE OF COLUMN F_TREPDARZ2.A18`; `A19 TYPE OF COLUMN F_TREPDARZ2.A19`; `A20 TYPE OF COLUMN F_TREPDARZ2.A20`; `A21 TYPE OF COLUMN F_TREPDARZ2.A21`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Darz1.cs

#### SP_F_REP_DARZ_3

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPDARZ1.ID`; `SPID TYPE OF COLUMN F_TREPDARZ1.SPID`; `DID TYPE OF COLUMN F_TREPDARZ1.DID`; `RID TYPE OF COLUMN F_TREPDARZ1.RID`; `DETE TYPE OF COLUMN F_TREPDARZ1.DETE`; `NRX TYPE OF COLUMN F_TREPDARZ1.NRX`; `DOCTYP TYPE OF COLUMN F_TREPDARZ1.DOCTYP`; `DOCST TYPE OF COLUMN F_TREPDARZ1.DOCST`; `DOCNR TYPE OF COLUMN F_TREPDARZ1.DOCNR`; `CLID TYPE OF COLUMN F_TREPDARZ1.CLID`; `NAME TYPE OF COLUMN F_TREPDARZ1.NAME`; `REGNR TYPE OF COLUMN F_TREPDARZ1.REGNR`; `DESCR TYPE OF COLUMN F_TREPDARZ1.DESCR`; `AC1 TYPE OF COLUMN F_TREPDARZ1.AC1`; `AC2 TYPE OF COLUMN F_TREPDARZ1.AC2`; `AA TYPE OF COLUMN F_TREPDARZ1.AA`; `A1 TYPE OF COLUMN F_TREPDARZ1.A1`; `A2 TYPE OF COLUMN F_TREPDARZ1.A2`; `A3 TYPE OF COLUMN F_TREPDARZ1.A3`; `A4 TYPE OF COLUMN F_TREPDARZ1.A4`; `A5 TYPE OF COLUMN F_TREPDARZ1.A5`; `A6 TYPE OF COLUMN F_TREPDARZ1.A6`; `A7 TYPE OF COLUMN F_TREPDARZ1.A7`; `A8 TYPE OF COLUMN F_TREPDARZ1.A8`; `A9 TYPE OF COLUMN F_TREPDARZ1.A9`; `A10 TYPE OF COLUMN F_TREPDARZ1.A10`; `A11 TYPE OF COLUMN F_TREPDARZ1.A11`; `A12 TYPE OF COLUMN F_TREPDARZ1.A12`; `A13 TYPE OF COLUMN F_TREPDARZ1.A13`; `A14 TYPE OF COLUMN F_TREPDARZ1.A14`; `A15 TYPE OF COLUMN F_TREPDARZ1.A15`; `A16 TYPE OF COLUMN F_TREPDARZ1.A16`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Darz1.cs

#### SP_F_REP_DARZ_4

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPDARZ2.ID`; `SPID TYPE OF COLUMN F_TREPDARZ2.SPID`; `RID0 TYPE OF COLUMN F_TREPDARZ2.RID0`; `A1 TYPE OF COLUMN F_TREPDARZ2.A1`; `A2 TYPE OF COLUMN F_TREPDARZ2.A2`; `A3 TYPE OF COLUMN F_TREPDARZ2.A3`; `A4 TYPE OF COLUMN F_TREPDARZ2.A4`; `A5 TYPE OF COLUMN F_TREPDARZ2.A5`; `A6 TYPE OF COLUMN F_TREPDARZ2.A6`; `A7 TYPE OF COLUMN F_TREPDARZ2.A7`; `A8 TYPE OF COLUMN F_TREPDARZ2.A8`; `A9 TYPE OF COLUMN F_TREPDARZ2.A9`; `A10 TYPE OF COLUMN F_TREPDARZ2.A10`; `A11 TYPE OF COLUMN F_TREPDARZ2.A11`; `A12 TYPE OF COLUMN F_TREPDARZ2.A12`; `A13 TYPE OF COLUMN F_TREPDARZ2.A13`; `A14 TYPE OF COLUMN F_TREPDARZ2.A14`; `A15 TYPE OF COLUMN F_TREPDARZ2.A15`; `A16 TYPE OF COLUMN F_TREPDARZ2.A16`; `A17 TYPE OF COLUMN F_TREPDARZ2.A17`; `A18 TYPE OF COLUMN F_TREPDARZ2.A18`; `A19 TYPE OF COLUMN F_TREPDARZ2.A19`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Darz1.cs

#### SP_F_REP_DOKS_11

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10)`; `PANDOR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF/Form_OpsFilter.cs

#### SP_F_REP_KG_11

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_KasesGr.cs

### SP_F_REP_KIEO*

#### SP_F_REP_KIEO_1

- In: `PDID INTEGER`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF/Form_Docs.cs

#### SP_F_REP_KIEO_21

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_KasesGr.cs

#### SP_F_REP_KIZO_21

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_KasesGr.cs

### SP_F_REP_KORESP*

#### SP_F_REP_KORESP_01

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_KORESP_02

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_KORESP_11

- In: `PSD DATE`; `PED DATE`; `PAC VARCHAR(8`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Koresp.cs

### SP_F_REP_KORESP_01*

#### SP_F_REP_KORESP_01_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_KORESP_01_CLID2

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_AvNor.cs

#### SP_F_REP_KORESP_01_CUR

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Currency.cs

#### SP_F_REP_KORESP_02_CLID

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS3A.ID`; `SPID TYPE OF COLUMN F_ROPS3A.SPID`; `RAC TYPE OF COLUMN F_ROPS3A.RAC`; `NAME TYPE OF COLUMN F_ROPS3A.NAME`; `SDB TYPE OF COLUMN F_ROPS3A.SDB`; `SCR TYPE OF COLUMN F_ROPS3A.SCR`; `AC1 TYPE OF COLUMN F_ROPS3A.AC1`; `CLID TYPE OF COLUMN F_ROPS3A.CLID`
- Reads: F_ACP21, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_Koresp.cs

### SP_F_REP_KORESP_11*

#### SP_F_REP_KORESP_11_CLID

- In: `PSD DATE`; `PED DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Koresp.cs

#### SP_F_REP_KORESP_11_CLID2

- In: `PSD DATE`; `PED DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_AvNor.cs

#### SP_F_REP_KORESP_11_CUR

- In: `PSD DATE`; `PED DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15)`; `PCUR VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Currency.cs

### SP_F_REP_NPMT*

#### SP_F_REP_NPMT_11

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_14`

#### SP_F_REP_NPMT_12

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_14`

#### SP_F_REP_NPMT_13

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_14`, `SP_F_REP_NPMT_24`

#### SP_F_REP_NPMT_14

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Writes: F_TREPMT
- Calls: `SP_F_REP_NPMT_11`, `SP_F_REP_NPMT_12`, `SP_F_REP_NPMT_13`
- Used from C#: FormsF_rep/FormRep_NPMT.cs

#### SP_F_REP_NPMT_21

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP24, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_24`

#### SP_F_REP_NPMT_22

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP24, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_24`

#### SP_F_REP_NPMT_24

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Writes: F_TREPMT
- Calls: `SP_F_REP_NPMT_13`, `SP_F_REP_NPMT_21`, `SP_F_REP_NPMT_22`
- Used from C#: FormsF_rep/FormRep_NPMT.cs

#### SP_F_REP_NPMT_31

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP23, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_NPMT.cs

#### SP_F_REP_NPMT_41

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP23, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_44`

#### SP_F_REP_NPMT_42

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP23, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_44`

#### SP_F_REP_NPMT_43

- In: `SDT DATE`; `EDT DATE`; `PAD VARCHAR(3`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Reads: F_ACP21, F_ACP23, F_BAL0, F_OPS, F_OPSD
- Called by: `SP_F_REP_NPMT_44`

#### SP_F_REP_NPMT_44

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPMT.ID`; `SPID TYPE OF COLUMN F_TREPMT.SPID`; `AD TYPE OF COLUMN F_TREPMT.AD`; `AC1 TYPE OF COLUMN F_TREPMT.AC1`; `AC2 TYPE OF COLUMN F_TREPMT.AC2`; `ACN1 TYPE OF COLUMN F_TREPMT.ACN1`; `ACN2 TYPE OF COLUMN F_TREPMT.ACN2`; `M1 TYPE OF COLUMN F_TREPMT.M1`; `M2 TYPE OF COLUMN F_TREPMT.M2`; `M3 TYPE OF COLUMN F_TREPMT.M3`; `M4 TYPE OF COLUMN F_TREPMT.M4`; `M5 TYPE OF COLUMN F_TREPMT.M5`; `M6 TYPE OF COLUMN F_TREPMT.M6`; `M7 TYPE OF COLUMN F_TREPMT.M7`; `M8 TYPE OF COLUMN F_TREPMT.M8`; `M9 TYPE OF COLUMN F_TREPMT.M9`; `M10 TYPE OF COLUMN F_TREPMT.M10`; `M11 TYPE OF COLUMN F_TREPMT.M11`; `M12 TYPE OF COLUMN F_TREPMT.M12`; `N1 TYPE OF COLUMN F_TREPMT.N1`; `N2 TYPE OF COLUMN F_TREPMT.N2`; `N3 TYPE OF COLUMN F_TREPMT.N3`; `N4 TYPE OF COLUMN F_TREPMT.N4`; `N5 TYPE OF COLUMN F_TREPMT.N5`; `N6 TYPE OF COLUMN F_TREPMT.N6`; `N7 TYPE OF COLUMN F_TREPMT.N7`; `N8 TYPE OF COLUMN F_TREPMT.N8`; `N9 TYPE OF COLUMN F_TREPMT.N9`; `N10 TYPE OF COLUMN F_TREPMT.N10`; `N11 TYPE OF COLUMN F_TREPMT.N11`; `N12 TYPE OF COLUMN F_TREPMT.N12`; `MT TYPE OF COLUMN F_TREPMT.MT`; `NT TYPE OF COLUMN F_TREPMT.NT`
- Writes: F_TREPMT
- Calls: `SP_F_REP_NPMT_41`, `SP_F_REP_NPMT_42`, `SP_F_REP_NPMT_43`
- Used from C#: FormsF_rep/FormRep_NPMT.cs

### SP_F_REP_PERS*

#### SP_F_REP_PERS_11

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_12

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP21, F_BAL0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_13

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPA1.ID`; `SPID TYPE OF COLUMN F_TREPA1.SPID`; `I1 TYPE OF COLUMN F_TREPA1.I1`; `NM TYPE OF COLUMN F_TREPA1.NM`; `DT TYPE OF COLUMN F_TREPA1.DT`; `ST TYPE OF COLUMN F_TREPA1.ST`; `NR TYPE OF COLUMN F_TREPA1.NR`; `S1 TYPE OF COLUMN F_TREPA1.S1`; `S2 TYPE OF COLUMN F_TREPA1.S2`; `S3 TYPE OF COLUMN F_TREPA1.S3`; `S4 TYPE OF COLUMN F_TREPA1.S4`
- Reads: F_ACP21, F_DOCS0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_14

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPA1.ID`; `SPID TYPE OF COLUMN F_TREPA1.SPID`; `I1 TYPE OF COLUMN F_TREPA1.I1`; `NM TYPE OF COLUMN F_TREPA1.NM`; `DT TYPE OF COLUMN F_TREPA1.DT`; `ST TYPE OF COLUMN F_TREPA1.ST`; `NR TYPE OF COLUMN F_TREPA1.NR`; `S1 TYPE OF COLUMN F_TREPA1.S1`; `S2 TYPE OF COLUMN F_TREPA1.S2`; `S3 TYPE OF COLUMN F_TREPA1.S3`; `S4 TYPE OF COLUMN F_TREPA1.S4`
- Reads: F_ACP21, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_15

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPA1.ID`; `SPID TYPE OF COLUMN F_TREPA1.SPID`; `I1 TYPE OF COLUMN F_TREPA1.I1`; `NM TYPE OF COLUMN F_TREPA1.NM`; `DT TYPE OF COLUMN F_TREPA1.DT`; `ST TYPE OF COLUMN F_TREPA1.ST`; `NR TYPE OF COLUMN F_TREPA1.NR`; `S1 TYPE OF COLUMN F_TREPA1.S1`; `S2 TYPE OF COLUMN F_TREPA1.S2`; `S3 TYPE OF COLUMN F_TREPA1.S3`; `S4 TYPE OF COLUMN F_TREPA1.S4`
- Reads: F_ACP21, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_16

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPA1.ID`; `SPID TYPE OF COLUMN F_TREPA1.SPID`; `I1 TYPE OF COLUMN F_TREPA1.I1`; `NM TYPE OF COLUMN F_TREPA1.NM`; `DT TYPE OF COLUMN F_TREPA1.DT`; `ST TYPE OF COLUMN F_TREPA1.ST`; `NR TYPE OF COLUMN F_TREPA1.NR`; `S1 TYPE OF COLUMN F_TREPA1.S1`; `S2 TYPE OF COLUMN F_TREPA1.S2`; `S3 TYPE OF COLUMN F_TREPA1.S3`; `S4 TYPE OF COLUMN F_TREPA1.S4`
- Reads: F_ACP21, F_DOCS0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

#### SP_F_REP_PERS_17

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PCLID VARCHAR(15`
- Out: `ID TYPE OF COLUMN F_TREPA1.ID`; `SPID TYPE OF COLUMN F_TREPA1.SPID`; `AC TYPE OF COLUMN F_OPS.AC11`; `I1 TYPE OF COLUMN F_TREPA1.I1`; `NM TYPE OF COLUMN F_TREPA1.NM`; `DT TYPE OF COLUMN F_TREPA1.DT`; `ST TYPE OF COLUMN F_TREPA1.ST`; `NR TYPE OF COLUMN F_TREPA1.NR`; `S1 TYPE OF COLUMN F_TREPA1.S1`; `S2 TYPE OF COLUMN F_TREPA1.S2`; `S3 TYPE OF COLUMN F_TREPA1.S3`; `S4 TYPE OF COLUMN F_TREPA1.S4`
- Reads: F_ACP21, F_DOCS0, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_Persons.cs

### SP_F_REP_PVN*

#### SP_F_REP_PVN_10

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_ROPS2A.ID`; `SPID TYPE OF COLUMN F_ROPS2A.SPID`; `AC TYPE OF COLUMN F_ROPS2A.AC`; `RAC TYPE OF COLUMN F_ROPS2A.RAC`; `NAME TYPE OF COLUMN F_ROPS2A.NAME`; `B0 TYPE OF COLUMN F_ROPS2A.B0`; `SDB TYPE OF COLUMN F_ROPS2A.SDB`; `SCR TYPE OF COLUMN F_ROPS2A.SCR`; `TDB TYPE OF COLUMN F_ROPS2A.TDB`; `TCR TYPE OF COLUMN F_ROPS2A.TCR`; `CLID TYPE OF COLUMN F_ROPS2A.CLID`; `NAME1 TYPE OF COLUMN F_ROPS2A.NAME1`; `REGNR TYPE OF COLUMN F_ROPS2A.REGNR`; `RNAME TYPE OF COLUMN F_ROPS2A.RNAME`
- Reads: F_ACP25, F_OPS, F_OPSD
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs, FormsF_rep/FormRep_PVNKops.cs

#### SP_F_REP_PVN_21

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `DID TYPE OF COLUMN F_TTEMP_PVN1.DID`; `CLID TYPE OF COLUMN F_TTEMP_PVN1.CLID`; `DOCTYP1 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP2`; `DOCTYPC TYPE OF COLUMN F_TTEMP_PVN1.DOCTYPC`; `RAC5 TYPE OF COLUMN F_TTEMP_PVN1.RAC5`; `SUMM TYPE OF COLUMN F_TTEMP_PVN1.SUMM`; `PVN TYPE OF COLUMN F_TTEMP_PVN1.PVN`; `SUMMC TYPE OF COLUMN F_TTEMP_PVN1.SUMMC`; `CUR TYPE OF COLUMN F_TTEMP_PVN1.CUR`
- Reads: F_ACPVN, F_OPS, F_OPSD
- Called by: `SP_F_REP_PVN_22`, `SP_F_REP_PVN_CHECK_01`

#### SP_F_REP_PVN_22

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Writes: F_TTEMP_PVN1, F_TTEMP_PVN2
- Reads: F_DOCTYP, F_OPSD, F_PERSONS
- Calls: `SP_F_REP_PVN_21`
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs

#### SP_F_REP_PVN_31

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `DID TYPE OF COLUMN F_TTEMP_PVN1.DID`; `CLID TYPE OF COLUMN F_TTEMP_PVN1.CLID`; `DOCTYP1 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP2`; `DOCTYPC TYPE OF COLUMN F_TTEMP_PVN1.DOCTYPC`; `RAC5 TYPE OF COLUMN F_TTEMP_PVN1.RAC5`; `SUMM TYPE OF COLUMN F_TTEMP_PVN1.SUMM`; `PVN TYPE OF COLUMN F_TTEMP_PVN1.PVN`; `SUMMC TYPE OF COLUMN F_TTEMP_PVN1.SUMMC`; `CUR TYPE OF COLUMN F_TTEMP_PVN1.CUR`
- Reads: F_ACPVN, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Called by: `SP_F_REP_PVN_32`, `SP_F_REP_PVN_CHECK_02`

#### SP_F_REP_PVN_32

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Writes: F_TTEMP_PVN1, F_TTEMP_PVN2
- Reads: F_OPSD, F_PERSONS
- Calls: `SP_F_REP_PVN_31`
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs

#### SP_F_REP_PVN_41

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACPVN, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs

#### SP_F_REP_PVN_42

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACPVN, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs

#### SP_F_REP_PVN_51

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `DID TYPE OF COLUMN F_TTEMP_PVN1.DID`; `CLID TYPE OF COLUMN F_TTEMP_PVN1.CLID`; `DOCTYP1 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_TTEMP_PVN1.DOCTYP2`; `DOCTYPC TYPE OF COLUMN F_TTEMP_PVN1.DOCTYPC`; `RAC5 TYPE OF COLUMN F_TTEMP_PVN1.RAC5`; `SUMM TYPE OF COLUMN F_TTEMP_PVN1.SUMM`; `PVN TYPE OF COLUMN F_TTEMP_PVN1.PVN`; `SUMMC TYPE OF COLUMN F_TTEMP_PVN1.SUMMC`; `CUR TYPE OF COLUMN F_TTEMP_PVN1.CUR`
- Reads: F_ACPVN, F_OPS, F_OPSD
- Called by: `SP_F_REP_PVN_52`

#### SP_F_REP_PVN_52

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `RG2 MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Writes: F_TTEMP_PVN1
- Reads: F_DOCTYP, F_OPSD, F_PERSONS
- Calls: `SP_F_REP_PVN_51`
- Used from C#: FormsF_rep/FormRep_PVNDekl.cs

#### SP_F_REP_PVNZ_01

- In: `SDT DATE`; `EDT DATE`
- Out: `ID TYPE OF COLUMN F_TREPPVNZ1.ID`; `SPID TYPE OF COLUMN F_TREPPVNZ1.SPID`; `DID TYPE OF COLUMN F_TREPPVNZ1.DID`; `RID TYPE OF COLUMN F_TREPPVNZ1.RID`; `DETE TYPE OF COLUMN F_TREPPVNZ1.DETE`; `NRX TYPE OF COLUMN F_TREPPVNZ1.NRX`; `DOCTYP TYPE OF COLUMN F_TREPPVNZ1.DOCTYP`; `DOCST TYPE OF COLUMN F_TREPPVNZ1.DOCST`; `DOCNR TYPE OF COLUMN F_TREPPVNZ1.DOCNR`; `DOCSTR TYPE OF COLUMN F_TREPPVNZ1.DOCSTR`; `CLID TYPE OF COLUMN F_TREPPVNZ1.CLID`; `NAME TYPE OF COLUMN F_TREPPVNZ1.NAME`; `REGNR TYPE OF COLUMN F_TREPPVNZ1.REGNR`; `DESCR TYPE OF COLUMN F_TREPPVNZ1.DESCR`; `AA TYPE OF COLUMN F_TREPPVNZ1.AA`; `A8 TYPE OF COLUMN F_TREPPVNZ1.A8`; `A9 TYPE OF COLUMN F_TREPPVNZ1.A9`; `A10 TYPE OF COLUMN F_TREPPVNZ1.A10`; `A11 TYPE OF COLUMN F_TREPPVNZ1.A11`; `A12 TYPE OF COLUMN F_TREPPVNZ1.A12`; `A13 TYPE OF COLUMN F_TREPPVNZ1.A13`; `A14 TYPE OF COLUMN F_TREPPVNZ1.A14`; `A15 TYPE OF COLUMN F_TREPPVNZ1.A15`; `A16 TYPE OF COLUMN F_TREPPVNZ1.A16`; `A17 TYPE OF COLUMN F_TREPPVNZ1.A17`; `A18 TYPE OF COLUMN F_TREPPVNZ1.A18`; `A19 TYPE OF COLUMN F_TREPPVNZ1.A19`; `A20 TYPE OF COLUMN F_TREPPVNZ1.A20`; `A21 TYPE OF COLUMN F_TREPPVNZ1.A21`; `A22 TYPE OF COLUMN F_TREPPVNZ1.A22`; `A23 TYPE OF COLUMN F_TREPPVNZ1.A23`; `A24 TYPE OF COLUMN F_TREPPVNZ1.A24`; `A25 TYPE OF COLUMN F_TREPPVNZ1.A25`; `A26 TYPE OF COLUMN F_TREPPVNZ1.A26`; `A27 TYPE OF COLUMN F_TREPPVNZ1.A27`; `A28 TYPE OF COLUMN F_TREPPVNZ1.A28`; `A29 TYPE OF COLUMN F_TREPPVNZ1.A29`; `A30 TYPE OF COLUMN F_TREPPVNZ1.A30`; `A31 TYPE OF COLUMN F_TREPPVNZ1.A31`
- Reads: F_ACPVN, F_DOCTYP, F_OPS, F_OPSD, F_PERSONS, F_TREPPVNZ1
- Used from C#: FormsF_rep/FormRep_PVNZ1.cs

### SP_F_REP_PVN_CHECK*

#### SP_F_REP_PVN_CHECK_01

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `LIKME MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPSD, F_PERSONS
- Calls: `SP_F_REP_PVN_21`
- Used from C#: FormsF_rep/FormRep_PVNCheck.cs

#### SP_F_REP_PVN_CHECK_02

- In: `PSD DATE`; `PED DATE`; `RG1 MONEY`; `LIKME MONEY`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_DOCTYP, F_OPSD, F_PERSONS
- Calls: `SP_F_REP_PVN_31`
- Used from C#: FormsF_rep/FormRep_PVNCheck.cs

### SP_F_REP_SKAIDRA*

#### SP_F_REP_SKAIDRA_01

- In: `SDT DATE`; `EDT DATE`; `PSUMM NUMERIC(14,5)`; `PPERTYP VARCHAR(5`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_SkaidraNauda.cs

#### SP_F_REP_SKAIDRA_02

- In: `SDT DATE`; `EDT DATE`; `PSUMM NUMERIC(14,5)`; `PPERTYP VARCHAR(5`
- Out: `ID TYPE OF COLUMN F_ROPS1A.ID`; `SPID TYPE OF COLUMN F_ROPS1A.SPID`; `DID TYPE OF COLUMN F_ROPS1A.DID`; `DETE TYPE OF COLUMN F_ROPS1A.DETE`; `NRX TYPE OF COLUMN F_ROPS1A.NRX`; `DOCTYP TYPE OF COLUMN F_ROPS1A.DOCTYP`; `DOCTYP1 TYPE OF COLUMN F_ROPS1A.DOCTYP1`; `DOCTYP2 TYPE OF COLUMN F_ROPS1A.DOCTYP2`; `DOCST TYPE OF COLUMN F_ROPS1A.DOCST`; `DOCNR TYPE OF COLUMN F_ROPS1A.DOCNR`; `CLID TYPE OF COLUMN F_ROPS1A.CLID`; `CLID2 TYPE OF COLUMN F_ROPS1A.CLID2`; `NAME TYPE OF COLUMN F_ROPS1A.NAME`; `NAME2 TYPE OF COLUMN F_ROPS1A.NAME2`; `REGNR TYPE OF COLUMN F_ROPS1A.REGNR`; `REGNR2 TYPE OF COLUMN F_ROPS1A.REGNR2`; `B0 TYPE OF COLUMN F_ROPS1A.B0`; `DESCR TYPE OF COLUMN F_ROPS1A.DESCR`; `DESCR2 TYPE OF COLUMN F_ROPS1A.DESCR2`; `AC1 TYPE OF COLUMN F_ROPS1A.AC1`; `AC2 TYPE OF COLUMN F_ROPS1A.AC2`; `SAC1 TYPE OF COLUMN F_ROPS1A.SAC1`; `SAC2 TYPE OF COLUMN F_ROPS1A.SAC2`; `SUMMC TYPE OF COLUMN F_ROPS1A.SUMMC`; `CUR TYPE OF COLUMN F_ROPS1A.CUR`; `SUMM TYPE OF COLUMN F_ROPS1A.SUMM`; `PVN TYPE OF COLUMN F_ROPS1A.PVN`; `RAC TYPE OF COLUMN F_ROPS1A.RAC`; `SDB TYPE OF COLUMN F_ROPS1A.SDB`; `SCR TYPE OF COLUMN F_ROPS1A.SCR`; `RAC2 TYPE OF COLUMN F_ROPS1A.RAC2`; `RAC3 TYPE OF COLUMN F_ROPS1A.RAC3`; `RAC4 TYPE OF COLUMN F_ROPS1A.RAC4`; `RAC5 TYPE OF COLUMN F_ROPS1A.RAC5`; `QV TYPE OF COLUMN F_ROPS1A.QV`; `ZNR TYPE OF COLUMN F_ROPS1A.ZNR`
- Reads: F_ACP21, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF_rep/FormRep_SkaidraNauda.cs

#### SP_F_RESET_YEAR_GEN

- _No caller found by static search (C#, other procedures, triggers). May be built dynamically, called from a report, or unused._

#### SP_F_SET_KIEONR

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PNR INTEGER`
- Writes: F_OPSD
- Reads: F_OPS
- Used from C#: FormsF_rep/FormRep_KasesGr.cs

#### SP_F_SET_KIZONR

- In: `SDT DATE`; `EDT DATE`; `PAC VARCHAR(8)`; `PNR INTEGER`
- Writes: F_OPSD
- Reads: F_OPS
- Used from C#: FormsF_rep/FormRep_KasesGr.cs

#### SP_F_SET_USERNAME

- In: `USERNAME VARCHAR(15`
- Used from C#: Classes/KlonsData.cs

#### SP_F_VWOPS_FILTER_AND

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `DOCTYP2 TYPE OF COLUMN F_DOCTYP.ID1`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `NAME TYPE OF COLUMN F_PERSONS.NAME`; `REGNR TYPE OF COLUMN F_PERSONS.REGNR`; `PVNREGNR TYPE OF COLUMN F_PERSONS.PVNREGNR`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `NAME2 TYPE OF COLUMN F_PERSONS.NAME`; `REGNR2 TYPE OF COLUMN F_PERSONS.REGNR`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `DESCR2 TYPE OF COLUMN F_OPS.DESCR`
- Reads: F_DOCTYP, F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

#### SP_F_VWOPS_FILTER_OR

- In: `PDATE1 DATE`; `PDATE2 DATE`; `PTEXT VARCHAR(50)`; `PCLID VARCHAR(15)`; `PAC11 VARCHAR(8)`; `PAC12 VARCHAR(8)`; `PAC13 VARCHAR(5)`; `PAC14 VARCHAR(8)`; `PAC15 VARCHAR(5)`; `PAC21 VARCHAR(8)`; `PAC22 VARCHAR(8)`; `PAC23 VARCHAR(5)`; `PAC24 VARCHAR(8)`; `PAC25 VARCHAR(5)`; `PDOCGR VARCHAR(10`
- Out: `ID TYPE OF COLUMN F_OPS.ID`; `DOCID TYPE OF COLUMN F_OPS.DOCID`; `DETE TYPE OF COLUMN F_OPSD.DETE`; `NRX TYPE OF COLUMN F_OPSD.NRX`; `ZNR TYPE OF COLUMN F_OPSD.ZNR`; `DOCTYP TYPE OF COLUMN F_OPSD.DOCTYP`; `DOCST TYPE OF COLUMN F_OPSD.DOCST`; `DOCNR TYPE OF COLUMN F_OPSD.DOCNR`; `DOCTYP2 TYPE OF COLUMN F_DOCTYP.ID1`; `CLID TYPE OF COLUMN F_OPSD.CLID`; `NAME TYPE OF COLUMN F_PERSONS.NAME`; `REGNR TYPE OF COLUMN F_PERSONS.REGNR`; `PVNREGNR TYPE OF COLUMN F_PERSONS.PVNREGNR`; `CLID2 TYPE OF COLUMN F_OPSD.CLID2`; `NAME2 TYPE OF COLUMN F_PERSONS.NAME`; `REGNR2 TYPE OF COLUMN F_PERSONS.REGNR`; `DESCR TYPE OF COLUMN F_OPSD.DESCR`; `AC11 TYPE OF COLUMN F_OPS.AC11`; `AC12 TYPE OF COLUMN F_OPS.AC12`; `AC13 TYPE OF COLUMN F_OPS.AC13`; `AC14 TYPE OF COLUMN F_OPS.AC14`; `AC15 TYPE OF COLUMN F_OPS.AC15`; `AC21 TYPE OF COLUMN F_OPS.AC21`; `AC22 TYPE OF COLUMN F_OPS.AC22`; `AC23 TYPE OF COLUMN F_OPS.AC23`; `AC24 TYPE OF COLUMN F_OPS.AC24`; `AC25 TYPE OF COLUMN F_OPS.AC25`; `SUMMC TYPE OF COLUMN F_OPS.SUMMC`; `CUR TYPE OF COLUMN F_OPS.CUR`; `SUMM TYPE OF COLUMN F_OPS.SUMM`; `QV TYPE OF COLUMN F_OPS.QV`; `DESCR2 TYPE OF COLUMN F_OPS.DESCR`
- Reads: F_DOCTYP, F_DOCTYPA, F_DOCTYPB, F_OPS, F_OPSD, F_PERSONS
- Used from C#: FormsF/Form_Docs.cs, FormsF/Form_OpsFilter.cs

#### SP_F_ZDT_OPSD_SET

- In: `ID INTEGER`; `ZDT TIMESTAMP`
- Writes: F_OPSD
- Used from C#: Classes/DatasetImporter.cs

#### SP_F_ZDT_OPS_SET

- In: `ID INTEGER`; `ZDT TIMESTAMP`
- Writes: F_OPS
- Used from C#: Classes/DatasetImporter.cs
