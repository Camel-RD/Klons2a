using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KlonsLIB.Misc;
using KlonsF.Classes;
using KlonsMDataSet = KlonsF.DataSets.KlonsMDataSet;

namespace KlonsM.Classes
{
    // The enums below are an old copy (note the different numbering of types 12..17). The live definitions are in
    // Klons2.DataSets/Classes/SomeDataDefsM.cs; don't uncomment this block. see ISSUES.md #M-4
    /*
    public enum EStoreCalcMethod
    {
        FIFO, AveragePrice
    }

    public enum EAccountType
    {
        Nenoteikts = 1,
        Noliktava = 2,
        Izmaksas = 3,
        Ieņēmumi = 4,
        Debitori = 5,
        Kreditori = 6
    }

    public enum EAccountingType
    {
        MakeNone = 0,
        MakeAll = 1,
        MakeForWares = 2,
        MakeForSale = 3
    }

    public enum EStoreType
    {
        Nenoteikts = 1,
        Noliktava = 2,
        Darbinieks = 3,
        Partneris = 4,
        Partneris_turētājs = 5,
        Pakalpojumi = 6,
        Citi = 7,
        Noliktava_ārpus = 8,
        Ražošana = 9

    }

    public enum EPVNType
    {
        Nenoteikts = 1,
        Iekšzemē_apliekama_persona = 2,
        Iekšzemē_neapliekama_persona = 3,
        Eiropas_kopienā_apliekama_persona = 4,
        Eiropas_kopienā_neapliekama_persona = 5,
        Trešās_valstis = 6,
        Nav_PVN = 7
    }

    public enum EDocType
    {
        Nenoteikts = 1,
        Iepirkums = 2,
        Realizācija = 3,
        Atgriezts_piegādātājam = 4,
        Atgriezts_no_pircēja = 5,
        Kredītrēķins_no_piegādātāja = 6,
        Kredītrēķins_pircējam = 7,
        Pārvietots = 8,
        Sākuma_atlikums = 9,
        Norakstīts = 10,
        Pierakstīts = 11,
        Uz_noliktavu = 12,
        No_noliktavas = 13,
        Izlietots = 14,
        Saražots = 15,
        Saņemti_pakalpojumi = 16,
        Sniegti_pakalpojumi = 17
    }
    
    public enum EDocType2
    {
        Nenoteikts,
        Iekšējs,
        Saņemts_no_partnera,
        Izdots_partnerim
    }

    public enum EDocState
    {
        Melnraksts = 0,
        Apstiprināts = 1,
        Iegrāmatots = 2,
        Iekontēts = 3,
        Atvērts = 4
    }

    public enum EInventoryDocState
    {
        Melnraksts = 0,
        Salīdzināts = 1,
        Apstiprināts = 2,
        Iegrāmatots = 3
    }


    public enum EAccountsForTemplates
    {
        Nav = 0,
        PVN = 1,
        Krājumi = 2,
        Debitori = 3,
        Kreditori = 4,
        Ieņēmumi = 5,
        Izmaksas = 6
    }
    */

    /// <summary>
    /// <para>Warehouse rules on codes: which store types may stand on which side of each document type, the VAT type
    /// and finance accounts a document derives from its stores, which types are credit notes, internal, sales-side
    /// (231) or purchase-side (531), which carry no stock, and which get automatic finance postings. Also the state
    /// texts and the fixed combo-box lists.</para>
    /// <para>Callers: DataTasks.CheckDocHeader/UpdateDocAcc (validation, document accounts), FormM_Doc (VAT type,
    /// buy price, state handling), PVNCalc (posting scheme accounts), FormM_DocFin (finance posting).</para>
    /// </summary>
    public class SomeDataDefs
    {
        /// <summary>Costing method choices for item categories (EStoreCalcMethod; FormM_ItemsCat). Not applied, ISSUES.md #M-7.</summary>
        public static List<MyListItemInt> StoreCalcMethods { private set; get; } = null;
        /// <summary>Choices for EAccountingType. Not bound to any control. see ISSUES.md #M-4</summary>
        public static List<MyListItemInt16> AccountinType { private set; get; } = null;
        /// <summary>EDocState choices for the document list filter (FormM_DocList).</summary>
        public static List<MyListItemInt> DocStates { private set; get; } = null;
        /// <summary>EInventoryDocState choices for the stock count list filter (FormM_InvDocList).</summary>
        public static List<MyListItemInt> InventoryDocStates { private set; get; } = null;
        /// <summary>
        /// Account placeholders (EAccountsForTemplates) offered for the net-amount columns of a VAT posting scheme
        /// (FormM_PvnRates2). Shown as account masks: 21-- stock, 231- receivables, 531- payables, 6--- income, 7--- expense.
        /// </summary>
        public static List<MyListItemInt> AccTemplatesBase { private set; get; } = null;
        /// <summary>
        /// Account placeholders offered for the VAT-amount columns of a posting scheme: 5731 VAT, receivables, payables.
        /// </summary>
        public static List<MyListItemInt> AccTemplatesPVN { private set; get; } = null;

        /// <summary>Builds the fixed combo-box lists. Keys are the stored enum values.</summary>
        static SomeDataDefs()
        {
            StoreCalcMethods = MakeListB(
                "0", "FIFO",
                "1", "VS");
            AccountinType = MakeListA(
                "0", "Nekontēt",
                "1", "Visu",
                "2", "Krājumus",
                "3", "Realizāciju"
                );
            DocStates = MakeListB(
                "0", "Melnraksts",
                "1", "Apstiprināts",
                "2", "Iegrāmatots",
                "3", "Iekontēts",
                "4", "Atvērts"
                );
            InventoryDocStates = MakeListB(
                "0", "Melnraksts",
                "1", "Salīdzināts",
                "2", "Apstiprināts",
                "3", "Iegrāmatots"
                );
            AccTemplatesBase = MakeListB(
                "0", "Nav",
                "2", "21--",
                "3", "231-",
                "4", "531-",
                "5", "6---",
                "6", "7---");
            AccTemplatesPVN = MakeListB(
                "0", "Nav",
                "1", "5731",
                "3", "231-",
                "4", "531-");
            /*
            AccTemplatesBase = MakeListB(
                "0", "Nav",
                "2", "Krājumi",
                "3", "Debitori",
                "4", "Kreditori",
                "5", "Ieņēmumi",
                "6", "Izmaksas");
            AccTemplatesPVN = MakeListB(
                "0", "Nav",
                "1", "PVN",
                "3", "Debitori",
                "4", "Kreditori");
            */
        }

        /// <summary>Display text of a document state (document form header, list grids).</summary>
        public static string GetDocStateText(EDocState state)
        {
            switch (state)
            {
                case EDocState.Melnraksts: return "Melnraksts";
                case EDocState.Atvērts: return "Atvērts";
                case EDocState.Iegrāmatots: return "Iegrāmatots";
                case EDocState.Apstiprināts: return "Apstiprināts";
                case EDocState.Iekontēts: return "Iekontēts";
            }
            return "?";
        }

        /// <summary>Display text of a stock count document state.</summary>
        public static string GetInventoryDocStateText(EInventoryDocState state)
        {
            switch (state)
            {
                case EInventoryDocState.Melnraksts: return "Melnraksts";
                case EInventoryDocState.Salīdzināts: return "Salīdzināts";
                case EInventoryDocState.Apstiprināts: return "Apstiprināts";
                case EInventoryDocState.Iegrāmatots: return "Iegrāmatots";
            }
            return "?";
        }

        /// <summary>
        /// Classifies a document type by the movement of goods: internal, received from a partner, or issued to a partner.
        /// Returns and credit notes of both sides count as "issued to partner" because their goods move out of our
        /// warehouse (see the sign convention on EDocType). Throws if a new EDocType value is not listed here.
        /// </summary>
        public static EDocType2 GetDocType2(EDocType doctype)
        {
            switch (doctype)
            {
                case EDocType.Nenoteikts: 
                    return EDocType2.Nenoteikts;
                case EDocType.Pārvietots:
                case EDocType.Pierakstīts:
                case EDocType.Norakstīts:
                case EDocType.Sākuma_atlikums:
                case EDocType.Uz_noliktavu:
                case EDocType.No_noliktavas:
                case EDocType.Izlietots:
                case EDocType.Saražots:
                    return EDocType2.Iekšējs;
                case EDocType.Iepirkums:
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Iepirkuma_rēķins:
                    return EDocType2.Saņemts_no_partnera;
                case EDocType.Realizācija:
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.Kredītrēķins_pircējam:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return EDocType2.Izdots_partnerim;
            }
            throw new Exception("DocType list incomplete");
        }

        /// <summary>
        /// VAT type of a document (M_DOCS.PVNTYPE), recalculated by FormM_Doc when the type or a store changes: internal
        /// documents get Nav_PVN, partner documents get the VAT type of the partner store (receiving store for issued goods,
        /// issuing store for received goods). If that side is not a Partneris store (e.g. "Citi" on an invoice, which
        /// IsGoodStoreIn/Out allow) the result is Nenoteikts, and PVNCalc then needs a posting scheme for Nenoteikts.
        /// see ISSUES.md #M-2
        /// </summary>
        public static EPVNType GetPVNType(EDocType doctype, EStoreType storeintype,
            EStoreType storeouttype, EPVNType storeinpvntype, EPVNType storeoutpvntype)
        {
            var doctype2 = GetDocType2(doctype);
            if (doctype2 == EDocType2.Nenoteikts) return EPVNType.Nenoteikts;
            if (doctype2 == EDocType2.Iekšējs) return EPVNType.Nav_PVN;
            if (doctype2 == EDocType2.Izdots_partnerim)
            {
                if (!IsStorePartner(storeintype)) return EPVNType.Nenoteikts;
                return storeinpvntype;
            }
            if (doctype2 == EDocType2.Saņemts_no_partnera)
            {
                if (!IsStorePartner(storeouttype)) return EPVNType.Nenoteikts;
                return storeoutpvntype;
            }
            return EPVNType.Nenoteikts;
        }

        /// <summary>
        /// True only for Partneris: the store type that is a VAT counterparty with receivable/payable accounts.
        /// Partneris_turētājs holds our goods and counts as ours (IsStoreOurs).
        /// </summary>
        public static bool IsStorePartner(EStoreType storetype)
        {
            return storetype == EStoreType.Partneris;
        }

        /// <summary>
        /// Store types whose document account is their stock account ACC21 (DataTasks.UpdateDocAcc). Everything except
        /// Nenoteikts and Partneris, so also services, "Citi" and production.
        /// </summary>
        public static bool IsStoreOurs(EStoreType storetype)
        {
            switch (storetype)
            {
                case EStoreType.Noliktava:
                case EStoreType.Darbinieks:
                case EStoreType.Partneris_turētājs:
                case EStoreType.Pakalpojumi:
                case EStoreType.Citi:
                case EStoreType.Noliktava_ārpus:
                case EStoreType.Ražošana:
                    return true;
            }
            return false;
    }

        /// <summary>
        /// Whether the issuing store (IDSTOREOUT) has a type allowed for the document type. Checked by
        /// DataTasks.CheckDocHeader before posting. Together with IsGoodStoreIn this fixes the direction of every type,
        /// e.g. a customer return is warehouse → partner like a sale (with negative quantities).
        /// </summary>
        public static bool IsGoodStoreOut(EDocType doctype, EStoreType storeouttype)
        {
            if (storeouttype == EStoreType.Nenoteikts) return false;
            switch (doctype)
            {
                case EDocType.Nenoteikts:
                    return false;

                case EDocType.Iepirkums:
                case EDocType.Saņemti_pakalpojumi:
                    return storeouttype == EStoreType.Partneris;

                case EDocType.Realizācija:
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.Kredītrēķins_pircējam:
                case EDocType.Pārvietots:
                case EDocType.Norakstīts:
                case EDocType.Izlietots:
                case EDocType.Uz_noliktavu:
                    return storeouttype == EStoreType.Noliktava;

                case EDocType.Sākuma_atlikums:
                case EDocType.Pierakstīts:
                    return storeouttype == EStoreType.Citi;

                case EDocType.No_noliktavas:
                    return storeouttype == EStoreType.Noliktava_ārpus;

                case EDocType.Saražots:
                    return storeouttype == EStoreType.Ražošana;

                case EDocType.Sniegti_pakalpojumi:
                    return storeouttype == EStoreType.Pakalpojumi;

                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return storeouttype == EStoreType.Noliktava ||
                        storeouttype == EStoreType.Pakalpojumi ||
                        storeouttype == EStoreType.Citi;

                case EDocType.Iepirkuma_rēķins:
                    return storeouttype == EStoreType.Partneris ||
                        storeouttype == EStoreType.Citi;

            }
            return false;
        }

        /// <summary>
        /// Whether the receiving store (IDSTOREIN) has a type allowed for the document type. Counterpart of IsGoodStoreOut.
        /// Invoice-only types (no stock) also accept "Citi" as the partner side; intended by the owner, but the finance
        /// side doesn't handle a non-partner counterparty yet. see ISSUES.md #M-2
        /// </summary>
        public static bool IsGoodStoreIn(EDocType doctype, EStoreType storeintype)
        {
            if (storeintype == EStoreType.Nenoteikts) return false;
            switch (doctype)
            {
                case EDocType.Nenoteikts:
                    return false;

                case EDocType.Iepirkums:
                case EDocType.Pārvietots:
                case EDocType.Pierakstīts:
                case EDocType.No_noliktavas:
                case EDocType.Sākuma_atlikums:
                case EDocType.Saražots:
                    return storeintype == EStoreType.Noliktava;

                case EDocType.Saņemti_pakalpojumi:
                    return storeintype == EStoreType.Pakalpojumi;

                case EDocType.Realizācija:
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.Kredītrēķins_pircējam:
                case EDocType.Sniegti_pakalpojumi:
                    return storeintype == EStoreType.Partneris;

                case EDocType.Norakstīts:
                    return storeintype == EStoreType.Citi;

                case EDocType.Uz_noliktavu:
                    return storeintype == EStoreType.Noliktava_ārpus;

                case EDocType.Izlietots:
                    return storeintype == EStoreType.Ražošana;

                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return storeintype == EStoreType.Partneris ||
                        storeintype == EStoreType.Citi;

                case EDocType.Iepirkuma_rēķins:
                    return storeintype == EStoreType.Noliktava ||
                        storeintype == EStoreType.Pakalpojumi ||
                        storeintype == EStoreType.Citi;
            }
            return false;
        }

        /// <summary>
        /// Credit note types. They must reference the original document (IDCREDDOC) and no other type may
        /// (DataTasks.CheckDocHeader).
        /// </summary>
        public static bool IsCreditDoc(EDocType doctype)
        {
            return doctype == EDocType.Kredītrēķins_no_piegādātāja ||
                doctype == EDocType.Kredītrēķins_pircējam ||
                doctype == EDocType.Kredītrēķins_vienkāršs;
        }

        /// <summary>
        /// Customer-side types: the partner's account on the document is its receivables account ACC23
        /// (DataTasks.UpdateDocAcc).
        /// </summary>
        public static bool IsDoc231(EDocType doctype)
        {
            switch (doctype)
            {
                case EDocType.Realizācija:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.Kredītrēķins_pircējam:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Supplier-side types: the partner's account on the document is its payables account ACC53. Supplier returns and
        /// credit notes stay supplier-side although their goods go to the partner.
        /// </summary>
        public static bool IsDoc531(EDocType doctype)
        {
            switch (doctype)
            {
                case EDocType.Iepirkums:
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Iepirkuma_rēķins:
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Stock account (ACC21) of our store on the document, receiving side first. Null if neither side is ours.
        /// </summary>
        public static string GetAcc21(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (IsStoreOurs(dr_doc.XStoreInType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC21;
            if (IsStoreOurs(dr_doc.XStoreOutType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC21;
            return null;
        }

        /// <summary>Receivables account (ACC23) of the partner store on the document; null if there is no Partneris.</summary>
        public static string GetAcc231(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (IsStorePartner(dr_doc.XStoreInType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC23;
            if (IsStorePartner(dr_doc.XStoreOutType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC23;
            return null;
        }

        /// <summary>Payables account (ACC53) of the partner store on the document; null if there is no Partneris.</summary>
        public static string GetAcc531(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (IsStorePartner(dr_doc.XStoreInType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC53;
            if (IsStorePartner(dr_doc.XStoreOutType))
                return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC53;
            return null;
        }

        /// <summary>
        /// True for a credit note dated in the same month as the original document (CREDDOCDT). PVNCalc then prefers a
        /// posting scheme marked INCURMT, if one exists. Owner's rule: in the original's month a credit note posts like the
        /// original with negative amounts; later it posts on the opposite sides with positive amounts. Customer credit notes
        /// carry negative quantities, so their same-month schemes keep the sign and the later-month ones flip it (all rates
        /// since upgrade 054, #M-31); supplier credit notes carry positive quantities, so it is the other way round (same
        /// month flips, base code 401). Returns have no original date and always use the later-month scheme.
        /// </summary>
        public static bool IsCreditDocInTheSameMonth(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var doctp = dr_doc.XDocType;
            if (!IsCreditDoc(doctp)) return false;
            if (dr_doc.IsCREDDOCDTNull()) return false;
            bool rt = dr_doc.DT.FirstDayOfMonth() == dr_doc.CREDDOCDT.FirstDayOfMonth();
            return rt;
        }

        /// <summary>
        /// Internal types (same list as EDocType2.Iekšējs in GetDocType2). PVNCalc gives them no posting scheme (write-offs
        /// and write-ons are posted stock to stock); GetAccT refuses them.
        /// </summary>
        public static bool IsInnerDoc(EDocType doctype)
        {
            switch (doctype)
            {
                case EDocType.Pārvietots:
                case EDocType.Pierakstīts:
                case EDocType.No_noliktavas:
                case EDocType.Sākuma_atlikums:
                case EDocType.Saražots:
                case EDocType.Norakstīts:
                case EDocType.Uz_noliktavu:
                case EDocType.Izlietots:
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Types where the entered price is the purchase (cost) price, so FormM_Doc copies PRICE/TPRICE into
        /// BUYPRICE/TBUYPRICE. For outgoing types the cost comes from the stock links instead.
        /// </summary>
        public static bool PriceIsBuyPrice(EDocType doctype)
        {
            switch (doctype)
            {
                case EDocType.Iepirkums:
                case EDocType.Pārvietots:
                case EDocType.Saražots:
                case EDocType.Pierakstīts:
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.No_noliktavas:
                case EDocType.Uz_noliktavu:
                case EDocType.Sākuma_atlikums:
                case EDocType.Iepirkuma_rēķins:
                    return true;
            }
            return false;
        }


        /// <summary>
        /// Resolves an account placeholder of a VAT posting scheme (M_PVNRATES2) to the real account for a document row:
        /// 5731 for VAT, the store's stock/receivables/payables account, or the item category's income/expense account.
        /// Returns null when the document has no store of the needed kind; PVNCalc then reports a missing account.
        /// Internal documents never use schemes, hence the exception.
        /// </summary>
        public static string GetAccT(KlonsMDataSet.M_ROWSRow dr_row,
            EAccountsForTemplates tacc)
        {
            if (IsInnerDoc(dr_row.M_DOCSRow.XDocType))
                throw new Exception("Bad call.");
            switch (tacc)
            {
                case EAccountsForTemplates.Nav: return null;
                case EAccountsForTemplates.PVN: return "5731";
                case EAccountsForTemplates.Krājumi: return GetAcc21(dr_row.M_DOCSRow);
                case EAccountsForTemplates.Debitori: return GetAcc231(dr_row.M_DOCSRow);
                case EAccountsForTemplates.Kreditori: return GetAcc531(dr_row.M_DOCSRow);
                case EAccountsForTemplates.Ieņēmumi: return dr_row.M_ITEMSRow.M_ITEMS_CATRow.ACC6;
                case EAccountsForTemplates.Izmaksas: return dr_row.M_ITEMSRow.M_ITEMS_CATRow.ACC7;
            }
            return null;
        }

        /// <summary>
        /// Types without stock movement (services and invoice-only documents). For them the stock-posting step is implicit:
        /// FormM_Doc sets "posted" just before the finance posting and goes straight to "reopened" (deleting the finance
        /// document) when the document is opened again.
        /// </summary>
        public static bool SkipIegrāmatotOp(EDocType doctp)
        {
            switch (doctp)
            {
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Iepirkuma_rēķins:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Types where the original document's number, series and date may be typed in by hand on a credit note (FormM_Doc);
        /// for stock types they come from the referenced document. Same list as SkipIegrāmatotOp.
        /// </summary>
        /// <summary>
        /// Sales types that can be a final invoice after an advance invoice: they can carry the advance already paid
        /// (M_DOCS.PREPAID), which the e-invoice deducts from the amount payable (Peppol PrepaidAmount, BT-113). The advance
        /// invoice is referenced through CREDDOCDT / CREDDOCSR / CREDDOCNR.
        /// </summary>
        public static bool AllowPrepaid(EDocType doctp)
        {
            switch (doctp)
            {
                case EDocType.Realizācija:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Sniegti_pakalpojumi:
                    return true;
            }
            return false;
        }

        public static bool AlloeCreditDocDataEdit(EDocType doctp)
        {
            switch (doctp)
            {
                case EDocType.Realizācija:  // final invoice after an advance: reference to the advance invoice, typed by hand
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Iepirkuma_rēķins:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Types that get an automatic finance document per warehouse document (FormM_DocFin). The others (opening
        /// balance, transfer, production, consumption, outside warehouse) are booked in finance as a monthly summary;
        /// FormM_Doc marks them posted with XDoAutoFinOps = false. Intended (owner); the totals for that monthly posting
        /// come from the cost-of-sales report, which lists them by account (SP_M_REP_INNERACC_1/_2).
        /// Per-document postings carry only the income side; cost goes monthly through the cost-of-sales report.
        /// Norakstīts is posted per document anyway (taxes may apply) and is also in that report; one of the two is
        /// skipped per document (ACCTP1 / ACCTP2), ISSUES.md #M-13.
        /// </summary>
        public static bool AutoMakeFinOps(EDocType doctp)
        {
            switch (doctp)
            {
                case EDocType.Iepirkums:
                case EDocType.Realizācija:
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Kredītrēķins_pircējam:
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Norakstīts:
                case EDocType.Pierakstīts:
                case EDocType.Iepirkuma_rēķins:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return true;
            }
            return false;
        }

        /// <summary>Builds an int-keyed combo list from "key", "text" pairs.</summary>
        public static List<MyListItemInt> MakeListB(params string[] data)
        {
            return MakeListB1(data);
        }

        /// <summary>Array form of MakeListB; returns an empty list for an odd number of strings.</summary>
        public static List<MyListItemInt> MakeListB1(string[] data)
        {
            var list = new List<MyListItemInt>();
            if (data == null || data.Length == 0 || data.Length % 2 == 1) return list;
            for (int i = 0; i < data.Length; i += 2)
            {
                int k = int.Parse(data[i]);
                list.Add(new MyListItemInt(k, data[i + 1]));
            }
            return list;
        }

        /// <summary>Builds a short-keyed combo list from "key", "text" pairs (for SMALLINT columns).</summary>
        public static List<MyListItemInt16> MakeListA(params string[] data)
        {
            return MakeListA1(data);
        }

        /// <summary>Array form of MakeListA; returns an empty list for an odd number of strings.</summary>
        public static List<MyListItemInt16> MakeListA1(string[] data)
        {
            var list = new List<MyListItemInt16>();
            if (data == null || data.Length == 0 || data.Length % 2 == 1) return list;
            for (int i = 0; i < data.Length; i += 2)
            {
                short k = short.Parse(data[i]);
                list.Add(new MyListItemInt16(k, data[i + 1]));
            }
            return list;
        }
    }

    /// <summary>Key/text pair for combo boxes (int key; Key16 for SMALLINT-bound columns).</summary>
    public class MyListItemInt
    {
        public int Key { get; set; } = 0;
        public Int16 Key16 
        { 
            get => (Int16)Key; 
            set => Key = value; 
        }
        public string Val { get; set; } = null;

        public MyListItemInt(int key, string val)
        {
            Key = key;
            Val = val;
        }
    }

    /// <summary>Key/text pair for combo boxes (short key).</summary>
    public class MyListItemInt16
    {
        public short Key { get; set; } = 0;
        public string Val { get; set; } = null;

        public MyListItemInt16(short key, string val)
        {
            Key = key;
            Val = val;
        }
    }

    /// <summary>Key/text pair for combo boxes (nullable key; defaults to 0, not null).</summary>
    public class MyListItemIntN
    {
        public int? Key { get; set; } = 0;
        public string Val { get; set; } = null;

        public MyListItemIntN(int? key, string val)
        {
            Key = key;
            Val = val;
        }
    }

}
