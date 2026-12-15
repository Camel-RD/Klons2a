using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsM.Classes
{
    /// <summary>
    /// Costing method of an item category (M_ITEMS_CAT.METHOD): meant to say how the cost of outgoing stock is taken
    /// from the incoming lots it consumes (M_LINKS). Nothing reads it: the SP_M_MAKELINKS_* procedures always use
    /// FIFO. see ISSUES.md #M-7
    /// </summary>
    public enum EStoreCalcMethod
    {
        FIFO, AveragePrice  // 0 = FIFO (oldest lot first), 1 = weighted average price ("VS" in the combo box)
    }

    /// <summary>
    /// Kind of a finance account in the warehouse account list (M_ACCOUNTS.TP). Used only to filter the account
    /// pickers: stock (ACC21), receivables (ACC23) and payables (ACC53) on stores, income (ACC6) and expense (ACC7)
    /// on item categories.
    /// </summary>
    public enum EAccountType
    {
        Nenoteikts = 1,
        Noliktava = 2,  // stock (21xx)
        Izmaksas = 3,  // expenses / cost of sales (7xxx)
        Ieņēmumi = 4,  // income (6xxx)
        Debitori = 5,  // receivables (231x)
        Kreditori = 6  // payables (531x)
    }

    /// <summary>
    /// Intended scope of a document's finance postings (M_DOCS.ACCOUNTINGTP): none, everything, stock only, sale only.
    /// The column is copied with the document but nothing reads it, and the combo list SomeDataDefs.AccountinType is
    /// not bound anywhere. see ISSUES.md #M-4
    /// </summary>
    public enum EAccountingType
    {
        MakeNone = 0,
        MakeAll = 1,
        MakeForWares = 2,
        MakeForSale = 3
    }

    /// <summary>
    /// Type of an M_STORES row (M_STORETYPE). Stores and partners share one table, so this says what the "store" is.
    /// M_STORETYPE.TRACKSTOCK marks the types whose stock is tracked: Noliktava, Darbinieks, Partneris_turētājs.
    /// Which type may stand on which side of which document is decided by SomeDataDefs.IsGoodStoreOut/IsGoodStoreIn.
    /// </summary>
    public enum EStoreType
    {
        Nenoteikts = 1,  // not set; rejected on every document
        Noliktava = 2,  // own warehouse
        Darbinieks = 3,  // employee holding our goods (counted as ours)
        Partneris = 4,  // customer or supplier; the only type that is a VAT/receivable/payable counterparty
        Partneris_turētājs = 5,  // partner holding our goods (consignment); counted as ours, not as a partner
        Pakalpojumi = 6,  // services: the "store" of service rows, no stock
        Citi = 7,  // other: counter-side of opening balances, write-ons and write-offs
        Noliktava_ārpus = 8,  // outside warehouse (No_noliktavas / Uz_noliktavu documents, which can't be created, ISSUES.md #M-4)
        Ražošana = 9  // production: consumption goes to it, produced goods come from it

    }

    /// <summary>
    /// VAT status of a partner (M_PVNTYPE, M_STORES.PVNTP) and of a document (M_DOCS.PVNTYPE, set by
    /// SomeDataDefs.GetPVNType). With the VAT rate and document type it selects the posting scheme in M_PVNRATES2.
    /// </summary>
    public enum EPVNType
    {
        Nenoteikts = 1,  // not set; also the document value when the counterparty is not a Partneris store
        Iekšzemē_apliekama_persona = 2,  // IA: domestic VAT-registered person
        Iekšzemē_neapliekama_persona = 3,  // IN: domestic person not registered for VAT
        Eiropas_kopienā_apliekama_persona = 4,  // EA: VAT-registered person in another EU member state
        Eiropas_kopienā_neapliekama_persona = 5,  // EN: unregistered person in another EU member state
        Trešās_valstis = 6,  // T: outside the EU
        Nav_PVN = 7  // NAV: no VAT (internal documents)
    }

    /// <summary>
    /// Warehouse document type (M_DOCTYPES.ID, M_DOCS.TP; also M_PVNRATES2.IDTRTP). The values must match the
    /// M_DOCTYPES rows. Every document moves goods from IDSTOREOUT to IDSTOREIN; see SomeDataDefs.IsGoodStoreOut and
    /// IsGoodStoreIn for the store types allowed on each side.
    /// Sign convention (checked in DataTasks.CheckRowFor*): customer returns and customer credit notes keep the
    /// direction of a sale (our warehouse → customer) with NEGATIVE quantities; supplier returns and supplier credit
    /// notes go our warehouse → supplier with positive quantities.
    /// Types 14, 15 and 18..21 carry no stock (service and invoice-only documents, SomeDataDefs.SkipIegrāmatotOp).
    /// </summary>
    public enum EDocType
    {
        Nenoteikts = 1,
        Iepirkums = 2,  // purchase: supplier → warehouse
        Realizācija = 3,  // sale: warehouse → customer
        Atgriezts_piegādātājam = 4,  // returned to supplier: warehouse → supplier, positive quantities
        Atgriezts_no_pircēja = 5,  // returned by customer: warehouse → customer, negative quantities
        Kredītrēķins_no_piegādātāja = 6,  // credit note from supplier: warehouse → supplier, positive quantities; needs IDCREDDOC
        Kredītrēķins_pircējam = 7,  // credit note to customer: warehouse → customer, negative quantities; needs IDCREDDOC
        Pārvietots = 8,  // transfer between own warehouses (same stock account required); posted with SP_M_MAKELINKS_41
        Sākuma_atlikums = 9,  // opening balance: "Citi" → warehouse
        Norakstīts = 10,  // write-off: warehouse → "Citi"
        Pierakstīts = 11,  // write-on (surplus found): "Citi" → warehouse
        Izlietots = 12,  // consumed in production: warehouse → production
        Saražots = 13,  // produced: production → warehouse
        Saņemti_pakalpojumi = 14,  // services received: supplier → services store, no stock
        Sniegti_pakalpojumi = 15,  // services provided: services store → customer, no stock
        No_noliktavas = 16,  // from an outside warehouse; no M_DOCTYPES row, ISSUES.md #M-4
        Uz_noliktavu = 17,  // to an outside warehouse; no M_DOCTYPES row, ISSUES.md #M-4
        Iepirkuma_rēķins = 18,  // purchase invoice without stock
        Pārdošanas_rēķins = 19,  // sales invoice without stock
        Avansa_rēķins = 20,  // advance (prepayment) invoice
        Kredītrēķins_vienkāršs = 21,  // simple credit note without stock; needs IDCREDDOC
    }

    /// <summary>
    /// Direction of a document relative to partners, derived from EDocType by SomeDataDefs.GetDocType2 (internal,
    /// goods received from a partner, goods issued to a partner). Classified by the movement of goods, not by who
    /// issued the paper: a supplier credit note counts as "issued to partner". Not stored.
    /// </summary>
    public enum EDocType2
    {
        Nenoteikts,
        Iekšējs,
        Saņemts_no_partnera,
        Izdots_partnerim
    }

    /// <summary>
    /// Life cycle of a warehouse document (M_DOCS.STATE); see docs/modules/warehouse.md "Document life cycle".
    /// </summary>
    public enum EDocState
    {
        Melnraksts = 0,  // draft
        Apstiprināts = 1,  // approved; never set for warehouse documents (only drafts and reopened ones are posted)
        Iegrāmatots = 2,  // posted to stock (DataTasks.ProcessDoc), not yet posted to finance
        Iekontēts = 3,  // posted to finance (F_OPSD document linked by IDDOCM)
        Atvērts = 4  // reopened for correction after posting; must be posted again
    }

    /// <summary>
    /// Life cycle of a stock count (inventory) document, FormM_InvDoc.
    /// </summary>
    public enum EInventoryDocState
    {
        Melnraksts = 0,
        Salīdzināts = 1,  // counted quantities compared with calculated stock
        Apstiprināts = 2,
        Iegrāmatots = 3  // differences turned into write-off / write-on documents
    }


    /// <summary>
    /// Account placeholder in a VAT posting scheme (M_PVNRATES2.BASE_DEB_FIN, BASE_CRED_FIN, PVN_DEB_FIN, PVN_CRED_FIN).
    /// SomeDataDefs.GetAccT resolves it to a real account for a document row.
    /// </summary>
    public enum EAccountsForTemplates
    {
        Nav = 0,  // no account
        PVN = 1,  // fixed 5731 (VAT settlements)
        Krājumi = 2,  // stock: ACC21 of our store on the document
        Debitori = 3,  // receivables: ACC23 of the partner store
        Kreditori = 4,  // payables: ACC53 of the partner store
        Ieņēmumi = 5,  // income: ACC6 of the item's category
        Izmaksas = 6  // expense / cost of sales: ACC7 of the item's category
    }

}
