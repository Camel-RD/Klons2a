using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Forms;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using FirebirdSql.Data.FirebirdClient;
using KlonsF.Classes;

namespace KlonsM.Classes
{
    /// <summary>
    /// <para>Warehouse operations on documents. Most of the work is done server-side by the SP_M_MAKELINKS_* procedures;
    /// this class validates first, runs the procedure and reloads what it changed.</para>
    /// <para>Posting to stock (ProcessDoc): header and per-type row checks, then, for outgoing types, credit notes and
    /// returns, a server-side dry run that returns per-row results, then the posting procedure. Posting links every
    /// outgoing row to the rows its quantity comes from (M_LINKS: ID2 = the posted row, ID1 = a lot, or for customer
    /// returns and credit notes the original sale row; returns also write negative lot links that give the units back)
    /// and sets the row's cost (BUYPRICE/TBUYPRICE). Sales take lots oldest first (FIFO) from incoming documents of any
    /// warehouse; returns to suppliers take that supplier's purchases newest first; customer returns and credit notes
    /// give back the original sale's lots. The costing method of the item category is not used (ISSUES.md #M-7).
    /// Opening a posted document (OpenDoc) removes its links and its finance document.</para>
    /// <para>Also: credit notes from a sale or purchase, credit notes from return documents, copying, full recalculation
    /// runs (FormM_SPRunner), translation of procedure errors into ErrorList messages, and temporary-ID replacement.</para>
    /// <para>Sign convention: see EDocType (customer returns and customer credit notes have negative quantities).</para>
    /// </summary>
    public static class DataTasks
    {
        public static KlonsData MyData => KlonsData.St;


        /// <summary>
        /// Name of a store/partner by ID; null if not loaded.
        /// </summary>
        public static string GetStoreName(int id)
        {
            return MyData.DataSetKlonsM.M_STORES.FindByID(id)?.NAME;
        }

        /// <summary>
        /// Code of a store/partner by ID; null if not loaded. Used in error messages.
        /// </summary>
        public static string GetStoreCode(int id)
        {
            return MyData.DataSetKlonsM.M_STORES.FindByID(id)?.CODE;
        }

        /// <summary>
        /// "code name" of a store/partner (current stock form header).
        /// </summary>
        public static string GetStoreCodeAndName(int id)
        {
            var dr_store = MyData.DataSetKlonsM.M_STORES.FindByID(id);
            if (dr_store == null) return null;
            return dr_store.CODE + " " + dr_store.NAME;
        }

        /// <summary>
        /// Store ID by code among the loaded stores (FormM_Doc: the default "main store" parameter).
        /// </summary>
        public static int? GetStoreIdByCode(string code)
        {
            var dr = MyData.DataSetKlonsM.M_STORES
                .WhereX(x => x.CODE == code)
                .FirstOrDefault();
            return dr == null ? (int?)null : dr.ID;
        }

        /// <summary>
        /// "barcode name" of an item, for messages and the item stock form.
        /// </summary>
        public static string GetItemCodeAndName(int id)
        {
            var dr = MyData.DataSetKlonsM.M_ITEMS.FindByID(id);
            if (dr == null) return null;
            return $"{dr.BARCODE} {dr.NAME.Nz()}";
        }

        /// <summary>
        /// Next value of the posting sequence GEN_M_DOCSEQ. IDSEQ orders documents and rows in time within a day: the
        /// posting procedures take lots in (DT, IDSEQ) order.
        /// </summary>
        public static int GetNextIdSeq()
        {
            return (int)MyData.KlonsMQueriesTableAdapter.SP_M_GEN_DOCSEQ();
        }

        /// <summary>
        /// Reserves count consecutive sequence values in one call; returns the first and last.
        /// </summary>
        public static (int id1, int id2) GetNextIdSeqRange(int count)
        {
            int id2 = (int)MyData.KlonsMQueriesTableAdapter.SP_M_GEN_DOCSEQ2(count);
            int id1 = id2 - count + 1;
            return (id1, id2);
        }

        /// <summary>
        /// Gives the document and its new rows (IDSEQ = -1) sequence values, in the rows' current order. The posting
        /// procedures renumber them again when the document is posted.
        /// </summary>
        public static void UpdateIdSeq(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (dr_doc.IDSEQ == -1)
                dr_doc.IDSEQ = GetNextIdSeq();
            var drs_rows = dr_doc.GetM_ROWSRows().WhereX(x => x.IDSEQ == -1).ToList();
            int ct = drs_rows.Count;
            if (ct == 0) return;
            (int id1, int id2) = GetNextIdSeqRange(ct);
            int cid = id1;
            foreach (var dr_row in drs_rows)
            {
                dr_row.IDSEQ = cid;
                cid++;
            }
        }

        /// <summary>
        /// Checks common to all types before posting: type, both stores and the number set; store types allowed for the
        /// document type (SomeDataDefs.IsGoodStoreOut/In); a credit note references its original and nothing else does;
        /// both document accounts (ACCIN/ACCOUT, set by UpdateDocAcc) are filled; a transfer stays within one stock account.
        /// Returns at the first error.
        /// </summary>
        public static ErrorList CheckDocHeader(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            if (dr_doc.XDocType == EDocType.Nenoteikts)
            {
                ret.AddDocError(dr_doc.ID, "Jānorāda dokumenta veids");
                return ret;
            }
            if (dr_doc.IDSTOREIN == 1 || dr_doc.IDSTOREOUT == 1)  // store ID 1 is the "not set" placeholder row
            {
                ret.AddDocError(dr_doc.ID, "Jānorāda noliktavas/partneri.");
                return ret;
            }
            if (dr_doc.NR.IsNOE())
            {
                ret.AddDocError(dr_doc.ID, "Jānorāda dokumenta numurs.");
                return ret;
            }
            if (!SomeDataDefs.IsGoodStoreOut(dr_doc.XDocType, dr_doc.XStoreOutType))
            {
                ret.AddDocError(dr_doc.ID, "Jānorāda dokumenta veidam atbilstoša izdevēja noliktava.");
                return ret;
            }
            if (!SomeDataDefs.IsGoodStoreIn(dr_doc.XDocType, dr_doc.XStoreInType))
            {
                ret.AddDocError(dr_doc.ID, "Jānorāda dokumenta veidam atbilstoša saņēmēja noliktava.");
                return ret;
            }
            if (SomeDataDefs.IsCreditDoc(dr_doc.XDocType) && dr_doc.IsIDCREDDOCNull())
            {
                ret.AddDocError(dr_doc.ID, "Kredītrēķinam nav norādīts sākotnējais rēķins.");
                return ret;
            }
            if (!SomeDataDefs.IsCreditDoc(dr_doc.XDocType) && !dr_doc.IsIDCREDDOCNull())
            {
                ret.AddDocError(dr_doc.ID, "Tikai kredītrēķinam var būt norādīts sākotnējais rēķins.");
                return ret;
            }

            if (dr_doc.PREPAID != 0M)
            {
                if (!SomeDataDefs.AllowPrepaid(dr_doc.XDocType))
                {
                    ret.AddDocError(dr_doc.ID, "Avansu var norādīt tikai realizācijai, pārdošanas rēķinam vai sniegtajiem pakalpojumiem.");
                    return ret;
                }
                if (dr_doc.PREPAID < 0M || dr_doc.PREPAID > dr_doc.SUMM)
                {
                    ret.AddDocError(dr_doc.ID, "Avansam jābūt no 0 līdz dokumenta summai.");
                    return ret;
                }
            }

            if (!IsGoodAcc(dr_doc.ACCOUT) || !IsGoodAcc(dr_doc.ACCIN))
            {
                ret.AddDocError(dr_doc.ID, "Izsniedzējam vai saņēmējam nav norādīti finanšu grāmatvedības konti.");
                return ret;
            }

            if (dr_doc.XDocType == EDocType.Pārvietots && dr_doc.ACCIN != dr_doc.ACCOUT)
            {
                ret.AddDocError(dr_doc.ID, "Pārvietošanas dokumentam izsniedzējam un saņēmējam finanšu konti nedrīkst atšķirties.");
                return ret;
            }
            return ret;
        }

        static bool IsGoodAcc(string acc) => !acc.IsNOE() && acc != "?" && acc != ".?";  // ".?" is the column default / "not set" placeholder

        /// <summary>
        /// Sets the document's two accounts from its stores: our side gets the store's stock account ACC21, a partner gets
        /// its receivable ACC23 on customer-side types or its payable ACC53 on supplier-side types (SomeDataDefs.IsDoc231/531).
        /// Called by FormM_Doc when the type or a store changes. ACCOUT is what the cost-of-sales reports credit
        /// (SP_M_REP_COSTACC_*). Note: "Citi" counts as ours here (ISSUES.md #M-2).
        /// </summary>
        public static void UpdateDocAcc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            bool is_storeout_ours = SomeDataDefs.IsStoreOurs(dr_doc.XStoreOutType);
            bool is_storein_ours = SomeDataDefs.IsStoreOurs(dr_doc.XStoreInType);
            if (is_storeout_ours)
                dr_doc.ACCOUT = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC21;
            if (is_storein_ours)
                dr_doc.ACCIN = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC21;
            if (is_storeout_ours && is_storein_ours) return;
            bool is_storeout_partner = SomeDataDefs.IsStorePartner(dr_doc.XStoreOutType);
            bool is_storein_partner = SomeDataDefs.IsStorePartner(dr_doc.XStoreInType);
            if (SomeDataDefs.IsDoc231(dr_doc.XDocType))
            {
                if (is_storeout_partner)
                    dr_doc.ACCOUT = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC23;
                if (is_storein_partner)
                    dr_doc.ACCIN = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC23;
            }
            else if (SomeDataDefs.IsDoc531(dr_doc.XDocType))
            {
                if (is_storeout_partner)
                    dr_doc.ACCOUT = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC53;
                if (is_storein_partner)
                    dr_doc.ACCIN = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC53;
            }
        }

        /// <summary>
        /// Every row must have the income (ACC6) and expense (ACC7) accounts taken from its item category.
        /// </summary>
        public static ErrorList CheckRowsForBadAcc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows();
            foreach (var dr_row in drs_rows)
            {
                if (!IsGoodAcc(dr_row.ACC6) || !IsGoodAcc(dr_row.ACC7))
                    ret.AddItemError(dr_row.IDITEM, "Artikulam nav norādīti finanšu grāmatvedības konti.");
            }
            return ret;
        }

        /// <summary>
        /// An item may appear only once in the document. Required by the per-row stock checks, which compare one row
        /// with the stock, not the item's total in the document.
        /// </summary>
        public static ErrorList CheckRowsForRepeatingItems(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0) return ret;

            var ids_items_morethanone = drs_rows
                .GroupBy(x => x.IDITEM)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToList();

            foreach (int id_items_morethanone in ids_items_morethanone)
            {
                ret.AddItemError(id_items_morethanone, "Artikuls ievadīts vairāk kā vienu reizi.");
            }
            return ret;
        }

        /// <summary>
        /// Validation for incoming types posted with SP_M_MAKELINKS_11 (purchase, opening balance, "from outside
        /// warehouse"): rows present, header, row accounts, positive quantities. Repeated items are allowed.
        /// </summary>
        public static ErrorList CheckDocForIepirkums(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);

            foreach (var dr_rows in drs_rows)
                ret += CheckRowForIepirkums(dr_rows);

            return ret;
        }

        /// <summary>
        /// Quantity must be positive.
        /// </summary>
        public static ErrorList CheckRowForIepirkums(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_doc = dr_row.M_DOCSRow;
            var dr_item = dr_row.M_ITEMSRow;
            int id_item = dr_item.ID;

            if (dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Nekorekts daudzums.");
            }

            return ret;
        }

        /// <summary>
        /// Validation for outgoing types posted with SP_M_MAKELINKS_01B (sale, write-off, consumption, "to outside
        /// warehouse"): header, accounts, no repeated items, quantity against the loaded stock of the issuing store, then the
        /// server-side check SP_M_MAKELINKS_02B (one result per row, "OK" or an error message).
        /// </summary>
        public static ErrorList CheckDocForRealizacija(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);

            foreach (var dr_rows in drs_rows)
                ret += CheckRowForRealizacija(dr_rows);

            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_02BTableAdapter();
            var table_checkrows = ad.GetDataBy_SP_M_MAKELINKS_02B(dr_doc.ID);

            foreach (var dr_checkrows in table_checkrows)
            {
                if (dr_checkrows.RESULT == "OK") continue;
                ret += GetErrorListFromMessage(dr_checkrows.RESULT);
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be positive and not above the issuing store's stock (M_ITEMS_PER_STORE as loaded, so possibly
        /// stale; the server check follows). Service rows: only a positive quantity. Also used for transfers.
        /// </summary>
        public static ErrorList CheckRowForRealizacija(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_doc = dr_row.M_DOCSRow;
            var dr_item = dr_row.M_ITEMSRow;
            int id_storeout = dr_doc.IDSTOREOUT;
            int id_item = dr_item.ID;
            // services have no stock (no M_ITEMS_PER_STORE row): only the quantity sign is checked
            if (dr_item.XIsServices)
            {
                if (dr_row.AMOUNT <= 0)
                    ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            var table_itemsperstore = MyData.DataSetKlonsM.M_ITEMS_PER_STORE;
            var dr_amount = table_itemsperstore.FindByIDITEMIDSTORE(id_item, id_storeout);

            if (dr_amount == null || dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            if (dr_amount == null || dr_amount.AMOUNT < dr_row.AMOUNT)
            {
                ret.AddItemError(id_item, "Nepietiekams atlikums.");
                return ret;
            }

            return ret;
        }


        /// <summary>
        /// Validation for a credit note to a customer: header, accounts, no repeated items, negative quantities, then the
        /// server-side check SP_M_MAKELINKS_52 (against the original sale and earlier credit notes). _52 can also raise an
        /// exception ("used amount greater than sale"); it is turned into the error list.
        /// </summary>
        public static ErrorList CheckDocForRealizacijasKreditrekins(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);

            foreach (var dr_rows in drs_rows)
                ret += CheckRowForRealizacijasKreditrekins(dr_rows);

            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.MAKELINKS_CHECK_1TableAdapter();
            KlonsF.DataSets.KlonsMRepDataSet.MAKELINKS_CHECK_1DataTable table_checkrows;
            try
            {
                table_checkrows = ad.GetDataBy_SP_M_MAKELINKS_52(dr_doc.ID);
            }
            catch (Exception ex)
            {
                ret += GetErrorListFromMessage(ex.Message);
                return ret;
            }

            foreach(var dr_checkrows in table_checkrows)
            {
                if (dr_checkrows.RESULT == "OK") continue;
                ret += GetErrorListFromMessage(dr_checkrows.RESULT);
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be negative (the credit note reverses part of a sale). The message states the rule, not the fault.
        /// </summary>
        public static ErrorList CheckRowForRealizacijasKreditrekins(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_item = dr_row.M_ITEMSRow;
            int id_item = dr_item.ID;

            if (dr_row.AMOUNT >= 0)
            {
                ret.AddItemError(id_item, "Realizācijas kredītrēķinā uzrāda negatīvu daudzumu.");
                return ret;
            }

            return ret;
        }

        /// <summary>
        /// Validation for a credit note from a supplier: header, accounts, no repeated items, positive quantities within the
        /// warehouse's stock, then the server-side check SP_M_MAKELINKS_62 (against the original purchase).
        /// </summary>
        public static ErrorList CheckDocForPiegadatajaKreditrekins(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);

            foreach (var dr_rows in drs_rows)
                ret += CheckRowForPiegadatajaKreditrekins(dr_rows);

            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.MAKELINKS_CHECK_1TableAdapter();
            var table_checkrows = ad.GetDataBy_SP_M_MAKELINKS_62(dr_doc.ID);

            foreach (var dr_checkrows in table_checkrows)
            {
                if (dr_checkrows.RESULT == "OK") continue;
                ret += GetErrorListFromMessage(dr_checkrows.RESULT);
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be positive and not above the issuing warehouse's loaded stock: the credited goods leave our
        /// warehouse. Service rows: only a positive quantity.
        /// </summary>
        public static ErrorList CheckRowForPiegadatajaKreditrekins(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_doc = dr_row.M_DOCSRow;
            var dr_item = dr_row.M_ITEMSRow;
            int id_storeout = dr_doc.IDSTOREOUT;
            int id_item = dr_item.ID;
            // services have no stock (no M_ITEMS_PER_STORE row): only the quantity sign is checked
            if (dr_item.XIsServices)
            {
                if (dr_row.AMOUNT <= 0)
                    ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            var table_itemsperstore = MyData.DataSetKlonsM.M_ITEMS_PER_STORE;
            var dr_amount = table_itemsperstore.FindByIDITEMIDSTORE(id_item, id_storeout);

            if (dr_amount == null || dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            if (dr_amount == null || dr_amount.AMOUNT < dr_row.AMOUNT)
            {
                ret.AddItemError(id_item, "Nepietiekams atlikums.");
                return ret;
            }

            return ret;
        }


        /// <summary>
        /// Validation for a return to a supplier, and with setprice = true also prices the rows (FormM_Doc "fill prices",
        /// before making credit notes). Checks header, accounts, no repeated items and stock, then the dry run
        /// SP_M_MAKELINKS_22B: one row per non-service row with the cost of the purchase lots that the return would take
        /// (that supplier's purchases, newest first) or an error. setprice writes that cost as the row's price.
        /// </summary>
        public static ErrorList CheckDocForAtgrieztsPiegadatajam(
            KlonsMDataSet.M_DOCSRow dr_doc, bool setprice)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            if (ret.HasErrors) return ret;

            var ids_items_morethanone = drs_rows
                .GroupBy(x => x.IDITEM)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToList();

            if (ids_items_morethanone.Count > 0)
            {
                foreach (int id_items_morethanone in ids_items_morethanone)
                {
                    ret.AddItemError(id_items_morethanone, "Artikuls ievadīts vairāk kā vienu reizi.");
                }
                return ret;
            }

            var items_withallamount = drs_rows  // per-item total; equals the row amount, since repeated items were rejected above
                .GroupBy(x => x.IDITEM)
                .Select(x => (key: x.Key, amount: x.Sum(y => y.AMOUNT)));

            var drs_rows_withallamount = drs_rows
                .Join(items_withallamount, x => x.IDITEM, x => x.key, (dr, y) => (dr, y.amount));


            foreach (var dr_row_withallamount in drs_rows_withallamount)
            {
                ret += CheckRowForAtgrieztsPiegadatajam(dr_row_withallamount.dr, dr_row_withallamount.amount);
            }

            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_02BTableAdapter();
            var table_rowchecks = ad.GetDataBy_SP_M_MAKELINKS_22B(dr_doc.ID);

            if (table_rowchecks.Rows.Count == 0)  // only service rows, or no rows returned at all
            {
                ret.AddError("", "Nav atlikuma atgiešanai.");
                return ret;
            }

            foreach (var row_checks in table_rowchecks)
            {
                if (row_checks.RESULT == "OK") continue;
                ret += GetErrorListFromMessage(row_checks.RESULT);
            }

            if (ret.HasErrors) return ret;

            if (!setprice) return ret;
            
            foreach (var dr_row in drs_rows)
            {
                if (dr_row.XIsServices) continue;
                var dr_checks = table_rowchecks.Where(x => x.IDROW == dr_row.ID).Single();  // the procedure returns exactly one row per non-service row
                dr_row.PRICE0 = dr_checks.BUYPRICE;
                dr_row.DISCOUNT = 0f;
                dr_row.PRICE = dr_checks.BUYPRICE;
                dr_row.TPRICE = dr_checks.TBUYPRICE;
            }

            return ret;
        }

        /// <summary>
        /// Quantity positive and not above the warehouse's loaded stock. Service rows: only a positive quantity.
        /// </summary>
        public static ErrorList CheckRowForAtgrieztsPiegadatajam(KlonsMDataSet.M_ROWSRow dr_row, decimal allamount)
        {
            var ret = new ErrorList();
            var dr_doc = dr_row.M_DOCSRow;
            var dr_item = dr_row.M_ITEMSRow;
            int id_storeout = dr_doc.IDSTOREOUT;
            int id_item = dr_item.ID;
            // services have no stock (no M_ITEMS_PER_STORE row): only the quantity sign is checked
            if (dr_item.XIsServices)
            {
                if (dr_row.AMOUNT <= 0)
                    ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            var table_itemsperstore = MyData.DataSetKlonsM.M_ITEMS_PER_STORE;
            var dr_amount = table_itemsperstore.FindByIDITEMIDSTORE(id_item, id_storeout);

            if (dr_amount == null || dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Nekorekts daudzums.");
                return ret;
            }

            if (dr_amount == null || dr_amount.AMOUNT < dr_row.AMOUNT || allamount < dr_row.AMOUNT)
            {
                ret.AddItemError(id_item, "Nepietiekams atlikums.");
                return ret;
            }

            return ret;
        }


        /// <summary>
        /// Validation for a return from a customer (negative quantities, sale direction), and with setprice = true also
        /// prices the rows. Dry run SP_M_MAKELINKS_33B finds the sales to that customer the return reverses (newest first)
        /// and returns their sale price and cost. setprice sets PRICE0/PRICE to the (positive) sale price and TPRICE to the
        /// negated total, so TPRICE = AMOUNT × PRICE with the negative quantity, OLDPRICE/TOLDPRICE to the original sale
        /// values, BUYPRICE to the positive unit cost and TBUYPRICE to the negative total, as the posting (_31A) writes them.
        /// </summary>
        public static ErrorList CheckDocForAtgrieztsNoPircēja(
            KlonsMDataSet.M_DOCSRow dr_doc, bool setprice)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            if (ret.HasErrors) return ret;

            var ids_items_morethanone = drs_rows
                .GroupBy(x => x.IDITEM)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToList();

            if (ids_items_morethanone.Count > 0)
            {
                foreach (int id_items_morethanone in ids_items_morethanone)
                {
                    ret.AddItemError(id_items_morethanone, "Artikuls ievadīts vairāk kā vienu reizi.");
                }
                return ret;
            }

            var items_withallamount = drs_rows
                .GroupBy(x => x.IDITEM)
                .Select(x => (key: x.Key, amount: x.Sum(y => y.AMOUNT)));

            var drs_rows_withallamount = drs_rows
                .Join(items_withallamount, x => x.IDITEM, x => x.key, (dr, y) => (dr, y.amount));


            foreach (var dr_row_withallamount in drs_rows_withallamount)
            {
                ret += CheckRowForAtgrieztsNoPircēja(dr_row_withallamount.dr, dr_row_withallamount.amount);
            }
            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_33BTableAdapter();
            var table_rowchecks = ad.GetDataBy_SP_M_MAKELINKS_33B(dr_doc.ID);

            if (table_rowchecks.Rows.Count == 0)
            {
                ret.AddError("", "Nav atlikuma atgiešanai.");
                return ret;
            }

            foreach (var row_checks in table_rowchecks)
            {
                if (row_checks.RESULT == "OK") continue;
                ret += GetErrorListFromMessage(row_checks.RESULT);
            }

            if (ret.HasErrors) return ret;

            if (!setprice) return ret;

            foreach (var dr_row in drs_rows)
            {
                if (dr_row.XIsServices) continue;
                var dr_checks = table_rowchecks.Where(x => x.IDROW == dr_row.ID).Single();
                dr_row.PRICE0 = dr_checks.SELLPRICE;
                dr_row.DISCOUNT = 0f;
                dr_row.PRICE = dr_checks.SELLPRICE;
                dr_row.TPRICE = -dr_checks.SELLTOTALPRICE;
                dr_row.OLDPRICE = dr_checks.SELLPRICE;
                dr_row.TOLDPRICE = dr_checks.SELLTOTALPRICE;
                dr_row.BUYPRICE = dr_checks.BUYPRICE;
                dr_row.TBUYPRICE = -dr_checks.BUYTOTALPRICE;
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be negative. No stock check: the goods come back.
        /// </summary>
        public static ErrorList CheckRowForAtgrieztsNoPircēja(KlonsMDataSet.M_ROWSRow dr_row, decimal allamount)
        {
            var ret = new ErrorList();
            var dr_doc = dr_row.M_DOCSRow;
            var dr_item = dr_row.M_ITEMSRow;
            int id_item = dr_item.ID;

            if (dr_row.AMOUNT >= 0)
            {
                ret.AddItemError(id_item, "No pircēja atgrieztas preces dokumentā uzrāda negatīvus daudzumus.");
                return ret;
            }

            //if (dr_item.XIsServices) return ret;

            return ret;
        }


        /// <summary>
        /// Validation for a write-on (surplus found): header, accounts, no repeated items, positive quantities, and a last
        /// price for every goods item from SP_M_MAKELINKS_12 (latest posted purchase, opening balance or production up to the
        /// document date; no row when there is none, which refuses posting). With setprice = true the rows are priced at it.
        /// </summary>
        public static ErrorList CheckDocForPierakstīts(
            KlonsMDataSet.M_DOCSRow dr_doc, bool setprice)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);
            if (ret.HasErrors) return ret;


            foreach (var dr_row in drs_rows)
                ret += CheckRowForPierakstīts(dr_row);
            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_12TableAdapter();
            var table_lastprices = ad.GetDataBy_SP_M_MAKELINKS_12(dr_doc.ID);

            var drs_missinglastprice = drs_rows
                .Where(x => !x.XIsServices && !table_lastprices.Where(y => y.IDITEM == x.IDITEM).Any())
                .ToList();

            foreach (var dr in drs_missinglastprice)
                ret.AddItemError(dr.IDITEM, "Nav atrasta pēdējā iepirkuma cena.");


            if (ret.HasErrors) return ret;

            if (!setprice) return ret;

            foreach (var dr_row in drs_rows)
            {
                if (dr_row.XIsServices) continue;
                var dr_lastprice = table_lastprices.Where(x => x.IDITEM == dr_row.IDITEM).FirstOrDefault();
                if(dr_lastprice == null)
                {
                    dr_row.PRICE0 = 0M;
                    dr_row.DISCOUNT = 0f;
                    dr_row.PRICE = 0M;
                    dr_row.TPRICE = 0M;
                    dr_row.BUYPRICE = 0M;
                    dr_row.TBUYPRICE = 0M;
                }
                else
                {
                    var price = dr_lastprice.LASTBUYPRICE;
                    var tprice = Math.Round(price * dr_row.AMOUNT, 2);  // banker's rounding here, away-from-zero in FormM_Doc; the posting procedure recomputes the total anyway
                    dr_row.PRICE0 = price;
                    dr_row.DISCOUNT = 0f;
                    dr_row.PRICE = price;
                    dr_row.TPRICE = tprice;
                    dr_row.BUYPRICE = price;
                    dr_row.TBUYPRICE = tprice;
                }
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be positive.
        /// </summary>
        public static ErrorList CheckRowForPierakstīts(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_item = dr_row.M_ITEMSRow;
            int id_item = dr_item.ID;

            if (dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Daudzumam jābūt lielākam par 0.");
                return ret;
            }

            return ret;
        }


        /// <summary>
        /// Validation for produced goods: header, accounts, no repeated items, positive quantities, and a production cost
        /// for every item from SP_M_MAKELINKS_14A (taken from the item card; zero counts as missing). With setprice = true the
        /// rows are priced at that cost (no caller passes true; FormM_Doc pre-fills PRODCOST when the item is chosen). Posted
        /// like a purchase (SP_M_MAKELINKS_11): the rows become new lots at the price on the row.
        /// </summary>
        public static ErrorList CheckDocForSaražots(
            KlonsMDataSet.M_DOCSRow dr_doc, bool setprice)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);
            if (ret.HasErrors) return ret;


            foreach (var dr_row in drs_rows)
                ret += CheckRowForSaražots(dr_row);
            if (ret.HasErrors) return ret;

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_14ATableAdapter();
            var table_prodcosts = ad.GetDataBy_SP_M_MAKELINKS_14A(dr_doc.ID);

            var drs_missinglastprice = drs_rows
                .Where(x => !table_prodcosts.Where(y => y.IDITEM == x.IDITEM).Any())
                .ToList();

            foreach (var dr in drs_missinglastprice)
                ret.AddItemError(dr.IDITEM, "Nav atrasta pašizmaksa.");

            var iditems_zerocost = table_prodcosts
                .Where(x => x.PRODCOST == 0M)
                .Select(x => x.IDITEM)
                .ToList();

            foreach (var iditem in iditems_zerocost)
                ret.AddItemError(iditem, "Nav norādīta pašizmaksa.");

            if (ret.HasErrors) return ret;

            if (!setprice) return ret;

            foreach (var dr_row in drs_rows)
            {
                if (dr_row.XIsServices) continue;
                var dr_costs = table_prodcosts.Where(x => x.IDITEM == dr_row.IDITEM).FirstOrDefault();
                if (dr_costs == null)
                {
                    dr_row.PRICE0 = 0M;
                    dr_row.DISCOUNT = 0f;
                    dr_row.PRICE = 0M;
                    dr_row.TPRICE = 0M;
                    dr_row.BUYPRICE = 0M;
                    dr_row.TBUYPRICE = 0M;
                }
                else
                {
                    var price = dr_costs.PRODCOST;
                    var tprice = Math.Round(price * dr_row.AMOUNT, 2);
                    dr_row.PRICE0 = price;
                    dr_row.DISCOUNT = 0f;
                    dr_row.PRICE = price;
                    dr_row.TPRICE = tprice;
                    dr_row.BUYPRICE = price;
                    dr_row.TBUYPRICE = tprice;
                }
            }

            return ret;
        }

        /// <summary>
        /// Quantity must be positive.
        /// </summary>
        public static ErrorList CheckRowForSaražots(KlonsMDataSet.M_ROWSRow dr_row)
        {
            var ret = new ErrorList();
            var dr_item = dr_row.M_ITEMSRow;
            int id_item = dr_item.ID;

            if (dr_row.AMOUNT <= 0)
            {
                ret.AddItemError(id_item, "Daudzumam jābūt lielākam par 0.");
                return ret;
            }

            return ret;
        }

        /// <summary>
        /// Runs one posting procedure and reloads the document, its rows and the affected items' stock data from the
        /// database (the procedures change prices, links and quantities server-side). Database exceptions carry
        /// item:[n] / store:[n] markers, which GetErrorListFromMessage turns into Latvian messages attached to the item.
        /// </summary>
        public static ErrorList ProcessDocXXX(KlonsMDataSet.M_DOCSRow dr_doc,
            Action act)
        {
            var ret = new ErrorList();
            try
            {
                act();
                DataMLoader.LoadDocAndRowsByFilter(dr_doc.ID, false);
                DataMLoader.LoadLatestAmountsByDoc(dr_doc.ID);
                return ret;
            }
            catch (Exception ex)
            {
                ret += GetErrorListFromMessage(ex.Message);
                return ret;
            }
        }

        static int docstate_iegrāmatots = (int)EDocState.Iegrāmatots;  // new state passed to every posting procedure
        /// <summary>
        /// Posts an incoming document (purchase, opening balance): SP_M_MAKELINKS_11 updates stock amounts, makes each
        /// row a lot with cost = its price, renumbers IDSEQ and sets the state. No links: incoming rows are what others link to.
        /// </summary>
        public static ErrorList ProcessDocIepirkums(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc, 
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_11(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts an outgoing document: SP_M_MAKELINKS_01B updates stock amounts and, per non-service row, links it to the
        /// oldest open lots of the item (SP_M_MAKELINKS_01A, FIFO over all warehouses) and sets its cost from them.
        /// </summary>
        public static ErrorList ProcessDocRealizacija(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_01B(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts a credit note to a customer: SP_M_MAKELINKS_51B links each (negative) row back to the original sale row and
        /// its lots, checking against the sale and earlier credit notes and returns of that sale row. It re-prices every row
        /// at the original sale price and cost, so this type can only reverse quantities; a price reduction needs
        /// Kredītrēķins_vienkāršs. Units already given back to a lot by earlier credit notes or returns of the same sale are
        /// not given back again.
        /// </summary>
        public static ErrorList ProcessDocRealizacijasKreditrekins(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_51B(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts a credit note from a supplier: SP_M_MAKELINKS_61B links each row to the original purchase row, checking
        /// against the quantity received and already used.
        /// </summary>
        public static ErrorList ProcessDocPiegadatajaKreditrekins(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_61B(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts a return to a supplier: SP_M_MAKELINKS_21B links each row to that supplier's purchase lots, newest first,
        /// and sets the row's cost from them.
        /// </summary>
        public static ErrorList ProcessDocAtgrieztsPiegadatajam(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_21B(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }
        
        /// <summary>
        /// Posts a return from a customer: SP_M_MAKELINKS_31B links each (negative) row to earlier sales to that customer.
        /// </summary>
        public static ErrorList ProcessDocAtgrieztsNoPirceja(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_31B(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts a transfer between our stores: SP_M_MAKELINKS_41 moves the per-store amounts (SP_M_CALC_DOC_AMOUNTS, which
        /// refuses a shortage in the issuing store), renumbers and sets the state. Lots are company-wide, so no links.
        /// </summary>
        public static ErrorList ProcessDocPārvietots(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_41(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts a write-on: SP_M_MAKELINKS_13 prices each row at the last price of a purchase, opening balance or production
        /// (CheckDocForPierakstīts has made sure there is one) and makes it a lot.
        /// </summary>
        public static ErrorList ProcessDocPierakstīts(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_13(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Posts produced goods like a purchase (SP_M_MAKELINKS_11): rows become lots at their entered cost.
        /// </summary>
        public static ErrorList ProcessDocSaražots(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = ProcessDocXXX(dr_doc,
                () => MyData.KlonsMQueriesTableAdapter.SP_M_MAKELINKS_11(dr_doc.ID, docstate_iegrāmatots));
            return ret;
        }

        /// <summary>
        /// Reads the number in a "name:[123]" marker that the procedures put into their exception texts (item, store,
        /// idrow). Null if absent.
        /// </summary>
        public static int? GetIdFromErrorMessage(string msg, string idname)
        {
            if (msg.IsNOE()) return null;
            var s1 = $"{idname}:[";
            int k1 = msg.IndexOf(s1);
            if (k1 == -1) return null;
            k1 += s1.Length;
            int k2 = msg.IndexOf(']', k1);
            if (k2 == -1) return null;
            var s2 = msg.Substring(k1, k2 - k1);
            if (!int.TryParse(s2, out int ret)) return null;
            return ret;
        }

        /// <summary>
        /// Turns a procedure exception into one Latvian message with store code and item name (for FormM_SPRunner). Some
        /// prefixes are shortened to also match the procedures' misspelt texts ("reveived", "Amount mus be negative").
        /// Firebird puts the exception name ("EX_FAILURE") on the first line and the text on the second.
        /// </summary>
        public static string GetErrorInfoFromMessage(string msg)
        {
            var ret = msg;
            var s1 = msg;
            var ss = msg.Split("\r\n".ToArray(), StringSplitOptions.RemoveEmptyEntries);
            if (ss.Length > 1 && msg.StartsWith("EX_FAILURE"))
                s1 = ss[1];
            
            if (s1.StartsWith("Amount cant be < 0"))
                return "Daudzums nedrīkst būt negatīvs.";

            bool TestErrorA(string startswith, string msgformat)
            {
                if (!s1.StartsWith(startswith)) return false;
                int? iditem = GetIdFromErrorMessage(msg, "item");
                int? idstore = GetIdFromErrorMessage(msg, "store");
                if (iditem.HasValue && idstore.HasValue)
                {
                    var itemdata = GetItemCodeAndName(iditem.Value);
                    var storecode = GetStoreCode(idstore.Value);
                    ret = $"{msgformat}\nNoliktava: {storecode}\nArtikuls: {itemdata}";
                }
                else if (iditem.HasValue)
                {
                    var itemdata = GetItemCodeAndName(iditem.Value);
                    ret = $"{msgformat}\nArtikuls: {itemdata}";
                }
                else
                {
                    ret = msgformat;
                }
                return true;
            }

            if (TestErrorA("Not enough amount in stock", 
                "Nepietiekams atlikums noliktavā."))
                return ret;

            if (TestErrorA("Not enough amount recieved from supplier to return",
                "Nepietiekams daudzums saņemts no piegādātāja lai atgrieztu."))
                return ret;

            if (TestErrorA("Not enough amount sent to buyer to return",
                "Nepietiekams atlikums nosūtīts pircējam lai atgrieztu."))
                return ret;

            if (TestErrorA("Credited amount greater than sale",
                "Kredītrēķinā daudzums lielāks kā sākotnējā rēķinā."))
                return ret;

            if (TestErrorA("Used amount greater than sale",
                "Kredītrēķinos norādītais daudzums lielāks kā sākotnējā rēķinā."))
                return ret;

            if (TestErrorA("Credited amount greater than re",  // "received" (61A, 62) and "reveived" (RECALCITEM_06)
                "Kredītrēķinā daudzums lielāks kā sākotnējā rēķinā."))
                return ret;

            if (TestErrorA("Used amount greater than received",
                "Kredītrēķinos un izejošajos rēķinos norādītais daudzums lielāks kā sākotnējā rēķinā."))
                return ret;
            
            if (TestErrorA("Items in row used in other doc",
                "Prece izmantota citā dokumentā."))
                return ret;
            
            if (TestErrorA("Creditdoc date older than original doc",
                "Kredītrēķina datums vecāks kā originālā dokumenta datums."))
                return ret;
            
            if (TestErrorA("Amount mus",  // "Amount must be negative" (31A, 51A), "Amount mus be negative" (52)
                "Realizācijas kredītrēķinā norādītajiem daudzumiem jābūt negatīviem."))
                return ret;
            return ret;
        }

        /// <summary>
        /// Like GetErrorInfoFromMessage, but returns an ErrorList with the error attached to the item, so the document form
        /// can mark the row. Unknown messages are passed through unchanged.
        /// </summary>
        public static ErrorList GetErrorListFromMessage(string msg)
        {
            var ret = new ErrorList();
            var s1 = msg;
            var ss = msg.Split("\r\n".ToArray(), StringSplitOptions.RemoveEmptyEntries);
            if (ss.Length > 1 && msg.StartsWith("EX_FAILURE"))
                s1 = ss[1];

            if (s1.StartsWith("Amount cant be < 0"))
            {
                ret.AddError("", $"Daudzums nedrīkst būt negatīvs.");
                return ret;
            }

            bool TestErrorA(string startswith, string msgformat, string msgformat2)
            {
                if (!s1.StartsWith(startswith)) return false;
                int? iditem = GetIdFromErrorMessage(msg, "item");
                int? idstore = GetIdFromErrorMessage(msg, "store");
                if (iditem.HasValue && idstore.HasValue)
                {
                    var storecode = GetStoreCode(idstore.Value);
                    var fmsg = msgformat + string.Format(msgformat2, storecode);
                    ret.AddItemError(iditem.Value, fmsg);
                }
                else if (iditem.HasValue)
                {
                    ret.AddItemError(iditem.Value, msgformat);
                }
                else
                {
                    ret.AddError("", msgformat);
                }
                return true;
            }

            if (TestErrorA("Not enough amount in stock", 
                "Nepietiekams atlikums noliktavā.", "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Not enough amount recieved from supplier to return",
                "Nepietiekams daudzums saņemts no piegādātāja lai atgrieztu.", 
                "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Not enough amount sent to buyer to return",
                "Nepietiekams atlikums nosūtīts pircējam lai atgrieztu.", "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Credited amount greater than sale",
                "Kredītrēķinā daudzums lielāks kā sākotnējā rēķinā.",
                "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Used amount greater than sale",
                "Kredītrēķinos norādītais daudzums lielāks kā sākotnējā rēķinā.", 
                "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Credited amount greater than re",
                "Kredītrēķinā daudzums lielāks kā sākotnējā rēķinā.", 
                "\nNoliktava: {0}"))
                return ret;

            if (TestErrorA("Used amount greater than received",
                "Kredītrēķinos un izejošajos rēķinos norādītais daudzums lielāks kā sākotnējā rēķinā.", 
                "\nNoliktava: {0}"))
                return ret;
            
            if (TestErrorA("Items in row used in other doc",
                "Prece izmantota citā dokumentā.", ""))
                return ret;
            
            if (TestErrorA("Creditdoc date older than original doc",
                "Kredītrēķina datums vecāks kā originālā dokumenta datums.", ""))
                return ret;
            
            if (TestErrorA("Amount mus",
                "Realizācijas kredītrēķinā norādītajiem daudzumiem jābūt negatīviem.", ""))
                return ret;

            ret.AddError("", msg);
            return ret;
        }

        /// <summary>
        /// Validation for a transfer: header, accounts, no repeated items, quantities against the issuing store's stock
        /// (CheckRowForRealizacija).
        /// </summary>
        public static ErrorList CheckDocForPārvietots(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                ret.AddError("dokuments", "Dokuments nesatur rindas.");
                return ret;
            }

            ret += CheckDocHeader(dr_doc);
            ret += CheckRowsForBadAcc(dr_doc);
            ret += CheckRowsForRepeatingItems(dr_doc);
            if (ret.HasErrors) return ret;

            foreach (var dr_row in drs_rows)
                ret += CheckRowForRealizacija(dr_row);

            return ret;
        }

        /// <summary>
        /// Posting to stock ("Iegrāmatot"). Dispatches by type to a check and a posting procedure:
        /// - purchase, opening balance, from outside warehouse: CheckDocForIepirkums + SP_M_MAKELINKS_11;
        /// - sale, write-off, consumption, to outside warehouse: CheckDocForRealizacija + SP_M_MAKELINKS_01B (FIFO links);
        /// - credit notes, returns, write-on: their own check and procedure; production: own check, posted like a
        ///   purchase (SP_M_MAKELINKS_11);
        /// - transfer: CheckDocForPārvietots + SP_M_MAKELINKS_41 (amounts only, no links).
        /// Service and invoice-only types (14, 15, 18..21) match no branch and return no errors without posting anything;
        /// FormM_Doc handles their state itself (SomeDataDefs.SkipIegrāmatotOp).
        /// The procedures recalculate amounts, write links and costs, renumber IDSEQ and set the state; the document, its rows
        /// and the items' stock are then reloaded (ProcessDocXXX). Finance postings are made separately (FormM_DocFin).
        /// </summary>
        public static ErrorList ProcessDoc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var err = CheckDocHeader(dr_doc);
            if (err.HasErrors) return err;
            if (!dr_doc.IsOpenForChanges)
            {
                err.AddDocError(dr_doc.ID, "Dokuments jau iegrāmatots.");
                return err;
            }
            if (dr_doc.XDocType == EDocType.Iepirkums ||
                dr_doc.XDocType == EDocType.Sākuma_atlikums ||
                dr_doc.XDocType == EDocType.No_noliktavas)
            {
                err = CheckDocForIepirkums(dr_doc);
                if (err.HasErrors) return err;
                err += ProcessDocIepirkums(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Realizācija ||
                dr_doc.XDocType == EDocType.Norakstīts ||
                dr_doc.XDocType == EDocType.Uz_noliktavu ||
                dr_doc.XDocType == EDocType.Izlietots)
            {
                err = CheckDocForRealizacija(dr_doc);
                if (err.HasErrors) return err;
                err += ProcessDocRealizacija(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Kredītrēķins_pircējam)
            {
                err = CheckDocForRealizacijasKreditrekins(dr_doc);
                if (err.HasErrors) return err;
                err += ProcessDocRealizacijasKreditrekins(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Kredītrēķins_no_piegādātāja)
            {
                err = CheckDocForPiegadatajaKreditrekins(dr_doc);
                if (err.HasErrors) return err;
                err += ProcessDocPiegadatajaKreditrekins(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Atgriezts_piegādātājam)
            {
                err = CheckDocForAtgrieztsPiegadatajam(dr_doc, false);
                if (err.HasErrors) return err;
                err += ProcessDocAtgrieztsPiegadatajam(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Atgriezts_no_pircēja)
            {
                err = CheckDocForAtgrieztsNoPircēja(dr_doc, false);
                if (err.HasErrors) return err;
                err += ProcessDocAtgrieztsNoPirceja(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Pārvietots)
            {
                err = CheckDocForPārvietots(dr_doc);
                if (err.HasErrors) return err;
                err += ProcessDocPārvietots(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Pierakstīts)
            {
                err = CheckDocForPierakstīts(dr_doc, false);
                if (err.HasErrors) return err;
                err += ProcessDocPierakstīts(dr_doc);
                return err;
            }
            if (dr_doc.XDocType == EDocType.Saražots)
            {
                err = CheckDocForSaražots(dr_doc, false);
                if (err.HasErrors) return err;
                err += ProcessDocSaražots(dr_doc);
                return err;
            }


            return err;
        }

        /// <summary>
        /// Removes the finance document of a warehouse document: drops it from the loaded finance data, then deletes it in
        /// the database (SP_M_DEL_FINDOC).
        /// </summary>
        public static void DoDeleteFinDocByDocM(int iddocm)
        {
            DataTasks.DetachFinDocByIdDocM(iddocm);
            MyData.KlonsMQueriesTableAdapter.SP_M_DEL_FINDOC(iddocm);
        }

        /// <summary>
        /// "Open for correction": SP_M_REMOVELINKS_01 refuses if another document already consumed any of this
        /// document's rows (they are someone's lot), otherwise deletes this document's links, marks the lots it had used up as
        /// available again, reverses its stock amounts, sets the state and deletes the finance document. The finance document
        /// is then deleted again client-side (harmless repeat).
        /// </summary>
        public static ErrorList OpenDoc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            if (dr_doc.IsOpenForChanges)
                return ret;
            var newstate = (int)EDocState.Atvērts;
            try
            {
                MyData.KlonsMQueriesTableAdapter.SP_M_REMOVELINKS_01(dr_doc.ID, newstate);
                DataMLoader.LoadDocAndRowsByFilter(dr_doc.ID, false);
                DataMLoader.LoadLatestAmountsByDoc(dr_doc.ID);
                DoDeleteFinDocByDocM(dr_doc.ID);
                return ret;
            }
            catch (Exception ex)
            {
                ret += GetErrorListFromMessage(ex.Message);
            }
            return ret;
        }

        /// <summary>
        /// Post or open a document "with full recalculation" (FormM_Doc): re-links the document's items from its date on,
        /// via FullRecalcDocA. A cancelled or failed run is returned as an error.
        /// </summary>
        public static ErrorList RecalcDoc(KlonsMDataSet.M_DOCSRow dr_doc, EDocState newstate) 
        {
            var ret = new ErrorList();
            try
            {
                //MyData.KlonsMQueriesTableAdapter.SP_M_RECALCITEM_01C(dr_doc.ID, (int)newstate, 0);
                var rt = FullRecalcDocA(dr_doc.ID, newstate);
                if (rt == "Canceled")
                {
                    ret.AddError("dokuments", "Pārrēķins tika pārtraukts.");
                    return ret;
                }
                if (rt != "OK")
                {
                    ret.AddError("dokuments", "Pārrēķins neizdevās.");
                    return ret;
                }
                DataMLoader.LoadDocAndRowsByFilter(dr_doc.ID, false);
                DataMLoader.LoadLatestAmountsByDoc(dr_doc.ID);
                return ret;
            }
            catch (Exception ex)
            {
                ret += GetErrorListFromMessage(ex.Message);
            }
            return ret;
        }

        /// <summary>
        /// Copies a document as a new draft dated today: same type, number, stores, VAT type, "we are a VAT payer", "include in
        /// cost calculation" and rows (list price, discount and price as they are; IDSEQ renewed). This is the simple copy (same type and direction);
        /// returns and credit notes have their own functions.
        /// </summary>
        public static string CopyDoc(KlonsMDataSet.M_DOCSRow dr_doc,
            out KlonsMDataSet.M_DOCSRow new_dr_doc)
        {
            new_dr_doc = null;

            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var drs_rows = dr_doc.GetM_ROWSRows()
                .OrderBy(x => x.IDSEQ)
                .ToList();

            new_dr_doc = table_docs.NewM_DOCSRow();
            new_dr_doc.BeginEdit();
            new_dr_doc.DT = DateTime.Today;
            new_dr_doc.XDocType = dr_doc.XDocType;
            new_dr_doc["IDTRANSACTIONTYPE"] = dr_doc["IDTRANSACTIONTYPE"];
            new_dr_doc.XState = EDocState.Melnraksts;
            new_dr_doc.SR = dr_doc.SR;
            new_dr_doc.NR = dr_doc.NR;
            new_dr_doc.IDSTOREIN = dr_doc.IDSTOREIN;
            new_dr_doc.IDSTOREOUT = dr_doc.IDSTOREOUT;

            new_dr_doc["IDCARRIER"] = dr_doc["IDCARRIER"];
            new_dr_doc["IDADDRESSOUT"] = dr_doc["IDADDRESSOUT"];
            new_dr_doc["IDADDRESSIN"] = dr_doc["IDADDRESSIN"];
            new_dr_doc["IDPAYMENTTYPE"] = dr_doc["IDPAYMENTTYPE"];
            new_dr_doc["IDDRIVER"] = dr_doc["IDDRIVER"];
            new_dr_doc["DUEDATE"] = dr_doc["DUEDATE"];

            new_dr_doc.PVNTYPE = dr_doc.PVNTYPE;
            new_dr_doc.SUMM = dr_doc.SUMM;
            new_dr_doc.ACCIN = dr_doc.ACCIN;
            new_dr_doc.ACCOUT = dr_doc.ACCOUT;
            new_dr_doc.IDSEQ = GetNextIdSeq();
            //new_dr_doc["IDCREDDOC"] = dr_doc["IDCREDDOC"];
            //new_dr_doc["CREDDOCDT"] = dr_doc["CREDDOCDT"];
            //new_dr_doc.CREDDOCSR = dr_doc.SR;
            //new_dr_doc.CREDDOCNR = dr_doc.NR;
            new_dr_doc.WEVATPAYER = dr_doc.WEVATPAYER;
            new_dr_doc.ACCTP2 = dr_doc.ACCTP2;
            new_dr_doc.EndEdit();
            table_docs.AddM_DOCSRow(new_dr_doc);

            foreach (var dr_row in drs_rows)
            {
                var new_dr_row = table_rows.NewM_ROWSRow();
                new_dr_row.BeginEdit();
                new_dr_row.IDDOC = new_dr_doc.ID;
                new_dr_row.M_DOCSRow = new_dr_doc;
                //new_dr_row.IDCREDROW = dr_row.IDCREDROW;
                new_dr_row.IDITEM = dr_row.IDITEM;
                new_dr_row.IDPVNRATE = dr_row.IDPVNRATE;
                new_dr_row.UNITS = dr_row.UNITS;
                //new_dr_row.IDSEQ = dr_row.IDSEQ;
                new_dr_row.AMOUNT = dr_row.AMOUNT;
                new_dr_row.DISCOUNT = dr_row.DISCOUNT;
                new_dr_row.PRICE0 = dr_row.PRICE0;
                new_dr_row.PRICE = dr_row.PRICE;
                new_dr_row.TPRICE = dr_row.TPRICE;
                new_dr_row.BUYPRICE = dr_row.BUYPRICE;
                new_dr_row.TBUYPRICE = dr_row.TBUYPRICE;
                new_dr_row.ACC6 = dr_row.ACC6;
                new_dr_row.ACC7 = dr_row.ACC7;
                new_dr_row.EndEdit();
                table_rows.AddM_ROWSRow(new_dr_row);
            }

            UpdateIdSeq(new_dr_doc);

            return "OK";
        }

        /// <summary>
        /// Creates a draft credit note for a posted sale or purchase with all its rows, referencing the original
        /// (IDCREDDOC, CREDDOC*, row IDCREDROW). Sale → credit note to customer: same direction, negated quantities and totals,
        /// original prices kept in OLDPRICE. Purchase → credit note from supplier: stores and accounts swapped (goods go back
        /// to the supplier), quantities positive. The rows can then be edited down to what is actually credited.
        /// </summary>
        public static string MakeCreditDoc(KlonsMDataSet.M_DOCSRow dr_doc,
            out KlonsMDataSet.M_DOCSRow new_dr_doc)
        {
            new_dr_doc = null;
            if (dr_doc.XState == EDocState.Melnraksts || dr_doc.XState == EDocState.Atvērts)
                return "Dokuments nav iegrāmatots.";
            if (dr_doc.XDocType != EDocType.Iepirkums && dr_doc.XDocType != EDocType.Realizācija)
                return "Kredītrēķinu var veidot tikai iepirkuma vai realizācijas dokumentam.";
            
            EDocType new_doctype = EDocType.Kredītrēķins_pircējam;
            if (dr_doc.XDocType == EDocType.Iepirkums)
                new_doctype = EDocType.Kredītrēķins_no_piegādātāja;
            
            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var drs_rows = dr_doc.GetM_ROWSRows()
                .OrderBy(x => x.IDSEQ)
                .ToList();

            new_dr_doc = table_docs.NewM_DOCSRow();
            new_dr_doc.BeginEdit();
            new_dr_doc.IDCREDDOC = dr_doc.ID;
            new_dr_doc.DT = DateTime.Today;
            new_dr_doc.XDocType = new_doctype;
            new_dr_doc["IDTRANSACTIONTYPE"] = dr_doc["IDTRANSACTIONTYPE"];
            new_dr_doc.XState = EDocState.Melnraksts;
            new_dr_doc.SR = dr_doc.SR;
            new_dr_doc.NR = dr_doc.NR;
            if (new_doctype == EDocType.Kredītrēķins_pircējam)
            {
                new_dr_doc.IDSTOREIN = dr_doc.IDSTOREIN;
                new_dr_doc.IDSTOREOUT = dr_doc.IDSTOREOUT;
                new_dr_doc.ACCIN = dr_doc.ACCIN;
                new_dr_doc.ACCOUT = dr_doc.ACCOUT;
            }
            else
            {
                new_dr_doc.IDSTOREIN = dr_doc.IDSTOREOUT;
                new_dr_doc.IDSTOREOUT = dr_doc.IDSTOREIN;
                new_dr_doc.ACCIN = dr_doc.ACCOUT;
                new_dr_doc.ACCOUT = dr_doc.ACCIN;
            }
            new_dr_doc.PVNTYPE = dr_doc.PVNTYPE;
            new_dr_doc.IDSEQ = GetNextIdSeq();
            new_dr_doc.CREDDOCDT = dr_doc.DT;
            new_dr_doc.CREDDOCSR = dr_doc.SR;
            new_dr_doc.CREDDOCNR = dr_doc.NR;
            new_dr_doc.WEVATPAYER = dr_doc.WEVATPAYER;
            new_dr_doc.ACCTP2 = dr_doc.ACCTP2;
            new_dr_doc.EndEdit();
            table_docs.AddM_DOCSRow(new_dr_doc);

            foreach (var dr_row in drs_rows)
            {
                var new_dr_row = table_rows.NewM_ROWSRow();
                new_dr_row.BeginEdit();
                new_dr_row.IDDOC = new_dr_doc.ID;
                new_dr_row.M_DOCSRow = new_dr_doc;
                new_dr_row.IDCREDROW = dr_row.ID;
                new_dr_row.IDITEM = dr_row.IDITEM;
                new_dr_row.IDPVNRATE = dr_row.IDPVNRATE;
                new_dr_row.UNITS = dr_row.UNITS;
                //new_dr_row.IDSEQ = cidseq;
                new_dr_row.PRICE0 = dr_row.PRICE;
                new_dr_row.PRICE = dr_row.PRICE;
                if (new_doctype == EDocType.Kredītrēķins_pircējam)
                {
                    new_dr_row.AMOUNT = -dr_row.AMOUNT;
                    new_dr_row.TPRICE = -dr_row.TPRICE;
                }
                else
                {
                    new_dr_row.AMOUNT = dr_row.AMOUNT;
                    new_dr_row.TPRICE = dr_row.TPRICE;
                }
                if (new_doctype == EDocType.Kredītrēķins_pircējam)
                {
                    new_dr_row.OLDPRICE = dr_row.PRICE;
                    new_dr_row.TOLDPRICE = dr_row.TPRICE;
                }
                new_dr_row.BUYPRICE = dr_row.BUYPRICE;
                new_dr_row.TBUYPRICE = dr_row.TBUYPRICE;
                new_dr_row.ACC6 = dr_row.ACC6;
                new_dr_row.ACC7 = dr_row.ACC7;
                new_dr_row.EndEdit();
                table_rows.AddM_ROWSRow(new_dr_row);
            }

            UpdateIdSeq(new_dr_doc);

            return "OK";
        }


        /// <summary>
        /// From an unposted return to a supplier, creates one credit note from the supplier per original purchase the
        /// returned units came from (SP_M_MAKELINKS_23B proposes the purchase rows, newest first). Every row must be fully
        /// covered, otherwise nothing is created. The proposal takes per purchase row what is left of it. The return document is
        /// left as it is; posting both it and the credit notes takes the units out twice. Owner: the return is the waybill
        /// and a credit note with it is the simple credit note, so this function doesn't fit the workflow (ISSUES.md #M-37).
        /// </summary>
        public static ErrorList MakeCreditDocsFromAtgrieztsPiegadatajam(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            if (!dr_doc.IsOpenForChanges)
            {
                ret.AddError("", "Dokuments nevar būt iegrāmatots.");
                return ret;
            }
            if (dr_doc.XDocType != EDocType.Atgriezts_piegādātājam)
            {
                ret.AddError("", "Dokumenta veidam jābūt Atgriezts piegādātājam.");
                return ret;
            }

            var new_doctype = EDocType.Kredītrēķins_no_piegādātāja;

            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var drs_rows = dr_doc.GetM_ROWSRows()
                .OrderBy(x => x.IDSEQ)
                .ToList();

            if(drs_rows.Count == 0)
            {
                ret.AddError("", "Dokumentam nav izveidotas rindas.");
                return ret;
            }

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_23BTableAdapter();
            var table_usedrows = ad.GetDataBy_SP_M_MAKELINKS_23B(dr_doc.ID);

            if (table_usedrows.Rows.Count == 0)
            {
                ret.AddError("", "Nav atlikumu atgiešanai.");
                return ret;
            }

            foreach (var dr_row in drs_rows)
            {
                var drs_usage = table_usedrows.Where(x => x.IDROW == dr_row.ID).ToList();
                var tamount = drs_usage.Count > 0 ? drs_usage.Sum(x => x.AMOUNT) : 0M;
                if (tamount != dr_row.AMOUNT)
                {
                    ret.AddItemError(dr_row.IDITEM, "Nav atlikuma atgiešanai.");
                }
            }

            if (ret.HasErrors) return ret;

            var grps_cred = table_usedrows
                .GroupBy(x => x.CREDDOCID)
                .ToList();

            foreach(var grp_cred in grps_cred)
            {
                var new_dr_doc = table_docs.NewM_DOCSRow();
                var grp_cred_r1 = grp_cred.First();
                new_dr_doc.BeginEdit();
                new_dr_doc.DT = DateTime.Today;
                new_dr_doc.XDocType = new_doctype;
                new_dr_doc["IDTRANSACTIONTYPE"] = dr_doc["IDTRANSACTIONTYPE"];
                new_dr_doc.XState = EDocState.Melnraksts;
                new_dr_doc.SR = "?";
                new_dr_doc.NR = "?";
                new_dr_doc.IDSTOREIN = dr_doc.IDSTOREIN;
                new_dr_doc.IDSTOREOUT = dr_doc.IDSTOREOUT;
                new_dr_doc.PVNTYPE = dr_doc.PVNTYPE;
                new_dr_doc.ACCIN = dr_doc.ACCIN;
                new_dr_doc.ACCOUT = dr_doc.ACCOUT;
                //new_dr_doc.IDSEQ = GetNextIdSeq();
                new_dr_doc.IDCREDDOC = grp_cred_r1.CREDDOCID;
                new_dr_doc.CREDDOCDT = grp_cred_r1.CREDDOCDT;
                new_dr_doc.CREDDOCSR = grp_cred_r1.CREDDOCSR;
                new_dr_doc.CREDDOCNR = grp_cred_r1.CREDDOCNR;
                new_dr_doc.WEVATPAYER = dr_doc.WEVATPAYER;
                new_dr_doc.ACCTP2 = dr_doc.ACCTP2;
                new_dr_doc.EndEdit();
                table_docs.AddM_DOCSRow(new_dr_doc);

                foreach (var cred_row in grp_cred)
                {
                    var cdr_row = drs_rows.Where(x => x.ID == cred_row.IDROW).First();
                    var new_dr_row = table_rows.NewM_ROWSRow();
                    new_dr_row.BeginEdit();
                    new_dr_row.IDDOC = new_dr_doc.ID;
                    new_dr_row.M_DOCSRow = new_dr_doc;
                    new_dr_row.IDCREDROW = cred_row.CREDROWID;
                    new_dr_row.IDITEM = cdr_row.IDITEM;
                    new_dr_row.IDPVNRATE = cdr_row.IDPVNRATE;
                    new_dr_row.UNITS = cdr_row.UNITS;
                    //new_dr_row.IDSEQ = cdr_row.IDSEQ;
                    new_dr_row.AMOUNT = cred_row.AMOUNT;
                    new_dr_row.PRICE0 = cred_row.BUYPRICE;
                    new_dr_row.PRICE = cred_row.BUYPRICE;
                    new_dr_row.TPRICE = cred_row.TBUYPRICE;
                    new_dr_row.BUYPRICE = cred_row.BUYPRICE;
                    new_dr_row.TBUYPRICE = cred_row.TBUYPRICE;
                    new_dr_row.ACC6 = cdr_row.ACC6;
                    new_dr_row.ACC7 = cdr_row.ACC7;
                    new_dr_row.EndEdit();
                    table_rows.AddM_ROWSRow(new_dr_row);
                }

                UpdateIdSeq(new_dr_doc);
            }

            return ret;
        }

        /// <summary>
        /// From an unposted return from a customer, creates one credit note to the customer per original sale the returned
        /// units came from (SP_M_MAKELINKS_32B), with the sale's prices and negated quantities. Every row must be fully
        /// covered, otherwise nothing is created. The proposal takes per sale row what is left of it (less earlier returns
        /// and credit notes).
        /// </summary>
        public static ErrorList MakeCreditDocsFromAtgrieztsNoPirceja(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            if (!dr_doc.IsOpenForChanges)
            {
                ret.AddError("", "Dokuments nevar būt iegrāmatots.");
                return ret;
            }
            if (dr_doc.XDocType != EDocType.Atgriezts_no_pircēja)
            {
                ret.AddError("", "Dokumenta veidam jābūt Atgriezts no pircēja.");
                return ret;
            }

            var new_doctype = EDocType.Kredītrēķins_pircējam;

            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var drs_rows = dr_doc.GetM_ROWSRows()
                .OrderBy(x => x.IDSEQ)
                .ToList();

            if (drs_rows.Count == 0)
            {
                ret.AddError("", "Dokumentam nav izveidotas rindas.");
                return ret;
            }

            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_MAKELINKS_32BTableAdapter();
            var table_usedrows = ad.GetDataBy_SP_M_MAKELINKS_32B(dr_doc.ID);

            if (table_usedrows.Rows.Count == 0)
            {
                ret.AddError("", "Nav atlikumu atgiešanai.");
                return ret;
            }

            foreach (var dr_row in drs_rows)
            {
                var drs_usage = table_usedrows.Where(x => x.IDROW == dr_row.ID).ToList();
                var tamount = drs_usage.Count > 0 ? drs_usage.Sum(x => x.AMOUNT) : 0M;
                if (tamount != -dr_row.AMOUNT)  // return rows are negative, the procedure returns positive amounts
                {
                    ret.AddItemError(dr_row.IDITEM, "Nav atlikuma atgiešanai.");
                }
            }

            if (ret.HasErrors) return ret;

            var grps_cred = table_usedrows
                .GroupBy(x => x.CREDDOCID)
                .ToList();

            foreach (var grp_cred in grps_cred)
            {
                var new_dr_doc = table_docs.NewM_DOCSRow();
                var grp_cred_r1 = grp_cred.First();
                new_dr_doc.BeginEdit();
                new_dr_doc.DT = DateTime.Today;
                new_dr_doc.XDocType = new_doctype;
                new_dr_doc["IDTRANSACTIONTYPE"] = dr_doc["IDTRANSACTIONTYPE"];
                new_dr_doc.XState = EDocState.Melnraksts;
                new_dr_doc.SR = "?";
                new_dr_doc.NR = "?";
                new_dr_doc.IDSTOREIN = dr_doc.IDSTOREIN;
                new_dr_doc.IDSTOREOUT = dr_doc.IDSTOREOUT;
                new_dr_doc.PVNTYPE = dr_doc.PVNTYPE;
                new_dr_doc.ACCIN = dr_doc.ACCIN;
                new_dr_doc.ACCOUT = dr_doc.ACCOUT;
                new_dr_doc.IDSEQ = GetNextIdSeq();
                new_dr_doc.IDCREDDOC = grp_cred_r1.CREDDOCID;
                new_dr_doc.CREDDOCDT = grp_cred_r1.CREDDOCDT;
                new_dr_doc.CREDDOCSR = grp_cred_r1.CREDDOCSR;
                new_dr_doc.CREDDOCNR = grp_cred_r1.CREDDOCNR;
                new_dr_doc.WEVATPAYER = dr_doc.WEVATPAYER;
                new_dr_doc.ACCTP2 = dr_doc.ACCTP2;
                new_dr_doc.EndEdit();
                table_docs.AddM_DOCSRow(new_dr_doc);

                foreach (var cred_row in grp_cred)
                {
                    var cdr_row = drs_rows.Where(x => x.ID == cred_row.IDROW).First();
                    var new_dr_row = table_rows.NewM_ROWSRow();
                    new_dr_row.BeginEdit();
                    new_dr_row.IDDOC = new_dr_doc.ID;
                    new_dr_row.M_DOCSRow = new_dr_doc;
                    new_dr_row.IDCREDROW = cred_row.CREDROWID;
                    new_dr_row.IDITEM = cdr_row.IDITEM;
                    new_dr_row.IDPVNRATE = cdr_row.IDPVNRATE;
                    new_dr_row.UNITS = cdr_row.UNITS;
                    //new_dr_row.IDSEQ = cdr_row.IDSEQ;
                    new_dr_row.AMOUNT = -cred_row.AMOUNT;
                    new_dr_row.PRICE0 = cred_row.PRICE;
                    new_dr_row.PRICE = cred_row.PRICE;
                    new_dr_row.TPRICE = -cred_row.TPRICE;
                    new_dr_row.BUYPRICE = cred_row.PRICE;  // sale price, not cost; overwritten when the credit note is posted
                    new_dr_row.TBUYPRICE = cred_row.TPRICE;
                    new_dr_row.ACC6 = cdr_row.ACC6;
                    new_dr_row.ACC7 = cdr_row.ACC7;
                    new_dr_row.EndEdit();
                    table_rows.AddM_ROWSRow(new_dr_row);
                }

                UpdateIdSeq(new_dr_doc);
            }

            return ret;
        }

        /// <summary>
        /// Marks the loaded finance documents of a warehouse document as deleted (not saved here). Not used.
        /// </summary>
        public static void DeleteLocalFinDocByIdDocM(int iddocm)
        {
            var table_fdocs = MyData.DataSetKlonsF.OPSd;
            var drs_doc = table_fdocs
                .WhereX(x => x.IDDOCM == iddocm)
                .ToList();
            if (drs_doc.Count == 0) return;
            foreach (var dr_doc in drs_doc)
            {
                dr_doc.Delete();
            }
        }

        /// <summary>
        /// Removes the finance document of a warehouse document and its postings from the loaded finance DataSet without
        /// marking them deleted, so nothing is sent to the database; used before the database deletes it.
        /// </summary>
        public static void DetachFinDocByIdDocM(int iddocm)
        {
            var table_fdocs = MyData.DataSetKlonsF.OPSd;
            var table_frows = MyData.DataSetKlonsF.OPS;
            var drs_doc = table_fdocs
                .WhereX(x => !x.IsIDDOCMNull() && x.IDDOCM == iddocm)
                .ToList();
            if (drs_doc.Count == 0) return;
            foreach (var dr_doc in drs_doc)
            {
                var drs_row = dr_doc.GetOPSRows();
                foreach (var dr_row in drs_row)
                {
                    table_frows.RemoveOPSRow(dr_row);
                }
                table_fdocs.RemoveOPSdRow(dr_doc);
            }
        }


        public static int RowCountForFullRecalcEvents = -1;  // cached row count for progress events; -1 = not counted yet

        /// <summary>
        /// Menu "full recalculation" of all warehouse data; returns "OK" or a translated error.
        /// </summary>
        public static string FullRecalc()
        {
            try
            {
                return FullRecalcA();
            }
            catch (Exception ex)
            {
                return GetErrorInfoFromMessage(ex.Message);
            }
        }

        /// <summary>
        /// Menu "recalculate stock amounts"; returns "OK" or a translated error.
        /// </summary>
        public static string RecalcAmounts()
        {
            try
            {
                return RecalcAmountsA();
            }
            catch (Exception ex)
            {
                return GetErrorInfoFromMessage(ex.Message);
            }
        }

        /// <summary>
        /// Recalculates the "used up" flag of incoming rows (ISGONE); without prompt when called after loading.
        /// </summary>
        public static string RecalcIsGone(bool promptforconfirm)
        {
            try
            {
                return RecalcIsGoneA(promptforconfirm);
            }
            catch (Exception ex)
            {
                return GetErrorInfoFromMessage(ex.Message);
            }
        }

        /// <summary>
        /// Command for SP_M_RECALCITEM_01A(start date, progress step), built by hand because FormM_SPRunner needs an
        /// FbCommand it can cancel.
        /// </summary>
        static FbCommand Create_CM_SP_M_RECALCITEM_01A()
        {
            var cm = new FbCommand();
            cm.CommandText = "\"SP_M_RECALCITEM_01A\"";
            cm.CommandType = CommandType.StoredProcedure;
            var param = new FbParameter();
            param.ParameterName = "PSTARTDATE";
            param.DbType = DbType.DateTime;
            param.Size = 4;
            param.IsNullable = true;
            cm.Parameters.Add(param);
            param = new FbParameter();
            param.ParameterName = "PPROGRESSTEP";
            param.DbType = DbType.Int32;
            param.Size = 4;
            param.IsNullable = true;
            cm.Parameters.Add(param);
            return cm;
        }

        /// <summary>
        /// Command for SP_M_RECALCITEM_01C(document, new state, progress step).
        /// </summary>
        static FbCommand Create_CM_SP_M_RECALCITEM_01C()
        {
            var cm = new FbCommand();
            cm.CommandText = "\"SP_M_RECALCITEM_01C\"";
            cm.CommandType = CommandType.StoredProcedure;
            var param = new FbParameter();
            param.ParameterName = "PIDDOC";
            param.DbType = DbType.Int32;
            param.Size = 4;
            param.IsNullable = true;
            cm.Parameters.Add(param);
            param = new FbParameter();
            param.ParameterName = "PNEWDOCSTATE";
            param.DbType = DbType.Int32;
            param.Size = 4;
            param.IsNullable = true;
            cm.Parameters.Add(param);
            param = new FbParameter();
            param.ParameterName = "PPROGRESSTEP";
            param.DbType = DbType.Int32;
            param.Size = 4;
            param.IsNullable = true;
            cm.Parameters.Add(param);
            return cm;
        }

        /// <summary>
        /// Re-links all documents from scratch (SP_M_RECALCITEM_01A: deletes the links, rebuilds costs and links in
        /// date order) in FormM_SPRunner. With more than 50000 rows the procedure posts progress events every 15000
        /// rows. Then reloads item data.
        /// </summary>
        public static string FullRecalcA()
        {
            int progressstep = 0;
            if (RowCountForFullRecalcEvents == -1)
                RowCountForFullRecalcEvents = (int)MyData.KlonsMRepQueriesTableAdapter.SP_M_GETCOUNTSFOREVENTS(1, 0);
            bool hasevents = RowCountForFullRecalcEvents > 50000;
            if (hasevents)
                progressstep = 15000;

            //Func<object> func = () => MyData.KlonsMQueriesTableAdapter.SP_M_RECALCITEM_01A(null, progressstep);

            var cm = Create_CM_SP_M_RECALCITEM_01A();
            cm.Parameters[0].Value = DBNull.Value;
            cm.Parameters[1].Value = progressstep;

            var frm = new FormsM.FormM_SPRunner();
            frm.SPCommand = cm;
            //frm.TaskFunc = func;
            frm.TaskText = "Pilns pārrēķins.";
            frm.TextDoneText = "Pārrēķins pabeigts.  (izpildes laiks: {0})";
            frm.CanCancel = true;
            frm.HasProgressEvents = hasevents;
            frm.MaxProgressValue = RowCountForFullRecalcEvents;
            frm.ProgressEventStep = 15000;
            
            var rt = frm.ShowDialog(MyData.MyMainForm);

            if (rt == System.Windows.Forms.DialogResult.Abort)
                return "Aborted";
            if (rt == System.Windows.Forms.DialogResult.Cancel)
                return "Canceled";
            DataMLoader.LoadLatestItemsData();
            return "OK";
        }

        /// <summary>
        /// Like FullRecalcA, from one document on, also setting that document's new state.
        /// </summary>
        public static string FullRecalcDocA(int iddoc, EDocState newstate)
        {
            int progressstep = 0;
            if (RowCountForFullRecalcEvents == -1)
                RowCountForFullRecalcEvents = (int)MyData.KlonsMRepQueriesTableAdapter.SP_M_GETCOUNTSFOREVENTS(1, 0);
            bool hasevents = RowCountForFullRecalcEvents > 50000;
            if (hasevents)
            {
                progressstep = 15000;
                int maxcount = (int)MyData.KlonsMRepQueriesTableAdapter.SP_M_GETCOUNTSFOREVENTS(2, iddoc);
                hasevents = maxcount > 50000;
            }

            //Func<object> func = () => MyData.KlonsMQueriesTableAdapter.SP_M_RECALCITEM_01C(iddoc, (int)newstate, progressstep);

            var cm = Create_CM_SP_M_RECALCITEM_01C();
            cm.Parameters[0].Value = iddoc;
            cm.Parameters[1].Value = (int)newstate;
            cm.Parameters[2].Value = progressstep;

            var frm = new FormsM.FormM_SPRunner();
            frm.SPCommand = cm;
            //frm.TaskFunc = func;
            frm.TaskText = "Pilns dokumenta pārrēķins.";
            frm.TextDoneText = "Pārrēķins pabeigts.  (zpildes laiks: {0})";
            frm.CanCancel = true;
            frm.HasProgressEvents = hasevents;
            frm.MaxProgressValue = RowCountForFullRecalcEvents;
            frm.ProgressEventStep = 15000;

            var rt = frm.ShowDialog(MyData.MyMainForm);

            if (rt == System.Windows.Forms.DialogResult.Abort)
                return "Aborted";
            if (rt == System.Windows.Forms.DialogResult.Cancel)
                return "Canceled";
            DataMLoader.LoadLatestItemsData();
            return "OK";
        }

        /// <summary>
        /// Recomputes stock amounts per item and store (SP_M_RECALCAMOUNTS_1), then reloads item data.
        /// </summary>
        public static string RecalcAmountsA()
        {
            Func<object> func = () => MyData.KlonsMRepQueriesTableAdapter.SP_M_RECALCAMOUNTS_1();
            var frm = new FormsM.FormM_SPRunner();
            frm.TaskText = "Atlikumu pārrēķins.";
            frm.TextDoneText = "Atlikumu pārrēķins pabeigts.";
            frm.CanCancel = false;
            frm.TaskFunc = func;
            frm.HasProgressEvents = false;
            var rt = frm.ShowDialog(MyData.MyMainForm);
            if (rt == System.Windows.Forms.DialogResult.Abort)
                return "Aborted";
            if (rt == System.Windows.Forms.DialogResult.Cancel)
                return "Canceled";
            DataMLoader.LoadLatestItemsData();
            return "OK";
        }

        /// <summary>
        /// Recomputes ISGONE (SP_M_RECALC_ROWSISGONE_1); with promptforconfirm = false the runner starts and closes by itself.
        /// </summary>
        public static string RecalcIsGoneA(bool promptforconfirm)
        {
            Func<object> func = () => MyData.KlonsMRepQueriesTableAdapter.SP_M_RECALC_ROWSISGONE_1();
            var frm = new FormsM.FormM_SPRunner();
            frm.TaskText = "Izlietojuma pazīmes pārrēķins.";
            frm.TextDoneText = "Pārrēķins pabeigts.";
            frm.CanCancel = false;
            frm.TaskFunc = func;
            frm.HasProgressEvents = false;
            if (!promptforconfirm)
            {
                frm.AutoStart = true;
                frm.CloseOnDone = true;
            }
            var rt = frm.ShowDialog(MyData.MyMainForm);
            if (rt == System.Windows.Forms.DialogResult.Abort)
                return "Aborted";
            if (rt == System.Windows.Forms.DialogResult.Cancel)
                return "Canceled";
            return "OK";
        }

        /// <summary>
        /// Replaces temporary negative IDs of new rows with generator values before saving, for all tables of the manager.
        /// </summary>
        public static void SetNewIDs(MyAdapterManager adaptermanager)
        {
            if (adaptermanager.TableNames == null) return;
            SetNewIDs(adaptermanager.TableNames);
        }

        /// <summary>
        /// Same, for the named tables; names not in the map are skipped.
        /// </summary>
        public static void SetNewIDs(params string[] tablenames)
        {
            if (SetNewIds_List == null || SetNewIds_List.Count == 0) Make_SetNewIDs_List();
            foreach (var tablename in tablenames)
            {
                if (tablename == null) continue;
                var list_item = SetNewIds_List.Find(x => x.Name == tablename);
                if (list_item == null) continue;
                SetNewIDs(list_item.func_gettable, list_item.func_getidfunc, list_item.idcolumnname);
            }
        }

        /// <summary>
        /// Table name → (DataSet table, ID generator procedure) map for SetNewIDs.
        /// </summary>
        public static void Make_SetNewIDs_List()
        {
            void Add_SetNewIDsItem(
                string name,
                Func<KlonsMDataSet, DataTable> func_gettable,
                Func<KlonsF.DataSets.KlonsMDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc,
                string idcolumnname = "ID")
            {
                var new_item = new SetNewIds_ListItemM()
                {
                    Name = name,
                    func_gettable = func_gettable,
                    func_getidfunc = func_getidfunc,
                    idcolumnname = idcolumnname
                };
                SetNewIds_List.Add(new_item);
            }

            Add_SetNewIDsItem("M_DOCS", x => x.M_DOCS, x => x.SP_M_GEN_DOCS_ID);
            Add_SetNewIDsItem("M_ROWS", x => x.M_ROWS, x => x.SP_M_GEN_ROWS_ID);
            Add_SetNewIDsItem("M_ITEMS", x => x.M_ITEMS, x => x.SP_M_GEN_ITEMS_ID);
            Add_SetNewIDsItem("M_ITEMS_CAT", x => x.M_ITEMS_CAT, x => x.SP_M_GEN_ITEMS_CAT_ID);
            Add_SetNewIDsItem("M_ITEMS_TEXTS", x => x.M_ITEMS_TEXTS, x => x.SP_M_GEN_ITEMS_TEXTS_ID);
            Add_SetNewIDsItem("M_ITEMS_MAP", x => x.M_ITEMS_MAP, x => x.SP_M_GEN_ITEMS_MAP_ID);
            Add_SetNewIDsItem("M_STORES", x => x.M_STORES, x => x.SP_M_GEN_STORES_ID);
            Add_SetNewIDsItem("M_CONTACTS", x => x.M_CONTACTS, x => x.SP_M_GEN_CONTACTS_ID);
            Add_SetNewIDsItem("M_ADDRESSSES", x => x.M_ADDRESSSES, x => x.SP_M_GEN_ADDRESSSES_ID);
            Add_SetNewIDsItem("M_VEHICLES", x => x.M_VEHICLES, x => x.SP_M_GEN_VEHICLES_ID);
            Add_SetNewIDsItem("M_BANKACCOUNTS", x => x.M_BANKACCOUNTS, x => x.SP_M_GEN_BANKACCOUNTS_ID);
            Add_SetNewIDsItem("M_INV_DOCS", x => x.M_INV_DOCS, x => x.SP_M_GEN_INV_DOCS_ID);
            Add_SetNewIDsItem("M_INV_ROWS", x => x.M_INV_ROWS, x => x.SP_M_GEN_INV_ROWS_ID);
            Add_SetNewIDsItem("M_DISC_LISTS", x => x.M_DISC_LISTS, x => x.SP_M_GEN_DISC_LISTS_ID);
            Add_SetNewIDsItem("M_DISC_LISTS_P", x => x.M_DISC_LISTS_P, x => x.SP_M_GEN_DISC_LISTS_P_ID);
            Add_SetNewIDsItem("M_DISC_LISTS_R", x => x.M_DISC_LISTS_R, x => x.SP_M_GEN_DISC_LISTS_R_ID);
            Add_SetNewIDsItem("M_PRICE_LISTS", x => x.M_PRICE_LISTS, x => x.SP_M_GEN_PRICE_LISTS_ID);
            Add_SetNewIDsItem("M_PRICE_LISTS_P", x => x.M_PRICE_LISTS_P, x => x.SP_M_GEN_PRICE_LISTS_P_ID);
            Add_SetNewIDsItem("M_PRICE_LISTS_R", x => x.M_PRICE_LISTS_R, x => x.SP_M_GEN_PRICE_LISTS_R_ID);
            Add_SetNewIDsItem("M_BANKS", x => x.M_BANKS, x => x.SP_M_GEN_BANKS_ID);
            Add_SetNewIDsItem("M_COUNTRIES", x => x.M_COUNTRIES, x => x.SP_M_GEN_COUNTRIES_ID);
            Add_SetNewIDsItem("M_STORETYPE", x => x.M_STORETYPE, x => x.SP_M_GEN_STORETYPE_ID);
            Add_SetNewIDsItem("M_DOCTYPES", x => x.M_DOCTYPES, x => x.SP_M_GEN_DOCTYPES_ID);
            Add_SetNewIDsItem("M_UNITS", x => x.M_UNITS, x => x.SP_M_GEN_UNITS_ID);
            Add_SetNewIDsItem("M_PAYMENTTYPE", x => x.M_PAYMENTTYPE, x => x.SP_M_GEN_PAYMENTTYPE_ID);
            Add_SetNewIDsItem("M_TRANSACTIONTYPE", x => x.M_TRANSACTIONTYPE, x => x.SP_M_GEN_TRANSACTIONTYPE_ID);
            Add_SetNewIDsItem("M_PVNRATES", x => x.M_PVNRATES, x => x.SP_M_GEN_PVNRATES_ID);
            Add_SetNewIDsItem("M_PVNRATES2", x => x.M_PVNRATES2, x => x.SP_M_GEN_PVNRATES2_ID);
            Add_SetNewIDsItem("M_PVNTEXTS", x => x.M_PVNTEXTS, x => x.SP_M_GEN_PVNTEXTS_ID);
            Add_SetNewIDsItem("M_STORES_CAT", x => x.M_STORES_CAT, x => x.SP_M_GEN_STORES_CAT_ID);
        }

        /// <summary>
        /// One table entry of the SetNewIDs map.
        /// </summary>
        class SetNewIds_ListItemM
        {
            public string Name;
            public Func<KlonsMDataSet, DataTable> func_gettable;
            public Func<KlonsF.DataSets.KlonsMDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc;
            public string idcolumnname = "ID";
        }

        static List<SetNewIds_ListItemM> SetNewIds_List = new List<SetNewIds_ListItemM>();


        /// <summary>
        /// Gives every added row with a negative ID a new generator value.
        /// </summary>
        private static void SetNewIDs(
            Func<KlonsMDataSet, DataTable> func_gettable,
            Func<KlonsF.DataSets.KlonsMDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc,
            string idcolumnname = "ID")
        {
            var table = func_gettable(MyData.DataSetKlonsM);
            var drs = DataSetHelper.GetNewRows(table);
            var adapter = func_getidfunc(MyData.KlonsMQueriesTableAdapter);
            foreach (var dr in drs)
            {
                if ((int)dr[idcolumnname] >= 0) continue;
                int new_id = (int)adapter();
                dr[idcolumnname] = new_id;
            }
        }
    }

}
