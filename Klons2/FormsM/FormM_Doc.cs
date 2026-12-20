using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using KlonsF.DataSets;
using KlonsM.Classes;
using KlonsLIB.Forms;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using KlonsF.Classes;
using KlonsLIB.Components;
using System.IO;
using KlonsF;
using SourceGrid;

namespace KlonsM.FormsM
{
    /// <summary>
    /// <para>Warehouse document editor for all document types: a header grid (type, stores/partners, VAT type, the
    /// two document accounts, credit-note reference, transport data, flags) and the rows (item, quantity, list price,
    /// discount, price, VAT rate, cost).</para>
    /// <para>The rules live in the DataTable events (M_DOCS_ColumnChangedA, M_ROWS_ColumnChangedA): the VAT type and
    /// accounts follow the stores, prices and totals follow the item, list price, discount and quantity. The default
    /// price is set when the item is chosen (see M_ROWS_ColumnChangedA); price and discount lists are applied by a menu
    /// (sales only).</para>
    /// <para>Commands: post to stock (DataTasks.ProcessDoc) and then to finance (FormM_DocFin), reopen, credit notes,
    /// return prices, copy, print, e-invoice, cost summary, VAT split, row import. State flow: draft → posted to stock
    /// → posted to finance; "reopened" allows correcting a posted document. Only drafts and reopened documents are
    /// editable.</para>
    /// </summary>
    public partial class FormM_Doc : MyFormBaseF, 
        IMyDgvTextboxEditingControlEvents2, IMyDgvTextboxEditingControlEvents
    {
        /// <summary>
        /// Price columns use the "decimals in prices" parameter; the VAT split menu is shown only when we are not a VAT payer.
        /// </summary>
        public FormM_Doc()
        {
            InitializeComponent();
            CheckMyFontAndColors();

            DecimalsInPrices = MyData.Params.DECIMALSINPRICES;
            string price_format = "N" + DecimalsInPrices;
            dgcRowsPrice0.DefaultCellStyle.Format = price_format;
            dgcRowsPrice.DefaultCellStyle.Format = price_format;
            dgcRowsBuyPrice.DefaultCellStyle.Format = price_format;

            miSplitPVN.Visible = !AreWeVATPayer;

            LoadColumnWidthsFromSettings();
            MakeGrid();
        }

        /// <summary>
        /// Restores the row grid's column widths from user settings (format version 1).
        /// </summary>
        private void LoadColumnWidthsFromSettings()
        {
            string scw = MyData.Settings.ColumnWidths_MDoc;
            (int ver, int[] cw) = dgvRows.ParseColumnWidths(scw);
            if (ver == 1 && cw != null && cw.Length > 0)
                dgvRows.SetColumnWidths(cw);
        }

        /// <summary>
        /// Stores the row grid's column widths in user settings.
        /// </summary>
        private void SaveColumnWidthsToSettings()
        {
            MyData.Settings.ColumnWidths_MDoc = dgvRows.GetColumnWidths2(10f, 1);
        }

        /// <summary>
        /// Called by the base form on close: saves the column widths.
        /// </summary>
        public override void SaveParams()
        {
            SaveColumnWidthsToSettings();
        }

        /// <summary>
        /// Builds the header grid (SourceGrid property list) and sizes the splitter to its height.
        /// </summary>
        private void MakeGrid()
        {
            sgrDocA.MakeGrid2();
            sgrDocA.LinkGrid();
            int h = sgrDocA.Rows.Take(grDocStoreIn.RowNr + 1).Sum(x => x.Height);
            mySplitContainer1.SplitterDistance = h + SystemInformation.HorizontalScrollBarHeight + 6;
            //grDocPVNType.DataCell.View.WordWrap = true;
        }

        /// <summary>
        /// Moves to a loaded document by ID; false if it isn't in the binding source.
        /// </summary>
        public bool FindDoc(int iddoc)
        {
            if (bsDocs.Count == 0) return false;
            for(int i = 0; i < bsDocs.Count; i++)
            {
                var dr = (bsDocs[i] as DataRowView).Row as KlonsMDataSet.M_DOCSRow;
                if (dr.ID != iddoc) continue;
                bsDocs.Position = i;
                ActiveDocId = iddoc;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Opens the form as a dialog on one document (from the document list); closes it again if the document isn't loaded.
        /// </summary>
        public static bool ShowDocMyDialog(int iddoc)
        {
            var form = KlonsData.St.MyMainForm.ShowFormMDialog<FormM_Doc>((Action<int>)null);
            bool rt = form.FindDoc(iddoc);
            if (!rt)
            {
                form.Close();
                KlonsData.St.MyMainForm.ShowError("Neizdevās atvērt dokumentu.");
                return false;
            }
            return true;
        }

        public int? ActiveDocId = null;  // set by FindDoc; not read in this form
        private int DecimalsInPrices = 2;  // Params.DECIMALSINPRICES; unit prices are rounded to it, totals to 2

        /// <summary>
        /// Hooks the DataTable events that carry the document rules (column changes on M_DOCS and M_ROWS, row changes
        /// and deletions on M_ROWS) and the pick buttons of the header grid. Unhooked in FormClosed, because the DataSet is
        /// shared by all forms.
        /// </summary>
        private void FormM_Doc_Load(object sender, EventArgs e)
        {
            CheckSave();
            CheckEnableRows();
            CheckEnableDocsCheckBoxes();

            MyData.DataSetKlonsM.M_DOCS.ColumnChanged += M_DOCS_ColumnChanged;
            MyData.DataSetKlonsM.M_ROWS.ColumnChanged += M_ROWS_ColumnChanged;

            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowDeleted += M_ROWS_M_ROWSRowDeleted;
            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowDeleting += M_ROWS_M_ROWSRowDeleting;
            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowChanged += M_ROWS_M_ROWSRowChanged;
            //MyData.DataSetKlonsM.M_DOCS.TableNewRow += M_DOCS_TableNewRow;

            grDocTP.ButtonClicked += GrDocTP_ButtonClicked;
            grDocTransType.ButtonClicked += GrDocTransType_ButtonClicked;
            grDocStoreOut.ButtonClicked += GrDocStore_ButtonClicked;
            grDocStoreIn.ButtonClicked += GrDocStore_ButtonClicked;
            grDocCarrier.ButtonClicked += GrDocStore_ButtonClicked;
            grDocAddressOut.ButtonClicked += GrDocAddressInOut_ButtonClicked;
            grDocAddressIn.ButtonClicked += GrDocAddressInOut_ButtonClicked;
            grDocDriver.ButtonClicked += GrDocDriver_ButtonClicked;
            grDocVehicle.ButtonClicked += GrDocVehicle_ButtonClicked;
            grDocAccIn.ButtonClicked += GrDocAcc_ButtonClicked;
            grDocAccOut.ButtonClicked += GrDocAcc_ButtonClicked;
            grDocPVNType.ButtonClicked += GrDocPVNType_ButtonClicked;
        }

        /// <summary>
        /// Unhooks everything FormM_Doc_Load hooked.
        /// </summary>
        private void FormM_Doc_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsM.M_DOCS.ColumnChanged -= M_DOCS_ColumnChanged;
            MyData.DataSetKlonsM.M_ROWS.ColumnChanged -= M_ROWS_ColumnChanged;

            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowDeleted -= M_ROWS_M_ROWSRowDeleted;
            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowDeleting -= M_ROWS_M_ROWSRowDeleting;
            MyData.DataSetKlonsM.M_ROWS.M_ROWSRowChanged -= M_ROWS_M_ROWSRowChanged;

            grDocTP.ButtonClicked -= GrDocTP_ButtonClicked;
            grDocTransType.ButtonClicked -= GrDocTransType_ButtonClicked;
            grDocStoreOut.ButtonClicked -= GrDocStore_ButtonClicked;
            grDocStoreIn.ButtonClicked -= GrDocStore_ButtonClicked;
            grDocCarrier.ButtonClicked -= GrDocStore_ButtonClicked;
            grDocAddressOut.ButtonClicked -= GrDocAddressInOut_ButtonClicked;
            grDocAddressIn.ButtonClicked -= GrDocAddressInOut_ButtonClicked;
            grDocDriver.ButtonClicked -= GrDocDriver_ButtonClicked;
            grDocVehicle.ButtonClicked -= GrDocVehicle_ButtonClicked;
            grDocAccIn.ButtonClicked -= GrDocAcc_ButtonClicked;
            grDocAccOut.ButtonClicked -= GrDocAcc_ButtonClicked;
            grDocPVNType.ButtonClicked -= GrDocPVNType_ButtonClicked;
        }


        private KlonsMDataSet.M_DOCSRow last_doc_RowDeleting_parent = null;
        /// <summary>
        /// Remembers the document of a row being deleted: after the delete, a new row no longer knows its parent.
        /// </summary>
        private void M_ROWS_M_ROWSRowDeleting(object sender, KlonsMDataSet.M_ROWSRowChangeEvent e)
        {
            last_doc_RowDeleting_parent = e.Row.M_DOCSRow;
        }

        /// <summary>
        /// Not used.
        /// </summary>
        private void M_ROWS_M_ROWSRowDeleted(object sender, KlonsMDataSet.M_ROWSRowChangeEvent e)
        {

        }

        /// <summary>
        /// Recomputes the document total after a row is added, changed or deleted. For a deleted row the document is found
        /// through the original IDDOC, or, for a row never saved, through the parent remembered in RowDeleting.
        /// </summary>
        private void M_ROWS_M_ROWSRowChanged(object sender, KlonsMDataSet.M_ROWSRowChangeEvent e)
        {
            if (e.Action == DataRowAction.Commit) return;

            KlonsMDataSet.M_DOCSRow dr = null;

            if(e.Row.RowState == DataRowState.Deleted ||
                e.Row.RowState == DataRowState.Detached)
            {
                if (e.Row.HasVersion(DataRowVersion.Original))
                {
                    int iddoc = (int)e.Row["IDDOC", DataRowVersion.Original];
                    dr = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
                }
                else
                {
                    if (e.Action == DataRowAction.Delete)
                        dr = last_doc_RowDeleting_parent;
                }
            }
            else
            {
                dr = e.Row.M_DOCSRow;
            }
            if (dr == null) return;
            UpdateDocSums(dr);
        }

        private bool ignoreColumnChangeEvent = false;  // never set; would switch both column handlers off
        // Re-entrancy guards: the handlers change other columns of the same row; reset in finally.
        private bool InDocs_ColumnChanged = false;
        private bool InRows_ColumnChanged = false;

        /// <summary>
        /// Entry point for document column changes; guards against re-entry and calls M_DOCS_ColumnChangedA.
        /// </summary>
        private void M_DOCS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (ignoreColumnChangeEvent) return;
            if (InDocs_ColumnChanged) return;
            InDocs_ColumnChanged = true;
            try
            {
                M_DOCS_ColumnChangedA(e);
            }
            finally
            {
                InDocs_ColumnChanged = false;
            }
        }

        /// <summary>
        /// Entry point for row column changes; guards against re-entry and calls M_ROWS_ColumnChangedA.
        /// </summary>
        private void M_ROWS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (ignoreColumnChangeEvent) return;
            if (InRows_ColumnChanged) return;
            InRows_ColumnChanged = true;
            try
            {
                M_ROWS_ColumnChangedA(e);
            }
            finally
            {
                InRows_ColumnChanged = false;
            }
        }


        /// <summary>
        /// Document rules (kept in the DataTable event, not in the grid, by design):
        /// - type or a store changed: recompute the document VAT type (SomeDataDefs.GetPVNType) and the two document
        ///   accounts (DataTasks.UpdateDocAcc);
        /// - a store changed: clear that side's delivery address; the carrier changed: clear driver and vehicle;
        /// - the type changed to something other than a credit note: clear the reference to the original document.
        /// </summary>
        private void M_DOCS_ColumnChangedA(DataColumnChangeEventArgs e)
        {
            var table = MyData.DataSetKlonsM.M_DOCS;
            var dr = e.Row as KlonsMDataSet.M_DOCSRow;
            if (e.Column == table.TPColumn ||
                e.Column == table.IDSTOREINColumn ||
                e.Column == table.IDSTOREOUTColumn)
            {
                var doctype = dr.XDocType;
                var storeintype = dr.XStoreInType;
                var storeouttype = dr.XStoreOutType;
                var storeinpvntype = dr.XStoreInPVNType;
                var storeoutpvntype = dr.XStoreOutPVNType;
                var pvntype = SomeDataDefs.GetPVNType(doctype, storeintype, storeouttype,
                    storeinpvntype, storeoutpvntype);
                dr.XPVNType = pvntype;
                DataTasks.UpdateDocAcc(dr);
            }
            if (e.Column == table.IDSTOREINColumn)
            {
                dr.SetIDADDRESSINNull();
            }
            if (e.Column == table.IDSTOREOUTColumn)
            {
                dr.SetIDADDRESSOUTNull();
            }
            if (e.Column == table.IDCARRIERColumn)
            {
                dr.SetIDDRIVERNull();
                dr.SetIDVEHICLENull();
            }
            if (e.Column == table.TPColumn)
            {
                if(dr.XDocType != EDocType.Kredītrēķins_no_piegādātāja &&  // also clears when changing to Kredītrēķins_vienkāršs (21), whose reference is typed by hand: intended (owner)
                    dr.XDocType != EDocType.Kredītrēķins_pircējam &&
                    !dr.IsCREDDOCDTNull())
                {
                    dr.SetIDCREDDOCNull();
                    dr.SetCREDDOCDTNull();
                    dr.CREDDOCSR = null;
                    dr.CREDDOCNR = null;
                }
                if (!SomeDataDefs.AllowPrepaid(dr.XDocType) && dr.PREPAID != 0M)
                    dr.PREPAID = 0M;
            }
        }

        /// <summary>
        /// Rounds a unit price to DecimalsInPrices, half away from zero.
        /// </summary>
        private decimal RoundPrice(decimal price)
        {
            return Math.Round(price, DecimalsInPrices, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Row rules.
        /// Item chosen: the default price is the item's sale price (SELLPRICE) on sale-side types and transfers, its
        /// production cost on production, otherwise 0 to be typed in; units, VAT rate and the income/expense accounts come
        /// from the item and its category. Price lists and discount lists are applied only by the "prices and discounts" menu
        /// (sales only).
        /// Item, list price, discount or quantity changed: PRICE = PRICE0 × (1 + DISCOUNT/100), rounded to the price
        /// decimals (DISCOUNT is signed: a discount is negative), TPRICE = AMOUNT × PRICE rounded to cents. On types where the
        /// price is the cost (SomeDataDefs.PriceIsBuyPrice) BUYPRICE/TBUYPRICE follow. Then the document total is updated.
        /// A change to PRICE itself is not handled (code that sets a price sets PRICE0).
        /// </summary>
        private void M_ROWS_ColumnChangedA(DataColumnChangeEventArgs e)
        {
            var table = MyData.DataSetKlonsM.M_ROWS;
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            if (e.Column == table.IDITEMColumn)
            {
                var dr = e.Row as KlonsMDataSet.M_ROWSRow;
                int iditem = dr.IDITEM;
                var dr_item = table_items.FindByID(iditem);
                if (dr_item == null) return;
                dr.BeginEdit();
                if(dr.M_DOCSRow.XDocType == EDocType.Realizācija ||
                    dr.M_DOCSRow.XDocType == EDocType.Sniegti_pakalpojumi ||
                    dr.M_DOCSRow.XDocType == EDocType.Pārdošanas_rēķins ||
                    dr.M_DOCSRow.XDocType == EDocType.Avansa_rēķins ||
                    dr.M_DOCSRow.XDocType == EDocType.Kredītrēķins_vienkāršs
                    )
                {
                    dr.PRICE0 = RoundPrice(dr_item.SELLPRICE);
                    dr.PRICE = RoundPrice(dr_item.SELLPRICE);
                    dr.DISCOUNT = 0f;
                }
                else if (dr.M_DOCSRow.XDocType == EDocType.Saražots)
                {
                    dr.PRICE0 = RoundPrice(dr_item.PRODCOST);
                    dr.PRICE = RoundPrice(dr_item.PRODCOST);
                    dr.DISCOUNT = 0f;
                }
                else if (dr.M_DOCSRow.XDocType == EDocType.Pārvietots)
                {
                    // the cost of a transfer: the item's last purchase price (kept by posting, SP_M_MAKELINKS_11)
                    dr.PRICE0 = RoundPrice(dr_item.LASTBUYPRICE);
                    dr.PRICE = RoundPrice(dr_item.LASTBUYPRICE);
                    dr.DISCOUNT = 0f;
                }
                else
                {
                    dr.DISCOUNT = 0f;
                    dr.PRICE0 = 0M;
                    dr.PRICE = 0M;
                }
                dr.UNITS = dr_item.UNITS;
                dr.IDPVNRATE = dr_item.PVNRATE;
                dr.ACC6 = dr_item.M_ITEMS_CATRow.ACC6;
                dr.ACC7 = dr_item.M_ITEMS_CATRow.ACC7;
                dr.EndEdit();
                dgvRows.RefreshCurrent();
            }

            if (e.Column == table.IDITEMColumn ||
                e.Column == table.PRICE0Column ||
                e.Column == table.DISCOUNTColumn ||
                e.Column == table.AMOUNTColumn)
            {
                var dr = e.Row as KlonsMDataSet.M_ROWSRow;
                var price = RoundPrice(dr.PRICE0 + (decimal)dr.DISCOUNT / 100M * dr.PRICE0);  // DISCOUNT in %, negative for a discount
                var tprice = Math.Round(dr.AMOUNT * price, 2, MidpointRounding.AwayFromZero);
                if (dr.PRICE != price) dr.PRICE = price;
                if (dr.TPRICE != tprice) dr.TPRICE = tprice;
                if (SomeDataDefs.PriceIsBuyPrice(dr.M_DOCSRow.XDocType))
                {
                    if (dr.PRICE != dr.BUYPRICE) dr.BUYPRICE = dr.PRICE;
                    if (dr.TPRICE != dr.TBUYPRICE) dr.TBUYPRICE = dr.TPRICE;
                }
                UpdateDocSums(dr.M_DOCSRow);
                dgvRows.RefreshCurrent();
                //TODO -- dgvDocs.RefreshCurrent();
            }
            else if (e.Column == table.IDPVNRATEColumn)
            {
                // the rate decides the VAT and the posting scheme (#M-42)
                var dr = e.Row as KlonsMDataSet.M_ROWSRow;
                UpdateDocSums(dr.M_DOCSRow);
            }

        }

        /// <summary>
        /// Recomputes the document total SUMM = net + VAT through PVNCalc.GetPVNData. With header errors or VAT
        /// calculation errors the total is set to 0 and the errors are shown (also while rows are being typed). Returns false
        /// on errors; the posting commands use it as a pre-check.
        /// </summary>
        private bool UpdateDocSums(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            var err = DataTasks.CheckDocHeader(dr_doc);
            if (err.HasErrors)
            {
                if (dr_doc.SUMM != 0M) dr_doc.SUMM = 0M;
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            if (drs_rows.Count == 0)
            {
                if (dr_doc.SUMM != 0M) dr_doc.SUMM = 0M;
                return true;
            }
            var docpvndata = PVNCalc.GetPVNData(dr_doc);
            if (docpvndata.Err.HasErrors)
            {
                if (dr_doc.SUMM != 0M) dr_doc.SUMM = 0M;
                FormM_ErrorList.ShowErrorList(this, docpvndata.Err);
                return false;
            }
            decimal summ = docpvndata.PVNBase + docpvndata.PVN;
            if (dr_doc.SUMM != summ)
                dr_doc.SUMM = summ;
            return true;
        }


        /// <summary>
        /// Header "type" pick button: document type picker.
        /// </summary>
        private void GetDocTpCellValue(KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox grow)
        {
            var id = (int)grow.Value;
            int? new_id = FormM_DocTypes.GetDocTypeId(id);
            if (!new_id.HasValue) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Header "transaction type" pick button (M_TRANSACTIONTYPE).
        /// </summary>
        private void GetDocTransTypeCellValue(KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox grow)
        {
            var id = (int)grow.Value;
            int? new_id = FormM_TransactionType.GetTransactionTypeId(id);
            if (!new_id.HasValue) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Header store/partner/carrier pick button: store picker, starting at the current code.
        /// </summary>
        private void GetDocStoreCellValue(KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox grow)
        {
            var id = (int?)grow.Value;
            string code = null;
            if (id != null)
                code = DataTasks.GetStoreCode(id.Value);
            int? new_id = FormM_Stores.GetStoreId(code);
            if (!new_id.HasValue) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Pick button handler, see GetDocTpCellValue.
        /// </summary>
        private void GrDocTP_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocTpCellValue(grow);
        }

        /// <summary>
        /// Account pick button (the account cells themselves are read-only).
        /// </summary>
        private void GetDocAccCellValue(KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox grow)
        {
            var code = (string)grow.Value;
            string new_code = FormM_Accounts.GetAccCode(code);
            if (new_code.IsNOE()) return;
            grow.Value = new_code;
        }

        /// <summary>
        /// VAT type pick button. The VAT type is recomputed whenever the type or a store changes, overwriting a manual pick.
        /// </summary>
        private void GetDocPVNTypeCellValue(KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox grow)
        {
            var id = (int)grow.Value;
            int? new_id = FormM_PVNTypes.GetPVNTypeId(id);
            if (!new_id.HasValue) return;
            grow.Value = new_id.Value;
        }


        /// <summary>
        /// Pick button handler, see GetDocTransTypeCellValue.
        /// </summary>
        private void GrDocTransType_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocTransTypeCellValue(grow);
        }

        /// <summary>
        /// Pick button handler for both stores and the carrier.
        /// </summary>
        private void GrDocStore_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocStoreCellValue(grow);
        }

        /// <summary>
        /// Address picker for the issuing or receiving side. For our own warehouses the addresses of the "main store"
        /// (Params.MAINSTORE) are offered instead, so the company address is kept in one place.
        /// </summary>
        private void GrDocAddressInOut_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            if (grow != grDocAddressOut && grow != grDocAddressIn) return;
            var id_store = grow == grDocAddressOut ? docData1._IDSTOREOUT : docData1._IDSTOREIN;
            var mainstore = MyData.Params.MAINSTORE;
            var store_type = MyData.DataSetKlonsM.M_STORES.FindByID(id_store).XStoreType;
            if (!mainstore.IsNOE() && store_type == EStoreType.Noliktava)
            {
                var id2 = DataTasks.GetStoreIdByCode(mainstore);
                if (id2.HasValue) 
                    id_store = id2.Value;
            }
            int? new_id = FormM_Addresses.GetAddresstId(id_store);
            if (!new_id.HasValue) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Driver picker among the carrier's contacts (main store's contacts if the carrier is our warehouse).
        /// </summary>
        private void GrDocDriver_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            if (grow != grDocDriver) return;
            var id_store = docData1._IDCARRIER;
            if (id_store == null) return;
            var mainstore = MyData.Params.MAINSTORE;
            var store_type = MyData.DataSetKlonsM.M_STORES.FindByID(id_store.Value).XStoreType;
            if (!mainstore.IsNOE() && store_type == EStoreType.Noliktava)
            {
                var id2 = DataTasks.GetStoreIdByCode(mainstore);
                if (id2.HasValue)
                    id_store = id2.Value;
            }
            int? new_id = FormM_Contacts.GetContactId(id_store.Value);
            if (new_id == null) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Vehicle picker among the carrier's vehicles (main store's if the carrier is our warehouse).
        /// </summary>
        private void GrDocVehicle_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            if (grow != grDocVehicle) return;
            var id_store = docData1._IDCARRIER;
            if (id_store == null) return;
            var mainstore = MyData.Params.MAINSTORE;
            var store_type = MyData.DataSetKlonsM.M_STORES.FindByID(id_store.Value).XStoreType;
            if (!mainstore.IsNOE() && store_type == EStoreType.Noliktava)
            {
                var id2 = DataTasks.GetStoreIdByCode(mainstore);
                if (id2.HasValue)
                    id_store = id2.Value;
            }
            int? new_id = FormM_Vehicles.GetVehicleId(id_store.Value);
            if (new_id == null) return;
            grow.Value = new_id.Value;
        }

        /// <summary>
        /// Pick button handler, see GetDocAccCellValue.
        /// </summary>
        private void GrDocAcc_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocAccCellValue(grow);
        }

        /// <summary>
        /// Pick button handler, see GetDocPVNTypeCellValue.
        /// </summary>
        private void GrDocPVNType_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocPVNTypeCellValue(grow);
        }

        /// <summary>
        /// The current document row, or null.
        /// </summary>
        private KlonsMDataSet.M_DOCSRow GetCurrentDocRow()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return null;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_DOCSRow;
            return dr_doc;
        }

        /// <summary>
        /// The current document after saving; null if saving failed or changes remain. Every command that runs procedures
        /// starts with it, because the procedures read the database, not the DataSet.
        /// </summary>
        private KlonsMDataSet.M_DOCSRow GetGoodCurrentDocRow()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return null;
            if (!SaveData())
            {
                MyMainForm.ShowWarning("Neizdevās saglabāt datus.");
                return null;
            }
            if (myAdapterManager1.HasChanges())
            {
                MyMainForm.ShowWarning("Ir nesaglabāti dati.");
                return null;
            }
            return dr_doc;
        }


        /// <summary>
        /// Shows the header and enables the rows only when a document is selected.
        /// </summary>
        private void CheckEnableRows()
        {
            SetControlVisible(sgrDocA, bsDocs.Count > 0 && bsDocs.Current != null);
            SetControlEnabled(dgvRows, bsDocs.Count > 0 && bsDocs.Current != null);
        }

        /// <summary>
        /// The "we are a VAT payer" check box is editable only on an editable document.
        /// </summary>
        private void CheckEnableDocsCheckBoxes()
        {
            var b = CanEditCurrentDoc();
            grDocWeVATPayer.ReadOnly = !b;
        }

        /// <summary>
        /// Ends grid edits, replaces temporary IDs (DataTasks.SetNewIDs) and saves all tables of the adapter manager.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvRows.EndEditX()) return false;
            if (!Validate()) return false;
            try
            {
                DataTasks.SetNewIDs(myAdapterManager1);
                bool rt = myAdapterManager1.UpdateAll();
                CheckSave();
                return rt;
            }
            catch (Exception e)
            {
                CheckSave();
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        /// <summary>
        /// Unsaved changes in any table of the adapter manager.
        /// </summary>
        private bool HasChanges()
        {
            return myAdapterManager1.HasChanges();
        }

        /// <summary>
        /// Colours the save button by HasChanges.
        /// </summary>
        private void CheckSave()
        {
            SetSaveButton(HasChanges());
        }

        /// <summary>
        /// Turns the save button red (unsaved) or normal.
        /// </summary>
        private void SetSaveButton(bool red)
        {
            bNav.SetSaveButtonRed(red);
        }

        /// <summary>
        /// Deletes the current ROW (the navigator is bound to the rows) and saves; only on an editable document.
        /// </summary>
        public void DeleteCurrent()
        {
            if (!CanEditCurrentDoc()) return;
            bNav.DeleteCurrent();
            SaveData();
        }

        /// <summary>
        /// A document is editable as a draft or when reopened (IsOpenForChanges); approved and posted documents are not.
        /// </summary>
        public bool CanEditDoc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (dr_doc == null) return false;
            return dr_doc.IsOpenForChanges;
        }

        /// <summary>
        /// CanEditDoc for the current document.
        /// </summary>
        public bool CanEditCurrentDoc()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return false;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_DOCSRow;
            if (dr_doc == null) return false;
            return dr_doc.IsOpenForChanges;
        }

        /// <summary>
        /// Store picker (FormM_Stores), optionally filtered by store type.
        /// </summary>
        public int? GetStoreId(string code, EStoreType storefilter = EStoreType.Nenoteikts)
        {
            return FormM_Stores.GetStoreId(code, storefilter);
        }

        /// <summary>
        /// Item picker (FormM_Items), starting at a code.
        /// </summary>
        public int? GetItemId(string code)
        {
            return FormM_Items.GetItemId(code);
        }

        /// <summary>
        /// Item text picker, preselecting the row's current text.
        /// </summary>
        public (bool, int?) GetItemTextId(int iditem, int? iditemtext)
        {
            return FormM_ItemsTexts.GetItemTextId(iditem, iditemtext);
        }

        /// <summary>
        /// A document is selected.
        /// </summary>
        private bool CanEditDocsCurrentCell()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return false;
            return true;
        }

        /// <summary>
        /// A row and a cell are selected.
        /// </summary>
        private bool CanEditRowsCurrentCell()
        {
            if (bsRows.Count == 0 || bsRows.Current == null) return false;
            if (dgvRows.CurrentRow == null) return false;
            //if (dgvRows.CurrentRow.IsNewRow) return false;
            if (dgvRows.CurrentCell == null) return false;
            return true;
        }

        /// <summary>
        /// Puts a picked ID into the active header editor (combo box or pick text box).
        /// </summary>
        private void SetCurrentDocEditorValue(int value)
        {
            if (ActiveControl == null) return;
            try
            {
                if (ActiveControl is MyMcComboBox c1)
                {
                    c1.SelectedValue = value;
                }
                else if (ActiveControl is MyPickRowTextBox2 c2)
                {
                    c2.SelectedValue = value;
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Puts a picked item into the item cell's editor (by ID or barcode) and ends the edit, which raises the item rules.
        /// </summary>
        private void SetCurrentRowsItemId(int itemid)
        {
            if (dgvRows.CurrentCell == null) return;
            try
            {
                var dr_item = MyData.DataSetKlonsM.M_ITEMS.FindByID(itemid);
                if (dr_item == null) return;
                dgvRows.BeginEdit(false);
                var s = dgvRows.EditingControl.GetType().Name;
                if (dgvRows.EditingControl is MyMcComboBox c1)
                {
                    c1.SelectedValue = itemid;
                }
                else if (dgvRows.EditingControl is MyPickRowTextBox2 c2)
                {
                    c2.Text = dr_item.BARCODE;
                }
                dgvRows.EndEdit();
            }
            catch (Exception) { }
        }


        /// <summary>
        /// Store picker for the active header editor.
        /// </summary>
        public void GetDocStoreId()
        {
            if (!CanEditDocsCurrentCell()) return;
            var dv = ActiveControl.Text;
            var rt = GetStoreId(dv);
            if (rt == null) return;
            SetCurrentDocEditorValue(rt.Value);
        }

        /// <summary>
        /// Item picker for the current row.
        /// </summary>
        public void GetRowItemID()
        {
            if (!CanEditRowsCurrentCell()) return;
            var cv = dgvRows.CurrentCell.FormattedValue as string;
            var ret = GetItemId(cv);
            if (ret == null) return;
            //var dr = (dgvRows.CurrentRow.DataBoundItem as DataRowView).Row as KlonsMDataSet.M_ROWSRow;
            SetCurrentRowsItemId(ret.Value);
        }

        /// <summary>
        /// VAT rate picker for the current row. The rate comes from the item when the item is chosen and can be changed
        /// (e.g. the ordinary rate instead of a reverse-charge one for a customer who is not VAT-registered, #M-42).
        /// </summary>
        public void GetRowPVNRateID()
        {
            if (!CanEditRowsCurrentCell()) return;
            var ret = FormM_PVNRates.GetPVNRateId();
            if (ret == null) return;
            var dr_row = (KlonsMDataSet.M_ROWSRow)dgvRows.GetCurrentDataRow();
            if (dr_row == null) return;
            if (dr_row.IDPVNRATE != ret.Value) dr_row.IDPVNRATE = ret.Value;
        }

        /// <summary>
        /// Alternative item text (M_ITEMS_TEXTS) for the current row; the row shows that text instead of the item name.
        /// </summary>
        public void GetRowItemTextID()
        {
            if (!CanEditRowsCurrentCell()) return;
            var dr_row = (KlonsMDataSet.M_ROWSRow)dgvRows.GetCurrentDataRow();
            if (dr_row == null) return;
            int? id_itemtext = dr_row.IsIDITEMTEXTNull() ? null : dr_row.IDITEMTEXT;
            (bool ret, int? idtext) = GetItemTextId(dr_row.IDITEM, id_itemtext);
            if (!ret) return;
            if (idtext == null)
                dr_row.SetIDITEMTEXTNull();
            else
                dr_row.IDITEMTEXT = idtext.Value;
            dgvRows.InvalidateCell(dgvRows.CurrentCell);
        }

        /// <summary>
        /// Moves to a document by ID (after creating a credit note).
        /// </summary>
        public void SelectDoc(int id)
        {
            for (int i = 0; i < bsDocs.Count; i++)
            {
                var dr = (bsDocs[i] as DataRowView).Row as KlonsMDataSet.M_DOCSRow;
                if (dr == null) return;
                if (dr.ID == id)
                {
                    bsDocs.Position = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Finds the next/previous row whose item name, barcode or VAT rate code (by the current column) contains text.
        /// </summary>
        private int SearchRowText(string text, int colindex,
            int startindex = 0, bool forward = true)
        {
            string propname = dgvRows.Columns[colindex].DataPropertyName;
            if (bsRows.Count == 0) return -1;
            if (startindex < 0 || startindex >= bsRows.Count) return -1;
            if (string.IsNullOrEmpty(text)) return -1;
            var rv = bsRows[startindex] as DataRowView;
            if (rv == null) return -1;
            int colnr = rv.Row.Table.Columns.IndexOf(propname);
            if (colnr == -1) return -1;
            string columnname = rv.Row.Table.Columns[colnr].ColumnName;
            int di = forward ? 1 : -1;
            string val;
            text = text.ToLower();
            for (int i = startindex; i >= 0 && i < bsRows.Count; i += di)
            {
                var dr = (bsRows[i] as DataRowView).Row as KlonsMDataSet.M_ROWSRow;
                if (dr == null) continue;
                val = null;
                if (colindex == dgcRowsItemName.Index)
                    val = dr.M_ITEMSRow.NAME;
                else if (colindex == dgcRowsIdItem.Index)
                    val = dr.M_ITEMSRow.BARCODE;
                else if (colindex == dgcRowsIdPVNRate.Index)
                    val = dr.M_PVNRATESRow.CODE;
                if (val == null) continue;
                if (val.ToLower().Contains(text))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Toolbar search in the rows, from the first row or from the current one.
        /// </summary>
        private void SearchRowText(bool fromfirst = true, bool forward = true)
        {
            if (dgvRows.CurrentRow == null || dgvRows.CurrentRow.IsNewRow) return;
            if (!dgvRows.EndEditX()) return;

            int startindex = dgvRows.CurrentRow.Index;
            startindex = fromfirst ? 0 : (forward ? startindex + 1 : startindex - 1);
            string text = tsbFind.Text;
            if (text == "") return;
            int newindex = SearchRowText(text, dgvRows.CurrentCell.ColumnIndex, startindex, forward);
            if (newindex == -1)
            {
                MyMainForm.ShowInfo("Tekts [" + text + "] netika atrasts.");
                return;
            }
            dgvRows.CurrentCell = dgvRows[dgvRows.CurrentCell.ColumnIndex, newindex];
        }

        /// <summary>
        /// Shows the item text (or name), the unit code and the VAT rate code instead of IDs.
        /// </summary>
        private void dgvRows_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;

            if (e.ColumnIndex == dgcRowsItemName.Index)
            {
                var dr_row = (KlonsMDataSet.M_ROWSRow)dgvRows.GetDataRow(e.RowIndex);
                if (dr_row == null)
                {
                    return;
                }
                int id_item = dr_row.ID;
                if (dr_row.IsIDITEMTEXTNull())
                {
                    var table_items = MyData.DataSetKlonsM.M_ITEMS;
                    var dr = table_items.FindByID(dr_row.IDITEM);
                    if (dr == null) return;
                    e.Value = dr.NAME;
                    e.FormattingApplied = true;
                }
                else
                {
                    var table_itemstexts = MyData.DataSetKlonsM.M_ITEMS_TEXTS;
                    var dr = table_itemstexts.FindByID(dr_row.IDITEMTEXT);
                    if (dr == null) return;
                    e.Value = dr.TEXT;
                    e.FormattingApplied = true;
                }
            }
            if (e.ColumnIndex == dgcRowsUnits.Index)
            {
                int id = (int)e.Value;
                var table_units = MyData.DataSetKlonsM.M_UNITS;
                var dr = table_units.FindByID(id);
                if (dr == null) return;
                e.Value = dr.CODE;
                e.FormattingApplied = true;
            }

        }

        /// <summary>
        /// Rounds a typed list price to the price decimals.
        /// </summary>
        private void dgvRows_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;
            if (e.ColumnIndex == dgcRowsPrice0.Index)
            {
                decimal price;
                if (e.Value is string sval)
                {
                    if (!decimal.TryParse(sval, out price)) return;
                }
                else if (e.Value is decimal)
                {
                    price = (decimal)e.Value;
                }
                else
                    return;
                decimal rprice = RoundPrice(price);
                if (price == rprice) return;
                e.Value = rprice;
                e.ParsingApplied = true;
            }
        }

        /// <summary>
        /// Toolbar: save.
        /// </summary>
        private void bniSave_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>
        /// Toolbar: delete the current row.
        /// </summary>
        private void bniDelete_Click(object sender, EventArgs e)
        {
            DeleteCurrent();
        }

        /// <summary>
        /// Toolbar: new row.
        /// </summary>
        private void bniNew_Click(object sender, EventArgs e)
        {
            dgvRows.MoveToNewRow();
        }

        /// <summary>
        /// Confirms deleting rows with the Del key; refused on a document that is not editable (plain Del is not
        /// intercepted by MyDataGridView, only Ctrl+Del is).
        /// </summary>
        private void dgvRows_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (!CanEditCurrentDoc())
            {
                e.Cancel = true;
                return;
            }
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>
        /// Confirms the navigator's row delete (reached only through DeleteCurrent, which checks editability first).
        /// </summary>
        private void bNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            if (!CanEditCurrentDoc())
            {
                e.Cancel = true;
                return;
            }
            e.Cancel = !AskCanDelete();
        }

        /// <summary>
        /// Row grid keys: Ctrl+Del deletes the row, Shift+Ins goes to a new row, F4 opens the item or item text picker, F2 the item text picker.
        /// </summary>
        private void dgvRows_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvRows.CurrentCell == null) return;
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                DeleteCurrent();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvRows.EndEdit()) return;
                dgvRows.MoveToNewRow();
                e.Handled = true;
                return;
            }

            if (dgvRows.CurrentRow == null || 
                //dgvRows.CurrentRow.IsNewRow ||
                dgvRows.CurrentCell == null) return;
            int colnr = dgvRows.CurrentCell.ColumnIndex;

            if (e.KeyCode == Keys.F4)
            {
                if (!CanEditCurrentDoc()) return;
                if (colnr == dgcRowsIdItem.Index)
                {
                    GetRowItemID();
                    e.Handled = true;
                    return;
                }
                if (colnr == dgcRowsItemName.Index)
                {
                    GetRowItemTextID();
                    e.Handled = true;
                    return;
                }
                if (colnr == dgcRowsIdPVNRate.Index)
                {
                    GetRowPVNRateID();
                    e.Handled = true;
                    return;
                }
            }
            if (e.KeyCode == Keys.F2)
            {
                if (!CanEditCurrentDoc()) return;
                if (colnr == dgcRowsItemName.Index)
                {
                    GetRowItemTextID();
                    e.Handled = true;
                    return;
                }
            }
        }

        /// <summary>
        /// Double click on the item or name column opens its picker (editable documents only).
        /// </summary>
        private void dgvRows_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvRows.CurrentRow == null || 
                //dgvRows.CurrentRow.IsNewRow ||
                dgvRows.CurrentCell == null) return;
            if (!CanEditCurrentDoc()) return;
            int colnr = dgvRows.CurrentCell.ColumnIndex;

            if (colnr == dgcRowsIdItem.Index)
            {
                GetRowItemID();
                return;
            }
            if (colnr == dgcRowsItemName.Index)
            {
                GetRowItemTextID();
                return;
            }
            if (colnr == dgcRowsIdPVNRate.Index)
            {
                GetRowPVNRateID();
                return;
            }
        }

        /// <summary>
        /// Refreshes the save button while editing.
        /// </summary>
        private void dgvRows_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }


        /// <summary>
        /// Refreshes enabled states and the save button when the document list changes.
        /// </summary>
        private void bsDocs_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckEnableRows();
            CheckEnableDocsCheckBoxes();
            CheckSave();
        }

        /// <summary>
        /// Refreshes enabled states when another document is selected.
        /// </summary>
        private void bsDocs_CurrentChanged(object sender, EventArgs e)
        {
            CheckEnableRows();
            CheckEnableDocsCheckBoxes();
        }

        /// <summary>
        /// Refreshes the save button when rows change.
        /// </summary>
        private void bsRows_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (e.ListChangedType == ListChangedType.Reset) return;
            CheckSave();
        }

        /// <summary>
        /// Gives a new row a provisional IDSEQ after the largest loaded one, to keep the order of entry. Posting renumbers
        /// the rows from the sequence generator.
        /// </summary>
        private void dgvRows_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var sq = table_rows.Any() ? table_rows.Max(x => x.IDSEQ) + 1 : 1;
            e.Row.Cells[dgcRowsIdSeq.Index].Value = sq;
        }

        /// <summary>
        /// Pick button inside a grid editor (new editor type): store or item picker.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsStoreIn || control.DataSource == bsStoreOut)
            {
                GetDocStoreId();
                return;
            }
            if (control.DataSource == bsItems)
            {
                GetRowItemID();
                return;
            }
            if (control.DataSource == bsPVNRate)
            {
                GetRowPVNRateID();
                return;
            }
        }

        /// <summary>
        /// Pick button inside a grid editor (old editor type): store or item picker.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents.OnButtonClicked(MyDgvTextboxEditingControl control)
        {
            if (control.DataSource == bsStoreIn || control.DataSource == bsStoreOut)
            {
                GetDocStoreId();
                return;
            }
            if (control.DataSource == bsItems)
            {
                GetRowItemID();
                return;
            }
        }
        
        /// <summary>
        /// Row cells can be edited only on an editable document.
        /// </summary>
        private void dgvRows_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            var dr_row = (bsRows[e.RowIndex] as DataRowView).Row as KlonsMDataSet.M_ROWSRow;
            if (dr_row == null) return;
            var dr_doc = GetCurrentDocRow();
            if (!CanEditDoc(dr_doc))
                e.Cancel = true;
        }

        /// <summary>
        /// Shows the document state as text.
        /// </summary>
        private void sgrDocA_ConvertingValueToDisplayString(object sender, DevAge.ComponentModel.ConvertingObjectEventArgs e)
        {
            if (sender == grDocState)
            {
                var state = (EDocState)e.Value;
                var val = SomeDataDefs.GetDocStateText(state);
                e.Value = val;
                e.ConvertingStatus = DevAge.ComponentModel.ConvertingStatus.Completed;
            }
        }

        /// <summary>
        /// Toolbar: search backwards.
        /// </summary>
        private void tsbFindPrev_Click(object sender, EventArgs e)
        {
            SearchRowText(false, false);
            dgvRows.Focus();
        }

        /// <summary>
        /// Toolbar: search forwards.
        /// </summary>
        private void tsbFindNext_Click(object sender, EventArgs e)
        {
            SearchRowText(false, true);
            dgvRows.Focus();
        }

        /// <summary>
        /// Enter searches from the first row; Esc returns to the grid.
        /// </summary>
        private void tsbFind_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                SearchRowText();
                dgvRows.Focus();
                e.Handled = true;
                return;
            }
            if (e.KeyChar == (char)Keys.Escape)
            {
                dgvRows.Focus();
                e.Handled = true;
                return;
            }
        }

        /// <summary>
        /// Clears the search box on entry.
        /// </summary>
        private void tsbFind_Enter(object sender, EventArgs e)
        {
            tsbFind.Text = "";
        }

        /// <summary>
        /// "Iegrāmatot" (post to stock): save, recompute the total, then DataTasks.ProcessDoc. The menu then continues with
        /// DoAccounting(true).
        /// </summary>
        public bool DoIegrāmatot()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments jau ir iegrāmatots.");
                return false;
            }
            if (!UpdateDocSums(dr_doc)) return false;
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            var err = DataTasks.ProcessDoc(dr_doc);
            CheckSave();
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Removes the finance document of a warehouse document (same as DataTasks.DoDeleteFinDocByDocM). Not used here.
        /// </summary>
        public void DoDeleteFinDocA(int iddocm)
        {
            DataTasks.DetachFinDocByIdDocM(iddocm);
            MyData.KlonsMQueriesTableAdapter.SP_M_DEL_FINDOC(iddocm);
        }

        /// <summary>
        /// "Open for correction". Stock types go through DataTasks.OpenDoc (removes links, reverses amounts, deletes the
        /// finance document). Types without stock are set to "reopened", their finance document is deleted and the state is
        /// saved at once.
        /// </summary>
        public void DoAtvērt()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments jau ir atvērts.");
                return;
            }
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return;
            }
            if (SomeDataDefs.SkipIegrāmatotOp(dr_doc.XDocType))
            {
                dr_doc.BeginEdit();
                dr_doc.XState = EDocState.Atvērts;
                dr_doc.EndEdit();
                DataTasks.DoDeleteFinDocByDocM(dr_doc.ID);
                if (!SaveData())
                    MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
            }
            else
            {
                var err = DataTasks.OpenDoc(dr_doc);
                CheckSave();
                if (err.HasErrors)
                {
                    FormM_ErrorList.ShowErrorList(this, err);
                    return;
                }
            }
        }

        /// <summary>
        /// "Post with full recalculation" (DataTasks.RecalcDoc to "posted").
        /// </summary>
        public bool DoIegrānatotVeicotPilnuAprēķinu()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts.");
                return false;
            }
            if (!UpdateDocSums(dr_doc)) return false;
            DataTasks.UpdateIdSeq(dr_doc);
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            var err = DataTasks.RecalcDoc(dr_doc, EDocState.Iegrāmatots);
            CheckSave();
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// "Open with full recalculation" (DataTasks.RecalcDoc to "reopened").
        /// </summary>
        public bool DoAtvērtVeicotPilnuAprēķinu()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments jau ir atvērts.");
                return false;
            }
            if (!UpdateDocSums(dr_doc)) return false;
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            var err = DataTasks.RecalcDoc(dr_doc, EDocState.Atvērts);
            CheckSave();
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Creates a credit note for the posted sale or purchase (DataTasks.MakeCreditDoc) and moves to it.
        /// </summary>
        public bool DoIzveidotKredītrēķinu()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (!UpdateDocSums(dr_doc)) return false;
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            var err = DataTasks.MakeCreditDoc(dr_doc, out var new_dr_doc);
            CheckSave();
            if (err != "OK")
            {
                MyMainForm.ShowWarning(err);
                return false;
            }
            SelectDoc(new_dr_doc.ID);
            return true;
        }

        /// <summary>
        /// Return documents: fills prices from the server dry run (DataTasks.CheckDocForAtgriezts*, setprice = true): the
        /// cost of the supplier's lots for a return to a supplier, the original sale price and the negated total for a
        /// customer return. Not saved.
        /// </summary>
        public bool DoPrečuAtgriešanaCenasAprēķins()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (!UpdateDocSums(dr_doc)) return false;
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšnai.");
                return false;
            }
            ErrorList err;
            if (dr_doc.XDocType == EDocType.Atgriezts_piegādātājam)
            {
                err = DataTasks.CheckDocForAtgrieztsPiegadatajam(dr_doc, true);
            }
            else if (dr_doc.XDocType == EDocType.Atgriezts_no_pircēja)
            {
                err = DataTasks.CheckDocForAtgrieztsNoPircēja(dr_doc, true);
            }
            else
            {
                MyMainForm.ShowWarning("Dokumenta vaidam jābūt Atgriezts piegādātājam vai Atgriezts no pircēja.");
                return false;
            }
            CheckSave();
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Return documents: fills prices as above, then creates one credit note per original document
        /// (DataTasks.MakeCreditDocsFromAtgriezts*).
        /// </summary>
        public bool DoPrečuAtgriešanaIzveidotKredītrēķinus()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (!UpdateDocSums(dr_doc)) return false;
            if (!SaveData())
            {
                MyMainForm.ShowError("Neizdevās saglabāt izmaiņas.");
                return false;
            }
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšnai.");
                return false;
            }
            ErrorList err;
            if (dr_doc.XDocType == EDocType.Atgriezts_piegādātājam)
            {
                err = DataTasks.CheckDocForAtgrieztsPiegadatajam(dr_doc, true);
                if (!err.HasErrors)
                    err = DataTasks.MakeCreditDocsFromAtgrieztsPiegadatajam(dr_doc);
            }
            else if (dr_doc.XDocType == EDocType.Atgriezts_no_pircēja)
            {
                err = DataTasks.CheckDocForAtgrieztsNoPircēja(dr_doc, true);
                if (!err.HasErrors)
                    err = DataTasks.MakeCreditDocsFromAtgrieztsNoPirceja(dr_doc);
            }
            else
            {
                MyMainForm.ShowWarning("Dokumenta vaidam jābūt Atgriezts piegādātājam vai Atgriezts no pircēja.");
                return false;
            }
            CheckSave();
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// The document is posted (to stock or already to finance). Not used in this form.
        /// </summary>
        public bool CanDoAccounting()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return false;
            if (dr_doc.XState != EDocState.Iegrāmatots &&
                dr_doc.XState != EDocState.Iekontēts)
            {
                MyMainForm.ShowWarning("Dokuments nav iegrāmatots.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Finance posting (FormM_DocFin). Types without automatic postings (monthly summary, SomeDataDefs.AutoMakeFinOps)
        /// are only marked "no automatic posting" (ACCTP1 = 0) right after posting to stock, or get a warning from the menu.
        /// Types without stock are set to "posted" first (the stock step is implicit for them).
        /// </summary>
        public void DoAccounting(bool after_iegramatots)
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (!SomeDataDefs.AutoMakeFinOps(dr_doc.XDocType))
            {
                if (after_iegramatots)
                {
                    dr_doc.BeginEdit();
                    dr_doc.XState = EDocState.Iegrāmatots;
                    dr_doc.XDoAutoFinOps = false;
                    dr_doc.EndEdit();
                    SaveData();
                }
                else
                {
                    MyMainForm.ShowWarning("Šis dokuments veids netiek kontēts.\n" +
                        "Kontēts tiek mēneša kopsavilkums.");
                }
                return;
            }
            if (SomeDataDefs.SkipIegrāmatotOp(dr_doc.XDocType))
            {
                dr_doc.BeginEdit();
                dr_doc.XState = EDocState.Iegrāmatots;
                dr_doc.EndEdit();
                SaveData();
            }
            FormM_DocFin.ShowDialog(dr_doc.ID);
            CheckSave();
        }

        /// <summary>
        /// Copies the document as a new draft (DataTasks.CopyDoc, the simple copy).
        /// </summary>
        public void DoCopyDoc()
        {
            var dr = GetCurrentDocRow();
            if (dr == null) return;
            if (!SaveData()) return;
            if (!MyMainForm.AskSomething("Vai kopēt dokumentu?", this)) return;
            DataTasks.CopyDoc(dr, out var dr_new);
            FindDoc(dr_new.ID);
        }

        /// <summary>
        /// Deletes an editable document (after confirmation), saves and closes the form.
        /// </summary>
        public void DoDeleteDoc()
        {
            var dr = GetCurrentDocRow();
            if (dr == null) return;
            if (!dr.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšanai.");
                return;
            }
            if (!AskCanDelete()) return;
            bsDocs.RemoveCurrent();
            if (!SaveData()) return;
            Close();
        }

        /// <summary>
        /// Prints the waybill/invoice (FormM_Invoice).
        /// </summary>
        public void DoPrint()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            MyMainForm.ShowFormDialog(typeof(FormM_Invoice), dr_doc.ID, 0);
        }

        /// <summary>
        /// Shows the cost postings of a sale-side document (FormM_DocCosts).
        /// </summary>
        public void DoCostRep()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            FormM_DocCosts.ShowRep(dr_doc);
        }

        /// <summary>
        /// We are a VAT payer when the company has a VAT registration number (Params.CompRegNrPVN).
        /// </summary>
        public bool AreWeVATPayer => !MyData.Params.CompRegNrPVN.IsNOE();

        /// <summary>
        /// For a company that is not a VAT payer (owner: prices are entered as on the supplier's invoice and this tool adds
        /// the VAT to them, so the VAT becomes part of the cost). FormM_DocSplitPVN adds the VAT of the ordinary-rate rows to
        /// their list prices and books the rounding difference on a service item.
        /// </summary>
        public void DoSplitPVN()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšnai.");
                return;
            }
            if (dr_doc.XWeVATPayer)
            {
                MyMainForm.ShowWarning("Dokumenta ir atzīme, ka esam PVN maksātājs.\n" +
                    "Cenas pārrēķins pieskaitot PVN nav jāveic.");
                return;
            }
            if(dr_doc.XDocType != EDocType.Iepirkums)
            {
                MyMainForm.ShowWarning("Cenas pārrēķins pieskaitot PVN būtu jāveic tikai iepirkuma reķīniem.");
                return;
            }
            FormM_DocSplitPVN.ShowRep(dr_doc);
        }

        /// <summary>
        /// Applies the customer's price list and discount list to a sale (FormM_DocPricesAndDiscounts). Sales only.
        /// </summary>
        public void DoPricesAndDiscounts()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšnai.");
                return;
            }
            if (dr_doc.XDocType != EDocType.Realizācija)
            {
                MyMainForm.ShowWarning("Cenas un atlaides tiek piemērotas tikai realizācijas dokumentiem.");
                return;
            }
            FormM_DocPricesAndDiscounts.ApplyPricesAndDiscounts(dr_doc);
        }

        /// <summary>
        /// Adds rows pasted from a table (FormM_ImportPrices: item code, quantity, optionally price). Each row is added first
        /// and then filled, so the row rules give the item's defaults (units, VAT rate, accounts, default price); a pasted
        /// price goes into the list price PRICE0 (discount 0), from which the rules compute PRICE and TPRICE.
        /// </summary>
        public void DoImportRows()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            if (!dr_doc.IsOpenForChanges)
            {
                MyMainForm.ShowWarning("Dokuments nav atvērts rediģēšnai.");
                return;
            }

            var fm = new FormM_ImportPrices(FormM_ImportPrices.EImportMode.DocRows);
            var rt = fm.ShowDialog();
            if (rt != DialogResult.OK || fm.Result.Count == 0) return;

            var table_rows = MyData.DataSetKlonsM.M_ROWS;

            foreach (var row_data in fm.Result)
            {
                int iditem = row_data.IdItem.Value;
                var dr_new = table_rows.NewM_ROWSRow();
                dr_new.IDDOC = dr_doc.ID;
                dr_new.M_DOCSRow = dr_doc;
                table_rows.AddM_ROWSRow(dr_new);
                // the row rules (M_ROWS_ColumnChanged) run only for rows in the table
                dr_new.IDITEM = iditem;
                dr_new.AMOUNT = row_data.Amount;
                if (row_data.HasPrice)
                {
                    dr_new.DISCOUNT = 0f;
                    dr_new.PRICE0 = RoundPrice(row_data.Price);
                }
            }
            DataTasks.UpdateIdSeq(dr_doc);
            CheckSave();
            MyMainForm.ShowInfo("Datu imports pabeigts.", "", this);
        }

        /// <summary>
        /// Saves the document as a UBL e-invoice XML file (credit note XML for credit notes to customers and simple credit
        /// notes), after the header check. File name: date, number and partner name.
        /// </summary>
        public void DoMakeEInvoice()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (dr_doc.GetM_ROWSRows().Length == 0)
            {
                MyMainForm.ShowWarning("Dokumentam nav izveidoti ieraksti.");
                return;
            }
            var err = DataTasks.CheckDocHeader(dr_doc);
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return;
            }

            FileDialog fd = new SaveFileDialog();
            //var folder = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            //fd.InitialDirectory = folder;
            fd.ClientGuid = new Guid("3CBD031E-3244-407D-AC95-DA0BEE172B34");
            fd.DefaultExt = "xml";
            fd.Filter = "XML faili (*.xml)|*.xml";
            var dr_partner = EInvoiceTools.GetPartnerType(dr_doc);
            fd.FileName = $"{dr_doc.DT:yyyy.MM.dd}, Nr. {(dr_doc.SR.Nz() + " ").Trim()}{dr_doc.NR}, {dr_partner.NAME}";
            if (fd.ShowDialog(KlonsData.St.MyMainForm) != DialogResult.OK) return;
            var xml_text = "";
            if (dr_doc.XDocType == EDocType.Kredītrēķins_pircējam ||
                dr_doc.XDocType == EDocType.Kredītrēķins_vienkāršs)
            {
                var ecreditnotedoc = EInvoiceTools.ToECreditNote(dr_doc, true);
                xml_text = EInvoiceTools.GetXML(ecreditnotedoc);
            }
            else
            {
                var einvoicedoc = EInvoiceTools.ToEInvoice(dr_doc, true);
                xml_text = EInvoiceTools.GetXML(einvoicedoc);
            }
            try
            {
                File.WriteAllText(fd.FileName, xml_text);
                MyMainForm.ShowInfo("e-Rēķins veiksmīgi saglabāts.");
            }
            catch (Exception e)
            {
                MyException e1 = new MyException("Neizdevās saglabāt atskaiti.", e);
                Form_Error.ShowException(KlonsData.St.MyMainForm, e1);
            }
        }

        /// <summary>
        /// Header cells can be edited only on an editable document. The original document's number, series and date are
        /// typed in only on service and invoice-only types and on a sale (SomeDataDefs.AlloeCreditDocDataEdit); on the other stock
        /// types they come from the referenced document. On a sale or sales invoice they reference the advance invoice (or the
        /// corrected invoice). The advance paid (PREPAID) is entered only on types that can be a final invoice (AllowPrepaid).
        /// </summary>
        private void sgrDocA_EditStarting(object sender, CancelEventArgs e)
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null || !CanEditDoc(dr_doc))
            {
                e.Cancel = true;
                return;
            }
            if (sgrDocA.Selection.ActivePosition == Position.Empty) return;
            var activecell = sgrDocA.GetCell(sgrDocA.Selection.ActivePosition);
            if (activecell == null) return;
            if (activecell == grDocCdNr.DataCell || activecell == grDocCdSr.DataCell ||
                activecell == grDocCdDT.DataCell)
            {
                if (!SomeDataDefs.AlloeCreditDocDataEdit(dr_doc.XDocType))
                {
                    e.Cancel = true;
                    return;
                }
            }
            if (activecell == grDocPrepaid.DataCell && !SomeDataDefs.AllowPrepaid(dr_doc.XDocType))
            {
                e.Cancel = true;
                return;
            }
        }

        /// <summary>
        /// Menu: copy document.
        /// </summary>
        private void kopētDokumentuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoCopyDoc();
        }
        /// <summary>
        /// Menu: delete document.
        /// </summary>
        private void dzēstDokumentuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoDeleteDoc();
        }
        /// <summary>
        /// Menu: post to stock, then straight on to the finance posting.
        /// </summary>
        private void iegrāmatotToolStripMenuItem_Click(object sender, EventArgs e)
        {
            bool rt = DoIegrāmatot();
            if (!rt) return;
            DoAccounting(true);
        }
        /// <summary>
        /// Menu: open for correction.
        /// </summary>
        private void atvērtToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoAtvērt();
        }
        /// <summary>
        /// Menu: open with full recalculation.
        /// </summary>
        private void atvērtRediģēšanaiVeicotPilnuPārrēķinuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoAtvērtVeicotPilnuAprēķinu();
        }
        /// <summary>
        /// Menu: post with full recalculation, then the finance posting.
        /// </summary>
        private void iegrāmatotVeicotPilnuPārrēķinuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            bool rt = DoIegrānatotVeicotPilnuAprēķinu();
            if (!rt) return;
            DoAccounting(true);
        }
        /// <summary>
        /// Menu: create credit note.
        /// </summary>
        private void izveidotKredītrēķinuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIzveidotKredītrēķinu();
        }
        /// <summary>
        /// Menu: return prices.
        /// </summary>
        private void prečuAtgriešanaCenasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoPrečuAtgriešanaCenasAprēķins();
        }
        /// <summary>
        /// Menu: credit notes from a return.
        /// </summary>
        private void prečuAtgriešanaIzveidotKredītrēķinusToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoPrečuAtgriešanaIzveidotKredītrēķinus();
        }
        /// <summary>
        /// Menu: finance posting.
        /// </summary>
        private void kontējumsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoAccounting(false);
        }
        /// <summary>
        /// Menu: cost summary.
        /// </summary>
        private void miIzmaksuKopsavilkums_Click(object sender, EventArgs e)
        {
            DoCostRep();
        }
        /// <summary>
        /// Menu: print waybill.
        /// </summary>
        private void pavadzīmeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoPrint();
        }
        /// <summary>
        /// Menu: split VAT out of purchase prices.
        /// </summary>
        private void miSplitPVN_Click(object sender, EventArgs e)
        {
            DoSplitPVN();
        }

        /// <summary>
        /// Menu: apply price and discount lists.
        /// </summary>
        private void miPricesAndDiscounts_Click(object sender, EventArgs e)
        {
            DoPricesAndDiscounts();
        }

        /// <summary>
        /// Menu: import rows.
        /// </summary>
        private void miImportRows_Click(object sender, EventArgs e)
        {
            DoImportRows();
        }

        /// <summary>
        /// Menu: e-invoice file.
        /// </summary>
        private void TsiMakeEInvoice_Click(object sender, System.EventArgs e)
        {
            DoMakeEInvoice();
        }

    }
}
