# Warehouse module (KlonsM)

Stock accounting, sales and purchase documents, pricing, invoices and e-invoices, with automatic postings to the
finance ledger. The program still labels the module as being in development ("beta" notice in `Form_Main.ShowFormM`).
Tables: see [database/warehouse.md](../database/warehouse.md). Code: `Klons2/ClassesM`, `FormsM`, `FormsEI`; data is
in `KlonsMDataSet`.

## Model

```mermaid
erDiagram
    M_STORES ||--o{ M_DOCS : "IDSTOREIN / IDSTOREOUT"
    M_DOCS ||--o{ M_ROWS : "IDDOC"
    M_ITEMS ||--o{ M_ROWS : "IDITEM"
    M_ITEMS_CAT ||--o{ M_ITEMS : "CAT"
    M_ROWS ||--o{ M_LINKS : "incoming ID1 / outgoing ID2"
    M_PVNRATES ||--o{ M_ROWS : "IDPVNRATE"
    M_STORES_CAT ||--o{ M_STORES : "IDCAT (price and discount lists)"
```

- **Stores and partners share one table** (`M_STORES`). The store type says whether stock is tracked: own
  warehouses do, customers and suppliers don't. Every document moves goods *from* a store *to* a store, so a sale is
  "our warehouse → customer" and a purchase is "supplier → our warehouse".
- **Document types** (`EDocType`) include purchase, sale, returns in both directions, credit notes in both directions,
  transfer, opening balance, write-off, write-on, production, consumption, and services received or provided.
- **Stock links** (`M_LINKS`) record which incoming row each outgoing row consumed, and how much. Cost of goods sold
  is computed from these links, always FIFO: the item category's costing method (`EStoreCalcMethod`) is not used
  (average price is not implemented, owner; the column is hidden). Lots are company-wide: a sale takes the oldest open lot of the item from any warehouse, while quantities
  are checked per warehouse. The links are built server-side by the `SP_M_MAKELINKS_*` procedures.

## Document life cycle

```mermaid
stateDiagram-v2
    [*] --> Melnraksts: new (draft)
    Melnraksts --> Iegrāmatots: post to stock\nDataTasks.ProcessDoc → SP_M_MAKELINKS_*
    Iegrāmatots --> Iekontēts: post to finance\nFormM_DocFin.DoAccounting
    Iekontēts --> Iegrāmatots: remove finance document
    Iegrāmatots --> Atvērts: open for correction
    Atvērts --> Iegrāmatots: post again
```

1. **Entry** (`FormM_Doc`). Choosing an item fills the default price (the item's sale price on sale-side types and
   invoice types, its last purchase price on transfers, its production cost on production, otherwise 0), the units, the VAT rate (editable on the row, M-42) and the income/expense
   accounts. The customer's price list and discount list (via the store category) are applied only by the "prices
   and discounts" menu, on sales.
2. **Post to stock** (`DataTasks.ProcessDoc`). The document is validated for its type, then the posting procedure
   recalculates amounts, builds the stock links and assigns a posting sequence. The affected data is reloaded from
   the database.
3. **Post to finance** (`FormM_DocFin`).
   - **VAT and accounts.** `PVNCalc` groups the rows by VAT rate and maps each rate × partner VAT type ×
     transaction type through `M_PVNRATES2` to finance accounts and VAT codes, for both the net amount and the VAT.
   - **The finance document.** One `F_OPSD` document is created, linked by `IDDOCM`. It gets one `F_OPS` posting
     per account/VAT-code combination, and only balance accounts and VAT codes are filled.
   - **Exception.** Document types without automatic postings (transfers, consumption, production) are booked in
     finance as a monthly summary.
4. **Invoices and e-invoices.** Invoices are printed from the document (`FormM_Invoice`, `InvoiceData`). The
   document form saves a UBL e-invoice or credit note as an XML file (`EInvoiceTools`); the e-invoice manager
   (`Form_EInvoiceManager`) validates such files, moves them between folders and e-mails them.

Stock counts (`FormM_InvDoc`) compare counted and calculated quantities. Differences are meant to be turned into
write-off and write-on documents (draft documents, posted as usual). Long recalculations run through `FormM_SPRunner`, which shows progress reported by the stored
procedure through Firebird events.

## Codes and rules (`SomeDataDefsM` in Klons2.DataSets, `SomeDataDefs`)

The enums live in `Klons2.DataSets/Classes/SomeDataDefsM.cs`; the copy at the top of `ClassesM/SomeDataDefs.cs` is
commented out and numbered differently (M-4). Their values are the IDs of code tables seeded in the template database:
`EDocType` = `M_DOCTYPES` (also `M_PVNRATES2.IDTRTP`), `EStoreType` = `M_STORETYPE`, `EPVNType` = `M_PVNTYPE`.
Document types 16 and 17 (outside warehouse) have code but no table row, on purpose: meant for movements between
warehouses with their own stock accounting, not usable until that workflow is designed (owner).

- **Direction.** `IsGoodStoreOut/In` fix which store type may stand on each side of each document type; posting is
  refused otherwise (`DataTasks.CheckDocHeader`). Only `Partneris` is a counterparty. `Partneris_turētājs` and
  `Darbinieks` hold our goods and count as ours (`IsStoreOurs`), as do services, "Citi" and production.
- **Signs.** Customer returns and customer credit notes keep the sale's direction (warehouse → customer) with
  negative quantities; supplier returns and supplier credit notes go warehouse → supplier with positive quantities.
  So `GetDocType2` (direction by goods movement) puts all returns and credit notes under "issued to partner", while
  `IsDoc231`/`IsDoc531` (customer or supplier side) decide whether the partner's account is the receivable `ACC23`
  or the payable `ACC53` (`DataTasks.UpdateDocAcc`).
- **VAT type.** `GetPVNType` gives internal documents "no VAT" and partner documents the partner's VAT type;
  "Citi" on an invoice gives "not set". Owner: invoice documents don't touch stock, so any counterparty store type
  is allowed on them, and their VAT type can be picked by hand in the header; the finance document then has no partner.
- **Posting schemes.** `M_PVNRATES2` holds account placeholders (`EAccountsForTemplates`); `GetAccT` resolves them per
  row: 5731, the store's stock/receivable/payable account, or the item category's income `ACC6` / expense `ACC7`.
  A credit note in the same month as its original (`IsCreditDocInTheSameMonth`) prefers a scheme marked `INCURMT`:
  in the template (A21 customer credit notes) it posts like a negative sale, while the later-month scheme flips the sign onto the opposite
  sides; both use the same VAT codes.
- **Types without stock** (services, invoice-only, `SkipIegrāmatotOp`): the stock-posting state is set implicitly
  around the finance posting; the original document's number and date may be typed in by hand on their credit notes.
- **Posting model (owner).** The per-document finance posting of a sale or other outgoing document carries only
  the income side (revenue, receivable, VAT). The cost side (expense `ACC7` against the stock account) is posted
  monthly from the cost-of-sales report (`SP_M_REP_COSTACC_1`, `FormM_RepAccCosts`). Write-offs are the exception: they
  may be posted per document (taxes sometimes apply) and also appear in the report; the double posting is avoided
  by skipping one of them per document (`ACCTP1` automatic posting, `ACCTP2` include in cost calculation).
- **Monthly summary types** (`AutoMakeFinOps` false: opening balance, transfer, production, consumption): no
  automatic finance document. Write-offs and write-ons do get one, booked between the two stores' stock accounts.
  Owner: internal movements need no VAT and are posted in finance as a monthly summary, by hand if need be, from
  report totals: the cost-of-sales report ("Izmaksu kontējumi", per document too) also lists them by account at cost
  (debit the receiving store's account, credit the issuing store's; `SP_M_REP_INNERACC_1/_2`).
- `PriceIsBuyPrice`: on incoming types and transfers the entered price is the cost price and is copied to
  `BUYPRICE`; on outgoing types the cost comes from the stock links.

## Posting and its procedures (`DataTasks`)

Warehouse documents have no "approved" step: `EDocState.Apstiprināts` is never set; only drafts and reopened
documents are posted (`IsOpenForChanges`). Approval exists only for stock counts.

`DataTasks.ProcessDoc` validates, runs a server-side dry run where there is one, then the posting procedure, and
reloads the document, rows and stock (`ProcessDocXXX`). All posting procedures call `SP_M_CALC_DOC_AMOUNTS` first:
it checks the quantity sign (negative only for types 5 and 7), moves the item's company total
(`M_ITEMS.AMOUNTINSTORE`) when goods cross between a tracked and an untracked store, and the per-warehouse amount
(`M_ITEMS_PER_STORE`) on each tracked side; services are skipped. The per-warehouse amount goes wrong for the first
movement of an item in a warehouse (fixed, M-28); a sale also saves the item's last sale date. Then:

| Types | Check (C#, then server) | Posting procedure | Links (`M_LINKS`: ID2 = posted row, ID1 = where the quantity comes from) |
|---|---|---|---|
| Purchase, opening balance, produced | `CheckDocForIepirkums` / `ForSaražots` (cost from the item card, `_14A`) | `_11` | none: the rows become lots, cost = price |
| Sale, write-off, consumption | `CheckDocForRealizacija`, `_02B` | `_01B` → `_01A` per row | oldest open lots, any warehouse; row cost = their cost |
| Return to supplier | `CheckDocForAtgrieztsPiegadatajam`, `_22B` | `_21B` → `_21A` | that supplier's purchases, newest first |
| Return from customer (negative) | `CheckDocForAtgrieztsNoPircēja`, `_33B` | `_31B` → `_31A` | earlier sales to that customer |
| Credit note to customer (negative) | `CheckDocForRealizacijasKreditrekins`, `_52` | `_51B` → `_51A` | the original sale row and its lots (negative lot links give units back, less what earlier credit notes and returns of the sale gave back); rows re-priced at the original sale price |
| Credit note from supplier | `CheckDocForPiegadatajaKreditrekins`, `_62` | `_61B` → `_61A` | the original purchase row |
| Write-on | `CheckDocForPierakstīts`, `_12` (last price of a purchase, opening balance or production; refused if none) | `_13` | none; priced at that price |
| Transfer | `CheckDocForPārvietots` (issuing store's stock) | `_41` (per-store amounts only) | none needed (lots are company-wide) |

Service and invoice-only types are not posted to stock at all; `ProcessDoc` returns without errors for them.

- **Opening** (`OpenDoc` → `SP_M_REMOVELINKS_01`) is refused when another document already consumed one of the
  document's rows. Otherwise it deletes the document's links, marks the lots it used up as open again (`ISGONE` = 0),
  reverses the amounts and deletes the finance document.
- **Credit notes from documents.** `MakeCreditDoc` makes a full credit note for a posted sale or purchase.
  `MakeCreditDocsFromAtgriezts*` turn an unposted return into one credit note per original document the returned
  units came from (`_23B` for suppliers, `_32B` for customers; each proposes per original row what is left of it).
- **Full recalculation** (`SP_M_RECALCITEM_01A`) deletes the links and rebuilds them in date order; it aborts on any
  posted return to a supplier before the 054 fix (M-6). The per-document variant (`_01C`) runs from the document form's "with full recalculation" commands. `RecalcAmounts` and `RecalcIsGone`
  rebuild the amounts and the `ISGONE` flags (a lot is gone when its links cover its quantity).
- Errors come back as Firebird exceptions with `item:[id]`/`store:[id]` markers, translated to Latvian messages by
  `GetErrorListFromMessage`.
- **Returns and credit notes (owner).** A return document is the waybill and moves the stock; a credit note issued
  with it is the simple credit note (`Kredītrēķins_vienkāršs`, no stock). The menu that makes stock credit notes from
  a return stays (owner); "Izveidot kredītrēķinu" makes a credit note referencing its original.
- **Not a VAT payer (owner).** Purchase prices are entered as on the invoice; the VAT split tool adds the VAT to the
  prices of the ordinary-rate rows ("Cenas pārrēķins pieskaitot PVN", purchases), booking the rounding difference on a service item.
- `CopyDoc` is the simple copy (same type, direction and accounts). Owner's intent: separate copy procedures per
  target document (simple copy, return, credit note). The client-side stock checks only require a
  positive quantity on service rows; the procedures skip services. Owner's rule: service rows carry quantity 1 (-1 on customer returns
  and credit notes) with the whole amount in the price.

## Document form (`FormM_Doc`)

The form edits one document at a time; the rules are in the DataTable events, not in the grid:

- **Header.** Type or a store changed → VAT type (`GetPVNType`) and the two document accounts (`UpdateDocAcc`) are
  recomputed, overwriting manual picks; a store change clears its address, a carrier change clears driver and
  vehicle; leaving the credit-note types clears the original-document reference (owner: intended; credit notes get
  the reference when created, the simple credit note's is typed by hand).
  The original document's number and date can be typed in only on service and invoice-only types.
- **Rows.** `PRICE = PRICE0 × (1 + DISCOUNT/100)` rounded to the price decimals (discount negative), `TPRICE =
  AMOUNT × PRICE` rounded to cents, half away from zero. On incoming types and transfers the price is the cost
  (`BUYPRICE`). Every change recomputes the document total (net + VAT via `PVNCalc`); header errors show up while
  rows are typed and set the total to 0.
- **Editable** only as a draft or reopened (cell edits and row deletion are refused otherwise).
- **Commands.** Post to stock and continue to the finance posting; reopen; post/open with full recalculation
  (`RecalcDoc`); credit note from a sale or purchase; return prices and credit notes from a return; copy;
  delete; print; e-invoice XML; cost summary; VAT on reverse-charge purchase rows for a company that is not a VAT
  payer;
  price and discount lists (sales); row import (pasted code, quantity, optional price → list price).
- Flags in the header: "Manuāls kontējums" (`ACCTP1`, read-only, set by the finance posting), "Ir izmaksu aprēķinā"
  (`ACCTP2`, editable, default on: include in the cost-of-sales report), "we are a VAT payer" (`WEVATPAYER`).
- Addresses, drivers and vehicles of our own warehouses are taken from the main store (`Params.MAINSTORE`).
- Service rows: the owner's "quantity 1, whole amount in the price" is a convention, not enforced.

## Stock count (`FormM_InvDoc`)

One store per count (`M_INV_DOCS`, `M_INV_ROWS`). Draft: items and first counts (one row per item). "Compare"
fills the recorded stock (`AM_CALC`, all posted documents of the store, no date limit: the comparison is made
at the time of counting, owner) and adds uncounted
items with count 0; `AM_DIFF = AM_CALC − counted`, so positive is a shortage. After that only a recount
(`AM_COUNTED_2`, which replaces the first count in the difference) can be typed. "Approve" makes it read-only.
"Make documents" (approved counts only) creates a draft write-off (warehouse → the header's write-off "Citi" store)
for the shortages and a draft write-on (write-on "Citi" store → warehouse) for the surpluses, quantity = |difference|,
with the item's units, VAT rate, accounts and last purchase price (the write-on is re-priced when posted).

## Invoices and e-invoices (`InvoiceData`, `EInvoiceTools`, `Form_EInvoiceManager`)

- **Printed invoice** (`InvoiceData`): A = issuer (goods out), B = receiver (goods in), C = carrier. Our side comes
  from the company parameters, the partner from its store card; a document without a Partneris side shows our
  company twice (M-2). VAT totals and the total come from `PVNCalc`; prices are printed with as many decimals as
  needed (2–4).
- **E-invoice** (`EInvoiceTools`): UBL 2.1, Peppol BIS Billing 3.0. Endpoints under scheme 9939 (VAT number, or
  country code + registration number). VAT categories: O if we are not a VAT payer, AE for reverse charge, Z for 0 %,
  else S; VAT is calculated per category total. Lines: price = list price with the discount as allowance, or the net
  price. The net total is the document total `SUMM` minus the e-invoice's VAT; `PVNCalc` also rounds VAT per rate
  (per VAT account pair), so the two agree in normal cases. E-credit notes (381) are exported with positive quantities and amounts (Peppol); the program and the printed copy keep the negative signs.
- **Manager** (`Form_EInvoiceManager`): file-based, see the class summary.

## VAT and posting data (`PVNCalc`)

`PVNCalc.GetPVNData` serves the document total, the printed invoice and the finance posting:

1. **Per row** (`RowPVNAndAccData.ReadFrom`): net = `TPRICE`; accounts from the posting scheme `M_PVNRATES2` for
   (VAT rate, document VAT type, document type), preferring the "same month" variant for a credit note dated in its
   original's month. Write-offs and write-ons go stock account to stock account; the other internal types (transfer,
   opening balance, consumption, production) get no accounts (monthly summary). VAT accounts are used only when the
   document says we are a VAT payer. A reverse-charge rate with a partner that is not VAT-registered (IN, EN) is an
   error: the user sets the ordinary rate on the row (owner, M-42).
2. **Per rate** (`GetPVNData`): net, and the VAT of the rows whose scheme posts a VAT line, rounded to cents (display).
3. **Posting lines** (`GetAccData`): rows grouped by rate and accounts; net line and VAT line per group, summed per
   account pair and rounded to cents (sign flipped for schemes marked "change sign"); lines with an empty side or a
   0.00 sum dropped.
   The sign flip: in the original's month a return or credit note posts like the original with negative amounts, later
   on the opposite sides with positive amounts (owner; upgrade 054 sets it on all later-month customer schemes, M-31;
   returns are not tied to one original and always use the later-month scheme; the template's scheme list is for the accountant to complete). Reverse-charge VAT is posted where the scheme has a VAT line: purchases
   (D 5731 M12 / K 5731 "0") but not sales (owner). Opening balance, consumption and production are incomplete and untested (owner).
   **Self-assessed VAT** (a VAT line with neither side on the partner's receivable/payable: reverse charge, EU
   acquisitions) is posted but is not part of any total.
4. **Printed totals**: the same lines without the sign flip and without self-assessed VAT, summed per net/VAT and
   text, plus "KOPĀ". The document total is net + VAT. A document with VAT type "not set" totals 0.

## Finance posting form (`FormM_DocFin`)

Opened from the document form for a document posted to stock (types without stock are set to "posted" first).
`GetData` runs `PVNCalc.GetPVNData` and shows the VAT per rate and the proposed posting lines. The finance document's
total is the sum of the posting lines without self-assessed VAT and its VAT the sum of the VAT lines, both signed as
posted (as finance keeps them). Three commands:

- **Iekontēt** (`DoAccounting`): `CanDoAccounting` checks the state, that the type gets automatic postings, that
  finance has no unsaved edits, and that the partner (as a finance person, by code), every account, VAT code and
  the finance document type exist in finance. Then one `F_OPSD` (yearly `ZNR`, `IDDOCM` = warehouse document,
  document type by `GetDocTypeCode`: PPRks/PPRdi/PPR/Kr.rēķ./IPP/Akts/Rēķ) with one `F_OPS` per line is saved and the
  document is marked "posted to finance". It is refused when the calculation failed or gave no lines.
- **Manual posting** (`DoUseManualAccounting`): marks it "posted to finance" without a finance document
  (`XDoAutoFinOps` false); the accountant books it by hand.
- **Remove posting** (`DoClearAccounting`): deletes the linked finance document (`SP_M_DEL_FINDOC`, by `IDDOCM`) and
  returns the document to "posted to stock".

The finance partner is the issuing store if it is a partner, else the receiving store; for write-ons/write-offs that
would be a warehouse or "Citi" store: when neither side is a partner the finance document gets no partner (owner: for
VAT reporting it is the company itself; the user can fill it in later). A series over 6 or a number over 15
characters is refused (finance column sizes); the generated text is cut to 80.

## Master data and lists (Tier B forms)

- **Placeholder rows.** In stores, items and item categories the row with ID 1 is the "not set" entry (store code
  `.?`); the forms don't let it be edited or deleted.
- **Stores** (`FormM_Stores`): one list for warehouses and partners, filtered by store type. The three accounts are
  ACC21 stock, ACC23 receivable, ACC53 payable (`DataTasks.UpdateDocAcc` picks one by document side). The store
  category links partners to price and discount lists.
- **Items** (`FormM_Items`): the only DataTable rule is that choosing a category copies its "services"/"produced" flags
  to the item; posting reads the category's flags, the item's copy is for display and filtering. Price imports set the sale price or
  the production cost from a pasted code/price table.
- **Item categories** (`FormM_ItemsCat`): tree by code prefix (the item filter takes sub-categories by code), income
  ACC6 and expense ACC7 accounts. The costing method is stored but not used (hidden column).
- **Price and discount lists** (`FormM_PriceList`, `FormM_DiscountList`, near copies): a list has item rows (price;
  in discount lists an item or an item category) and partner rows (a store or a store category). They are applied to
  a sale only from the document form's "prices and discounts" menu.
- **Document list** (`FormM_DocList`): read-only; the filter is saved in `PARAMS`. Opening a document loads its rows.
- **Loading** (`DataMLoader`): code lists, stores, items and lists are loaded in full on the first use of a warehouse
  menu (`CheckLoad`, after an optional "used up" flag recalculation); documents by the list's filter; after posting,
  only the touched items and stock (`LoadLatestAmountsByDoc`). Fills merge by key and overwrite unsaved edits.

## Key classes

| Class | Role |
|---|---|
| `ClassesM/DataMLoader` | Loading: code lists on first use, documents and rows by filter, targeted reloads after server processing |
| `ClassesM/DataTasks` | Validation and posting of documents per type, credit notes and returns, recalculation, IDs |
| `SomeDataDefsM`, `ClassesM/SomeDataDefs` | Enums and the rules on them: store sides per document type, VAT type, document accounts, scheme placeholders |
| `ClassesM/PVNCalc` | VAT summary and finance account mapping (`M_PVNRATES2`) |
| `ClassesM/InvoiceData`, `EInvoiceTools` | Invoice print data; UBL e-invoice conversion |
| `FormsM/FormM_Doc`, `FormM_DocList`, `FormM_DocFin` | Document editing, list, finance posting |
| `FormsM/FormM_Items`, `FormM_ItemsCat`, `FormM_Stores`, price and discount list forms | Master data |

## Known issues

See [ISSUES.md](../ISSUES.md): M-1..M-46.
