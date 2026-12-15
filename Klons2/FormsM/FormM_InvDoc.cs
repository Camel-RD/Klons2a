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

namespace KlonsM.FormsM
{
    /// <summary>
    /// <para>Stock count (inventarizācija) of one store (M_INV_DOCS, M_INV_ROWS). Flow: draft (enter items and first
    /// counts) → "compared" (DoCompareWithDB fills the recorded stock and the differences; only a recount may be typed)
    /// → "approved" (read-only) → "posted" (write-off and write-on documents made, DoMakeStoreDoc).</para>
    /// <para>Difference sign: AM_DIFF = recorded − counted, so positive is a shortage, negative a surplus. The header
    /// names the "Citi" stores that receive written-off goods and supply written-on goods, and the numbers of the two
    /// documents.</para>
    /// </summary>
    public partial class FormM_InvDoc : MyFormBaseF, 
        IMyDgvTextboxEditingControlEvents2, IMyDgvTextboxEditingControlEvents
    {
        /// <summary>
        /// Builds the header grid.
        /// </summary>
        public FormM_InvDoc()
        {
            InitializeComponent();
            CheckMyFontAndColors();

            MakeGrid();
        }

        /// <summary>
        /// Hooks the M_INV_ROWS column rule and the three store pick buttons (counted store, write-off and write-on counter-stores).
        /// </summary>
        private void FormM_InvDoc_Load(object sender, EventArgs e)
        {
            CheckSave();
            CheckEnableRows();

            MyData.DataSetKlonsM.M_INV_ROWS.ColumnChanged += M_INV_ROWS_ColumnChanged; ;
            grDocStore.ButtonClicked += GrDocStore_ButtonClicked;
            grDocIdStoreNor.ButtonClicked += GrDocStore_ButtonClicked;
            grDocIdStorePier.ButtonClicked += GrDocStore_ButtonClicked;
        }

        /// <summary>
        /// Unhooks what Load hooked.
        /// </summary>
        private void FormM_InvDoc_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsM.M_INV_ROWS.ColumnChanged -= M_INV_ROWS_ColumnChanged; ;
            grDocStore.ButtonClicked -= GrDocStore_ButtonClicked;
            grDocIdStoreNor.ButtonClicked -= GrDocStore_ButtonClicked;
            grDocIdStorePier.ButtonClicked -= GrDocStore_ButtonClicked;
        }

        /// <summary>
        /// Builds the header grid.
        /// </summary>
        private void MakeGrid()
        {
            sgrDoc.MakeGrid2();
            sgrDoc.LinkGrid();
        }

        /// <summary>
        /// Moves to a loaded stock count by ID.
        /// </summary>
        public bool FindDoc(int iddoc)
        {
            if (bsDocs.Count == 0) return false;
            for (int i = 0; i < bsDocs.Count; i++)
            {
                var dr = (bsDocs[i] as DataRowView).Row as KlonsMDataSet.M_INV_DOCSRow;
                if (dr.ID != iddoc) continue;
                bsDocs.Position = i;
                ActiveDocId = iddoc;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Opens the form as a dialog on one stock count (from FormM_InvDocList).
        /// </summary>
        public static bool ShowDocMyDialog(int iddoc)
        {
            var form = KlonsData.St.MyMainForm.ShowFormMDialog<FormM_InvDoc>((Action<int>)null);
            bool rt = form.FindDoc(iddoc);
            if (!rt)
            {
                form.Close();
                KlonsData.St.MyMainForm.ShowError("Neizdevās atvērt dokumentu.");
                return false;
            }
            form.CheckColumnsVisible();
            return true;
        }

        public int? ActiveDocId = null;  // set by FindDoc; not read in this form
        private bool ignoreColumnChangeEvent = false;  // set by DoCompareWithDB while it fills the rows
        private bool InRows_ColumnChanged = false;

        /// <summary>
        /// Entry point for row column changes, with a re-entry guard.
        /// </summary>
        private void M_INV_ROWS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (ignoreColumnChangeEvent) return;
            if (InRows_ColumnChanged) return;
            InRows_ColumnChanged = true;
            try
            {
                M_INV_ROWS_ColumnChangedA(e);
            }
            finally
            {
                InRows_ColumnChanged = false;
            }
        }

        /// <summary>
        /// Row rules: an item fills its units; a change of the recount (AM_COUNTED_2) recomputes
        /// AM_DIFF = AM_CALC − counted, where counted is the recount if given, else the first count. AM_DIFF > 0 means fewer
        /// units counted than recorded (shortage), < 0 means more (surplus). AM_COUNTED_1 can be edited only before the
        /// comparison, so it has no rule.
        /// </summary>
        private void M_INV_ROWS_ColumnChangedA(DataColumnChangeEventArgs e)
        {
            var table = MyData.DataSetKlonsM.M_INV_ROWS;
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            var dr = e.Row as KlonsMDataSet.M_INV_ROWSRow;
            if (e.Column == table.IDITEMColumn)
            {
                int iditem = dr.IDITEM;
                var dr_item = table_items.FindByID(iditem);
                if (dr_item == null) return;
                dr.BeginEdit();
                dr.IDUNITS = dr_item.UNITS;
                dr.EndEdit();
                dgvRows.RefreshCurrent();
            }
            if (e.Column == table.AM_COUNTED_2Column)
            {
                dr.BeginEdit();
                var am_counted = dr.IsAM_COUNTED_2Null() ? dr.AM_COUNTED_1 : dr.AM_COUNTED_2;
                dr.AM_DIFF = dr.AM_CALC - am_counted;
                dr.EndEdit();
                dgvRows.RefreshCurrent();
            }
        }

        /// <summary>
        /// Shows the recount, calculated and difference columns once the count has been compared.
        /// </summary>
        public void CheckColumnsVisible()
        {
            var dr_doc = GetCurrentDocRow();
            if (dr_doc == null) return;
            var b = dr_doc.XState != EInventoryDocState.Melnraksts;
            dgcRowsAmCounted2.Visible = b;
            dgcRowsAmCalc.Visible = b;
            dgcRowsAmDiff.Visible = b;
        }

        /// <summary>
        /// Store picker for a header store cell, starting at the current code.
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
        /// Pick button handler for the three header stores.
        /// </summary>
        private void GrDocStore_ButtonClicked(object sender, EventArgs e)
        {
            var grow = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPickRowTextBox;
            GetDocStoreCellValue(grow);
        }


        /// <summary>
        /// The current stock count, or null.
        /// </summary>
        private KlonsMDataSet.M_INV_DOCSRow GetCurrentDocRow()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return null;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_INV_DOCSRow;
            return dr_doc;
        }

        /// <summary>
        /// The current stock count after saving; null if saving failed or changes remain.
        /// </summary>
        private KlonsMDataSet.M_INV_DOCSRow GetGoodCurrentDocRow()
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
        /// Shows the header and enables the rows only when a stock count is selected.
        /// </summary>
        private void CheckEnableRows()
        {
            SetControlVisible(sgrDoc, bsDocs.Count > 0 && bsDocs.Current != null);
            SetControlEnabled(dgvRows, bsDocs.Count > 0 && bsDocs.Current != null);
        }

        /// <summary>
        /// Ends grid edits, replaces temporary IDs and saves the stock count tables (and documents made from it).
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvRows.EndEditX()) return false;
            if (!this.Validate()) return false;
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
        /// Deletes the current row and saves; only in a draft (rows can't be deleted after the comparison).
        /// </summary>
        public void DeleteCurrent()
        {
            if (!CanEditCurrentDoc()) return;
            var dr_doc = GetCurrentDocRow();
            if (dr_doc.XState != EInventoryDocState.Melnraksts)
            {
                MyMainForm.ShowWarning("Pēc salīdzīnāšanas ierakstus dzēst nevar.", owner: this);
                return;
            }
            bNav.DeleteCurrent();
            SaveData();
        }

        /// <summary>
        /// Editable until approved: draft and compared counts (in a compared count only the recount can be typed).
        /// </summary>
        public bool IsOpenToChanges(KlonsMDataSet.M_INV_DOCSRow dr_doc)
        {
            return dr_doc.XState != EInventoryDocState.Apstiprināts &&
                dr_doc.XState != EInventoryDocState.Iegrāmatots;
        }

        /// <summary>
        /// IsOpenToChanges for a given count.
        /// </summary>
        public bool CanEditDoc(KlonsMDataSet.M_INV_DOCSRow dr_doc)
        {
            if (dr_doc == null) return false;
            return IsOpenToChanges(dr_doc);
        }

        /// <summary>
        /// IsOpenToChanges for the current count.
        /// </summary>
        public bool CanEditCurrentDoc()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return false;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_INV_DOCSRow;
            if (dr_doc == null) return false;
            return IsOpenToChanges(dr_doc);
        }

        /// <summary>
        /// A row may be deleted only in a draft.
        /// </summary>
        public bool CanDeleteCurrentRow()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null) return false;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_INV_DOCSRow;
            if (dr_doc == null) return false;
            if (bsRows.Count == 0 || bsRows.Current == null) return false;
            return dr_doc.XState == EInventoryDocState.Melnraksts;
        }

        /// <summary>
        /// Store picker (FormM_Stores), optionally filtered by type.
        /// </summary>
        public int? GetStoreId(string code, EStoreType storefilter = EStoreType.Nenoteikts)
        {
            return FormM_Stores.GetStoreId(code, storefilter);
        }

        /// <summary>
        /// Store code picker. Not used in this form.
        /// </summary>
        public string GetStoreCode(string code)
        {
            return FormM_Stores.GetStoreCode(code);
        }

        /// <summary>
        /// Item picker (FormM_Items).
        /// </summary>
        public int? GetItemId(string code)
        {
            return FormM_Items.GetItemId(code);
        }

        /// <summary>
        /// Item code picker. Not used in this form.
        /// </summary>
        public string GetItemCode(string code)
        {
            return FormM_Items.GetItemCode(code);
        }

        /// <summary>
        /// A stock count is selected.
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
        /// Puts a picked ID into the active header editor.
        /// </summary>
        private void SetCurrentDocEditorValue(int value)
        {
            if (this.ActiveControl == null) return;
            try
            {
                if (this.ActiveControl is KlonsLIB.Components.MyMcComboBox)
                {
                    var c = this.ActiveControl as KlonsLIB.Components.MyMcComboBox;
                    c.SelectedValue = value;
                }
                else if (this.ActiveControl is KlonsLIB.Components.MyPickRowTextBox2)
                {
                    var c = this.ActiveControl as KlonsLIB.Components.MyPickRowTextBox2;
                    c.SelectedValue = value;
                }
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Puts a picked item into the item cell's editor and ends the edit (raises the item rule).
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
                if (dgvRows.EditingControl is KlonsLIB.Components.MyMcComboBox)
                {
                    var c = dgvRows.EditingControl as KlonsLIB.Components.MyMcComboBox;
                    c.SelectedValue = itemid;
                }
                else if (dgvRows.EditingControl is KlonsLIB.Components.MyPickRowTextBox2)
                {
                    var c = dgvRows.EditingControl as KlonsLIB.Components.MyPickRowTextBox2;
                    c.Text = dr_item.BARCODE;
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
            var dv = this.ActiveControl.Text;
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
        /// Finds the next/previous row whose item name or barcode (by the current column) contains text.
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
                var dr = (bsRows[i] as DataRowView).Row as KlonsMDataSet.M_INV_ROWSRow;
                if (dr == null) continue;
                val = null;
                if (colindex == dgcRowsItemName.Index)
                    val = MyData.DataSetKlonsM.M_ITEMS.FindByID(dr.IDITEM)?.NAME;
                else if (colindex == dgcRowsIdItem.Index)
                    val = MyData.DataSetKlonsM.M_ITEMS.FindByID(dr.IDITEM)?.BARCODE;
                if (val == null) continue;
                if (val.ToLower().Contains(text))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Toolbar search in the rows.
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
        /// Shows item names and unit codes instead of IDs.
        /// </summary>
        private void dgvRows_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;

            if (e.ColumnIndex == dgcRowsItemName.Index)
            {
                int id = (int)e.Value;
                var table_items = MyData.DataSetKlonsM.M_ITEMS;
                var dr = table_items.FindByID(id);
                if (dr == null) return;
                e.Value = dr.NAME;
                e.FormattingApplied = true;
            }
            if (e.ColumnIndex == dgcRowsIdUnits.Index)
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
        /// Toolbar: new row. Blocked only after a comparison made in this session: AllowUserToAddRows is not set from the
        /// state when a compared count is opened later, and Shift+Ins ignores it.
        /// </summary>
        private void bniNew_Click(object sender, EventArgs e)
        {
            if (dgvRows.AllowUserToAddRows)
                dgvRows.MoveToNewRow();
        }

        /// <summary>
        /// Confirms deleting rows with the Del key. Returns without cancelling when the row may not be deleted, but the
        /// grid has AllowUserToDeleteRows = false, so the handler isn't reached.
        /// </summary>
        private void dgvRows_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (!CanDeleteCurrentRow()) return;  // would let the delete through, but row deletion is off on this grid
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>
        /// Confirms the navigator's row delete (reached through DeleteCurrent, which checks first).
        /// </summary>
        private void bNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            if (!CanDeleteCurrentRow()) return;
            e.Cancel = !AskCanDelete();
        }

        /// <summary>
        /// Ctrl+Del deletes the row, Shift+Ins adds one, F4 on the item column opens the item picker.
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
            }
        }

        /// <summary>
        /// Double click on the item column opens the item picker.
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
        /// Refreshes enabled states and the save button.
        /// </summary>
        private void bsDocs_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckEnableRows();
            CheckSave();
        }

        /// <summary>
        /// Refreshes enabled states when another count is selected.
        /// </summary>
        private void bsDocs_CurrentChanged(object sender, EventArgs e)
        {
            CheckEnableRows();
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
        /// Empty.
        /// </summary>
        private void dgvRows_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {

        }

        /// <summary>
        /// Pick button inside a grid editor (new editor type): store or item picker.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsStore)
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
        /// Pick button inside a grid editor (old editor type): store or item picker.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents.OnButtonClicked(MyDgvTextboxEditingControl control)
        {
            if (control.DataSource == bsStore)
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
        /// The recount column is editable only in a compared count.
        /// </summary>
        private bool CanEditAmCounted2(KlonsMDataSet.M_INV_DOCSRow dr_doc)
        {
            return dr_doc.XState == EInventoryDocState.Salīdzināts;
        }

        /// <summary>
        /// Edit rules by state: nothing after approval; before the comparison the item and first count, after it only
        /// the recount.
        /// </summary>
        private void dgvRows_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            var dr_row = (bsRows[e.RowIndex] as DataRowView).Row as KlonsMDataSet.M_INV_ROWSRow;
            if (dr_row == null) return;
            var dr_doc = dr_row.M_INV_DOCSRow;
            if (!CanEditDoc(dr_doc))
                e.Cancel = true;
            if (e.ColumnIndex == dgcRowsAmCounted2.Index && !CanEditAmCounted2(dr_doc))
                e.Cancel = true;
            if (e.ColumnIndex == dgcRowsAmCounted1.Index && CanEditAmCounted2(dr_doc))
                e.Cancel = true;
            if (e.ColumnIndex == dgcRowsIdItem.Index && CanEditAmCounted2(dr_doc))
                e.Cancel = true;
        }

        /// <summary>
        /// Shows the count state as text.
        /// </summary>
        private void sgrDoc_ConvertingValueToDisplayString(object sender, DevAge.ComponentModel.ConvertingObjectEventArgs e)
        {
            if (sender == grDocState)
            {
                var state = (EInventoryDocState)e.Value;
                var val = SomeDataDefs.GetInventoryDocStateText(state);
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
        /// Header cells are editable until the count is approved.
        /// </summary>
        private void sgrDoc_EditStarting(object sender, CancelEventArgs e)
        {
            if (!CanEditCurrentDoc())
            {
                e.Cancel = true;
            }
        }

        /// <summary>
        /// Each item may be counted in one row only.
        /// </summary>
        public ErrorList CheckOneEntryPerItem(KlonsMDataSet.M_INV_DOCSRow dr_doc)
        {
            var ret = new ErrorList();
            var drs_rows = dr_doc.GetM_INV_ROWSRows();
            var bad_ids = drs_rows
                .GroupBy(x => x.IDITEM)
                .Where(x => x.Count() > 1)
                .Select(x => x.Key)
                .ToList();
            foreach (var id in bad_ids)
                ret.AddItemError(id, "Artikuls ir ievadīts vairāk kā 1 reizi.");
            return ret;
        }

        /// <summary>
        /// "Compare": fills each row's calculated quantity AM_CALC with the store's stock and AM_DIFF = AM_CALC − first
        /// count; items in stock but not counted get a row with count 0; counted items without stock get AM_CALC 0. Then the
        /// count is "compared" (recount allowed, no new rows). The stock comes from SP_M_REP_ITEMSINSTORE_1: the sum of all
        /// posted incoming minus outgoing rows of the store, at the time of comparing; by design the comparison is made
        /// when counting (owner, ISSUES.md #M-18).
        /// </summary>
        public void DoCompareWithDB()
        {
            var err = new ErrorList();
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (bsRows.Count == 0)
            {
                MyMainForm.ShowWarning("Dokumentā nav ievadīti dati.", owner: this);
                return;
            }
            if(dr_doc.XState != EInventoryDocState.Melnraksts)
            {
                MyMainForm.ShowWarning("Datu salīdzināšana jau ir veikta.", owner: this);
                return;
            }
            err = CheckOneEntryPerItem(dr_doc);
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return;
            }
            var table_rows = MyData.DataSetKlonsM.M_INV_ROWS;
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            var ad = new KlonsF.DataSets.KlonsMRepDataSetTableAdapters.SP_M_REP_ITEMSINSTORE_1TableAdapter();
            var table_rep = ad.GetDataBy_SP_M_REP_ITEMSINSTORE_1(dr_doc.IDSTORE);
            var drs_rows = dr_doc.GetM_INV_ROWSRows();
            var dic_drs_rows = drs_rows.ToDictionary(x => x.IDITEM);
            var dic_drs_rep = table_rep.ToDictionary(x => x.IDITEM);

            table_rep
               .Where(x => table_items.FindByID(x.IDITEM) == null)
               .ForEach(x => err.AddError($"{x.ITEMCODE}", "Artiukuls nav atrasts artikulu sarakstā."));
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return;
            }

            ignoreColumnChangeEvent = true;
            foreach (var dr_rep in table_rep)
            {
                if (dic_drs_rows.TryGetValue(dr_rep.IDITEM, out var dr_row))
                {
                    dr_row.AM_CALC = dr_rep.AMOUNT;
                    dr_row.AM_DIFF = dr_rep.AMOUNT - dr_row.AM_COUNTED_1;
                }
                else
                {
                    var dr_new = table_rows.NewM_INV_ROWSRow();
                    dr_new.IDDOC = dr_doc.ID;
                    dr_new.M_INV_DOCSRow = dr_doc;
                    dr_new.IDITEM = dr_rep.IDITEM;
                    var dr_item = table_items.FindByID(dr_rep.IDITEM);
                    dr_new.IDUNITS = dr_item == null ? 1 : dr_item.UNITS;
                    dr_new.AM_COUNTED_1 = 0M;
                    dr_new.AM_COUNTED_2 = 0M;
                    dr_new.AM_CALC = dr_rep.AMOUNT;
                    dr_new.AM_DIFF = dr_rep.AMOUNT;
                    table_rows.AddM_INV_ROWSRow(dr_new);
                }
            }
            foreach (var dr_row in drs_rows)
            {
                if (!dic_drs_rep.TryGetValue(dr_row.IDITEM, out var dr_rep))
                {
                    dr_row.AM_CALC = 0M;
                    dr_row.AM_DIFF = -dr_row.AM_COUNTED_1;
                }
            }

            ignoreColumnChangeEvent = false;
            dr_doc.XState = EInventoryDocState.Salīdzināts;
            if (!SaveData())
            {
                dr_doc.XState = EInventoryDocState.Melnraksts;
                return;
            }
            dgvRows.AllowUserToAddRows = false;
            CheckColumnsVisible();
            dgvRows.Refresh();
        }

        /// <summary>
        /// "Approve" a compared count; it can then no longer be edited.
        /// </summary>
        public void DoCloseDoc()
        {
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (bsRows.Count == 0)
            {
                MyMainForm.ShowWarning("Dokumentā nav ievadīti dati.", owner: this);
                return;
            }
            if (dr_doc.XState != EInventoryDocState.Salīdzināts)
            {
                MyMainForm.ShowWarning("Datu salīdzināšana nav veikta.", owner: this);
                return;
            }
            if (dr_doc.XState == EInventoryDocState.Apstiprināts ||  // unreachable: the state was checked to be "compared" just above
                dr_doc.XState == EInventoryDocState.Iegrāmatots)
            {
                MyMainForm.ShowWarning("Dokuments jau ir apstiprināts.", owner: this);
                return;
            }
            dr_doc.XState = EInventoryDocState.Apstiprināts;
            SaveData();
            CheckColumnsVisible();
        }

        /// <summary>
        /// Turns an approved count into a draft write-off (Norakstīts, warehouse → write-off store) for the shortages
        /// (AM_DIFF > 0, quantity = difference) and a draft write-on (Pierakstīts, write-on store → warehouse) for the
        /// surpluses (AM_DIFF < 0, quantity = −difference). Rows get the item's units, VAT rate, accounts and its last
        /// purchase price (M_ITEMS.LASTBUYPRICE, kept by posting; the write-on is re-priced when posted,
        /// CheckDocForPierakstīts); the documents are then edited
        /// and posted in "Dokuments" as usual. A count already turned into documents can be turned again after a question.
        /// </summary>
        public void DoMakeStoreDoc()
        {
            ErrorList err;
            var dr_doc = GetGoodCurrentDocRow();
            if (dr_doc == null) return;
            if (bsRows.Count == 0)
            {
                MyMainForm.ShowWarning("Dokumentā nav ievadīti dati.", owner: this);
                return;
            }
            if (dr_doc.XState == EInventoryDocState.Melnraksts)
            {
                MyMainForm.ShowWarning("Datu salīdzināšana nav veikta.", owner: this);
                return;
            }
            if (dr_doc.XState == EInventoryDocState.Salīdzināts)
            {
                MyMainForm.ShowWarning("Dokuments nav apstiprināts.", owner: this);
                return;
            }
            if (dr_doc.XState == EInventoryDocState.Iegrāmatots)
            {
                bool rt = MyMainForm.AskSomething("Dokuments jau ir iegrāmatots.\n"+
                    "Vai veidot norakstīšanas / pierakstīšanas atkārtoti?", owner: this);
                if (!rt) return;
            }
            err = CheckOneEntryPerItem(dr_doc);
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return;
            }
            if (inventoryDocData1._IDSTORE_NOR == 1 || inventoryDocData1._IDSTORE_PIER == 1)
            {
                MyMainForm.ShowWarning("Jānorāda kodi uz kuriem tiks veikta norakstīšana / pierakstīšana. ", owner: this);
                return;
            }

            if (inventoryDocData1._NR_NOR.IsNOE() || inventoryDocData1._NR_PIER.IsNOE())
            {
                MyMainForm.ShowWarning("Jānorāda norakstīšanas / pierakstīšanas dokumentu numuri. ", owner: this);
                return;
            }

            var dr_store_nor = MyData.DataSetKlonsM.M_STORES.FindByID(inventoryDocData1._IDSTORE_NOR);
            var dr_store_pier = MyData.DataSetKlonsM.M_STORES.FindByID(inventoryDocData1._IDSTORE_PIER);

            if (dr_store_nor.XStoreType != EStoreType.Citi || dr_store_pier.XStoreType != EStoreType.Citi)
            {
                MyMainForm.ShowWarning("Norakstīšanas / pierakstīšanas noliktavas veidam jābūt 'Cits'. ", owner: this);
                return;
            }

            var drs_rows = dr_doc.GetM_INV_ROWSRows();
            var drs_rows_nor = drs_rows
                .Where(x => x.AM_DIFF > 0M)  // recorded > counted: missing units
                .ToList();
            var drs_rows_pier = drs_rows
                .Where(x => x.AM_DIFF < 0M)  // counted > recorded: extra units
                .ToList();

            if (drs_rows_nor.Count == 0 && drs_rows_pier.Count == 0)
            {
                MyMainForm.ShowWarning("Nav atšķirību.", owner: this);
                return;
            }

            if (drs_rows_nor.Count > 0)
                MakeStoreDoc(EDocType.Norakstīts, inventoryDocData1._NR_NOR,
                    dr_doc.IDSTORE, inventoryDocData1._IDSTORE_NOR, drs_rows_nor);
            if (drs_rows_pier.Count > 0)
                MakeStoreDoc(EDocType.Pierakstīts, inventoryDocData1._NR_PIER,
                    inventoryDocData1._IDSTORE_PIER, dr_doc.IDSTORE, drs_rows_pier);

            dr_doc.XState = EInventoryDocState.Iegrāmatots;
            SaveData();
            MyMainForm.ShowInfo("Norakstīšanas / pierakstīšanas dokumenti izveidoti.", owner: this);
        }

        /// <summary>
        /// One draft write-off or write-on from count rows: quantity = |AM_DIFF|, with the item's units, VAT rate, income and
        /// expense accounts and last purchase price; VAT type "no VAT" and the stores' stock accounts as on an internal document.
        /// </summary>
        private void MakeStoreDoc(EDocType doctype, string nr, int idstoreout, int idstorein,
            List<KlonsMDataSet.M_INV_ROWSRow> drs_inv)
        {
            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;

            var drnew_doc = table_docs.NewM_DOCSRow();
            drnew_doc.BeginEdit();
            drnew_doc.DT = DateTime.Today;
            drnew_doc.NR = nr;
            drnew_doc.XDocType = doctype;
            drnew_doc.XState = EDocState.Melnraksts;
            drnew_doc.IDSTOREOUT = idstoreout;
            drnew_doc.IDSTOREIN = idstorein;
            drnew_doc.XPVNType = EPVNType.Nav_PVN;
            drnew_doc.IDSEQ = DataTasks.GetNextIdSeq();
            drnew_doc.EndEdit();
            table_docs.AddM_DOCSRow(drnew_doc);
            DataTasks.UpdateDocAcc(drnew_doc);

            foreach (var dr_inv in drs_inv)
            {
                var dr_item = dr_inv.M_ITEMSRow;
                var amount = Math.Abs(dr_inv.AM_DIFF);
                var price = dr_item.LASTBUYPRICE;
                var tprice = Math.Round(amount * price, 2, MidpointRounding.AwayFromZero);
                var drnew_row = table_rows.NewM_ROWSRow();
                drnew_row.BeginEdit();
                drnew_row.IDDOC = drnew_doc.ID;
                drnew_row.M_DOCSRow = drnew_doc;
                drnew_row.IDITEM = dr_item.ID;
                drnew_row.UNITS = dr_inv.IDUNITS;
                drnew_row.IDPVNRATE = dr_item.PVNRATE;
                drnew_row.ACC6 = dr_item.M_ITEMS_CATRow.ACC6;
                drnew_row.ACC7 = dr_item.M_ITEMS_CATRow.ACC7;
                drnew_row.AMOUNT = amount;
                drnew_row.DISCOUNT = 0f;
                drnew_row.PRICE0 = price;
                drnew_row.PRICE = price;
                drnew_row.TPRICE = tprice;
                if (doctype == EDocType.Pierakstīts)
                {
                    drnew_row.BUYPRICE = price;
                    drnew_row.TBUYPRICE = tprice;
                }
                drnew_row.EndEdit();
                table_rows.AddM_ROWSRow(drnew_row);
            }
            DataTasks.UpdateIdSeq(drnew_doc);
        }

        /// <summary>
        /// Shows only rows with a difference, or all rows.
        /// </summary>
        public void DoFilter(bool applyfilter)
        {
            if (!applyfilter)
            {
                bsRows.RemoveFilter();
                return;
            }
            bsRows.Filter = "AM_DIFF <> 0";
        }

        /// <summary>
        /// Menu: compare with stock.
        /// </summary>
        private void miCompareWithDB_Click(object sender, EventArgs e)
        {
            DoCompareWithDB();
        }

        /// <summary>
        /// Menu: approve.
        /// </summary>
        private void miCloseDoc_Click(object sender, EventArgs e)
        {
            DoCloseDoc();
        }

        /// <summary>
        /// Menu: make write-off / write-on documents.
        /// </summary>
        private void miMakeStoreDoc_Click(object sender, EventArgs e)
        {
            DoMakeStoreDoc();
        }

        /// <summary>
        /// Menu: toggle the "differences only" filter.
        /// </summary>
        private void miFilterRows_Click(object sender, EventArgs e)
        {
            bool b = !miFilterRows.Checked;
            miFilterRows.Checked = b;
            DoFilter(b);
        }
    }
}
