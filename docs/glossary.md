# Glossary

The UI, the database and many identifiers in Klons2 are in Latvian. This list covers the terms and
abbreviations a developer meets in the code. Entries are grouped by area.

## General accounting

| Term | Meaning | Where it appears |
|---|---|---|
| Dokuments | Accounting document (journal entry header) | `F_OPSD`, `OPSd` dataset table |
| Kontējums | Posting: one debit/credit pair with amount | `F_OPS`, `OPS` |
| Grāmatojums, grāmatojuma nr. | Booking; posting number assigned per year | `F_OPSD.ZNR` |
| Debets (D, Db) / Kredīts (K, Cr) | Debit / credit | column suffixes `…1x` = debit, `…2x` = credit; `SDB`/`SCR`, `TDB`/`TCR` in reports |
| Konts, kontu plāns | Account, chart of accounts | `F_ACP21` |
| Apgrozījums | Turnover (sum of debits/credits in a period) | `SP_F_REP_APGR_*`, `FormRep_Apgr*` |
| Atlikums, sākuma atlikums | Balance, opening balance | `F_BAL0`, `B0` columns |
| Saldo | Balance (net) | reports |
| Bilance | Balance sheet | `F_BALA*`, `FormRep_Bilance` |
| PZA – peļņas un zaudējumu aprēķins | Profit & loss statement | balance formulas |
| Naudas plūsma (NP) | Cash flow | `AC12/AC22`, `SP_F_REP_NPMT_*`, `FormRep_ApgrNP` |
| Korespondence | Account correspondence (which accounts were posted against which) | `SP_F_REP_KORESP_*` |
| Darījumu žurnāls (DZ, Darz) | Income/expense journal of natural-person taxpayers | `F_TREPDARZ*`, `FormRep_Darz1` |
| Avansa norēķins (AvNor) | Advance report (employee spending company money) | `FormRep_AvNor` |
| Kases grāmata (KG) | Cash book | `FormRep_KasesGr`, `SP_F_REP_KG_11` |
| KIeO / KIzO | Cash receipt order / cash payment order | `SP_F_SET_KIEONR`, `Report_KIEO_1` |
| Debitori / Kreditori | Debtors (receivables) / creditors (payables) | accounts 2310 / 5310 |
| Neapmaksātie rēķini | Unpaid invoices | `F_DOCS0`, persons report |
| Persona, norēķinu persona | Business partner; settlement person (who received/paid cash) | `CLID`, `CLID2` |
| Saistītie dokumenti | Linked documents (an invoice and its payment) | `SP_F_LINKEDDOCS_*`, `Form_LinkedDocs` |
| Pārsummēt | Recompute (document totals) | `Form_Docs` |
| Stingrās uzskaites veidlapas | Strict-accounting forms (numbered receipts, waybills) | `F_TUDOCS`, doc groups |
| Valūta, kurss | Currency, exchange rate | `F_CURRENCY`, `CUR`, `SUMMC` |
| Salīdzināšanas akts (SalAkts) | Balance confirmation letter to a partner | `FormRep_SalAkts` |
| Skaidrā nauda | Cash (cash-transaction declaration) | `FormRep_SkaidraNauda` |

## Posting dimensions (F_OPS columns)

| Column | Latvian | Meaning |
|---|---|---|
| AC11 / AC21 | Bilances konts | Balance account (debit / credit) |
| AC12 / AC22 | Naudas plūsmas konts | Cash-flow account. Filled only when real money moves (or barter) |
| AC13 / AC23 | IIN pazīme | Income/expense journal code for personal-income-tax payers |
| AC14 / AC24 | Produkts / nozare | Product or sector |
| AC15 / AC25 | PVN pazīme | VAT code. This alone drives the VAT reports |
| SUMMC, CUR | Summa valūtā | Amount in currency |
| SUMM | Summa EUR | Amount in euro |
| QV | Daudzums | Quantity |

Money-account markers in the chart (`F_ACP21.ID1`): **KA** kase (cash, 2610), **BA** banka (bank, 2620),
**CN** cita nauda (other money / barter clearing, 2380).

IIN journal codes (`F_ACP23`): **LIE** agricultural income, **NIE** other income, **SUB** subsidies, **ZIE**
non-taxable income, **CIE** income not related to tax; **LIZ** agricultural expenses, **NIZ** non-agricultural
expenses, **PIZ** proportionally split expenses, **CIZ** expenses not shown, **DIZ** wages, **MIZ** micro-enterprise
tax paid.

## Tax and statutory

| Term | Meaning |
|---|---|
| PVN | Pievienotās vērtības nodoklis: VAT |
| Priekšnodoklis | Input VAT (deductible) |
| PVN deklarācija, pielikums (piel.) | VAT return, its annexes (PVN1 I/II/III) |
| Apgrieztā maksāšana | Reverse charge |
| IIN | Iedzīvotāju ienākuma nodoklis: personal income tax |
| MUN | Mikrouzņēmumu nodoklis: micro-enterprise tax |
| VSAOI (SI, SID) | Valsts sociālās apdrošināšanas obligātās iemaksas: social-insurance contributions. `SIDD` employer part (darba devējs), `SIDN` employee part (darba ņēmējs) |
| Neapliekamais minimums | Untaxed minimum (monthly IIN allowance) |
| Atvieglojumi (par apgādājamiem) | Tax reliefs (for dependants) |
| Algas nodokļu grāmatiņa (e-grāmatiņa) | Employee's tax book, imported from EDS |
| Slimības lapa (DN lapa) | Sick-leave certificate |
| VID | State Revenue Service |
| EDS | VID Electronic Declaration System (XML import/export) |
| Ziņas par darba ņēmējiem | Monthly employee report to VID |
| Fiziska persona (FP) / juridiska persona (JP) | Natural / legal person |
| PK – personas kods | Personal identity number |
| ATK | Administratīvi teritoriālais kods: territory code |

## Salary module

| Term | Meaning |
|---|---|
| Algas | Salaries / payroll module |
| Darbinieks, amats | Employee, position (an employee may hold several positions) |
| Algu lapa (SalarySheet) | Salary calculation sheet for a month |
| Darba laika uzskaite, tabele (TimeSheet) | Timesheet |
| Kalendāra plāns (Plan) | Work calendar / planned hours |
| Virsstundas, nakts darbs | Overtime, night work |
| Gabaldarbs, akorda darbs, akordalga (PieceWork) | Piecework, piece-rate pay |
| Piemaksas / atvilkumi (PlusMinus) | Additions / deductions |
| Atvaļinājums (Vacation) | Vacation |
| Vidējā izpeļņa (AvPay) | Average earnings (base for vacation/sick pay) |
| Izmaksu saraksts (PayList) | Payout list |
| Avanss, ieturējumi | Advance, withholdings |
| Koplapa | Summary sheet across departments |

## Fixed assets module

| Term | Meaning |
|---|---|
| Pamatlīdzeklis (PL) | Fixed asset |
| Nolietojums | Depreciation |
| Nodokļa nolietojums | Tax depreciation (category pool method) |
| Atlikusī vērtība | Net book value |
| Pārvērtēšana | Revaluation |
| Kapitālās izmaksas | Capital expenditure |
| Likvidācija | Disposal |
| Struktūrvienība, atrašanās vieta | Structural unit, location |

## Warehouse module

| Term | Meaning |
|---|---|
| Noliktava | Warehouse / stock |
| Artikuls, prece (Item) | Item |
| Pavadzīme (PPR, PZ) | Waybill / delivery note |
| Rēķins | Invoice |
| Kredītrēķins | Credit note |
| Cenu lapa, atlaižu lapa | Price list, discount list |
| Inventarizācija | Stock count |
| e-rēķins | E-invoice (UBL/Peppol) |

## Code abbreviations

| In code | Meaning |
|---|---|
| `F`, `A`, `P`, `M` prefixes | Finance, Algas (salary), Pamatlīdzekļi (assets), Materiāli/noliktava (warehouse) |
| `Rep` | Report (dataset or form) |
| `SD`, `ED` | Start date, end date |
| `YR`, `MT` | Year, month |
| `DT`, `DETE` | Date |
| `ZDT`, `ZU` | Change timestamp, change user |
| `SNR` | Sort number |
| `SPID` | Report session id (= Firebird `CURRENT_CONNECTION`) |
| `B0` | Opening balance |
| `Nz()`, `IsNOE()` | Null-to-empty / IsNullOrEmpty extension helpers (KlonsLIB) |
