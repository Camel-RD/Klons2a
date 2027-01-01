using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KlonsLIB.Forms;
using KlonsF.Classes;
using KlonsLIB.Data;

namespace KlonsM.Classes
{
    /// <summary>
    /// Warehouse data loading: code lists in full on first use (CheckLoad), documents and rows by filter, and targeted
    /// reloads after server-side processing (LoadLatestAmountsByDoc, LoadLatestItemsData).
    /// </summary>
    public static class DataMLoader
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>Empties all warehouse tables. Not called anywhere (the finance, asset and salary loaders have their own).</summary>
        public static void ClearAll()
        {
            var ds = MyData.DataSetKlonsM;
            ds.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.M_ACCOUNTS,
                ds.M_ACCOUNTTYPE,
                ds.M_DOCS,
                ds.M_DOCTYPES,
                ds.M_ITEMS_MAP,
                ds.M_ITEMS,
                ds.M_ITEMS_TEXTS,
                ds.M_ITEMS_CAT,
                ds.M_ITEMS_PER_STORE,
                ds.M_PVNRATES,
                ds.M_PVNRATES2,
                ds.M_PVNTEXTS,
                ds.M_PVNTYPE,
                ds.M_ROWS,
                ds.M_STORES,
                ds.M_BANKS,
                ds.M_BANKACCOUNTS,
                ds.M_COUNTRIES,
                ds.M_CONTACTS,
                ds.M_ADDRESSSES,
                ds.M_VEHICLES,
                ds.M_STORETYPE,
                ds.M_STORES_CAT,
                ds.M_UNITS,
                ds.M_PAYMENTTYPE,
                ds.M_TRANSACTIONTYPE,
                ds.M_DISC_LISTS,
                ds.M_DISC_LISTS_P,
                ds.M_DISC_LISTS_R,
                ds.M_PRICE_LISTS,
                ds.M_PRICE_LISTS_P,
                ds.M_PRICE_LISTS_R
            };

            try
            {
                foreach (var t in tables)
                    t.Clear();
            }
            finally
            {
                ds.EnforceConstraints = true;
            }
        }
        
        /// <summary>
        /// Loads all code lists, stores, items and price/discount lists (not documents); errors are shown, result false.
        /// </summary>
        public static bool FillAll()
        {
            return DoLoadCheckErrors(() =>
            {
                FillAllA();
            });
        }

        public static bool FillAllA()
        {
            var ds = MyData.DataSetKlonsM;
            ds.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.M_ACCOUNTS,
                ds.M_ACCOUNTTYPE,
                ds.M_DOCTYPES,
                ds.M_ITEMS,
                ds.M_ITEMS_TEXTS,
                ds.M_ITEMS_CAT,
                ds.M_ITEMS_PER_STORE,
                ds.M_PVNRATES,
                ds.M_PVNRATES2,
                ds.M_PVNTEXTS,
                ds.M_PVNTYPE,
                ds.M_STORES,
                ds.M_BANKS,
                ds.M_BANKACCOUNTS,
                ds.M_COUNTRIES,
                ds.M_CONTACTS,
                ds.M_ADDRESSSES,
                ds.M_VEHICLES,
                ds.M_STORETYPE,
                ds.M_STORES_CAT,
                ds.M_UNITS,
                ds.M_PAYMENTTYPE,
                ds.M_TRANSACTIONTYPE,
                ds.M_DISC_LISTS,
                ds.M_DISC_LISTS_P,
                ds.M_DISC_LISTS_R,
                ds.M_PRICE_LISTS,
                ds.M_PRICE_LISTS_P,
                ds.M_PRICE_LISTS_R
            };

            try
            {
                foreach (var t in tables)
                    MyData.FillTable(t);
            }
            finally
            {
                ds.EnforceConstraints = true;
            }

            return true;
        }

        /// <summary>
        /// Reloads all documents, rows, items and per-store stock. Not called anywhere: posting reloads per document
        /// (DataTasks.ProcessDocXXX).
        /// </summary>
        public static bool RefillAfterLinking()
        {
            return DoLoadCheckErrors(() =>
            {
                RefillAfterLinkingA();
            });
        }

        public static bool RefillAfterLinkingA()
        {
            var ds = MyData.DataSetKlonsM;
            ds.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.M_DOCS,
                ds.M_ROWS,
                ds.M_ITEMS,
                ds.M_ITEMS_PER_STORE
            };

            try
            {
                foreach (var t in tables)
                    MyData.FillTable2(t, false);
            }
            finally
            {
                ds.EnforceConstraints = true;
            }

            return true;
        }

        /// <summary>
        /// Runs a load, shows a failure with the constraint details (the loads switch EnforceConstraints back on in finally).
        /// </summary>
        private static bool DoLoadCheckErrors(Action act)
        {
            try
            {
                act();
                return true;
            }
            catch (ConstraintException ex)
            {
                var de = new DetailedConstraintException2(ex.Message, MyData.DataSetKlonsM);
                Form_Error.ShowException(de, "Neizdevās ielādēt datus no datu bāzes.");
                return false;
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex, "Neizdevās ielādēt datus no datu bāzes.");
                return false;
            }
        }

        /// <summary>
        /// First use of the module (menu entries in Form_Main): recalculates the "used up" flags first when CHECKISGONE is
        /// set, then loads everything. False when already loaded.
        /// </summary>
        public static bool CheckLoad()
        {
            if (MyData.DataSetKlonsM.M_STORETYPE.Count > 0) return false;
            if (MyData.Params.CHECKISGONE == 1)
            {
                KlonsM.Classes.DataTasks.RecalcIsGone(false);
            }
            FillAll();
            return true;
        }

        public static bool LoadDocsByFilter(DateTime? dt1, DateTime? dt2, int? tp,
            int? state, int? idstoreout, int? idstorein, int? idstoreoutorin)
        {
            return DoLoadCheckErrors(() => 
            {
                LoadDocsByFilterA(dt1, dt2, tp, state, idstoreout, idstorein, idstoreoutorin);
            });
        }

        /// <summary>
        /// Replaces the loaded documents with those matching the filter (SP_M_FILTERDOCS_01); rows are cleared.
        /// </summary>
        public static void LoadDocsByFilterA(DateTime? dt1, DateTime? dt2, int? tp,
            int? state, int? idstoreout, int? idstorein, int? idstoreoutorin)
        {
            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            table_rows.Clear();
            table_docs.Clear();
            var ad = MyData.KlonsMTableAdapterManager.M_DOCSTableAdapter;
            ad.FillBy_sp_m_filterdocs_01(table_docs, dt1, dt2, tp, state, 
                idstoreout, idstorein, idstoreoutorin);
        }

        public static bool LoadDocAndRowsByFilter(int iddoc, bool clearrowsbefore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadDocAndRowsByFilterA(iddoc, clearrowsbefore);
            });
        }

        /// <summary>
        /// Adds or refreshes one document and its rows (merge by key).
        /// </summary>
        public static void LoadDocAndRowsByFilterA(int iddoc, bool clearrowsbefore)
        {
            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var ad = MyData.KlonsMTableAdapterManager.M_DOCSTableAdapter;
            ad.ClearBeforeFill = false;
            ad.FillBy_sp_m_filterdoc_02(table_docs, iddoc);
            LoadRowsByFilter(iddoc, clearrowsbefore);
        }

        public static bool LoadRowsByFilter(int iddoc, bool clearbefore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadRowsByFilterA(iddoc, clearbefore);
            });
        }

        public static void LoadRowsByFilterA(int iddoc, bool clearbefore)
        {
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var ad = MyData.KlonsMTableAdapterManager.M_ROWSTableAdapter;
            ad.ClearBeforeFill = clearbefore;
            ad.FillBy_sp_mfilter_row_01(table_rows, iddoc);
        }

        /// <summary>
        /// Loads the item mapping rows (M_ITEMS_MAP) of one partner; idstore null = of all partners. The table is not
        /// part of FillAll: it is loaded by partner when the e-invoice import or the mapping list needs it. With
        /// clearbefore false the rows are merged into those already loaded (by ID).
        /// </summary>
        public static bool LoadItemsMapByFilter(int? idstore, bool clearbefore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadItemsMapByFilterA(idstore, clearbefore);
            });
        }

        public static void LoadItemsMapByFilterA(int? idstore, bool clearbefore)
        {
            var table_map = MyData.DataSetKlonsM.M_ITEMS_MAP;
            var ad = MyData.KlonsMTableAdapterManager.M_ITEMS_MAPTableAdapter;
            ad.ClearBeforeFill = clearbefore;
            ad.FillBy_SP_M_FILTER_ITEMS_MAP_01(table_map, idstore);
        }

        public static bool LoadInvDocsByFilter(DateTime? dt1, DateTime? dt2, 
            int? state, int? idstore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadInvDocsByFilterA(dt1, dt2, state, idstore);
            });
        }

        public static void LoadInvDocsByFilterA(DateTime? dt1, DateTime? dt2,
            int? state, int? idstore)
        {
            var table_invdocs = MyData.DataSetKlonsM.M_INV_DOCS;
            var table_invrows = MyData.DataSetKlonsM.M_INV_ROWS;
            table_invrows.Clear();
            table_invdocs.Clear();
            var ad = MyData.KlonsMTableAdapterManager.M_INV_DOCSTableAdapter;
            ad.FillBy_SP_M_INVDOCS_1(table_invdocs, dt1, dt2, state, idstore);
        }

        public static bool LoadInvRowsByFilter(int iddoc, bool clearbefore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadInvRowsByFilterA(iddoc, clearbefore);
            });
        }

        public static void LoadInvRowsByFilterA(int iddoc, bool clearbefore)
        {
            var table_invrows = MyData.DataSetKlonsM.M_INV_ROWS;
            var ad = MyData.KlonsMTableAdapterManager.M_INV_ROWSTableAdapter;
            ad.ClearBeforeFill = clearbefore;
            ad.FillBy_SP_M_INVROWS_1(table_invrows, iddoc);
        }


        public static bool LoadLatestAmountsByDoc(int iddoc)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadLatestAmountsByDocA(iddoc);
            });
        }

        /// <summary>
        /// After posting: refreshes the items and per-store stock touched by the document (merge by key; unsaved edits
        /// to those rows are overwritten).
        /// </summary>
        public static void LoadLatestAmountsByDocA(int iddoc)
        {
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            var table_itemsperstore = MyData.DataSetKlonsM.M_ITEMS_PER_STORE;
            var ad1 = MyData.KlonsMTableAdapterManager.M_ITEMSTableAdapter;
            var ad2 = MyData.KlonsMTableAdapterManager.M_ITEMS_PER_STORETableAdapter;
            ad1.ClearBeforeFill = false;
            ad2.ClearBeforeFill = false;
            ad1.FillBy_sp_m_filter_items_01(table_items, iddoc);
            ad2.FillBy_sp_m_filter_itemsperstore_01(table_itemsperstore, iddoc);
        }

        public static bool LoadLatestItemsData()
        {
            return DoLoadCheckErrors(() =>
            {
                LoadLatestItemsDataA();
            });
        }

        /// <summary>
        /// Refreshes all items and per-store stock (merge by key; rows deleted in the database stay loaded).
        /// </summary>
        public static void LoadLatestItemsDataA()
        {
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            var table_itemsperstore = MyData.DataSetKlonsM.M_ITEMS_PER_STORE;
            var ad1 = new KlonsF.DataSets.KlonsMDataSetTableAdapters.M_ITEMSTableAdapter();
            var ad2 = new KlonsF.DataSets.KlonsMDataSetTableAdapters.M_ITEMS_PER_STORETableAdapter();
            ad1.ClearBeforeFill = false;
            ad2.ClearBeforeFill = false;
            ad1.Fill(table_items);
            ad2.Fill(table_itemsperstore);
        }

    }
}
