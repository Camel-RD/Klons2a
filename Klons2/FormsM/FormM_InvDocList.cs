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
    /// List of stock counts (M_INV_DOCS) with a filter (dates, state, store), colour-marked by state; opens, creates
    /// and deletes counts. The counting itself is in FormM_InvDoc. The date filter shares its parameters with the warehouse
    /// document list (Params.MFILTERDOCSDT1/2). Edits in the list are saved at once.
    /// </summary>
    public partial class FormM_InvDocList : MyFormBaseF, IMyDgvTextboxEditingControlEvents2
    {
        /// <summary>
        /// Sets up the state filter combo (SomeDataDefs.InventoryDocStates) and the state colour mark.
        /// </summary>
        public FormM_InvDocList()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            dgvFilter.AutoGenerateColumns = false;

            dgcDocsState.ColorMarkNeeded += DgcDocsState_ColorMarkNeeded;

            dgcFilterState.DataSource = SomeDataDefs.InventoryDocStates;
            dgcFilterState.ValueMember = "Key";
            dgcFilterState.DisplayMember = "Val";
            dgcFilterState.ColumnNames = new[] { "Key", "Val" };
            dgcFilterState.ColumnWidths = "0;150";
        }

        /// <summary>
        /// Restores the filter and loads the counts if a filter is set.
        /// </summary>
        private void FormM_InvDocList_Load(object sender, EventArgs e)
        {
            LoadParams();
            LoadDataOnOpen();
        }

        /// <summary>
        /// Sizes the filter panel to one grid row.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            panel1.Height = dgvFilter.ColumnHeadersHeight + dgvFilter.RowTemplate.Height + 6;
        }

        /// <summary>
        /// Restores the filter dates (shared with the document list).
        /// </summary>
        private void LoadParams()
        {
            docFilterData1.Dt1 = MyData.Params.MFILTERDOCSDT1;
            docFilterData1.Dt2 = MyData.Params.MFILTERDOCSDT2;
        }

        /// <summary>
        /// Stores the filter dates on close.
        /// </summary>
        public override void SaveParams()
        {
            MyData.Params.MFILTERDOCSDT1 = docFilterData1.Dt1;
            MyData.Params.MFILTERDOCSDT2 = docFilterData1.Dt2;
        }

        /// <summary>
        /// Saves, then loads the counts matching the filter (DataMLoader.LoadInvDocsByFilter).
        /// </summary>
        public void LoadData()
        {
            if (!dgvFilter.EndEdit()) return;
            if (!SaveData()) return;
            DataMLoader.LoadInvDocsByFilter(
                docFilterData1.Dt1,
                docFilterData1.Dt2,
                docFilterData1.DocState,
                docFilterData1.IdStoreIn);
        }

        /// <summary>
        /// Loads on opening only when a filter is set and nothing is loaded or changed yet.
        /// </summary>
        public void LoadDataOnOpen()
        {
            if (!HasParamsSet()) return;
            if (MyData.DataSetKlonsM.M_INV_DOCS.Rows.Count > 0) return;
            if (MyData.DataSetKlonsM.M_INV_DOCS.HasChanges()) return;
            if (MyData.DataSetKlonsM.M_INV_ROWS.HasChanges()) return;
            LoadData();
        }

        /// <summary>
        /// Any filter field is set.
        /// </summary>
        public bool HasParamsSet()
        {
            return docFilterData1.Dt1 != null || docFilterData1.Dt2 != null ||
                docFilterData1.DocState != null || docFilterData1.IdStoreIn != null;
        }

        /// <summary>
        /// State colour: draft colour 1, compared/approved colour 2, posted colour 3.
        /// </summary>
        private void DgcDocsState_ColorMarkNeeded(object sender, DataGridViewColorMarkColumnEventArgs e)
        {
            e.MarkColor = myConfigA1.DocStatusColor1;
            if (e.RowNr == dgvDocs.NewRowIndex) return;
            var dr_doc = (bsDocs[e.RowNr] as DataRowView)?.Row as KlonsMDataSet.M_INV_DOCSRow;
            if (dr_doc == null) return;
            if (dr_doc.XState == EInventoryDocState.Iegrāmatots)
                e.MarkColor = myConfigA1.DocStatusColor3;
            else if (dr_doc.XState == EInventoryDocState.Apstiprināts ||
                dr_doc.XState == EInventoryDocState.Salīdzināts)
                e.MarkColor = myConfigA1.DocStatusColor2;
        }

        /// <summary>
        /// The current count, or null (also on the new-row line).
        /// </summary>
        private KlonsMDataSet.M_INV_DOCSRow GetCurrentDocRow()
        {
            if (bsDocs.Count == 0 || bsDocs.Current == null ||
                dgvDocs.CurrentRow.Index == dgvDocs.NewRowIndex) return null;
            var dr_doc = bsDocs.CurrentDataRow as KlonsMDataSet.M_INV_DOCSRow;
            return dr_doc;
        }

        /// <summary>
        /// The current count after saving. Not used in this form.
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
        /// Ends grid edits, replaces temporary IDs and saves.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvDocs.EndEditX()) return false;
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
        /// Unsaved changes in the adapter manager.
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
        /// Store picker (FormM_Stores).
        /// </summary>
        public int? GetStoreId(string code, EStoreType storefilter = EStoreType.Nenoteikts)
        {
            return FormM_Stores.GetStoreId(code, storefilter);
        }

        /// <summary>
        /// Store code picker. Not used.
        /// </summary>
        public string GetStoreCode(string code)
        {
            return FormM_Stores.GetStoreCode(code);
        }

        /// <summary>
        /// Store picker for the filter's store cell.
        /// </summary>
        public void GetDocStoreId()
        {
            var dv = this.ActiveControl.Text;
            var rt = GetStoreId(dv);
            if (rt == null) return;
            SetCurrentDocEditorValue(rt.Value);
        }

        /// <summary>
        /// Puts a picked ID into the active editor.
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
        /// Moves to a count by ID.
        /// </summary>
        public bool SelectDoc(int id)
        {
            for (int i = 0; i < bsDocs.Count; i++)
            {
                var dr = (bsDocs[i] as DataRowView).Row as KlonsMDataSet.M_INV_DOCSRow;
                if (dr == null) continue;
                if (dr.ID != id) continue;
                bsDocs.Position = i;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Finds the next/previous count whose date, number or store code (by the current column) contains text.
        /// </summary>
        private int SearchDocText(string text, int colindex,
            int startindex = 0, bool forward = true)
        {
            string propname = dgvDocs.Columns[colindex].DataPropertyName;
            if (bsDocs.Count == 0) return -1;
            if (startindex < 0 || startindex >= bsDocs.Count) return -1;
            if (string.IsNullOrEmpty(text)) return -1;
            var rv = bsDocs[startindex] as DataRowView;
            if (rv == null) return -1;
            int colnr = rv.Row.Table.Columns.IndexOf(propname);
            if (colnr == -1) return -1;
            int di = forward ? 1 : -1;
            string val;
            text = text.ToLower();
            for (int i = startindex; i >= 0 && i < bsDocs.Count; i += di)
            {
                var dr = (bsDocs[i] as DataRowView).Row as KlonsMDataSet.M_INV_DOCSRow;
                if (dr == null) continue;
                string columnname = dr.Table.Columns[colnr].ColumnName;
                val = null;
                switch (columnname)
                {
                    case "DT":
                        val = dr.DT.ToString("dd.MM.yyyy");
                        break;
                    case "NR":
                        val = dr.NR;
                        break;
                    case "IDSTORE":
                        val = MyData.DataSetKlonsM.M_STORES.FindByID(dr.IDSTORE)?.CODE;
                        break;
                }
                if (val == null) continue;
                if (val.ToLower().Contains(text))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>
        /// Toolbar search in the list.
        /// </summary>
        private void SearchDocText(bool fromfirst = true, bool forward = true)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!dgvDocs.EndEditX()) return;

            int startindex = dgvDocs.CurrentRow.Index;
            startindex = fromfirst ? 0 : (forward ? startindex + 1 : startindex - 1);
            string text = tsbFind.Text;
            if (text == "") return;
            int newindex = SearchDocText(text, dgvDocs.CurrentCell.ColumnIndex, startindex, forward);
            if (newindex == -1)
            {
                MyMainForm.ShowInfo("Tekts [" + text + "] netika atrasts.");
                return;
            }
            dgvDocs.CurrentCell = dgvDocs[dgvDocs.CurrentCell.ColumnIndex, newindex];
        }

        /// <summary>
        /// Shows the state as text and the multi-line persons field on one line.
        /// </summary>
        private void dgvDocs_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;

            if (e.ColumnIndex == dgcDocsState.Index)
            {
                var xstate = (EInventoryDocState)((int)e.Value);
                e.Value = SomeDataDefs.GetInventoryDocStateText(xstate);
                e.FormattingApplied = true;
            }

            if (e.ColumnIndex == dgcDocsPersons.Index)
            {
                var s = (string)e.Value;
                s = s.Replace("\r\n", ", ");
                s = s.Replace("\n", ", ");
                e.Value = s;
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
        /// Confirms deleting a count with the Del key (any state).
        /// </summary>
        private void dgvDocs_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>
        /// Confirms the navigator's delete.
        /// </summary>
        private void bNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            e.Cancel = !AskCanDelete();
        }

        /// <summary>
        /// Saves every change made in the list at once.
        /// </summary>
        private void dgvDocs_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            SaveData();
        }

        /// <summary>
        /// Refreshes the save button.
        /// </summary>
        private void bsDocs_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Enter searches from the first row; Esc returns to the grid.
        /// </summary>
        private void tsbFind_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                SearchDocText();
                dgvDocs.Focus();
                e.Handled = true;
                return;
            }
            if (e.KeyChar == (char)Keys.Escape)
            {
                dgvDocs.Focus();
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
        /// Toolbar: search backwards.
        /// </summary>
        private void tsbFindPrev_Click(object sender, EventArgs e)
        {
            SearchDocText(false, false);
            dgvDocs.Focus();
        }

        /// <summary>
        /// Toolbar: search forwards.
        /// </summary>
        private void tsbFindNext_Click(object sender, EventArgs e)
        {
            SearchDocText(false, true);
            dgvDocs.Focus();
        }

        /// <summary>
        /// Shows the filter's state as text.
        /// </summary>
        private void dgvFilter_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;

            if (e.ColumnIndex == dgcFilterState.Index)
            {
                var xstate = (EInventoryDocState)((int)e.Value);
                e.Value = SomeDataDefs.GetInventoryDocStateText(xstate);
                e.FormattingApplied = true;
            }
        }

        /// <summary>
        /// Parses typed filter dates (short forms allowed, Utils.DGVParseDateCell).
        /// </summary>
        private void dgvFilter_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex == dgcFilterDt1.Index ||
                e.ColumnIndex == dgcFilterDt2.Index)
            {
                Utils.DGVParseDateCell(e);
                return;
            }
        }

        /// <summary>
        /// Pick button in the filter's store cell.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsStore)
            {
                GetDocStoreId();
                return;
            }
        }


        /// <summary>
        /// Adds a draft count dated today and opens it in FormM_InvDoc (saved there).
        /// </summary>
        public void DoNewDoc()
        {
            var table_docs = MyData.DataSetKlonsM.M_INV_DOCS;
            var dr = table_docs.NewM_INV_DOCSRow();
            dr.DT = DateTime.Today;
            dr.XState = EInventoryDocState.Melnraksts;
            table_docs.Rows.Add(dr);
            var form = MyMainForm.ShowFormMDialog<FormM_InvDoc>((Action<int>)null);
            bool rt = form.FindDoc(dr.ID);
            if (!rt)
            {
                form.Close();
                MyMainForm.ShowError("Neizdevās atvērt dokumentu.");
                return;
            }
        }

        /// <summary>
        /// Saves, loads the count's rows and opens it in FormM_InvDoc.
        /// </summary>
        public void DoOpenDoc()
        {
            if (!SaveData()) return;
            var dr = GetCurrentDocRow();
            if (dr == null) return;
            DataMLoader.LoadInvRowsByFilter(dr.ID, true);
            FormM_InvDoc.ShowDocMyDialog(dr.ID);
        }

        /// <summary>
        /// Deletes the current count with its rows (loading them first so they are deleted too), after a confirmation.
        /// </summary>
        public void DoDeleteDoc()
        {
            if (!SaveData()) return;
            var dr = GetCurrentDocRow();
            if (dr == null) return;
            if (!AskCanDelete()) return;
            if (dr.GetM_INV_ROWSRows().Length == 0)
            {
                DataMLoader.LoadInvRowsByFilter(dr.ID, true);
            }
            bsDocs.RemoveCurrent();
            SaveData();
        }

        /// <summary>
        /// Double click on the date or number opens the count.
        /// </summary>
        private void dgvDocs_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgcDocsDT.Index ||
               e.ColumnIndex == dgcDocsNr.Index)
            {
                DoOpenDoc();
            }
        }

        /// <summary>
        /// Filter button: load.
        /// </summary>
        private void btFilter_Click(object sender, EventArgs e)
        {
            LoadData();
        }

        /// <summary>
        /// Toolbar: new count.
        /// </summary>
        private void bniAdd_Click(object sender, EventArgs e)
        {
            DoNewDoc();
        }

        /// <summary>
        /// Toolbar: open count.
        /// </summary>
        private void tsbOpenDoc_Click(object sender, EventArgs e)
        {
            DoOpenDoc();
        }

        /// <summary>
        /// Toolbar: delete count.
        /// </summary>
        private void bniDelete_Click(object sender, EventArgs e)
        {
            DoDeleteDoc();
        }
    }
}
