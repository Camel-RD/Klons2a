using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using KlonsA.Classes;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsLIB.Components;
using System.Globalization;

namespace KlonsA.Forms
{
    /// <summary>
    /// Pay lists (maksājumu saraksti): what is paid to each person-position and when. Step A (DataTasks.FillPayList*A)
    /// fills what is owed (salary, advance, withholdings) from the calculated sheets and earlier lists; step B
    /// (FillPayList*B, SP_A_PAY_MATCHLISTS_*) finds the sheets the payment settles and, for partly settled ones,
    /// PayListCalcInfo splits pay, reliefs and IIN, the not-paid items (PF/LI/HI, gifts) counted first, so IIN goes to
    /// the month it is paid. The form edits the lists and runs the steps.
    /// </summary>
    public partial class FormA_PayLists : MyFormBaseF
    {
        /// <summary>Builds the form and the row detail grid.</summary>
        public FormA_PayLists()
        {
            InitializeComponent();
            CheckMyFontAndColors();

            dgcListTpPay.DataSource = SomeDataDefs.PaylistTpPay;
            dgcListTpPay.DisplayMember = "Val";
            dgcListTpPay.ValueMember = "Key";

            try
            {
                MakeGrid();
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex);
            }
        }

        /// <summary>
        /// Restores the panel settings and hooks the PAYLISTS / PAYLISTS_R change events.
        /// </summary>
        private void Form_PayLists_Load(object sender, EventArgs e)
        {
            SetupToolStrips();

            ShowPayLists(MyData.Settings.ShowPayLists);
            ShowPayDataPanel(MyData.Settings.ShowPayDataPanel);
            ShowFilterPanel(MyData.Settings.ShowPayListFilterPanel);
            tslPeriod.Text = DataLoader.GetPeriodStr();
            MyData.DataSetKlonsA.PAYLISTS_R.ColumnChanged += PAYLISTS_R_ColumnChanged;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowChanged += PAYLISTS_R_PAYLISTS_RRowChanged;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowDeleted += PAYLISTS_R_PAYLISTS_RRowDeleted;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowDeleting += PAYLISTS_R_PAYLISTS_RRowDeleting;
            MyData.DataSetKlonsA.PAYLISTS.ColumnChanged += PAYLISTS_ColumnChanged;
            CheckEnableRows();
            CheckEnableSGR();
            CheckSave();
        }

        private KlonsADataSet.PAYLISTSRow last_list_RowDeleting_parent = null;
        /// <summary>
        /// Remembers the list of a row being deleted, for the RowDeleted handler (the deleted row no longer has a parent);
        /// cleared there.
        /// </summary>
        private void PAYLISTS_R_PAYLISTS_RRowDeleting(object sender, KlonsADataSet.PAYLISTS_RRowChangeEvent e)
        {
            last_list_RowDeleting_parent = e.Row.PAYLISTSRow;
        }

        /// <summary>A row was deleted: recompute its list's TOTAL_PAY (a delete doesn't raise RowChanged).</summary>
        private void PAYLISTS_R_PAYLISTS_RRowDeleted(object sender, KlonsADataSet.PAYLISTS_RRowChangeEvent e)
        {
            var dr = last_list_RowDeleting_parent;
            last_list_RowDeleting_parent = null;
            CheckListTotal(dr);
        }

        /// <summary>
        /// Row added or changed (and a rollback): recompute its list's TOTAL_PAY. Deletes are handled in RowDeleted.
        /// </summary>
        private void PAYLISTS_R_PAYLISTS_RRowChanged(object sender, KlonsADataSet.PAYLISTS_RRowChangeEvent e)
        {
            if (e.Action == DataRowAction.Commit) return;

            KlonsADataSet.PAYLISTSRow dr = null;

            if (e.Row.RowState == DataRowState.Deleted ||
                e.Row.RowState == DataRowState.Detached)
            {
                if (e.Row.HasVersion(DataRowVersion.Original))
                {
                    int listid = (int)e.Row["IDS", DataRowVersion.Original];
                    dr = MyData.DataSetKlonsA.PAYLISTS.FindByID(listid);
                }
                else
                {
                    dr = last_list_RowDeleting_parent;
                }
            }
            else
            {
                dr = e.Row.PAYLISTSRow;
            }
            if (dr == null) return;
            CheckListTotal(dr);
        }

        /// <summary>
        /// TOTAL_PAY = sum of the rows' TPAY, written only if different.
        /// </summary>
        private void CheckListTotal(KlonsADataSet.PAYLISTSRow listrow)
        {
            if (listrow == null || listrow.RowState == DataRowState.Deleted ||
                listrow.RowState == DataRowState.Detached) return;
            var total = SumTotal(listrow);
            if (listrow.TOTAL_PAY != total) listrow.TOTAL_PAY = total;
        }

        /// <summary>
        /// Sum of TPAY over the list's rows.
        /// </summary>
        private decimal SumTotal(KlonsADataSet.PAYLISTSRow listrow)
        {
            if (listrow == null || listrow.RowState == DataRowState.Deleted ||
                listrow.RowState == DataRowState.Detached) return 0.0M;
            decimal ret = 0.0M;
            var rows = listrow.GetPAYLISTS_RRows();
            foreach(var row in rows)
            {
                ret += row.TPAY;
            }
            return ret;
        }

        /// <summary>Unhooks the table events.</summary>
        private void Form_PayLists_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsA.PAYLISTS_R.ColumnChanged -= PAYLISTS_R_ColumnChanged;
            MyData.DataSetKlonsA.PAYLISTS.ColumnChanged -= PAYLISTS_ColumnChanged;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowChanged -= PAYLISTS_R_PAYLISTS_RRowChanged;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowDeleted -= PAYLISTS_R_PAYLISTS_RRowDeleted;
            MyData.DataSetKlonsA.PAYLISTS_R.PAYLISTS_RRowDeleting -= PAYLISTS_R_PAYLISTS_RRowDeleting;
        }

        /// <summary>Puts the list picker into the toolbar.</summary>
        private void SetupToolStrips()
        {
            InsertInToolStrip(toolStrip1, cbLists, 2);
        }

        /// <summary>Builds the row detail grid.</summary>
        private void MakeGrid()
        {
            sgrPayRow.MakeGrid();
            sgrPayRow.LinkGrid();
        }

        private bool ignoreColumnChangeEvent = false;
        private bool InPAYLISTS_R_ColumnChanged = false;

        /// <summary>
        /// Re-entry guard; also off while lists are being filled (ignoreColumnChangeEvent).
        /// </summary>
        private void PAYLISTS_R_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (ignoreColumnChangeEvent) return;
            if (InPAYLISTS_R_ColumnChanged) return;
            InPAYLISTS_R_ColumnChanged = true;
            PAYLISTS_R_ColumnChangedA(e);
            InPAYLISTS_R_ColumnChanged = false;
        }

        /// <summary>
        /// Payment date changed: YR/MT follow it.
        /// </summary>
        private void PAYLISTS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (e.Column == MyData.DataSetKlonsA.PAYLISTS.DTColumn)
            {
                if (e.ProposedValue == null || e.ProposedValue == DBNull.Value) return;
                var dr = e.Row as KlonsADataSet.PAYLISTSRow;
                var dt = (DateTime)e.ProposedValue;
                dr.YR = dt.Year;
                dr.MT = dt.Month;
            }
        }

        /// <summary>
        /// <para>Keeps a row's amounts consistent when the user edits it (PAY0, ADVANCE0, WITHHOLDINGS0 = what is owed, from
        /// step A; PAY, ADVANCE, WITHHOLDINGS = what is paid now; TPAY = cash paid):</para>
        /// <list type="bullet">
        /// <item>Person: the position becomes the person's first one (every person has one: the person forms don't
        /// allow a person without a position).</item>
        /// <item>PAY, ADVANCE or WITHHOLDINGS: PAY is capped at PAY0, TPAY = PAY + ADVANCE − WITHHOLDINGS; if PAY changed,
        /// the sheets it settles are matched again (UpdateListMatch).</item>
        /// <item>TPAY: split back. TPAY ≥ TPAY0 or PAY0 &lt; 0: PAY = PAY0. Otherwise the cash goes to the salary first
        /// (up to PAY0; when withholdings owed exceed the advance owed, the cash plus that excess); withholdings are
        /// covered in full and the rest goes to the advance (ADVANCE = rest + WITHHOLDINGS; owner). Then the sheets are
        /// matched again.</item>
        /// </list>
        /// </summary>
        private void PAYLISTS_R_ColumnChangedA(DataColumnChangeEventArgs e)
        {
            var table = MyData.DataSetKlonsA.PAYLISTS_R;
            if (e.Column == table.IDPColumn)
            {
                if (e.ProposedValue == null || e.ProposedValue == DBNull.Value) return;
                int idp = (int)e.ProposedValue;
                var drp = MyData.DataSetKlonsA.PERSONS.FindByID(idp);
                e.Row.BeginEdit();
                e.Row["IDAM"] = drp.GetPOSITIONSRows()[0].ID;  // a person always has a position (person forms)
                e.Row.EndEdit();
                dgvRows.RefreshCurrent();
                return;
            }

            /*
            if (e.Column == table.PAY0Column ||
                e.Column == table.ADVANCE0Column)
            {
                var dr = e.Row as KlonsADataSet.PAYLISTS_RRow;
                var d = dr.PAY0 + dr.ADVANCE0;
                if(d != dr.TPAY0)
                {
                    dr.BeginEdit();
                    dr.TPAY0 = d;
                    dr.EndEdit();
                    dgvRows.RefreshCurrent();
                }
                return;
            }
            */

            if (e.Column == table.PAYColumn ||
                e.Column == table.ADVANCEColumn ||
                e.Column == table.WITHHOLDINGSColumn)
            {
                var dr = e.Row as KlonsADataSet.PAYLISTS_RRow;
                var pay = dr.PAY;
                bool b1 = false;
                if (dr.PAY > 0.0M && dr.PAY > dr.PAY0)
                {
                    b1 = true;
                    pay = dr.PAY0;
                }
                var d = pay + dr.ADVANCE - dr.WITHHOLDINGS;
                if (d != dr.TPAY || pay != dr.PAY)
                {
                    dr.BeginEdit();
                    dr.TPAY = d;
                    dr.PAY = pay;
                    if (b1 || e.Column == table.PAYColumn)
                        UpdateListMatch(dr);
                    dr.EndEdit();
                    dgvRows.RefreshCurrent();
                }
                return;
            }

            if (e.Column == table.TPAYColumn)
            {
                var dr = e.Row as KlonsADataSet.PAYLISTS_RRow;
                var d = dr.PAY + dr.ADVANCE;
                var AW0 = dr.ADVANCE0 - dr.WITHHOLDINGS0;

                dr.BeginEdit();
                if (dr.TPAY >= dr.TPAY0 || dr.PAY0 < 0.0M)
                {
                    dr.PAY = dr.PAY0;
                }
                else
                {
                    if (AW0 >= 0.0M)
                    {
                        if (dr.TPAY >= 0.0M)
                            dr.PAY = Math.Min(dr.PAY0, dr.TPAY);
                        else
                            dr.PAY = 0.0M;
                    }
                    else
                    {
                        if (dr.TPAY >= 0.0M)
                            dr.PAY = Math.Min(dr.PAY0, dr.TPAY - AW0);
                        else
                            dr.PAY = Math.Min(dr.PAY0, - AW0);
                    }
                }
                var AW = dr.TPAY - dr.PAY;
                // Withholdings are always covered in full; cash beyond what is owed goes to the advance (owner).
                dr.WITHHOLDINGS = dr.WITHHOLDINGS0;
                dr.ADVANCE = AW + dr.WITHHOLDINGS;


                /*
                dr.IIN = dr.IIN0;
                if (dr.PAY0 < 0.0M)
                {
                    dr.IIN_REVERSE = dr.IIN0;
                    dr.PAY_REVERSE = dr.PAY0;
                }
                else if (dr.PAY0 == 0.0M)
                    dr.IIN = 0.0M;
                else
                    dr.IIN = Math.Round(dr.PAY / dr.PAY0 * dr.IIN0);
                */

                UpdateListMatch(dr);

                dr.EndEdit();
                dgvRows.RefreshCurrent();

                return;
            }
        }

        /// <summary>
        /// Step B for one row: which sheets this payment settles (SP_PAY_MATCHLISTS_12, from saved earlier lists) and the
        /// tax split for partly settled ones (DataTasks.FillPayRowC → PayListCalcInfo).
        /// </summary>
        public void UpdateListMatch(KlonsADataSet.PAYLISTS_RRow dr)
        {
            /*
            var ad = new KlonsF.DataSets.KlonsARepDataSetTableAdapters.SP_PAY_MATCHLISTSTableAdapter();
            var tab = ad.GetData_SP_REP_PAY_MATCHLISTS_02(dr.IDAM, dr.PAY, dr.PAYLISTSRow.DT);
            var pr = tab[0];
            DataTasks.FillPayRowB(dr, pr);
            */

                var ad2 = new KlonsF.DataSets.KlonsARepDataSetTableAdapters.SP_PAY_MATCHLISTS_1XTableAdapter();
            var tab2 = ad2.GetDataBy_SP_PAY_MATCHLISTS_12(dr.IDAM, dr.PAY, dr.PAYLISTSRow.DT, dr.IDS);
            var pr2 = tab2[0];
            DataTasks.FillPayRowC(dr, pr2);
  
        }

        /// <summary>
        /// Deletes the current list or row (whichever grid is active) and saves.
        /// </summary>
        public void DeleteCurrent()
        {
            bNav.DeleteCurrent();
            SaveData();
        }

        /// <summary>Grid delete of a list: asks first.</summary>
        private void dgvLists_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>Grid delete of a row: asks first.</summary>
        private void dgvRows_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>Navigator delete: asks first.</summary>
        private void bNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            e.Cancel = !AskCanDelete();
        }

        /// <summary>Lists grid active: the navigator works on the lists.</summary>
        private void dgvLists_Enter(object sender, EventArgs e)
        {
            bNav.BindingSource = bsLists;
            bNav.DataGrid = dgvLists;
            tsLabel1.Text = "Saraksti:";
        }

        /// <summary>Rows grid active: the navigator works on the rows.</summary>
        private void dgvRows_Enter(object sender, EventArgs e)
        {
            bNav.BindingSource = bsRows;
            bNav.DataGrid = dgvRows;
            tsLabel1.Text = "Rindas:";
        }

        /// <summary>
        /// Ctrl+Del deletes, Shift+Ins goes to a new row.
        /// </summary>
        private void dgvLists_KeyDown(object sender, KeyEventArgs e)
        {
            if (dgvLists.CurrentCell == null) return;
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                DeleteCurrent();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvLists.EndEdit()) return;
                dgvLists.MoveToNewRow();
                e.Handled = true;
                return;
            }
        }

        /// <summary>Ctrl+Del deletes, Shift+Ins goes to a new row.</summary>
        private void dgvRows_KeyDown(object sender, KeyEventArgs e)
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
        }

        /// <summary>
        /// F5 in the department column: department picker.
        /// </summary>
        private void dgvLists_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvLists.CurrentRow == null || dgvLists.CurrentRow.IsNewRow ||
                dgvLists.CurrentCell == null) return;
            int colnr = dgvLists.CurrentCell.ColumnIndex;

            if (e.KeyCode == Keys.F5)
            {
                if (colnr != dgcListsDep.Index) return;
                GetIDDepFromDialog();
                e.Handled = true;
                return;
            }
        }

        /// <summary>
        /// F5 in the person or position column: person/position picker.
        /// </summary>
        private void dgvRows_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvRows.CurrentRow == null || dgvRows.CurrentRow.IsNewRow ||
                dgvRows.CurrentCell == null) return;
            int colnr = dgvRows.CurrentCell.ColumnIndex;

            if (e.KeyCode == Keys.F5)
            {
                if (colnr != dgcRowsIDP.Index && colnr != dgcRowsIDAM.Index) return;
                GetIDPFromDialog();
                e.Handled = true;
                return;
            }
        }

        /// <summary>Double click on the department: department picker.</summary>
        private void dgvLists_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvLists.CurrentRow == null || dgvLists.CurrentRow.IsNewRow ||
                dgvLists.CurrentCell == null) return;
            int colnr = dgvLists.CurrentCell.ColumnIndex;
            if (colnr != e.ColumnIndex) return;

            if (colnr == dgcListsDep.Index)
            {
                GetIDDepFromDialog();
            }
        }

        /// <summary>Double click on person or position: person/position picker.</summary>
        private void dgvRows_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (dgvRows.CurrentRow == null || dgvRows.CurrentRow.IsNewRow ||
                dgvRows.CurrentCell == null) return;
            int colnr = dgvRows.CurrentCell.ColumnIndex;
            if (colnr != dgcRowsIDP.Index && colnr != dgcRowsIDAM.Index) return;
            GetIDPFromDialog();
        }

        /// <summary>
        /// Person/position picker for the current row: sets both person and position.
        /// </summary>
        public void GetIDPFromDialog()
        {
            if (bsRows.Count == 0 || bsRows.Current == null) return;
            if (dgvRows.CurrentRow == null || dgvRows.CurrentRow.IsNewRow) return;
            var fm = new FormA_Persons();
            fm.WhatToSelect = FormA_Persons.EWhatToSelect.Both;
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return;
            var dr = (dgvRows.CurrentRow.DataBoundItem as DataRowView).Row as KlonsADataSet.PAYLISTS_RRow;
            if (dgvRows.CurrentCell != null)
            {
                try
                {
                    if(dgvRows.CurrentCell.OwningColumn == dgcRowsIDP)
                    {
                        dgvRows.BeginEdit(false);
                        var c = dgvRows.EditingControl as DataGridViewComboBoxEditingControl;
                        c.SelectedValue = fm.SelectedIDP;
                        dgvRows.EndEdit();

                        dr.IDAM = fm.SelectedIDAM;
                    }
                    if (dgvRows.CurrentCell.OwningColumn == dgcRowsIDAM)
                    {
                        dgvRows.EndEdit();

                        dr.IDP = fm.SelectedIDP;

                        dgvRows.BeginEdit(false);
                        var c = dgvRows.EditingControl as DataGridViewComboBoxEditingControl;
                        c.SelectedValue = fm.SelectedIDAM;
                        dgvRows.EndEdit();
                    }
                }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// Department picker for the current list.
        /// </summary>
        public void GetIDDepFromDialog()
        {
            if (bsLists.Count == 0 || bsLists.Current == null) return;
            if (dgvLists.CurrentRow == null || dgvLists.CurrentRow.IsNewRow) return;
            var fm = new FormA_Departments();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return;
            var dr = (dgvLists.CurrentRow.DataBoundItem as DataRowView).Row as KlonsADataSet.PAYLISTSRow;
            if (dgvLists.CurrentCell != null)
            {
                try
                {
                    dgvLists.BeginEdit(false);
                    var c = dgvLists.EditingControl as MyMcComboBox;
                    c.SelectedValue = fm.SelectedValue;
                    dgvLists.EndEdit();
                }
                catch (Exception) { }
            }
        }

        /// <summary>
        /// Rows grid enabled only with a current (saved) list.
        /// </summary>
        private void CheckEnableRows()
        {
            SetControlEnabled(dgvRows,
                dgvLists.RowCount > 0 && dgvLists.CurrentRow != null &&
                dgvLists.CurrentRow != null && !dgvLists.CurrentRow.IsNewRow);

            CheckEnableSGR();
        }

        /// <summary>
        /// Row detail panel enabled only with a current row.
        /// </summary>
        private void CheckEnableSGR()
        {
            SetControlEnabled(sgrPayRow, 
                dgvRows.Enabled && bsRows.Count > 0 &&
                dgvRows.CurrentRow != null && !dgvRows.CurrentRow.IsNewRow);
        }

        /// <summary>Another list: enables the rows grid.</summary>
        private void dgvLists_CurrentCellChanged(object sender, EventArgs e)
        {
            CheckEnableRows();
        }

        /// <summary>Another row: enables the detail panel.</summary>
        private void dgvRows_CurrentCellChanged(object sender, EventArgs e)
        {
            CheckEnableSGR();
        }


        /// <summary>
        /// Ends edits, assigns real IDs and saves.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvLists.EndEditX()) return false;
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
                SetSaveButton(HasChanges());
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        /// <summary>Red save icon while there are unsaved changes.</summary>
        private void SetSaveButton(bool red)
        {
            bNav.SetSaveButton(tsbSave, red);
        }

        /// <summary>Unsaved changes in any table of the form?</summary>
        private bool HasChanges()
        {
            return myAdapterManager1.HasChanges();
        }

        /// <summary>Updates the save icon.</summary>
        private void CheckSave()
        {
            SetSaveButton(HasChanges());
        }

        /// <summary>Saves.</summary>
        private void tsbSave_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>Updates the save icon.</summary>
        private void dgvLists_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>Lists changed: updates the save icon.</summary>
        private void bsLists_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>Rows changed: updates the save icon.</summary>
        private void bsRows_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (e.ListChangedType == ListChangedType.Reset) return;
            CheckSave();
        }

        /// <summary>
        /// Position column: only the person's positions in use; not before a person is chosen.
        /// </summary>
        private void dgvRows_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (e.RowIndex == -1) return;
            if (e.ColumnIndex == dgcRowsIDAM.Index)
            {
                var val_idp = dgvRows[dgcRowsIDP.Index, e.RowIndex].Value;
                if (val_idp == null || val_idp == DBNull.Value)
                {
                    e.Cancel = true;
                    return;
                }
                var c0 = dgvRows[e.ColumnIndex, e.RowIndex];
                var c = c0 as DataGridViewComboBoxCell;
                if (c == null) return;
                int idp = (int)val_idp;
                bsAmatiF.Filter = "USED=1 and IDP=" + idp;
                c.DataSource = bsAmatiF;
            }
        }

        /// <summary>
        /// Restores the full position list (for display).
        /// </summary>
        private void dgvRows_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgcRowsIDAM.Index)
            {
                var c = dgvRows[e.ColumnIndex, e.RowIndex] as DataGridViewComboBoxCell;
                c.DataSource = bsAmati;
            }
        }

        /// <summary>
        /// New list typed into the grid: the loaded period's year/month, next number, today's date.
        /// </summary>
        private void dgvLists_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[dgcListsYR.Index].Value = DataLoader.LoadedDT2.Year;
            e.Row.Cells[dgcListsMT.Index].Value = DataLoader.LoadedDT2.Month;
            e.Row.Cells[dgcListsSNR.Index].Value = DataTasks.GetNextPayListNr(DataLoader.LoadedDT2.Year);
            e.Row.Cells[dgcListsDT.Index].Value = DateTime.Today;
        }

        /// <summary>New row: next row number.</summary>
        private void dgvRows_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[dgcRowsSNR.Index].Value = dgvRows.Rows.Count;
        }

        /// <summary>Payment date typed as text: parsed, cleared if invalid.</summary>
        private void dgvLists_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex == dgcListsDT.Index)
            {
                if (e.Value == null) return;
                if (!Utils.DGVParseDateCell(e))
                {
                    e.Value = null;
                    e.ParsingApplied = true;
                    return;
                }
            }
        }

        /// <summary>
        /// Adds an empty list.
        /// </summary>
        private void AddNew(int yr, int mt, DateTime dt, string iddep, string descr)
        {
            var table_paylists = MyData.DataSetKlonsA.PAYLISTS;
            var new_dr = table_paylists.NewPAYLISTSRow();
            new_dr.YR = yr;
            new_dr.MT = mt;
            new_dr.SNR = DataTasks.GetNextPayListNr(yr);
            new_dr.DT = dt;
            new_dr.DEP = iddep;
            new_dr.DESCR = descr.Nz();
            table_paylists.Rows.Add(new_dr);
        }

        /// <summary>
        /// New list(s) from the dialog: empty, from one template or from all templates (DataTasks.MakePayList(s)FromTempl);
        /// needs at least one template even for an empty list. Saves.
        /// </summary>
        public void MakeNewList()
        {
            if (MyData.DataSetKlonsA.PAYLIST_TEMPL.Count == 0)
            {
                MyMainForm.ShowWarning("Nav izveidotas sagataves.");
                return;
            }

            string er = "OK";

            var fm = new FormA_PayListsNew();
            if (fm.ShowDialog(MyMainForm) != DialogResult.OK) return;

            ignoreColumnChangeEvent = true;

            if (fm.MakeEmpty)
            {
                AddNew(fm.Year, fm.Month, fm.PayDate, fm.IdDepartment, fm.Descr);
            }
            else if (fm.MakeAll)
            {
                er = DataTasks.MakePayListsFromTempl(fm.PayDate, fm.Year, fm.Month, true);
            }
            else
            {
                er = DataTasks.MakePayListFromTempl(fm.PayDate, fm.IdSh, fm.Year, fm.Month, true);
            }

            if (er != "OK")
            {
                MyMainForm.ShowWarning(er);
            }

            ignoreColumnChangeEvent = false;

            SaveData();
        }

        /// <summary>
        /// Checks the list before recalculation (DataTasks.CheckPayListIDs); shows the errors.
        /// </summary>
        public bool CheckPayListIDs(int ids)
        {
            var err = DataTasks.CheckPayListIDs(ids);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return false;
            }
            return true;
        }

        /// <summary>
        /// Recalculates a list: step A (balances owed; with <paramref name="fullrecalc"/> the payment amounts too), save,
        /// step B (sheet matching and tax split), save. Step B needs A saved, because its procedures read the database.
        /// </summary>
        public void RecalcListA(bool fullrecalc)
        {
            if (bsLists.Count == 0 || bsLists.Current == null) return;
            if (!SaveBeforeProceed()) return;
            var dr = (bsLists.Current as DataRowView).Row as KlonsADataSet.PAYLISTSRow;

            if (!CheckPayListIDs(dr.ID)) return;

            ignoreColumnChangeEvent = true;
            DataTasks.FillPayListA(dr.ID, fullrecalc);
            if (!SaveData())
            {
                ignoreColumnChangeEvent = false;
                return;
            }
            DataTasks.FillPayListB(dr.ID);
            ignoreColumnChangeEvent = false;
            dgvLists.RefreshCurrent();
            SaveData();
        }

        /// <summary>
        /// As RecalcListA, for the current row.
        /// </summary>
        public void RecalcRowA(bool fullrecalc)
        {
            if (bsRows.Count == 0 || bsRows.Current == null) return;
            if (!SaveBeforeProceed()) return;
            var dr = (bsRows.Current as DataRowView).Row as KlonsADataSet.PAYLISTS_RRow;

            if (!CheckPayListIDs(dr.IDS)) return;

            ignoreColumnChangeEvent = true;
            DataTasks.FillPayListRowA(dr.ID, fullrecalc);
            if (!SaveData())
            {
                ignoreColumnChangeEvent = false;
                return;
            }
            DataTasks.FillPayListRowB(dr.ID);
            ignoreColumnChangeEvent = false;
            dgvRows.RefreshCurrent();
            SaveData();
        }

        /// <summary>
        /// Step B only, for the list.
        /// </summary>
        public void RecalcListB()
        {
            if (bsLists.Count == 0 || bsLists.Current == null) return;
            if (!SaveBeforeProceed()) return;
            var dr = (bsLists.Current as DataRowView).Row as KlonsADataSet.PAYLISTSRow;

            if (!CheckPayListIDs(dr.ID)) return;

            ignoreColumnChangeEvent = true;
            DataTasks.FillPayListB(dr.ID);
            ignoreColumnChangeEvent = false;
            dgvLists.RefreshCurrent();
            SaveData();
        }

        /// <summary>
        /// Step B only, for the current row.
        /// </summary>
        public void RecalcRowB()
        {
            if (bsRows.Count == 0 || bsRows.Current == null) return;
            if (!SaveBeforeProceed()) return;
            var dr = (bsRows.Current as DataRowView).Row as KlonsADataSet.PAYLISTS_RRow;
            
            if (!CheckPayListIDs(dr.IDS)) return;
            
            ignoreColumnChangeEvent = true;
            DataTasks.FillPayListRowB(dr.ID);
            ignoreColumnChangeEvent = false;
            dgvRows.RefreshCurrent();
            SaveData();
        }

        /// <summary>
        /// Steps A (payments kept) and B for every shown list, in date order (the grid sorts by DT, SNR).
        /// </summary>
        public void RecalcAllLists()
        {
            if (bsLists.Count == 0) return;
            if (!SaveBeforeProceed()) return;
            foreach (var item in bsLists)
            {
                var dr = (item as DataRowView).Row as KlonsADataSet.PAYLISTSRow;
                ignoreColumnChangeEvent = true;
                DataTasks.FillPayListA(dr.ID, false);
                if (!SaveData())
                {
                    ignoreColumnChangeEvent = false;
                    return;
                }
                DataTasks.FillPayListB(dr.ID);
                ignoreColumnChangeEvent = false;
            }

            dgvLists.Refresh();
            SaveData();
        }

        /// <summary>
        /// As RecalcAllLists, for shown lists from a chosen date, for all persons or one.
        /// </summary>
        public void RecalcAskWhat()
        {
            if (bsLists.Count == 0) return;
            if (!SaveBeforeProceed()) return;

            bool rt = FormA_PayListsRecalcParams.ShowDialog(out var datefrom, out var idp);
            if (!rt) return;

            foreach (var item in bsLists)
            {
                var dr_paylist = (item as DataRowView).Row as KlonsADataSet.PAYLISTSRow;
                if (dr_paylist.DT < datefrom) continue;

                if (idp == -1)
                {
                    ignoreColumnChangeEvent = true;
                    DataTasks.FillPayListA(dr_paylist.ID, false);
                    if (!SaveData())
                    {
                        ignoreColumnChangeEvent = false;
                        return;
                    }
                    DataTasks.FillPayListB(dr_paylist.ID);
                    ignoreColumnChangeEvent = false;
                }
                else
                {
                    var drs_paylistrow = dr_paylist.GetPAYLISTS_RRows();
                    foreach (var dr_paylistrow in drs_paylistrow)
                    {
                        if (dr_paylistrow.IDP != idp) continue;
                        ignoreColumnChangeEvent = true;
                        DataTasks.FillPayListRowA(dr_paylistrow.ID, false);
                        if (!SaveData())
                        {
                            ignoreColumnChangeEvent = false;
                            return;
                        }
                        DataTasks.FillPayListRowB(dr_paylistrow.ID);
                        ignoreColumnChangeEvent = false;

                    }
                }
            }

            dgvLists.Refresh();
            SaveData();
        }

        /// <summary>
        /// List picker text: "dd.MM.yyyy nr. description".
        /// </summary>
        private void myMcFlatComboBox1_Format(object sender, ListControlConvertEventArgs e)
        {
            var drv = e.ListItem as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.PAYLISTSRow;
            if (dr == null || dr.RowState == DataRowState.Deleted || dr.RowState == DataRowState.Deleted)  // Detached meant
            {
                e.Value = "?";
                return;
            }
            var s = string.Format("{0:dd.MM.yyyy} {1} {2}", dr.DT, dr.SNR, dr.DESCR);
            e.Value = s;
        }

        /// <summary>
        /// Shows the lists grid or, instead, the list picker; remembered.
        /// </summary>
        public void ShowPayLists(bool b)
        {
            mySplitContainer1.Panel1Collapsed = !b;
            cbLists.Visible = !b;
            MyData.Settings.ShowPayLists = b;
            rādītPaslēptSarakstuTabuluToolStripMenuItem.Checked = b;
        }

        /// <summary>
        /// Shows/hides the row detail panel; remembered.
        /// </summary>
        public void ShowPayDataPanel(bool b)
        {
            sgrPayRow.Visible = b;
            MyData.Settings.ShowPayDataPanel = b;
            rādītPaslēptDatuPaneliToolStripMenuItem.Checked = b;
        }

        /// <summary>
        /// Shows/hides the filter panel; remembered.
        /// </summary>
        public void ShowFilterPanel(bool b)
        {
            plFilter.Visible = b;
            MyData.Settings.ShowPayListFilterPanel = b;
            rādītPaslēptFiltraPaneliToolStripMenuItem.Checked = b;
        }

        /// <summary>
        /// Filters the lists by date range and department.
        /// </summary>
        public void DoFilter()
        {
            DateTime dt1 = DateTime.MinValue;
            DateTime dt2 = DateTime.MaxValue;
            if (!string.IsNullOrEmpty(tbDate1.Text))
                dt1 = Utils.StringToDate(tbDate1.Text).Value;
            if (!string.IsNullOrEmpty(tbDate2.Text))
                dt2 = Utils.StringToDate(tbDate2.Text).Value;
            string iddep = null;
            if (cbDep.SelectedIndex > -1 && cbDep.SelectedValue != null)
                iddep = (string)cbDep.SelectedValue;
            if (dt1 == DateTime.MinValue && dt2 == DateTime.MaxValue && cbDep.SelectedValue == null)
            {
                bsLists.RemoveFilter();
                return;
            }
            string fs = "";
            string sdt1 = dt1.ToString("d", CultureInfo.InvariantCulture);
            string sdt2 = dt2.ToString("d", CultureInfo.InvariantCulture);
            if (dt1 != DateTime.MinValue && dt2 != DateTime.MaxValue)
                fs = $"DT >= #{sdt1}# AND DT <= #{sdt2}#";
            else if (dt1 != DateTime.MinValue)
                fs = $"DT >= #{sdt1}#";
            else
                fs = $"DT <= #{sdt2}#";
            if (iddep != null)
            {
                string fs1 = $"DEP = '{iddep}'";
                if (fs == "") fs = fs1;
                else fs = $"({fs}) AND ({fs1})";
            }
            bsLists.Filter = fs;
        }

        /// <summary>Deletes the current list or row.</summary>
        private void bindingNavigatorDeleteItem_Click(object sender, EventArgs e)
        {
            DeleteCurrent();
        }

        /// <summary>New row (rows grid active) or new list from the dialog.</summary>
        private void bindingNavigatorAddNewItem_Click(object sender, EventArgs e)
        {
            if(bNav.BindingSource == bsRows)
            {
                dgvRows.MoveToNewRow();
                return;
            }
            else
            {
                MakeNewList();
            }
        }

        /// <summary>
        /// R1/R2 (share of a sheet settled) shown as percent.
        /// </summary>
        private void dgvRows_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 && e.ColumnIndex < 0) return;
            if (e.ColumnIndex == dgcRowsR1.Index || e.ColumnIndex == dgcRowsR2.Index)
            {
                if (e.Value == null) return;
                float f = (float)e.Value * 100.0f;
                e.Value = f.ToString("0.00");
                e.FormattingApplied = true;
            }
        }


        /// <summary>
        /// Detail panel: first name, last name and position title instead of IDs.
        /// </summary>
        private void sgrPayRow_ConvertingValueToDisplayString(object sender, DevAge.ComponentModel.ConvertingObjectEventArgs e)
        {
            if (bsRows.Count == 0 || bsRows.Current == null ||
                dgvRows.CurrentRow != null && dgvRows.CurrentRow.IsNewRow)
            {
                e.Value = "";
                e.ConvertingStatus = DevAge.ComponentModel.ConvertingStatus.Completed;
                return;
            }
            if (sender == grRowFName)
            {
                int idp = (int)e.Value;
                var ss = DataTasks.GetPersonNameAndPK(idp);
                e.Value = ss == null ? null : ss[0];
                e.ConvertingStatus = DevAge.ComponentModel.ConvertingStatus.Completed;
                return; 
            }
            if (sender == grRowLName)
            {
                int idp = (int)e.Value;
                var ss = DataTasks.GetPersonNameAndPK(idp);
                e.Value = ss == null ? null : ss[1];
                e.ConvertingStatus = DevAge.ComponentModel.ConvertingStatus.Completed;
                return;
            }
            if (sender == grRowPosition)
            {
                int idam = (int)e.Value;
                e.Value = DataTasks.GetPositionTitle(idam);
                e.ConvertingStatus = DevAge.ComponentModel.ConvertingStatus.Completed;
                return;
            }

        }

        /// <summary>
        /// Report data: the selected lists (or the current one) by number, rows with TPAY &gt; 0.
        /// </summary>
        private Report_PayList FillReport()
        {
            if (bsLists.Count == 0 || bsLists.Current == null) return null;
            if (bsRows.Count == 0) return null;
            if (dgvLists.Rows.Count == 0 || dgvLists.CurrentRow == null) return null;

            var drs_list = new List<KlonsADataSet.PAYLISTSRow>();
            if (dgvLists.SelectedRows.Count == 0)
            {
                drs_list.Add(bsLists.CurrentDataRow as KlonsADataSet.PAYLISTSRow);
            }
            else
            {
                for (int i = 0; i < dgvLists.SelectedRows.Count; i++)
                {
                    if (dgvLists.SelectedRows[i].IsNewRow) continue;
                    drs_list.Add((dgvLists.SelectedRows[i].DataBoundItem as DataRowView).Row as KlonsADataSet.PAYLISTSRow);
                }
            }

            drs_list = drs_list
                .OrderBy(d => d.SNR)
                .ToList();

            var rr = new Report_PayList();

            for (int i = 0; i < drs_list.Count; i++)
            {
                var dr_list = drs_list[i];
                var drs_rows = dr_list.GetPAYLISTS_RRows()
                    .Where(d => d.TPAY > 0.0M)
                    .OrderBy(d => d.SNR)
                    .ToArray();
                rr.AddToReport(dr_list, drs_rows);
            }

            return rr;
        }

        /// <summary>Pay list report ReportA_MaksSar_1, a row per position.</summary>
        private void ShowReport1()
        {
            var rr = FillReport();
            if (rr == null) return;
            rr.ShowReport1();
        }

        /// <summary>Pay list report ReportA_MaksSar_2, a row per position.</summary>
        private void ShowReport2()
        {
            var rr = FillReport();
            if (rr == null) return;
            rr.ShowReport2();
        }

        /// <summary>ReportA_MaksSar_1 with a person's positions merged.</summary>
        private void ShowReport3()
        {
            var rr = FillReport();
            if (rr == null) return;
            rr.GroupWithoutPositions();
            rr.ShowReport1();
        }

        /// <summary>ReportA_MaksSar_2 with a person's positions merged.</summary>
        private void ShowReport4()
        {
            var rr = FillReport();
            if (rr == null) return;
            rr.GroupWithoutPositions();
            rr.ShowReport2();
        }

        /// <summary>
        /// Renumbers the rows 1..n in display order.
        /// </summary>
        private void RenumRows()
        {
            for (int i = 0; i < bsRows.Count; i++)
            {
                var dr = (bsRows[i] as DataRowView).Row as KlonsADataSet.PAYLISTS_RRow;
                if (dr.SNR != (short)(i + 1)) dr.SNR = (short)(i + 1);
            }
        }

        /// <summary>
        /// Saves, then shows how the current row's payment is split over the sheets it settles (PayListCalcInfo report).
        /// </summary>
        void RepSplitPay()
        {
            if (!SaveData()) return;
            if (bsRows.Current == null || dgvRows.CurrentRow == null ||
                dgvRows.CurrentRow.IsNewRow) return;

            var dr = bsRows.CurrentDataRow as KlonsADataSet.PAYLISTS_RRow;

            var ad2 = new KlonsF.DataSets.KlonsARepDataSetTableAdapters.SP_PAY_MATCHLISTS_1XTableAdapter();
            var tab2 = ad2.GetDataBy_SP_PAY_MATCHLISTS_12(dr.IDAM, dr.PAY, dr.PAYLISTSRow.DT, dr.IDS);
            var dr2 = tab2[0];
            int idam = dr.IDAM;
            var dt = dr.PAYLISTSRow.DT;

            var ci = new PayListCalcInfo(true);
            var ret = ci.Calc(dr, dr2);
            if (ret != "OK")
            {
                MyMainForm.ShowWarning(ret);
                return;
            }
            FormA_PayCalc.Show(ci, FormA_PayCalc.EReportType.Splitpay);
        }

        /// <summary>
        /// Saves, then shows which sheets the current row's payment settles.
        /// </summary>
        void RepShList()
        {
            if (!SaveData()) return;
            if (bsRows.Current == null || dgvRows.CurrentRow == null ||
                dgvRows.CurrentRow.IsNewRow) return;

            var dr = bsRows.CurrentDataRow as KlonsADataSet.PAYLISTS_RRow;

            var ci = new PayListCalcInfo(true);
            ci.MakeReportB(dr);
            FormA_PayCalc.Show(ci, FormA_PayCalc.EReportType.SalarySheetList);
        }


        /// <summary>New list(s).</summary>
        private void izveidotJaunuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MakeNewList();
        }

        /// <summary>Recalculates the list, payment amounts too (full).</summary>
        private void pārrēķinātSarakstuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcListA(true);
        }

        /// <summary>Recalculates the current row, payment amount too (full).</summary>
        private void pārrēķinātDarbiniekamToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcRowA(true);
        }

        /// <summary>Recalculates the list, keeping the payment amounts.</summary>
        private void pārrēķinātSarakstuNemainotMaksājumuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcListA(false);
        }

        /// <summary>Recalculates the current row, keeping the payment amount.</summary>
        private void pārrēķinātDarbiniekamNemainotMaksājumuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcRowA(false);
        }

        /// <summary>Recalculates the shown lists from a date (all persons or one), keeping payments.</summary>
        private void PārrēķinātAtlasītosSarakstusNemainotMaksājumuToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcAskWhat();
        }

        /// <summary>Report layout 1.</summary>
        private void miReport1_Click(object sender, EventArgs e)
        {
            ShowReport1();
        }

        /// <summary>Report layout 2.</summary>
        private void miReport2_Click(object sender, EventArgs e)
        {
            ShowReport2();
        }

        /// <summary>Report layout 1, positions merged.</summary>
        private void miReport3_Click(object sender, EventArgs e)
        {
            ShowReport3();
        }

        /// <summary>Report layout 2, positions merged.</summary>
        private void miReport4_Click(object sender, EventArgs e)
        {
            ShowReport4();
        }


        /// <summary>Sheets settled by the current row's payment.</summary>
        private void miRepShList_Click(object sender, EventArgs e)
        {
            RepShList();
        }

        /// <summary>Tax split of the current row's payment.</summary>
        private void miRepSplitPay_Click(object sender, EventArgs e)
        {
            RepSplitPay();
        }

        /// <summary>Toggles the lists grid.</summary>
        private void rādītPaslēptSarakstuTabuluToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowPayLists(mySplitContainer1.Panel1Collapsed);
        }

        /// <summary>Toggles the detail panel.</summary>
        private void rādītPaslēptDatuPaneliToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowPayDataPanel(!sgrPayRow.Visible);
        }

        /// <summary>Toggles the filter panel.</summary>
        private void rādītPaslēptFiltraPaneliToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowFilterPanel(!plFilter.Visible);
        }

        /// <summary>Renumbers the rows.</summary>
        private void tsbRenum_Click(object sender, EventArgs e)
        {
            RenumRows();
        }

        /// <summary>Applies the filter.</summary>
        private void cmFilter_Click(object sender, EventArgs e)
        {
            DoFilter();
        }

        /// <summary>
        /// Creates a list from imported text (FormA_PayListImport, DataTasks.MakePayListFromImportData).
        /// </summary>
        private void sarakstaImportsNoTekstaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            var fm = new FormA_PayListImport();
            if (fm.ShowDialog(MyMainForm) != DialogResult.OK) return;
            var rows = fm.ListRows;
            var err = DataTasks.MakePayListFromImportData(rows);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
        }
    }
}
