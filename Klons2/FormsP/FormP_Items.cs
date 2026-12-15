using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using KlonsF.DataSets;
using KlonsP.Classes;
using KlonsF.Classes;
using KlonsLIB.Forms;
using KlonsLIB.Components;
using KlonsLIB.Misc;
using KlonsLIB.MySourceGrid.GridRows;
using KlonsLIB.Data;
using Microsoft.Reporting.WinForms;

namespace KlonsP.Forms
{
    /// <summary>
    /// Fixed-asset register: assets with their events. Values shown for an asset are its recalculated state at the
    /// chosen date (ItemInfo.UpdateItemToDate); editing events triggers recalculation of that asset. The list date and
    /// the filter panel give the register as of a date. Menus: new asset (with its acquisition), new event, depreciated
    /// replacement cost; per asset the monthly / yearly statement, the asset card (table or print) and the tax card;
    /// cards and tax cards for the whole filtered list.
    /// </summary>
    public partial class FormP_Items : MyFormBaseF
    {
        public FormP_Items()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            try
            {
                MakeGrid();
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex);
            }
            bsRows.CurrentChanged += bsRows_CurrentChanged;

            ShowDataPanel(MyData.Params.ShowItemDataPanel);
            ShowFilterPanel(MyData.Params.ShowItemsFilterPanel);

            dgvFilter.AutoGenerateColumns = false;
            dgcFilterSate.DataSource = SomeDataDefs.FilterList;
            dgcFilterSate.ValueMember = "Key";
            dgcFilterSate.DisplayMember = "Val";

            LoadColumnWidthsFromSettings();
        }

        public DateTime CurrentDate { get; private set; } = DateTime.MinValue;  // the list date: all assets are recalculated as of it (SetDate) and the T* columns show that state

        /// <summary>Hooks the event-table handler, then sets the list date (saved param), which recalculates all assets.</summary>
        private void Form_Items_Load(object sender, EventArgs e)
        {
            InsertInToolStrip(bnNav, tbDate, -1);

            MyData.DataSetKlonsP.ITEMS_EVENTS.ColumnChanged += ITEMS_EVENTS_ColumnChanged;

            mySplitContainer1.Panel1.Select();
            dgvItems.Select();

            IsLoading = false;
            SetDate(MyData.Params.ActiveDate);
            CheckSave();
        }

        /// <summary>Unhooks the handlers.</summary>
        private void Form_Items_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsP.ITEMS_EVENTS.ColumnChanged -= ITEMS_EVENTS_ColumnChanged;
            bsRows.CurrentChanged -= bsRows_CurrentChanged;
        }

        /// <summary>
        /// DataGridView quirk: closing the form while a grid has the focus threw "reentrant call to
        /// SetCurrentCellAddressCore". Taking the focus off it first avoids it (tested by the owner).
        /// </summary>
        private void FormP_Items_FormClosing(object sender, System.Windows.Forms.FormClosingEventArgs e)
        {
            ActiveControl = null;
        }

        private void MakeGrid()
        {
            sgrEvents.MakeGrid();
            sgrEvents.LinkGrid();
        }

        private void LoadColumnWidthsFromSettings()
        {
            string scw = MyData.Settings.ColumnWidths_PItems;
            (int ver, int[] cw) = dgvItems.ParseColumnWidths(scw);
            if (ver == 1 && cw != null && cw.Length > 0)
                dgvItems.SetColumnWidths(cw);

            scw = MyData.Settings.ColumnWidths_PEvents;
            (ver, cw) = dgvEvents.ParseColumnWidths(scw);
            if (ver == 1 && cw != null && cw.Length > 0)
                dgvEvents.SetColumnWidths(cw);
        }

        private void SaveColumnWidthsToSettings()
        {
            MyData.Settings.ColumnWidths_PItems = dgvItems.GetColumnWidths2(10.0f, 1);
            MyData.Settings.ColumnWidths_PEvents = dgvEvents.GetColumnWidths2(10.0f, 1);
        }


        /// <summary>Remembers the list date and the column widths.</summary>
        public override void SaveParams()
        {
            MyData.Params.ActiveDate = CurrentDate;
            SaveColumnWidthsToSettings();
        }

        /// <summary>Deletes the current asset or event (with confirmation), recalculates the asset after an event delete, and saves.</summary>
        public void DeleteCurrent()
        {
            bnNav.DeleteCurrent();
            if (bnNav.BindingSource == bsRows)
            {
                RecalcCurrent();
            }
            else if (bnNav.BindingSource == bsItems)
            {

            }
            SaveData();
        }


        // > 0 while the form itself changes event rows (adding events, recalculation writing snapshots back), so the
        // table handler below doesn't recalculate again. Always decremented in a finally block.
        private int Ignore_ITEMS_EVENTS_ColumnChanged = 0;

        /// <summary>
        /// DataTable handler on P_ITEMS_EVENTS (the TAX_VAL_C sync and the recalculation trigger; which columns may be
        /// edited is checked in the grid, dgvEvents_CellBeginEdit): runs ITEMS_EVENTS_ColumnChangedA once, ignoring the
        /// changes that it causes itself.
        /// </summary>
        private void ITEMS_EVENTS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (Ignore_ITEMS_EVENTS_ColumnChanged > 0) return;
            Ignore_ITEMS_EVENTS_ColumnChanged++;
            try
            {
                ITEMS_EVENTS_ColumnChangedA(sender, e);
            }
            finally
            {
                Ignore_ITEMS_EVENTS_ColumnChanged--;
            }
        }

        /// <summary>
        /// An edited value change also becomes the tax value change (TAX_VAL_C = VALUE_C; FullCalc recomputes it for every kind
        /// whose VALUE_C can be edited). A change of date, kind, depreciation category, MT_TOTAL or a value column (not TAX_VAL_C, MT_USED) recalculates the
        /// current asset at once.
        /// </summary>
        private void ITEMS_EVENTS_ColumnChangedA(object sender, DataColumnChangeEventArgs e)
        {
            var table_itemsevents = MyData.DataSetKlonsP.ITEMS_EVENTS;
            var dr = e.Row as KlonsPDataSet.ITEMS_EVENTSRow;

            if (dr.RowState == DataRowState.Detached)
            {
                return;
            }

            if (e.Column == table_itemsevents.VALUE_CColumn)
            {
                dr.TAX_VAL_C = dr.VALUE_C;
            }

            if (e.Column == table_itemsevents.DTColumn ||
                e.Column == table_itemsevents.EVENTColumn ||
                e.Column == table_itemsevents.CATDColumn ||
                e.Column == table_itemsevents.CAT1Column ||
                e.Column == table_itemsevents.CATTColumn ||
                e.Column == table_itemsevents.PLACEColumn ||
                e.Column == table_itemsevents.DEPARTMENTColumn ||
                e.Column == table_itemsevents.TAX_EACHColumn ||
                e.Column == table_itemsevents.MT_TOTALColumn ||
                e.Column == table_itemsevents.VALUE_0Column ||
                e.Column == table_itemsevents.VALUE_CColumn ||
                e.Column == table_itemsevents.DEPREC_0Column ||
                e.Column == table_itemsevents.DEPREC_CColumn ||
                e.Column == table_itemsevents.SELL_VALUEColumn ||
                e.Column == table_itemsevents.TAX_VALColumn ||
                e.Column == table_itemsevents.TAX_VAL_LEFTColumn)
            {
                RecalcCurrent();
                dgvEvents.RefreshCurrent();
            }

        }

        /// <summary>Position of the asset with this ID in the (filtered) list, or -1.</summary>
        public int FindItem(int id)
        {
            for (int i = 0; i < bsItems.Count; i++)
            {
                var dr = (bsItems[i] as DataRowView).Row as KlonsPDataSet.ITEMSRow;
                if (dr.RowState == DataRowState.Detached) continue;
                if (dr.ID == id) return i;
            }
            return -1;
        }

        /// <summary>Makes the asset with this ID current, if it is in the list.</summary>
        public void SelectItem(int id)
        {
            int pos = FindItem(id);
            if (pos == -1) return;
            bsItems.Position = pos;
        }


        /// <summary>The event before <paramref name="dr"/> in date and catalogue order (P_EVENTS.SNR), for marking changed cells.</summary>
        // Note: orders same-day events by P_EVENTS.SNR, the replay (ItemInfo.SetFromRow) by P_EVENTS.ID (the kind); the seeded catalogue
        // gives the same order.
        private KlonsPDataSet.ITEMS_EVENTSRow GetPrevRow(KlonsPDataSet.ITEMS_EVENTSRow dr)
        {
            var drs = bsRows.Cast<DataRowView>()
                .Select(d => d.Row as KlonsPDataSet.ITEMS_EVENTSRow)
                .OrderBy(d => d.DT)
                .ThenBy(d => d.EVENTSRow.SNR)
                .ToArray();
            int k = drs.IndexOf(dr);
            if (k < 1) return null;
            return drs[k - 1];
        }

        /// <summary>The asset's last event other than <paramref name="dr_excl"/>; a new grid row copies it.</summary>
        private KlonsPDataSet.ITEMS_EVENTSRow GetLastRow(KlonsPDataSet.ITEMS_EVENTSRow dr_excl)
        {
            return bsRows.Cast<DataRowView>()
                .Select(d => d.Row as KlonsPDataSet.ITEMS_EVENTSRow)
                .Where(d => d.RowState != DataRowState.Detached && d != dr_excl)
                .OrderBy(d => d.DT)
                .ThenBy(d => d.EVENTSRow.SNR)
                .LastOrDefault();
        }


        private void dgvItems_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        private void dgvEvents_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        private void bnNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            e.Cancel = !AskCanDelete();
        }

        private void dgvItems_Enter(object sender, EventArgs e)
        {
            bnNav.BindingSource = bsItems;
            bnNav.DataGrid = dgvItems;
            tslActiveTable.Text = "Pamatlīdzekļi:";
        }

        private void dgvEvents_Enter(object sender, EventArgs e)
        {
            bnNav.BindingSource = bsRows;
            bnNav.DataGrid = dgvEvents;
            tslActiveTable.Text = "Notikumi:";
        }

        /// <summary>Ctrl+Del deletes. Shift+Ins (go to the new row) does nothing: the grids don't allow adding rows (Designer).</summary>
        private void dgvItems_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvItems.CurrentCell == null) return;
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                DeleteCurrent();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvItems.EndEdit()) return;
                dgvItems.MoveToNewRow();
                e.Handled = true;
                return;
            }
        }

        /// <summary>Ctrl+Del deletes, F5 opens the picker of a code column; Shift+Ins does nothing (no new row in this grid).</summary>
        private void dgvEvents_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvEvents.CurrentCell == null) return;
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                DeleteCurrent();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvEvents.EndEdit()) return;
                dgvEvents.MoveToNewRow();
                e.Handled = true;
                return;
            }

            if (e.KeyCode == Keys.F5)
            {
                if(SetEventsCellFromDialog())
                    e.Handled = true;
                return;
            }

        }

        private void dgvEvents_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            SetEventsCellFromDialog();
        }

        /// <summary>Code columns of the event grid (categories, department, place): pick the value in the code list form.</summary>
        private bool SetEventsCellFromDialog()
        {
            if (bsEvents.Count == 0 || bsEvents.Current == null) return false;
            if (dgvEvents.CurrentRow == null || dgvEvents.CurrentRow.IsNewRow ||
                dgvEvents.CurrentCell == null) return false;
            int colnr = dgvEvents.CurrentCell.ColumnIndex;

            // only a column the event kind owns (as dgvEvents_CellBeginEdit), so the picker doesn't open for nothing
            var dr = dgvEvents.GetDataRow(dgvEvents.CurrentRow.Index) as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr == null || !SomeDataDefs.GetEditableFields(dr.XEvent).HasFlag(GetEventColInd(colnr))) return false;
            int id = int.MinValue;

            if (colnr == dgcEventsCat1.Index)
            {
                if (!GetCat1FromDialog(out id)) return false;
            }
            else if (colnr == dgcEventsCatD.Index)
            {
                if (!GetCatDFromDialog(out id)) return false;
            }
            else if (colnr == dgcEventsCatT.Index)
            {
                if (!GetCatTFromDialog(out id)) return false;
            }
            else if (colnr == dgcEventsDepartment.Index)
            {
                if (!GetDepFromDialog(out id)) return false;
            }
            else if (colnr == dgcEventsPlace.Index)
            {
                if (!GetPlaceFromDialog(out id)) return false;
            }

            if (id == int.MinValue) return false;

            try
            {
                dgvEvents.BeginEdit(false);
                var c = dgvEvents.EditingControl as MyDgvMcComboBox;
                c.SelectedValue = id;
                dgvEvents.EndEdit();
            }
            catch (Exception) { }

            return true;
        }

        private void dgvFilter_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            SetFilterCellFromDialog();
        }

        /// <summary>The same for the filter panel.</summary>
        private bool SetFilterCellFromDialog()
        {
            if (bsFilter.Count == 0 || bsFilter.Current == null) return false;
            if (dgvFilter.CurrentRow == null || dgvFilter.CurrentRow.IsNewRow ||
                dgvFilter.CurrentCell == null) return false;
            int colnr = dgvFilter.CurrentCell.ColumnIndex;

            //var dr = (dgvEvents.CurrentRow.DataBoundItem as DataRowView).Row as KlonsPDataSet.ITEMS_EVENTSRow;
            int id = int.MinValue;

            if (colnr == dgcFilterCat1.Index)
            {
                if (!GetCat1FromDialog(out id)) return false;
            }
            else if (colnr == dgcFilterCatD.Index)
            {
                if (!GetCatDFromDialog(out id)) return false;
            }
            else if (colnr == dgcFilterCatT.Index)
            {
                if (!GetCatTFromDialog(out id)) return false;
            }
            else if (colnr == dgcFilterDepartment.Index)
            {
                if (!GetDepFromDialog(out id)) return false;
            }
            else if (colnr == dgcFilterPlace.Index)
            {
                if (!GetPlaceFromDialog(out id)) return false;
            }

            if (id == int.MinValue) return false;

            try
            {
                dgvFilter.BeginEdit(false);
                var c = dgvFilter.EditingControl as MyDgvMcComboBox;
                c.SelectedValue = id;
                dgvFilter.EndEdit();
            }
            catch (Exception) { }

            return true;
        }


        /// <summary>Code list pickers: true and the chosen ID if the user confirmed.</summary>
        public bool GetCat1FromDialog(out int id)
        {
            id = int.MinValue;
            var fm = new FormP_Cat1();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return false;
            id = fm.SelectedValueInt;
            return true;
        }

        /// <summary>Picker for the depreciation category.</summary>
        public bool GetCatDFromDialog(out int id)
        {
            id = int.MinValue;
            var fm = new FormP_CatD();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return false;
            id = fm.SelectedValueInt;
            return true;
        }

        /// <summary>Picker for the tax category.</summary>
        public bool GetCatTFromDialog(out int id)
        {
            id = int.MinValue;
            var fm = new FormP_CatT();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return false;
            id = fm.SelectedValueInt;
            return true;
        }

        /// <summary>Picker for the department.</summary>
        public bool GetDepFromDialog(out int id)
        {
            id = int.MinValue;
            var fm = new FormP_Departments();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return false;
            id = fm.SelectedValueInt;
            return true;
        }

        /// <summary>Picker for the place.</summary>
        public bool GetPlaceFromDialog(out int id)
        {
            id = int.MinValue;
            var fm = new FormP_Places();
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return false;
            id = fm.SelectedValueInt;
            return true;
        }

        private void dgvItems_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if(e.ColumnIndex == dgcItemsDate1.Index || e.ColumnIndex == dgcItemsDate2.Index)
            {
                Utils.DGVParseDateCell(e);
            }
        }

        private void dgvEvents_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex == dgcEventsDT.Index || e.ColumnIndex == dgcEventsDtReg.Index)
            {
                Utils.DGVParseDateCell(e);
            }
        }

        /// <summary>The event grid is enabled only for a saved asset row.</summary>
        private void CheckEnableEvents()
        {
            dgvEvents.Enabled = dgvItems.RowCount > 0 && dgvItems.CurrentRow != null &&
                !dgvItems.CurrentRow.IsNewRow;

            CheckEnableSGR();
        }

        private void CheckEnableSGR()
        {
            sgrEvents.Enabled = dgvEvents.Enabled && bsRows.Count > 0 &&
                dgvEvents.CurrentRow != null && !dgvEvents.CurrentRow.IsNewRow;
        }

        private void dgvItems_CurrentCellChanged(object sender, EventArgs e)
        {
            CheckEnableEvents();
        }

        private void dgvEvents_CurrentCellChanged(object sender, EventArgs e)
        {
            CheckEnableSGR();
        }

        /// <summary>Ends editing, assigns IDs to new rows and saves assets and events.</summary>
        public override bool SaveData()
        {
            if (!dgvItems.EndEditX()) return false;
            if (!dgvEvents.EndEditX()) return false;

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

        private void SetSaveButton(bool red)
        {
            bnNav.SetSaveButtonRed(red);
        }

        private bool HasChanges()
        {
            return myAdapterManager1.HasChanges();
        }

        private void CheckSave()
        {
            SetSaveButton(HasChanges());
        }

        private void bnNav_SaveClicked(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>Leaving a changed asset row saves at once.</summary>
        private void dgvItems_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            SaveData();
        }

        private void bsItems_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        private void bsRows_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (e.ListChangedType == ListChangedType.Reset) return;
            CheckSave();
        }

        /// <summary>
        /// Not reachable: the event grid has AllowUserToAddRows = false, so DefaultValuesNeeded never fires.
        /// Fills a new grid row from the asset's last event: codes, sale value, rates, months, and the values after that
        /// event (VALUE_0 = value + change, DEPREC_0, TAX_VAL likewise). On recalculation FullCalc overwrites VALUE_0,
        /// DEPREC_0 and TAX_VAL (except for pienuzsk) and the codes / sale value the kind doesn't own; TAX_EACH stays
        /// and becomes the asset's.
        /// </summary>
        private void SetItemEventRowFrom(DataGridViewRow dr, KlonsPDataSet.ITEMS_EVENTSRow dr_from)
        {
            dr.Cells[dgcEventsCat1.Index].Value = dr_from.CAT1;
            dr.Cells[dgcEventsCatD.Index].Value = dr_from.CATD;
            dr.Cells[dgcEventsCatT.Index].Value = dr_from.CATT;
            dr.Cells[dgcEventsPlace.Index].Value = dr_from.PLACE;
            dr.Cells[dgcEventsDepartment.Index].Value = dr_from.DEPARTMENT;

            dr.Cells[dgcEventsValue0.Index].Value = dr_from.VALUE_0 + dr_from.VALUE_C;
            dr.Cells[dgcEventsDeprec0.Index].Value = dr_from.DEPREC_0 + dr_from.DEPREC_C;
            dr.Cells[dgcEventsSellValue.Index].Value = dr_from.SELL_VALUE;
            dr.Cells[dgcEventsRateD.Index].Value = dr_from.RATE_D;
            dr.Cells[dgcEventsRateDMt.Index].Value = dr_from.RATE_D_MT;

            dr.Cells[dgcEventsMtTotal.Index].Value = dr_from.MT_TOTAL;

            dr.Cells[dgcEventsTaxVal.Index].Value = dr_from.TAX_VAL + dr_from.TAX_VAL_C;
            dr.Cells[dgcEventsTaxRate.Index].Value = dr_from.TAX_RATE;
            dr.Cells[dgcEventsTaxEach.Index].Value = dr_from.TAX_EACH;
        }

        /// <summary>Defaults for a row added in the event grid (today's dates, user, next number, last event's values). Not reachable: adding rows is off; events are added with AddEvent.</summary>
        private void dgvEvents_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            e.Row.Cells[dgcEventsDT.Index].Value = DateTime.Today;
            e.Row.Cells[dgcEventsDtReg.Index].Value = DateTime.Today;
            e.Row.Cells[dgcEventsZDT.Index].Value = DateTime.Now;
            e.Row.Cells[dgcEventsZU.Index].Value = MyData.CurrentUserName;
            if (bsRows.Count == 0) return;
            KlonsPDataSet.ITEMS_EVENTSRow dr = null;
            try { dr = (e.Row.DataBoundItem as DataRowView)?.Row as KlonsPDataSet.ITEMS_EVENTSRow; }
            catch (Exception) { }
            var dr_last = GetLastRow(dr);
            if (dr_last == null || dr_last.RowState == DataRowState.Detached) return;
            e.Row.Cells[dgcEventsSNR.Index].Value = dr_last.SNR + 1;
            SetItemEventRowFrom(e.Row, dr_last);
        }

        /// <summary>
        /// Recalculates the current asset as of the list date; <paramref name="drtoinit"/> = a just-added event whose
        /// fields are filled from the asset's state (EventInfo.InitFields). Shows the error text if the events are
        /// inconsistent (the asset is then marked Error).
        /// </summary>
        public void RecalcCurrent(KlonsPDataSet.ITEMS_EVENTSRow drtoinit = null)
        {
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            if (dgvItems.CurrentRow == null || dgvItems.CurrentRow.IsNewRow) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var rt = RecalcItem(dr, drtoinit);
            if(rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
        }

        /// <summary>
        /// Recalculates every asset as of the list date (T* columns and event snapshots) and reports how many have
        /// errors. The changed rows are not saved here; the form's save button shows them.
        /// </summary>
        public void RecalcAll()
        {
            if (bsItems.Count == 0) return;
            var table_items = MyData.DataSetKlonsP.ITEMS;
            var drs_items = table_items.WhereNotDeleted();
            int k = 0;
            foreach (var dr in drs_items)
            {
                var rt = RecalcItem(dr);
                if (rt != "OK") k++;
            }
            if (k > 0)
            {
                MyMainForm.ShowWarning(
                    "Pārrēķinot datus, tika konstatētas kļūdas.\n" +
                    "Pamatlīdzekļu skaits ar kļūdainiem datiem: " + k);
            }
        }

        /// <summary>Recalculates one asset (ItemInfo.UpdateItemToDate) with the table handler switched off; "OK" or the error text.</summary>
        public string RecalcItem(KlonsPDataSet.ITEMSRow dritem, KlonsPDataSet.ITEMS_EVENTSRow drtoinit = null)
        {
            var it = new ItemInfo();
            it.SetFromRow(dritem);
            it.SetEventToInit(drtoinit);

            Ignore_ITEMS_EVENTS_ColumnChanged++;
            try
            {
                return it.UpdateItemToDate(CurrentDate);
            }
            finally
            {
                Ignore_ITEMS_EVENTS_ColumnChanged--;
            }
        }

        /// <summary>
        /// "New asset": number and name, and optionally its acquisition as an iegeks event (acquired and put into use)
        /// with date, document, value (VALUE_C and TAX_VAL_C), categories, department and place; then recalculates,
        /// saves and selects it. There is no field for accumulated depreciation: for an asset taken over, enter it as
        /// DEPREC_C of the iegeks in the grid, or use a pienuzsk event (opening values; only as the first event).
        /// </summary>
        public void AddItem()
        {
            var fm = new FormP_Items_New();
            if(fm.ShowDialog() != DialogResult.OK) return;
            var table_items = MyData.DataSetKlonsP.ITEMS;
            var table_events = MyData.DataSetKlonsP.ITEMS_EVENTS;
            var dr_new_item = table_items.NewITEMSRow();

            Ignore_ITEMS_EVENTS_ColumnChanged++;
            try
            {
                dr_new_item.REG_NR = fm.itemsEventsData1.fITEM_REG_NR;
                dr_new_item.NAME = fm.itemsEventsData1.fITEM_NAME;
                table_items.AddITEMSRow(dr_new_item);
                if (fm.AddEvent)
                {
                    var dr_new_event = table_events.NewITEMS_EVENTSRow();

                    dr_new_event.IDIT = dr_new_item.ID;
                    dr_new_event.ITEMSRow = dr_new_item;
                    dr_new_event.XEvent = EEvent.iegeks;
                    dr_new_event.DT = fm.itemsEventsData1.fDT;
                    dr_new_event.DTREG = fm.itemsEventsData1.fDT;
                    dr_new_event.DOCNR = fm.itemsEventsData1.fDOCNR;
                    dr_new_event.VALUE_C = fm.itemsEventsData1.fVALUE_0;
                    dr_new_event.TAX_VAL_C = fm.itemsEventsData1.fVALUE_0;
                    dr_new_event.CAT1 = fm.itemsEventsData1.fCAT1;
                    dr_new_event.CATD = fm.itemsEventsData1.fCATD;
                    dr_new_event.CATT = fm.itemsEventsData1.fCATT;
                    dr_new_event.DEPARTMENT = fm.itemsEventsData1.fDEPARTMENT;
                    dr_new_event.PLACE = fm.itemsEventsData1.fPLACE;

                    table_events.AddITEMS_EVENTSRow(dr_new_event);
                }
            }
            finally
            {
                Ignore_ITEMS_EVENTS_ColumnChanged--;
            }
            RecalcItem(dr_new_item);
            SaveData();
            SelectItem(dr_new_item.ID);
            if (bsItems.Count == 1)
                CheckChildGrid();
        }

        /// <summary>
        /// "New event": kind and date from the dialog; the new row's categories, place, values etc. are filled from the
        /// asset's state at that date by the recalculation (InitFields). Not saved here.
        /// </summary>
        public void AddEvent()
        {
            if (bsItems.Current == null) return;
            var fm = new FormP_Items_NewEvent();
            var rt = fm.ShowDialog();
            if (rt != DialogResult.OK) return;
            var dr_item = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var dt = fm.Date;
            int evid = fm.EventId;
            var table = MyData.DataSetKlonsP.ITEMS_EVENTS;
            var dr_new = table.NewITEMS_EVENTSRow();
            Ignore_ITEMS_EVENTS_ColumnChanged++;
            try
            {
                dr_new.IDIT = dr_item.ID;
                dr_new.DT = dt;
                dr_new.DTREG = dt;
                dr_new.EVENT = evid;
                dr_new.DESCR = dr_new.XEvent.ToMyStringFull();
                table.AddITEMS_EVENTSRow(dr_new);
            }
            finally
            {
                Ignore_ITEMS_EVENTS_ColumnChanged--;
            }
            RecalcCurrent(dr_new);
        }

        /// <summary>
        /// "Amortizētās aizstāšanas izmaksas" (depreciated replacement cost): a capital expenditure event (kapit) from
        /// FormP_ReplacePart with VALUE_C = 0, DEPREC_C = −(part value × annual rate × months used / 12) and TAX_VAL_C =
        /// +the same: the replaced part's depreciation is written back, so the net value rises; then recalculates.
        /// </summary>
        public void ReplacePart()
        {
            if (bsItems.Current == null) return;
            var dr_item = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var fm = new FormP_ReplacePart();
            fm.InitData(dr_item.ID);
            var rt = fm.ShowDialog(MyMainForm);
            if (rt != DialogResult.OK) return;

            var dt = fm.replacePartData1.fDATE.Value;
            var table = MyData.DataSetKlonsP.ITEMS_EVENTS;

            Ignore_ITEMS_EVENTS_ColumnChanged++;
            try
            {
                var dr_new = table.NewITEMS_EVENTSRow();
                dr_new.IDIT = dr_item.ID;
                dr_new.DT = dt;
                dr_new.DTREG = dt;
                dr_new.XEvent = EEvent.kapit;
                dr_new.DESCR = fm.replacePartData1.fDescr;
                dr_new.DOCNR = fm.replacePartData1.fDoc;
                dr_new.VALUE_C = fm.replacePartData1.fValueC;
                dr_new.DEPREC_C = fm.replacePartData1.fDeprecC;
                dr_new.TAX_VAL_C = fm.replacePartData1.fTaxValueC;
                table.AddITEMS_EVENTSRow(dr_new);
                RecalcCurrent(dr_new);
            }
            finally
            {
                Ignore_ITEMS_EVENTS_ColumnChanged--;
            }
        }


        /// <summary>Event grid column → its EChColInd flag (none for columns without an editing rule).</summary>
        private EChColInd GetEventColInd(int ind)
        {
            if (ind == dgcEventsCat1.Index) return EChColInd.cat1;
            if (ind == dgcEventsCatD.Index) return EChColInd.catd;
            if (ind == dgcEventsCatT.Index) return EChColInd.catt;
            if (ind == dgcEventsPlace.Index) return EChColInd.place;
            if (ind == dgcEventsDepartment.Index) return EChColInd.department;
            if (ind == dgcEventsValue0.Index) return EChColInd.value0;
            if (ind == dgcEventsDeprec0.Index) return EChColInd.deprec0;
            if (ind == dgcEventsValueC.Index) return EChColInd.valuec;
            if (ind == dgcEventsDeprecC.Index) return EChColInd.deprecc;
            if (ind == dgcEventsSellValue.Index) return EChColInd.sellvalue;
            if (ind == dgcEventsTaxVal.Index) return EChColInd.taxvalue;
            if (ind == dgcEventsTaxValLeft.Index) return EChColInd.taxvalueleft;
            if (ind == dgcEventsTaxValC.Index) return EChColInd.taxvaluec;
            if (ind == dgcEventsMtTotal.Index) return EChColInd.mttotal;
            if (ind == dgcEventsMtUsed.Index) return EChColInd.mtused;
            return EChColInd.none;
        }

        /// <summary>Data panel row → its EChColInd flag.</summary>
        private EChColInd GetEventColInd(MyGridRowBase row)
        {
            if (row == grCat1) return EChColInd.cat1;
            if (row == grCatD) return EChColInd.catd;
            if (row == grCatT) return EChColInd.catt;
            if (row == grPlace) return EChColInd.place;
            if (row == grDepartment) return EChColInd.department;
            if (row == grValue0) return EChColInd.value0;
            if (row == grDeprec0) return EChColInd.deprec0;
            if (row == grValueC) return EChColInd.valuec;
            if (row == grDeprecC) return EChColInd.deprecc;
            if (row == grSellValue) return EChColInd.sellvalue;
            if (row == grTaxVal) return EChColInd.taxvalue;
            if (row == grTaxValLeft) return EChColInd.taxvalueleft;
            if (row == grTaxValC) return EChColInd.taxvaluec;
            if (row == grMtTotal) return EChColInd.mttotal;
            if (row == grMtUsed) return EChColInd.mtused;
            return EChColInd.none;
        }

        /// <summary>Refuses editing a code or value column the event kind doesn't own (SomeDataDefs.GetEditableFields).</summary>
        private void dgvEvents_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            var dr = dgvEvents.GetDataRow(e.RowIndex) as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr == null) return;
            var col_ind = GetEventColInd(e.ColumnIndex);
            if (col_ind == EChColInd.none) return;
            var cols_editable = SomeDataDefs.GetEditableFields(dr.XEvent);
            if (!cols_editable.HasFlag(col_ind))
            {
                e.Cancel = true;
                return;
            }
        }

        /// <summary>The same rule for the data panel (sgrEvents).</summary>
        private void sgrEvents_EditStarting(object sender, CancelEventArgs e)
        {
            if(bsItems.Current == null || bsRows.Current == null)
            {
                e.Cancel = true;
                return;
            }
            var dr = bsRows.CurrentDataRow as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr == null) return;
            var col_ind = GetEventColInd(sender as MyGridRowBase);
            if (col_ind == EChColInd.none) return;
            var cols_editable = SomeDataDefs.GetEditableFields(dr.XEvent);
            if (!cols_editable.HasFlag(col_ind))
            {
                e.Cancel = true;
                return;
            }

        }

        /// <summary>Colors a cell as "changed by this event" or resets it.</summary>
        private void MarkEventRowCell(int rownr, int colnr, bool red)
        {
            var cell = dgvEvents[colnr, rownr];
            var column = dgvEvents.Columns[colnr];
            var cell_style = column.DefaultCellStyle;
            if (red)
            {
                cell_style = new DataGridViewCellStyle(cell_style);
                cell_style.ForeColor = MyMainForm.myStyleDefs.MarkedCellFore;
                cell_style.BackColor = MyMainForm.myStyleDefs.MarkedCellBack;
            }
            cell.Style = cell_style;
        }

        /// <summary>
        /// Shows the rates (stored as fractions) in %, and marks what an event changes: non-zero change columns
        /// (VALUE_C, DEPREC_C, TAX_VAL_C), and codes, sale value and months that differ from the previous event.
        /// </summary>
        private void dgvEvents_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (e.ColumnIndex == dgcEventsRateD.Index || e.ColumnIndex == dgcEventsTaxRate.Index)
            {
                float f = (float)e.Value;
                e.Value = (f * 100.0f).ToString();
                e.FormattingApplied = true;
            }
            if(Utils.IN(e.ColumnIndex, 
                dgcEventsCat1.Index, 
                dgcEventsCatD.Index,
                dgcEventsCatT.Index,
                dgcEventsPlace.Index,
                dgcEventsDepartment.Index,
                dgcEventsValueC.Index,
                dgcEventsDeprecC.Index,
                dgcEventsSellValue.Index,
                dgcEventsMtTotal.Index,
                dgcEventsTaxValC.Index
               ))
            {
                var dr = dgvEvents.GetDataRow(e.RowIndex) as KlonsPDataSet.ITEMS_EVENTSRow;
                if (dr == null) return;
                var propname = dgvEvents.Columns[e.ColumnIndex].DataPropertyName;
                var val_cur = dr[propname];

                if (Utils.IN(e.ColumnIndex,
                    dgcEventsValueC.Index,
                    dgcEventsDeprecC.Index,
                    dgcEventsTaxValC.Index
                   ))
                {
                    MarkEventRowCell(e.RowIndex, e.ColumnIndex, (decimal)val_cur != 0.0M);
                    return;
                }

                var dr_prev = GetPrevRow(dr);
                if (dr_prev == null)
                {
                    MarkEventRowCell(e.RowIndex, e.ColumnIndex, false);
                }
                else
                {
                    var val_prev = dr_prev[propname];
                    MarkEventRowCell(e.RowIndex, e.ColumnIndex, !object.Equals(val_prev, val_cur));
                }
            }
        }

        // data panel rows that are marked: checkRedRows when different from the previous event, checkRedRows2 (the change
        // rows) when not zero
        private MyGridRowPropEditorBase[] checkRedRows = null;
        private MyGridRowPropEditorBase[] checkRedRows2 = null;

        /// <summary>Fills the two lists above (on first use).</summary>
        private void SetCheckRedRows()
        {
            checkRedRows = new MyGridRowPropEditorBase[] {grCat1, grCatD, grCatT, grPlace, grDepartment
                , grValueC ,grDeprecC, grSellValue, grTaxValC, grMtTotal};
            checkRedRows2 = new MyGridRowPropEditorBase[] {grValueC ,grDeprecC, grTaxValC};
        }

        /// <summary>The same marking for the data panel, against the previous event in the grid.</summary>
        public void CheckEventRedRows()
        {
            if (checkRedRows == null) SetCheckRedRows();
            var dr = bsRows.CurrentDataRow as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr == null) return;
            if (bsRows.Position == 0)
            {
                sgrEvents.ClearRed();
            }
            else
            {
                var dr_prev = (bsRows[bsRows.Position - 1] as DataRowView)?.Row as KlonsPDataSet.ITEMS_EVENTSRow;
                if (dr_prev == null) return;
                sgrEvents.CheckRedRows(new[] { dr_prev }, new[] { dr }, new[] { bsRows }
                    ,d =>
                    {
                        if (!checkRedRows.Contains(d)) return false;
                        if (checkRedRows2.Contains(d))
                            return (decimal)d.Value != 0.0M;
                        return d.IsRed(new[] { dr_prev }, new[] { dr }, new[] { bsRows });
                    });
            }
        }

        /// <summary>Re-marks one data panel row after editing.</summary>
        public void CheckEventRedRows(KlonsLIB.MySourceGrid.GridRows.MyGridRowPropEditorBase row)
        {
            if (row == null || !row.CheckRed) return;
            var dr = bsRows.CurrentDataRow as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr == null) return;
            if (bsRows.Position <= 0) return;
            var dr_prev = (bsRows[bsRows.Position - 1] as DataRowView)?.Row as KlonsPDataSet.ITEMS_EVENTSRow;
            if (dr_prev == null) return;
            row.CheckRedRow(new[] { dr_prev }, new[] { dr }, new[] { bsRows });
        }

        /// <summary>Shows or hides the event data panel (Ctrl+D); remembered in the params.</summary>
        public void ShowDataPanel(bool b)
        {
            sgrEvents.Visible = b;
            MyData.Params.ShowItemDataPanel = b;
            rādītPaslēptDatuPaneliToolStripMenuItem.Checked = b;
        }

        /// <summary>Shows or hides the filter panel (Ctrl+G); remembered in the params.</summary>
        public void ShowFilterPanel(bool b)
        {
            pnFilter.Visible = b;
            MyData.Params.ShowItemsFilterPanel = b;
            rādītPaslēptFiltraPaneliToolStripMenuItem.Checked = b;
        }

        private void bsItems_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckChildGrid();
        }

        private void bsRows_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckEventRedRows();
        }

        private void sgrEvents_EditEnded(object sender, EventArgs e)
        {
            var row = sender as KlonsLIB.MySourceGrid.GridRows.MyGridRowPropEditorBase;
            CheckEventRedRows(row);
        }

        // false = the event grid is not rebound when the current asset changes (EnableDetailUpdate)
        private bool detail_update_enabled = true;
        /// <summary>Binds the event grid to the current asset's events (an empty view when there is none).</summary>
        public void CheckChildGrid(bool setnull = false)
        {
            DataRowView dv = bsItems.Current as DataRowView;
            if (dv == null
                || setnull
                || dv.Row.RowState == DataRowState.Deleted
                )
            {
                //bsRows.DataSource = null;
                bsRows.DataSource = new DataView(MyData.DataSetKlonsP.ITEMS_EVENTS, null, null, DataViewRowState.None);
                dgvEvents.Enabled = false;
            }
            else
            {
                if (!detail_update_enabled) return;

                DataView dv1 = dv.CreateChildView(dv.Row.Table.ChildRelations[0]);
                dgvEvents.Enabled = true;
                bsRows.DataSource = dv1;
            }
        }

        /// <summary>Switches the rebinding of the event grid on or off (off: the grid is emptied).</summary>
        public void EnableDetailUpdate(bool b)
        {
            detail_update_enabled = b;
            CheckChildGrid(!b);
        }

        /// <summary>
        /// Sets the list date: saves, then recalculates all assets as of <paramref name="dt"/>, so the list (T* columns),
        /// its filter and the event snapshots show the state at that date.
        /// </summary>
        public void SetDate(DateTime dt)
        {
            if (!SaveData()) return;
            CurrentDate = dt;
            filterData1.fDATE1 = dt;
            var dts = Utils.DateToString(dt);
            if (tbDate.Text != dts) tbDate.Text = dts;
            if (bsItems.Count == 0) return;
            RecalcAll();
            CheckChildGrid();
        }

        private void dgvItems_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex == dgcItemsState.Index)
            {
                if (e.Value == null || e.Value == DBNull.Value) return;
                int ist = (int)e.Value;
                EState est = (EState)ist;
                e.Value = est.ToMyString();
                e.FormattingApplied = true;
            }
        }

        private void myDataGridView1_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if(e.ColumnIndex == dgcFilterDate.Index)
            {
                Utils.DGVParseDateCell(e);
            }
        }

        private void dgvItems_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex == -1 || e.RowIndex == dgvItems.NewRowIndex || e.ColumnIndex == -1) return;
            var o = dgvItems[e.ColumnIndex, e.RowIndex].Value;
            if (o == null || o == DBNull.Value) return;
            if (e.ColumnIndex == dgcItemsCat1.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCat1Name(id);
                return;
            }
            if (e.ColumnIndex == dgcItemsCatD.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCatDName(id);
                return;
            }
            if (e.ColumnIndex == dgcItemsCatT.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCatTName(id);
                return;
            }
            if (e.ColumnIndex == dgcItemsDepartment.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetDepName(id);
                return;
            }
            if (e.ColumnIndex == dgcItemsPlace.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetPlaceName(id);
                return;
            }
        }

        private void dgvEvents_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex == -1 || e.RowIndex == dgvEvents.NewRowIndex || e.ColumnIndex == -1) return;
            var o = dgvEvents[e.ColumnIndex, e.RowIndex].Value;
            if (o == null || o == DBNull.Value) return;
            if (e.ColumnIndex == dgcEventsCat1.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCat1Name(id);
                return;
            }
            if (e.ColumnIndex == dgcEventsCatD.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCatDName(id);
                return;
            }
            if (e.ColumnIndex == dgcEventsCatT.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetCatTName(id);
                return;
            }
            if (e.ColumnIndex == dgcEventsDepartment.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetDepName(id);
                return;
            }
            if (e.ColumnIndex == dgcEventsPlace.Index)
            {
                int id = (int)o;
                e.ToolTipText = DataTasks.GetPlaceName(id);
                return;
            }
        }

        /// <summary>
        /// Applies the filter panel: the date (recalculates if changed), state (active = TSTATE OK or NotUsed, i.e. not
        /// disposed, no error, not before the first event; errors), and codes. Filters work on the T* columns, i.e. on the
        /// state at the list date. For category, department and place a "group" code (GROUP = 1) matches all codes
        /// starting with it; depreciation and tax categories are compared exactly.
        /// </summary>
        public void DoFilter()
        {
            if (!filterData1.fDATE1.HasValue) return;
            if (CurrentDate != filterData1.fDATE1.Value)
                SetDate(filterData1.fDATE1.Value);

            string fs = "";
            if (filterData1.fSTATE != null && filterData1.fSTATE.Value > 0)
            {
                var fs1 = "";
                if (filterData1.fSTATE.Value == 1)
                    fs1 = "TSTATE IN (0, 2)";
                else
                    fs1 = "TSTATE = 4";
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }
            if (filterData1.fCAT1 != null)
            {
                string fs1 = "";
                var drf = MyData.DataSetKlonsP.CAT1.FindByID(filterData1.fCAT1.Value);
                if (drf.GROUP == 0)
                {
                    fs1 = "TCAT1=" + filterData1.fCAT1.Value;
                }
                else
                {
                    fs1 = $"Parent(FK_ITEMS_TCAT1).CODE LIKE '{drf.CODE}*'";
                }
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }
            if (filterData1.fCATD != null)
            {
                var fs1 = "TCATD=" + filterData1.fCATD.Value;
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }
            if (filterData1.fCATT != null)
            {
                var fs1 = "TCATT=" + filterData1.fCATT.Value;
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }
            if (filterData1.fDEPARTMENT != null)
            {
                string fs1 = "";
                var drf = MyData.DataSetKlonsP.DEPARTMENTS.FindByID(filterData1.fDEPARTMENT.Value);
                if (drf.GROUP == 0)
                {
                    fs1 = "TDEPARTMENT=" + filterData1.fDEPARTMENT.Value;
                }
                else
                {
                    fs1 = $"Parent(FK_ITEMS_TDEPARTMENT).CODE LIKE '{drf.CODE}*'";
                }
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }
            if (filterData1.fPLACE != null)
            {
                string fs1 = "";
                var drf = MyData.DataSetKlonsP.PLACES.FindByID(filterData1.fPLACE.Value);
                if (drf.GROUP == 0)
                {
                    fs1 = "TPLACE=" + filterData1.fPLACE.Value;
                }
                else
                {
                    fs1 = $"Parent(FK_ITEMS_TPLACE).CODE LIKE '{drf.CODE}*'";
                }
                fs = fs == "" ? fs1 : fs + " AND (" + fs1 + ")";
            }

            if (fs == "")
                bsItems.RemoveFilter();
            else if (bsItems.Filter != fs)
                bsItems.Filter = fs;
            CheckChildGrid();
        }

        /// <summary>Applies the filter after each edit; the date is required.</summary>
        private void dgvFilter_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (!filterData1.fDATE1.HasValue)
            {
                MyMainForm.ShowWarning("Janorāda aprēķina datums.");
                return;
            }
            DoFilter();
        }

        /// <summary>The filter date can't be cleared.</summary>
        private void dgvFilter_CellValidating(object sender, DataGridViewCellValidatingEventArgs e)
        {
            if (e.ColumnIndex == dgcFilterDate.Index)
            {
                if (e.FormattedValue == null || e.FormattedValue == DBNull.Value)
                {
                    e.Cancel = true;
                    return;
                }
            }
        }

        /// <summary>Enter in the date box sets the list date (years 1900–2100 only).</summary>
        private void tbDate_KeyDown(object sender, KeyEventArgs e)
        {
            if(e.KeyCode == Keys.Return)
            {
                DateTime dt;
                if (tbDate.Text == "" || !Utils.StringToDate(tbDate.Text, out dt) 
                    || dt.Year < 1900 || dt.Year > 2100)
                {
                    MyMainForm.ShowWarning("Jānorāda korekts datums.");
                    tbDate.Text = Utils.DateToString(CurrentDate);
                    return;
                }
                SetDate(dt);
            }
        }

        /// <summary>Ctrl+D data panel, Ctrl+G filter panel, Ctrl+F search.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.D))
            {
                ShowDataPanel(!sgrEvents.Visible);
                return true;
            }
            if (keyData == (Keys.Control | Keys.G))
            {
                ShowFilterPanel(!pnFilter.Visible);
                return true;
            }
            if (keyData == (Keys.Control | Keys.F))
            {
                ShowSearchForm();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void ShowSearchForm()
        {
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            FormP_Search.Show(DoSearch, this);
        }

        /// <summary>Ctrl+F search: next asset whose number equals the text or whose name contains it (name case-insensitive, number exact).</summary>
        public void DoSearch(string text, FormP_Search.ESerchDirection dir)
        {
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var stext = text.ToLower();
            int pos = dir == FormP_Search.ESerchDirection.FromTop ? -1 : bsItems.Position;
            int step = dir == FormP_Search.ESerchDirection.Up ? -1 : 1;
            pos += step;
            while(pos >= 0 && pos < bsItems.Count)
            {
                var dr = (bsItems[pos] as DataRowView).Row as KlonsPDataSet.ITEMSRow;
                if (dr.REG_NR == text || (dr.NAME != null && dr.NAME.ToLower().Contains(stext)))
                {
                    bsItems.Position = pos;
                    return;
                }
                pos += step;
            }
        }

        private void bindingNavigatorAddNewItem_Click(object sender, EventArgs e)
        {
            if (bnNav.BindingSource == bsRows)
            {
                AddEvent();
            }
            if (bnNav.BindingSource == bsItems)
            {
                AddItem();
            }
        }

        private void bindingNavigatorDeleteItem_Click(object sender, EventArgs e)
        {
            DeleteCurrent();
        }

        private void tsbInfo_Click(object sender, EventArgs e)
        {
            var msg = string.Format("Pamatlīdzekļi: {0}\nNotikumi: {1}",
                bsItems.GetStats(),
                bsRows.GetStats());
            MyMainForm.ShowInfo(msg);

            /*
            var sb = new StringBuilder();
            sb.AppendLine(msg);
            sb.AppendLine(MyData.DataSetKlonsP.ITEMS.GetChangesAsString(0));
            MyMainForm.ShowInfo(sb.ToString());
            */
        }

        /// <summary>Monthly statement of the current asset up to the list date (FormP_RepMT).</summary>
        private void MakeReportMT()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var it = new ItemInfo();
            it.SetFromRow(dr);
            var rt = it.MakeReport_MT(DateTime.MinValue, CurrentDate);
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            var fm = MyMainForm.ShowForm(typeof(FormP_RepMT)) as FormP_RepMT;
            fm.SetItemDataMt(it, CurrentDate);
        }

        /// <summary>Yearly statement of the current asset (FormP_RepMT): rows on 31 December up to the list date's year, as the header says.</summary>
        private void MakeReportYR()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var it = new ItemInfo();
            it.SetFromRow(dr);
            var rt = it.MakeReport_YR(DateTime.MinValue, CurrentDate);
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            var fm = MyMainForm.ShowForm(typeof(FormP_RepMT)) as FormP_RepMT;
            fm.SetItemDataYr(it, new DateTime(CurrentDate.Year, 12, 31));
        }

        /// <summary>Asset card as a table: events with yearly depreciation rows (FormPRep_ItemMovement).</summary>
        private void MakeReportYRMergedTable()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var it = new ItemInfo();
            it.SetFromRow(dr);
            var rt = it.MakeReportYrMerged(DateTime.MinValue, CurrentDate);
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            var fm = MyMainForm.ShowForm(typeof(FormPRep_ItemMovement)) as FormPRep_ItemMovement;
            fm.SetItemDataYr(it, new DateTime(CurrentDate.Year, 12, 31));
        }

        /// <summary>Printed asset card of the current asset: menu "Izdruka 1" = ReportP_Kartina_2, "Izdruka 2" = _1, "Izdruka 3" (with tax) = _4.</summary>
        private void MakeReportYRMergedPrint(int repnr)
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var it = new ItemRepInfo();
            it.SetFromRow(dr);
            var rt = it.MakeReportYrMerged(DateTime.MinValue, CurrentDate);
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            it.SetSFields();
            it.FormatDescr();

            ReportViewerData rd = new ReportViewerData();
            if (repnr == 1)
                rd.FileName = "ReportP_Kartina_1";
            else if (repnr == 2)
                rd.FileName = "ReportP_Kartina_2";
            else
                rd.FileName = "ReportP_Kartina_4";
            rd.Sources["DataSet1"] = it.GetEventRepList();
            rd.Sources["DataSetItem"] = new List<ItemRepInfo>() { it };
            rd.AddReportParameters(
                new string[]
                {
                    "PCompany", MyData.Params.CompNameX,
                    "PDate", Utils.DateToString(CurrentDate),
                    "PIDIT", "0"
                });
            MyMainForm.ShowReport(rd);

        }

        /// <summary>Printed cards (ReportP_Kartina_2x) for all assets in the filtered list; stops at the first asset with errors.</summary>
        private void MakeReportYRMergedPrintSelected()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0)
            {
                MyMainForm.ShowWarning("Nav atlasīti pamatlīdzekļi.");
                return;
            }
            var list_it = new List<ItemRepInfo>();
            var dic_it = new Dictionary<int, ItemRepInfo>();
            foreach(var bsit in bsItems)
            {
                var dr = (bsit as DataRowView).Row as KlonsPDataSet.ITEMSRow;
                var it = new ItemRepInfo();
                it.SetFromRow(dr);
                var rt = it.MakeReportYrMerged(DateTime.MinValue, CurrentDate);
                if (rt != "OK")
                {
                    rt = $"Pamatlīdzeklis:[{dr.REG_NR.Nz()}]:\n{rt}";
                    MyMainForm.ShowWarning(rt);
                    return;
                }
                it.SetSFields();
                it.FormatDescr();
                list_it.Add(it);
                dic_it[it.IdIt] = it;
            }

            ReportViewerData rd = new ReportViewerData();
            rd.FileName = "ReportP_Kartina_2x";
            rd.Sources["DataSet1"] = list_it;
            rd.AddReportParameters(
                new string[]
                {
                    "PCompany", MyData.Params.CompNameX,
                    "PDate", Utils.DateToString(CurrentDate)
                });
            rd.OnSubreport = p =>
            {
                int idit = int.Parse(p.Parameters["PIDIT"].Values[0]);
                var itc = dic_it[idit];
                p.DataSources.Add(new ReportDataSource("DataSetItem", new[] { itc }));
                p.DataSources.Add(new ReportDataSource("DataSet1", itc.GetEventRepList()));
            };
            MyMainForm.ShowReport(rd);

        }

        /// <summary>Per-asset tax depreciation by years for the current asset (ReportP_NodNolPL_1).</summary>
        private void MakeReportTaxDeprec()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0 || bsItems.Current == null) return;
            var dr = bsItems.CurrentDataRow as KlonsPDataSet.ITEMSRow;
            var it = new ItemRepInfo();
            it.SetFromRow(dr);
            var rt = it.MakeReport_YR(DateTime.MinValue, CurrentDate);
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }

            ReportViewerData rd = new ReportViewerData();
            rd.FileName = "ReportP_NodNolPL_1";
            rd.Sources["dsItem"] = new List<ItemRepInfo>() { it };
            rd.Sources["dsEvents"] = it.GetEventRepList(); ;
            rd.AddReportParameters(
                new string[]
                {
                    "PCompany", MyData.Params.CompNameX
                });
            MyMainForm.ShowReport(rd);
        }

        /// <summary>The same for all assets in the filtered list (ReportP_NodNolPL_1x).</summary>
        private void MakeReportTaxDeprecSelected()
        {
            if (!SaveData()) return;
            if (bsItems.Count == 0)
            {
                MyMainForm.ShowWarning("Nav atlasīti pamatlīdzekļi.");
                return;
            }
            var list_it = new List<ItemRepInfo>();
            var dic_it = new Dictionary<int, ItemRepInfo>();
            foreach (var bsit in bsItems)
            {
                var dr = (bsit as DataRowView).Row as KlonsPDataSet.ITEMSRow;
                var it = new ItemRepInfo();
                it.SetFromRow(dr);
                var rt = it.MakeReport_YR(DateTime.MinValue, CurrentDate);
                if (rt != "OK")
                {
                    rt = $"Pamatlīdzeklis:[{dr.REG_NR.Nz()}]:\n{rt}";
                    MyMainForm.ShowWarning(rt);
                    return;
                }
                list_it.Add(it);
                dic_it[it.IdIt] = it;
            }

            ReportViewerData rd = new ReportViewerData();
            rd.FileName = "ReportP_NodNolPL_1x";
            rd.Sources["DataSet1"] = list_it;
            rd.AddReportParameters(
                new string[]
                {
                    "PCompany", MyData.Params.CompNameX
                });
            rd.OnSubreport = p =>
            {
                int idit = int.Parse(p.Parameters["PIDIT"].Values[0]);
                var itc = dic_it[idit];
                p.DataSources.Add(new ReportDataSource("dsItem", new[] { itc }));
                p.DataSources.Add(new ReportDataSource("dsEvents", itc.GetEventRepList()));
            };
            MyMainForm.ShowReport(rd);

        }

        private void pārrēķinātToolStripMenuItem_Click(object sender, EventArgs e)
        {
            RecalcCurrent();
        }
        private void jaunsPamatlīdzeklisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AddItem();
        }
        private void jaunsNotikumsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            AddEvent();
        }
        private void amortizētāsAizstāšanasIzmaksasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ReplacePart();
        }
        private void meklētPamatlīdzekliToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowSearchForm();
        }
        private void rādītPaslēptDatuPaneliToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowDataPanel(!sgrEvents.Visible);
        }

        private void rādītPaslēptFiltraPaneliToolStripMenuItem_Click(object sender, EventArgs e)
        {
            ShowFilterPanel(!pnFilter.Visible);
        }

        private void aprēķinaIzklāstsPaMēnešiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MakeReportMT();
        }

        private void aprēķinaIzklāstsPaGadiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MakeReportYR();
        }

        private void miKartiņaTabula_Click(object sender, EventArgs e)
        {
            MakeReportYRMergedTable();
        }

        // Print menus run inside ReportHelperF.CheckForErrors (errors shown instead of thrown).
        private void izdruka1ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportYRMergedPrint(2);
            });
        }

        private void izdruka2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportYRMergedPrint(1);
            });
        }
        private void izdruka3ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportYRMergedPrint(3);
            });
        }

        private void izdruka1VisiemToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportYRMergedPrintSelected();
            });
        }

        private void nolietojumsNodokļaVajadzībāmToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportTaxDeprec();
            });
        }

        private void nolietojumsNodokļaVajadzībāmToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                MakeReportTaxDeprecSelected();
            });
        }

    }
}
