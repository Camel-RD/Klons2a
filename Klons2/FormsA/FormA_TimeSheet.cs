using System;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using KlonsA.Classes;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using KlonsLIB.Forms;

namespace KlonsA.Forms
{
    /// <summary>
    /// Work-time sheet for a month: for each person-position (one TIMESHEET_LISTS_R row) a block of grid rows, plan,
    /// plan night, fact, night and overtime, with hours/day codes for every day, filled from the plan and the person's events and checked against them
    /// (DataTasks.CheckDarbaLaiksEvents).
    /// </summary>
    public partial class FormA_TimeSheet : MyFormBaseF
    {
        /// <summary>Builds the form: grid styles and default day headers.</summary>
        public FormA_TimeSheet()
        {
            InitializeComponent();
            CheckMyFontAndColors();

            dgvLapa.AutoGenerateColumns = false;
            myStyleDefs1.MakeStyles(dgvLapa);
            MakeColumnHeaders(CalendarMonth);
            tslPeriod.Text = DataLoader.GetPeriodStr();
            //RefreshHeaderFont();
        }

        /// <summary>
        /// Calendar of the shown month (weekdays, holidays) for the column headers and reports.
        /// </summary>
        public CalendarMonthInfo CalendarMonth = null;

        /// <summary>
        /// Hooks TIMESHEET column changes and shows the current timesheet.
        /// </summary>
        private void Form_TimeSheet_Load(object sender, EventArgs e)
        {
            SetupToolStrips();

            IsLoading = false;
            MyData.DataSetKlonsA.TIMESHEET.ColumnChanged += TIMESHEET_ColumnChanged;
            SetCurrentList();
            CheckSave();
        }

        /// <summary>
        /// Applies the form font to the grid and its day styles.
        /// </summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            dgvLapa.DefaultCellStyle.Font = Font;
            dgvLapa.ColumnHeadersDefaultCellStyle.Font = Font;
            myStyleDefs1.HeaderHolyDay.Font = Font;
            myStyleDefs1.HeaderWeekEnd.Font = Font;
            myStyleDefs1.HolyDay.Font = Font;
            myStyleDefs1.SickDay.Font = Font;
            myStyleDefs1.FreeDay.Font = Font;
            myStyleDefs1.Vacation.Font = Font;
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>Unhooks the TIMESHEET handler.</summary>
        private void Form_TimeSheet_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsA.TIMESHEET.ColumnChanged -= TIMESHEET_ColumnChanged;
        }

        private int disableColumnChangedEvent = 0;
        /// <summary>
        /// Re-entry guard around TIMESHEET_ColumnChangedA (its own changes don't trigger it again).
        /// </summary>
        private void TIMESHEET_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (disableColumnChangedEvent < 0) disableColumnChangedEvent = 0;
            if (disableColumnChangedEvent > 0) return;

            disableColumnChangedEvent++;
            TIMESHEET_ColumnChangedA(sender, e);
            disableColumnChangedEvent--;
        }

        /// <summary>
        /// A day's hours changed: recompute the row total K1. K1 changed: a total typed into a fact row is spread over its
        /// days (SpreadHours). The handler sees K1 changes of every TIMESHEET row (FormA_Plan, DataTasks set K1 = the day
        /// sum), so it spreads only when the changed row is the grid's current fact row and K1 differs from the day sum,
        /// i.e. a new total was typed.
        /// </summary>
        private void TIMESHEET_ColumnChangedA(object sender, DataColumnChangeEventArgs e)
        {
            var dr = e.Row as KlonsADataSet.TIMESHEETRow;
            var k1 = MyData.DataSetKlonsA.TIMESHEET.V1Column.Ordinal;
            var k2 = MyData.DataSetKlonsA.TIMESHEET.V31Column.Ordinal;
            if (k1 <= e.Column.Ordinal && e.Column.Ordinal <= k2)
            {
                RefreshK1(dr);
                return;
            }

            if (e.Column == MyData.DataSetKlonsA.TIMESHEET.K1Column)
            {
                var jr = bsLapa2.Current as TimeSheetJoinViewRow;
                if (jr?.RowSet?.Fact?.XRow == dr && dr.K1 != dr.SumV())
                    SpreadHours(dr.K1);
                RefreshK1(dr);
                return;
            }
        }

        /// <summary>
        /// K1 = sum of the row's day hours.
        /// </summary>
        private void RefreshK1(KlonsADataSet.TIMESHEETRow dr)
        {
            var sum = dr.SumV();
            if (dr.K1 != sum)
            {
                dr.K1 = sum;
                RefreshCell(dr, dgcK1.Index);
            }
        }

        /// <summary>Puts the timesheet picker into the toolbar.</summary>
        private void SetupToolStrips()
        {
            InsertInToolStrip(toolStrip1, cbLapuSar, 1);
        }

        /// <summary>
        /// Moves to the timesheet with this ID.
        /// </summary>
        public void SelectSheet(int id)
        {
            for (int i = 0; i < bsLapuSar.Count; i++)
            {
                var dr = (bsLapuSar[i] as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;
                if (dr.ID == id)
                {
                    bsLapuSar.Position = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Navigator delete: asks first. Not hooked up (the form has no bnavLapa).
        /// </summary>
        private void bnavLapa_ItemDeleting(object sender, CancelEventArgs e)
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow || !AskCanDelete())
                e.Cancel = true;
        }

        /// <summary>Grid delete: asks first. Not hooked up, and row deletion is off in the grid; the toolbar deletes a whole
        /// person-position.</summary>
        private void dgvLapa_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        /// <summary>Red save icon while there are unsaved changes.</summary>
        private void SetSaveButton(bool red)
        {
            if (red)
                tsbSave.Image = global::KlonsF.Properties.Resources.Save2;
            else
                tsbSave.Image = global::KlonsF.Properties.Resources.Save1;
        }

        /// <summary>
        /// Ends edits, assigns real IDs (DataTasks.SetNewIDs) and saves.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvLapa.EndEditX()) return false;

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

        /// <summary>Updates the save icon.</summary>
        private void CheckSave()
        {
            SetSaveButton(myAdapterManager1.HasChanges());
        }

        /// <summary>Saves when the grid reports changes.</summary>
        private void dgvLapa_MyCheckForChanges(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>Saves.</summary>
        private void tsbSave_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>Updates the save icon.</summary>
        private void bsLapa_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Re-applies the header styles of holiday and weekend columns. Not called (the constructor's call is commented out).
        /// </summary>
        public void RefreshHeaderFont()
        {
            var cs1 = new DataGridViewCellStyle(dgvLapa.ColumnHeadersDefaultCellStyle);
            cs1.BackColor = Color.Green;
            cs1.ForeColor = Color.White;

            var cs2 = new DataGridViewCellStyle(dgvLapa.ColumnHeadersDefaultCellStyle);
            cs2.BackColor = Color.DarkGoldenrod;
            cs2.ForeColor = Color.White;

            int nr1 = dgcV1.Index;

            for (int i = nr1; i < nr1 + 31; i++)
            {
                var col = dgvLapa.Columns[i];
                if (col.HeaderCell.Style.BackColor == cs1.BackColor)
                {
                    col.HeaderCell.Style = cs1;
                }
                if (col.HeaderCell.Style.BackColor == cs2.BackColor)
                {
                    col.HeaderCell.Style = cs2;
                }
            }
        }

        /// <summary>
        /// Day column headers "weekday\nday"; days beyond the month hidden; holiday and weekend headers coloured.
        /// </summary>
        public void MakeColumnHeaders(CalendarMonthInfo calmt)
        {
            int nr1 = dgcV1.Index, d1;
            string s;

            if (calmt == null || myStyleDefs1.HeaderHolyDay == null)
            {
                for (int i = nr1; i < nr1 + 31; i++)
                {
                    var col = dgvLapa.Columns[i];
                    col.HeaderText = (i - nr1 + 1).ToString();
                    col.Visible = true;
                }
                return;
            }

            string[] daystr = SomeDataDefs.GetDaysStr(calmt.WeekDays);

            for (int i = nr1; i < nr1 + 31; i++)
            {
                var col = dgvLapa.Columns[i];
                s = daystr[i - nr1] + "\n" + (i - nr1 + 1);
                d1 = calmt.WeekDays[i - nr1];
                if (d1 == -1)
                    s = "";
                col.Visible = d1 != -1;
                col.HeaderText = s;
                if (calmt.HolyDays[i - nr1] == EHolyDay.Holiday)
                {
                    col.HeaderCell.Style = myStyleDefs1.HeaderHolyDay;
                        
                }
                else if (Utils.IN(d1, 6, 7))
                {
                    col.HeaderCell.Style = myStyleDefs1.HeaderWeekEnd;
                }
                else
                {
                    col.HeaderCell.Style = dgvLapa.ColumnHeadersDefaultCellStyle;
                }

            }
        }

        /// <summary>
        /// Timesheet picker text: "YYYY.MM nr. description".
        /// </summary>
        private void cbLapuSar_Format(object sender, ListControlConvertEventArgs e)
        {
            var drv = e.ListItem as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.TIMESHEET_LISTSRow;
            if (dr == null) return;
            if (dr.RowState == DataRowState.Deleted || dr.RowState == DataRowState.Detached)
                e.Value = "?";
            else
                e.Value = string.Format("{0}.{1:00} {2}. {3}",dr.YR, dr.MT, dr.SNR, dr.DESCR.Nz());
        }

        private bool SkipSetCurrentList = false;

        /// <summary>
        /// While a new timesheet is being created (FormA_TimeSheets) the list isn't rebuilt; DoAfterAddNewList rebuilds it.
        /// </summary>
        public void DoBeforeAddNewList()
        {
            SkipSetCurrentList = true;
        }

        /// <summary>Ends DoBeforeAddNewList and rebuilds the grid.</summary>
        public void DoAfterAddNewList()
        {
            SkipSetCurrentList = false;
            SetCurrentList();
        }

        /// <summary>
        /// Builds the grid for the current timesheet (DLJoinView.MakeList, then the event check, which may change day codes,
        /// show errors and saves) and the calendar headers.
        /// </summary>
        public void SetCurrentList()
        {
            if(SkipSetCurrentList) return;

            if (bsLapuSar.Current == null)
            {
                dlJoinView1.ClearList();
                CalendarMonth = null;
                return;
            }
            var drv = bsLapuSar.Current as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.TIMESHEET_LISTSRow;
            if (dr == null) return;
            MakeList(dr);

            int yr = dr.YR;
            int mt = dr.MT;

            CalendarMonth = new CalendarMonthInfo(yr, mt);

            MakeColumnHeaders(CalendarMonth);
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>Another timesheet: rebuilds the grid.</summary>
        private void bsLapuSar_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            SetCurrentList();
        }


        /// <summary>
        /// Same value in this column as in the row above.
        /// </summary>
        bool IsTheSameCellValue(int column, int row)
        {
            if (row < 1 || row >= dgvLapa.Rows.Count) return false;
            DataGridViewCell cell1 = dgvLapa[column, row];
            DataGridViewCell cell2 = dgvLapa[column, row - 1];
            if (cell1.Value == null || cell2.Value == null) return false;
            if (cell1.Value.ToString() == cell2.Value.ToString()) return true;
            return false;
        }

        /// <summary>
        /// Same values in both columns as in the row above.
        /// </summary>
        bool IsTheSameCellValue(int column, int column2, int row)
        {
            if (row < 1 || row >= dgvLapa.Rows.Count) return false;
            DataGridViewCell cell1 = dgvLapa[column, row];
            DataGridViewCell cell2 = dgvLapa[column, row - 1];
            if (cell1.Value == null || cell2.Value == null) return false;
            if (cell1.Value.ToString() != cell2.Value.ToString()) return false;

            cell1 = dgvLapa[column2, row];
            cell2 = dgvLapa[column2, row - 1];
            if (cell1.Value == null || cell2.Value == null) return false;
            if (cell1.Value.ToString() != cell2.Value.ToString()) return false;
            return true;
        }

        /// <summary>
        /// Row's index within the block of rows with the same values in both columns (0 = first).
        /// </summary>
        int GetPositionInGroup(int column, int column2, int row)
        {
            if(row < 0 || row >= dgvLapa.Rows.Count) return -1;
            if(row == 0) return 0;
            var cell1 = dgvLapa[column, row];
            var cell1a = dgvLapa[column2, row];
            int k = row;
            while (true)
            {
                k--;
                var cell2 = dgvLapa[column, k];
                var cell2a = dgvLapa[column2, k];
                if (!object.Equals(cell1.Value, cell2.Value) ||
                    !object.Equals(cell1a.Value, cell2a.Value))
                    return row - k - 1;
                if(k == 0)
                    return row;
            }
        }

        /// <summary>
        /// Name and number columns: no line between rows of the same person-position.
        /// </summary>
        private void dataGridView_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (e.ColumnIndex != dgcTitle.Index &&
                e.ColumnIndex != dgcSNRX.Index) return;

            e.AdvancedBorderStyle.Bottom = IsTheSameCellValue(dgcIDX.Index, e.ColumnIndex, e.RowIndex + 1) ?
                DataGridViewAdvancedCellBorderStyle.None :
                dgvLapa.AdvancedCellBorderStyle.Top;

        }

        /// <summary>
        /// Fills the grid (DLJoinView) and runs the event check.
        /// </summary>
        public void MakeList(KlonsADataSet.TIMESHEET_LISTSRow dr_sar)
        {
            dlJoinView1.MakeList(dr_sar);
            CheckEvents();
        }

        /// <summary>
        /// Edit dialog for the current person-position (DLJoinView.EditCurrent); if person, position or plan changed,
        /// hours and day codes are filled again from plan and events, else only checked.
        /// </summary>
        private void EditCurrent()
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow) return;
            var jr = dgvLapa.CurrentRow.DataBoundItem as TimeSheetJoinViewRow;
            if (jr == null) return;
            var fm = new FormA_TimeSheetEdit();
            var prs = TypeDescriptor.GetProperties(jr);
            var id = jr.XObj.IDX;

            var table_sar_r = MyData.DataSetKlonsA.TIMESHEET_LISTS_R;
            var dr_sar_r = table_sar_r.FindByID(id);

            int snr = dr_sar_r.SNR;
            int idp = dr_sar_r.IDP;
            int idam = dr_sar_r.IDAM;
            int idpl = dr_sar_r.IDPL;
            bool plind = dr_sar_r.XPlanType == EPlanType.Individual;
            bool cur_plind = plind;
            bool night = dr_sar_r.NIGHT == 1;
            bool overtime = dr_sar_r.OVERTIME == 1;

            int old_snr = snr;
            int old_idp = idp;
            int old_idam = idam;
            int old_idpl = idpl;

            bool ret = fm.Execute(false, id, out snr, out idp, out idam, out idpl, out plind, out night, out overtime);
            if (ret == false) return;

            var er = jr.EditCurrent(snr, idp, idam, idpl, plind, night, overtime);
            if(er != "OK")
            {
                MyMainForm.ShowWarning(er);
                return;
            }

            if (old_idp != idp || old_idam != idam || old_idpl != idpl)
            {
                CheckEvents(dr_sar_r.ID, true, true);
            }
            else
            {
                CheckEvents(dr_sar_r.ID);
            }
            RefreshRowSet(id);
        }


        /// <summary>
        /// Any plan day rows for the timesheet's month?
        /// </summary>
        private bool HasAnyTimePlan(KlonsADataSet.TIMESHEET_LISTSRow row)
        {
            var rr = MyData.DataSetKlonsA.TIMESHEET.WhereX(d =>
            {
                return d.YR == row.YR && d.MT == row.MT &&
                (d.XKind1 == EKind1.PlanGroupDay || d.XKind1 == EKind1.PlanIndividualDay);
            });
            return rr.FirstOrDefault() != null;
        }

        /// <summary>
        /// Plan day rows of plan <paramref name="plid"/> for the month?
        /// </summary>
        private bool HasTimePlan(KlonsADataSet.TIMESHEET_LISTSRow row, int plid)
        {
            var rr = MyData.DataSetKlonsA.TIMESHEET.WhereX(d =>
            {
                return d.YR == row.YR && d.MT == row.MT &&
                (d.XKind1 == EKind1.PlanGroupDay || d.XKind1 == EKind1.PlanIndividualDay) &&
                (!d.IsIDPNull() && d.IDP == plid);
            });
            return rr.FirstOrDefault() != null;
        }

        /// <summary>
        /// Adds a person-position (needs a plan for the month; DLJoinView.AddNew), then fills hours and day codes from plan
        /// and events.
        /// </summary>
        private void AddNew()
        {
            if (bsLapuSar.Current == null) return;
            var dr_sar = (bsLapuSar.Current as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;
            var id = dr_sar.ID;

            if (!HasAnyTimePlan(dr_sar))
            {
                MyMainForm.ShowWarning("Mēnesim nav izveidots darba laika plāns");
                return;
            }
            
            var fm = new FormA_TimeSheetEdit();

            int new_id = 0;
            int snr = 1;
            int idp = -1;
            int idam = -1;
            int idpl = -1;
            bool plind = false;
            bool night = false;
            bool overtime = false;

            bool ret = fm.Execute(true, id, out snr, out idp, out idam, out idpl, out plind, out night, out overtime);
            if (ret == false) return;

            if (!HasTimePlan(dr_sar, idpl))
            {
                MyMainForm.ShowWarning("Mēnesim nav izveidots darba laika plāns");
                return;
            }

            var er = dlJoinView1.AddNew(dr_sar, out new_id, snr, idp, idam, idpl, plind, night, overtime);
            if (er != "OK")
            {
                MyMainForm.ShowWarning(er);
                return;
            }
            CheckEvents(new_id, true, true);
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>
        /// Deletes the current person-position's rows (DLJoinView.DeleteRowSet) and saves.
        /// </summary>
        public void DeleteCurrent()
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow) return;
            var jr = dgvLapa.CurrentRow.DataBoundItem as TimeSheetJoinViewRow;
            if (jr == null) return;
            jr.DeleteRowSet();
            SaveData();
        }


        /// <summary>Edits the current person-position.</summary>
        private void tsbEdit_Click(object sender, EventArgs e)
        {
            EditCurrent();
        }

        /// <summary>Adds a person-position.</summary>
        private void tsbNew_Click(object sender, EventArgs e)
        {
            AddNew();
        }

        /// <summary>Deletes the current person-position after asking.</summary>
        private void tsbDelete_Click(object sender, EventArgs e)
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow || !AskCanDelete()) return;
            DeleteCurrent();
        }

        /// <summary>
        /// Grid row index of a view row, -1 if not shown.
        /// </summary>
        public int FindRow(JoinViewRow jr)
        {
            if (jr == null) return -1;
            try
            {
                for (int i = 0; i < bsLapa2.Count; i++)
                    if (bsLapa2[i] == jr) return i;
            }
            catch (Exception)
            {
            }
            return -1;
        }

        /// <summary>
        /// Grid row index of a TIMESHEET row, -1 if not shown.
        /// </summary>
        public int FindRow(DataRow dr)
        {
            if (dr == null) return -1;
            try
            {
                for (int i = 0; i < bsLapa2.Count; i++)
                    if ((bsLapa2[i] as JoinViewRow)?.BaseRow?.Row == dr) return i;
            }
            catch (Exception)
            {
            }
            return -1;
        }

        /// <summary>
        /// Repaints a day cell of a view row.
        /// </summary>
        public void RefreshCell(JoinViewRow jr, int daynr)
        {
            int rownr = FindRow(jr);
            if (rownr == -1) return;
            dgvLapa.InvalidateCell(dgcV1.Index + daynr - 1, rownr);
        }

        /// <summary>
        /// Repaints a cell of a TIMESHEET row.
        /// </summary>
        public void RefreshCell(DataRow dr, int colnr)
        {
            int rownr = FindRow(dr);
            if (rownr == -1) return;
            dgvLapa.InvalidateCell(colnr, rownr);
        }

        /// <summary>
        /// Repaints all rows of a person-position (TIMESHEET_LISTS_R ID).
        /// </summary>
        private void RefreshRowSet(int idx)
        {
            for (int i = 0; i < dgvLapa.Rows.Count; i++)
            {
                var jr = dgvLapa.GetDataItem(i) as TimeSheetJoinViewRow;
                if (jr == null) continue;
                var id = jr.XObj.IDX;
                if (id == idx)
                {
                    for (int j = 0; j < dgcV1.Index; j++)
                    {
                        dgvLapa.UpdateCellValue(j, i);
                    }
                    dgvLapa.InvalidateRow(i);
                }
            }
        }

        /// <summary>
        /// Day cells: shared plan rows are read-only; individual plan rows editable; fact, night and overtime rows only on
        /// days whose fact code allows editing (SomeDataDefs.CanEditFact). K1 only on fact rows.
        /// </summary>
        private void dgvLapa_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var jr = dgvLapa.Rows[e.RowIndex].DataBoundItem as TimeSheetJoinViewRow;
            var dr = jr.XRow;
            if (dr == null) return;
            EKind1 kind1 = dr.XKind1;

            if (e.ColumnIndex >= dgcV1.Index &&  e.ColumnIndex <= dgcV31.Index)
            {
                if (kind1 == EKind1.PlanGroupDay ||
                    kind1 == EKind1.PlanGroupaNight)
                { 
                    e.Cancel = true;
                    return;
                }

                if (kind1 == EKind1.PlanIndividualDay ||
                    kind1 == EKind1.PlanIndividualNight)
                {
                    return;
                }

                int daynr = e.ColumnIndex - dgcV1.Index + 1;
                var daycode = jr.RowSet.Fact.XRow.DxFact[daynr - 1];

                //if (!SomeDataDefs.IsDayForWork(daycode))
                if (!SomeDataDefs.CanEditFact(daycode))
                {
                    e.Cancel = true;
                    return;
                }
            }
            if (e.ColumnIndex == dgcK1.Index)
            {
                if (kind1 != EKind1.Fact)
                {
                    e.Cancel = true;
                    return;
                }

            }

        }


        /// <summary>
        /// Checks one person-position against its events (DataTasks.CheckDarbaLaiksEvents); optionally refills hours
        /// and/or day codes. Shows errors, else saves.
        /// </summary>
        public bool CheckEvents(int id_sar_r, bool sethours = false, bool setdaycode = false)
        {
            if (bsLapuSar.Current == null) return true;
            var dr_sar = (bsLapuSar.Current as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;
            var err = DataTasks.CheckDarbaLaiksEvents(dr_sar.ID, id_sar_r, sethours, setdaycode);

            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return false;
            }
            SaveData();
            return true;
        }

        /// <summary>
        /// As above, for the whole timesheet.
        /// </summary>
        public bool CheckEvents(bool sethours = false, bool setdaycode = false)
        {
            if (bsLapuSar.Current == null) return true;
            var dr_sar = (bsLapuSar.Current as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;
            int idsar = dr_sar.ID;
            var err = DataTasks.CheckDarbaLaiksEvents(idsar, sethours: sethours, setdaycode: setdaycode);

            dgvLapa.Refresh();

            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return false;
            }
            SaveData();
            return true;
        }

        /// <summary>
        /// Number and name only on a person-position's first row (position on the second); kind names; day cells as
        /// "code hours" coloured by the day's code (vacation, sick, day off, holiday); night/overtime cells use the fact
        /// row's code, plan night cells the plan row's.
        /// </summary>
        private void dgvLapa_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex > 0 && e.ColumnIndex == dgcSNRX.Index &&
                IsTheSameCellValue(dgcIDX.Index, e.ColumnIndex, e.RowIndex))
            {
                e.Value = "";
                e.FormattingApplied = true;
                return;
            }
            if (e.RowIndex > 0 && e.ColumnIndex == dgcTitle.Index &&
                IsTheSameCellValue(dgcIDX.Index, e.ColumnIndex, e.RowIndex))
            {
                int cp = GetPositionInGroup(dgcIDX.Index, e.ColumnIndex, e.RowIndex);
                if (cp == 1)
                    e.Value = "  " + dgvLapa[dgcPosition.Index, e.RowIndex].Value;
                else
                    e.Value = "";
                e.FormattingApplied = true;
                return;
            }

            if (e.ColumnIndex == dgcKind1.Index)
            {
                if (e.Value == null || e.Value == DBNull.Value) return;
                if (!(e.Value is short)) return;
                EKind1 k = (EKind1)e.Value;
                var s = SomeDataDefs.DarbaLaiksK1[(int)k].Val;
                e.Value = s;
                e.FormattingApplied = true;
                return;
            }

            if (e.ColumnIndex >= dgcV1.Index && e.ColumnIndex <= dgcV31.Index)
            {
                var cell = dgvLapa[e.ColumnIndex, e.RowIndex];

                if (e.Value == null || e.Value == DBNull.Value)
                {
                    cell.Style = dgvLapa.DefaultCellStyle;
                    e.Value = "";
                    e.FormattingApplied = true;
                    return;
                }

                float v = (float)e.Value;

                int daynr = e.ColumnIndex - dgcV1.Index + 1;

                var jr = dgvLapa.Rows[e.RowIndex].DataBoundItem as TimeSheetJoinViewRow;
                var dr = jr.XRow;
                int dk = MyData.DataSetKlonsA.TIMESHEET.D1Column.Ordinal;

                if (jr.RowSet?.Fact?.XRow == null)
                {
                    cell.Style = dgvLapa.DefaultCellStyle;
                    e.Value = "";
                    e.FormattingApplied = true;
                    return;
                }

                short daycode = (short)dr[dk + daynr - 1];

                if (dr.XKind1 == EKind1.Fact)
                {
                    var daycodefact = dr.DxFact[daynr - 1];
                    if (SomeDataDefs.IsDayVacation(daycodefact))
                        cell.Style = myStyleDefs1.Vacation;
                    else if (SomeDataDefs.IsSickDay(daycodefact))
                        cell.Style = myStyleDefs1.SickDay;
                    else if (daycodefact == EDayFactId.B)
                        cell.Style = myStyleDefs1.FreeDay;
                    else if (daycodefact == EDayFactId.S)
                        cell.Style = myStyleDefs1.HolyDay;
                    else
                        cell.Style = dgvLapa.DefaultCellStyle;
                }
                else if (dr.XKind1 == EKind1.PlanIndividualDay || dr.XKind1 == EKind1.PlanGroupDay)
                {
                    var daycodeplan = dr.DxPlan[daynr - 1];
                    if (daycodeplan == EDayPlanId.BD)
                        cell.Style = myStyleDefs1.FreeDay;
                    else if (daycodeplan == EDayPlanId.SD || daycodeplan == EDayPlanId.DDSD || daycodeplan == EDayPlanId.SDDD)
                        cell.Style = myStyleDefs1.HolyDay;
                    else
                        cell.Style = dgvLapa.DefaultCellStyle;
                }
                else if (dr.XKind1 == EKind1.FactNight || dr.XKind1 == EKind1.FactOvertime)
                {
                    var daycodefact = jr.RowSet.Fact?.XRow == null ? 0 :
                        jr.RowSet.Fact.XRow.DxFact[daynr - 1];
                    daycode = (short)daycodefact;
                }
                else if (dr.XKind1 == EKind1.PlanIndividualNight || dr.XKind1 == EKind1.PlanGroupaNight)
                {
                    var daycodeplan = 
                        jr.RowSet.Plan.XRow == null ? 
                        0 :
                        jr.RowSet.Plan.XRow.DxPlan[daynr - 1];
                    daycode = (short)daycodeplan;
                    if (daycodeplan == EDayPlanId.BD)
                        cell.Style = myStyleDefs1.HeaderWeekEnd;
                }
                e.Value = FormatCell(v, daycode, dr.XKind1);
                e.FormattingApplied = true;
                return;
            }
        }

        /// <summary>
        /// Day cell text: plain hours for DD / D days (empty if 0); BD/SD plan days and fact codes: the code, with the hours
        /// if not 0; other plan codes (DDSD, SDDD): always "code hours".
        /// </summary>
        public string FormatCell(float v, short daycode, EKind1 kind1)
        {
            string ret = v.ToString();

            if (kind1 == EKind1.PlanIndividualDay || kind1 == EKind1.PlanGroupDay)
            {
                var daycodeplan = (EDayPlanId)daycode;
                if (daycodeplan == EDayPlanId.DD)
                {
                    if (v == 0.0F) return "";
                    return ret;
                }
                string daystr = SomeDataDefs.GetPlanIdStr(daycodeplan);
                if (daycodeplan == EDayPlanId.BD || daycodeplan == EDayPlanId.SD)
                {
                    if (v == 0.0f) ret = string.Format("{0}", daystr);
                    else ret = string.Format("{0} {1}", daystr, v);
                    return ret;
                }
                ret = string.Format("{0} {1}", daystr, v);
                return ret;
            }

            if (kind1 == EKind1.Fact)
            {
                var daycodefact = (EDayFactId)daycode;
                if (daycodefact == EDayFactId.D)
                {
                    if (v == 0.0F) return "";
                    return ret;
                }
                string daystr = SomeDataDefs.GetFactIdStr(daycodefact);
                if (v == 0.0f) ret = daystr;
                else ret = string.Format("{0} {1}", daystr, v);
                return ret;
            }

            if (v == 0.0f) return "";
            return ret;
        }


        /// <summary>
        /// Typed day cell "code hours": plan and fact rows set the day code and hours; a code that cannot have hours
        /// (SomeDataDefs.CanFactHaveHours / CanPlanHaveHours) zeroes the hours and the night/overtime hours of that day; a code
        /// typed without a number keeps them. Night/overtime cells accept hours only where the day allows them.
        /// </summary>
        private void dgvLapa_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex >= dgcV1.Index && e.ColumnIndex <= dgcV31.Index)
            {
                if (e.Value == null || e.Value == DBNull.Value)
                {
                    e.Value = 0.0f;
                    e.ParsingApplied = true;
                    return;
                }

                if (!(e.Value is string)) return;

                float hours;

                int daynr = e.ColumnIndex - dgcV1.Index + 1;
                var jr = dgvLapa.Rows[e.RowIndex].DataBoundItem as TimeSheetJoinViewRow;
                var dr = jr.XRow;
                int dk = MyData.DataSetKlonsA.TIMESHEET.D1Column.Ordinal;

                if (dr.XKind1 == EKind1.PlanIndividualDay)
                {
                    EDayPlanId daycodeplan;
                    EDayPlanId curdaycodeplan = dr.DxPlan[daynr - 1];

                    if (!SomeDataDefs.ParsePlanDayStr(e.Value as string, out daycodeplan, out hours))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                        return;
                    }

                    e.Value = hours;
                    e.ParsingApplied = true;

                    if (daycodeplan == EDayPlanId.None)
                        daycodeplan = curdaycodeplan;
                    if (daycodeplan != curdaycodeplan)
                        dr.DxPlan[daynr - 1] = daycodeplan;

                    if (!SomeDataDefs.CanPlanHaveHours(dr.DxPlan[daynr - 1]))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                        if(jr.RowSet.PlanNight != null && 
                            jr.RowSet.PlanNight.XRow.Vx[daynr - 1] != 0.0f)
                        {
                            jr.RowSet.PlanNight.XRow.Vx[daynr - 1] = 0.0f;
                            RefreshCell(jr.RowSet.PlanNight, daynr);
                        }
                    }

                    return;
                }

                if (dr.XKind1 == EKind1.PlanIndividualNight)
                {
                    if (jr.RowSet?.Plan?.XRow == null) return;
                    EDayPlanId daycodeplan = jr.RowSet.Plan.XRow.DxPlan[daynr - 1];
                    if (!SomeDataDefs.CanPlanHaveHours(daycodeplan))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                    }
                    return;
                }


                if (dr.XKind1 == EKind1.Fact)
                {
                    EDayFactId daycodefact;
                    EDayFactId curdaycodefact = dr.DxFact[daynr - 1];

                    if (!(SomeDataDefs.CanChangeDayId(curdaycodefact) ||
                        SomeDataDefs.CanEditHours(curdaycodefact))) return;

                    if (!SomeDataDefs.ParseFactDayStr(e.Value as string, out daycodefact, out hours))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                        return;
                    }

                    e.Value = hours;
                    e.ParsingApplied = true;

                    if (daycodefact == EDayFactId.None)
                        daycodefact = curdaycodefact;

                    if (daycodefact != curdaycodefact)
                        dr.DxFact[daynr - 1] = daycodefact;

                    if (!SomeDataDefs.CanFactHaveHours(dr.DxFact[daynr - 1]))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;

                        if (jr.RowSet.FactNight != null && 
                            jr.RowSet.FactNight.XRow.Vx[daynr - 1] != 0.0f)
                        {
                            jr.RowSet.FactNight.XRow.Vx[daynr - 1] = 0.0f;
                            RefreshCell(jr.RowSet.FactNight, daynr);
                        }

                        if (jr.RowSet.FactOvertime != null &&
                            jr.RowSet.FactOvertime.XRow.Vx[daynr - 1] != 0.0f)
                        {
                            jr.RowSet.FactOvertime.XRow.Vx[daynr - 1] = 0.0f;
                            RefreshCell(jr.RowSet.FactOvertime, daynr);
                        }
                    }

                    return;
                }

                if (dr.XKind1 == EKind1.FactNight)
                {
                    if (jr.RowSet?.Fact?.XRow == null) return;
                    EDayFactId daycodefact = jr.RowSet.Fact.XRow.DxFact[daynr - 1];

                    if (!SomeDataDefs.CanEditHours(daycodefact)) return;

                    if (!SomeDataDefs.CanFactHaveHours(daycodefact))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                    }

                    return;
                }

                if (dr.XKind1 == EKind1.FactOvertime)
                {
                    if (jr.RowSet?.Fact?.XRow == null) return;
                    EDayFactId daycodefact = jr.RowSet.Fact.XRow.DxFact[daynr - 1];

                    if (!SomeDataDefs.CanEditHours(daycodefact)) return;

                    if (!SomeDataDefs.CanFactHaveHours(daycodefact))
                    {
                        e.Value = 0.0f;
                        e.ParsingApplied = true;
                    }

                    return;
                }

            }
        }

        /// <summary>
        /// Day-code menu on day cells of individual plan rows and fact rows.
        /// </summary>
        private void dgvLapa_CellContextMenuStripNeeded(object sender, DataGridViewCellContextMenuStripNeededEventArgs e)
        {
            if (e.RowIndex == -1 || e.ColumnIndex == -1 || bsLapa2.Current == null) return;
            if (dgvLapa.CurrentCell != null && dgvLapa.CurrentCell.IsInEditMode) return;

            var cell = dgvLapa[e.ColumnIndex, e.RowIndex];
            dgvLapa.CurrentCell = cell;
            if (dgvLapa.CurrentCell != null && dgvLapa.CurrentRow.IsNewRow) return;

            if (e.ColumnIndex >= dgcV1.Index && e.ColumnIndex <= dgcV31.Index)
            {
                var jr = bsLapa2.Current as TimeSheetJoinViewRow;
                var dr = jr.XRow;
                var bounds = dgvLapa.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, true);

                if (dr.XKind1 == EKind1.PlanIndividualDay)
                {
                    e.ContextMenuStrip = cmsMenuMarkDayPlan;
                    return;
                }
                if (dr.XKind1 == EKind1.Fact)
                {
                    e.ContextMenuStrip = cmsMenuMarkDayFact;
                    return;
                }

            }
        }

        /// <summary>
        /// Ctrl+F1: asks for a number of hours and spreads them (SpreadHours(float)).
        /// </summary>
        private void SpreadHours()
        {
            if (bsLapa2.Count == 0 || bsLapa2.Current == null) return;

            var fm = new Form_InputBox("", "Stundas:", "0");
            if (fm.ShowDialog(MyMainForm) != DialogResult.OK) return;
            if (string.IsNullOrEmpty(fm.SelectedValue)) return;
            float hr = 0.0f;
            if (!float.TryParse(fm.SelectedValue, out hr)) return;
            if (hr < 0.0f) return;
            SpreadHours(hr);
        }

        /// <summary>
        /// Fills the current fact row with <paramref name="hr"/> hours: random candidate days (plan DD with plan hours, fact
        /// code D or B) get their full plan hours until the total is reached (the last one partly) and code D; the other
        /// candidate days become B with 0 hours, and their night and overtime hours are cleared. Days with other codes (K,
        /// V, N, S, DS, KS, vacation, sick leave, ...) are left as they are. Owner: an undocumented shortcut for marking
        /// the days an employee didn't show up as days off without marking them one by one. K1 = the row's hours.
        /// </summary>
        private void SpreadHours(float hr)
        {
            if (bsLapa2.Count == 0 || bsLapa2.Current == null) return;
            var jr = bsLapa2.Current as TimeSheetJoinViewRow;

            float shr = 0.0f;
            int i, dct = 0;
            float[] hr1 = new float[31];

            if (hr > 0.0f)
            {

                for (i = 0; i < 31; i++)
                {
                    var dayfactid = jr.RowSet.Fact.XRow.DxFact[i];
                    var dayplanid = jr.RowSet.Plan.XRow.DxPlan[i];
                    if (dayfactid != EDayFactId.D && dayfactid != EDayFactId.B) continue;
                    if (dayplanid != EDayPlanId.DD) continue;
                    hr1[i] = -jr.RowSet.Plan.XRow.Vx[i];
                    if (hr1[i] == 0.0f) continue;
                    dct++;
                }
                if (dct == 0) return;
                var rnd = new Random((int)DateTime.Now.Ticks & 0x0000FFFF);
                while (true)
                {
                    if (dct == 0 || shr == hr) break;
                    float lhr = hr - shr;
                    int k = rnd.Next(dct);
                    int k1 = 0;
                    for (i = 0; i < 31; i++)
                    {
                        if (hr1[i] < 0.0f)
                        {
                            if (k1 == k)
                            {
                                var h = -hr1[i];
                                if (h > lhr) h = lhr;
                                hr1[i] = h;
                                shr += h;
                                dct--;
                                break;
                            }
                            k1++;
                        }
                    }

                }

            }


            jr.RowSet.Fact.XRow.BeginEdit();

            for (i = 0; i < 31; i++)
            {
                if (hr1[i] > 0.0f)
                {
                    jr.RowSet.Fact.XRow.DxFact[i] = EDayFactId.D;
                    jr.RowSet.Fact.XRow.Vx[i] = hr1[i];
                }
                else
                {
                    var dc = jr.RowSet.Fact.XRow.DxFact[i];
                    if (dc != EDayFactId.D && dc != EDayFactId.B) continue;  // other codes stay as they are
                    jr.RowSet.Fact.XRow.Vx[i] = 0.0f;
                    jr.RowSet.Fact.XRow.DxFact[i] = EDayFactId.B;
                    if (jr.RowSet.FactNight != null && jr.RowSet.FactNight.XRow.Vx[i] != 0.0f)
                        jr.RowSet.FactNight.XRow.Vx[i] = 0.0f;
                    if (jr.RowSet.FactOvertime != null && jr.RowSet.FactOvertime.XRow.Vx[i] != 0.0f)
                        jr.RowSet.FactOvertime.XRow.Vx[i] = 0.0f;
                }
            }
            foreach (var jrx in new[] { jr.RowSet.FactNight, jr.RowSet.FactOvertime })
            {
                if (jrx == null) continue;
                var sx = jrx.XRow.SumV();
                if (jrx.XRow.K1 != sx) jrx.XRow.K1 = sx;
            }

            var sh = jr.RowSet.Fact.XRow.SumV();

            if (jr.RowSet.Fact.XRow.K1 != sh)
                jr.RowSet.Fact.XRow.K1 = sh;

            jr.RowSet.Fact.XRow.EndEditX();

            int rownr = FindRow(jr.RowSet.Fact.XRow);
            if (rownr == -1) return;
            dgvLapa.InvalidateRow(rownr);

        }

        /// <summary>
        /// Sets a fact day's code (if the current one may be changed); a code that cannot have hours zeroes that day's hours and its
        /// night/overtime hours.
        /// </summary>
        public void ChangeFactDayCode(int daynr, EDayFactId newdaycode)
        {
            if (bsLapa2.Count == 0 || bsLapa2.Current == null) return;
            var jr = bsLapa2.Current as TimeSheetJoinViewRow;
            var dr = jr.XRow;
            var curdaycode = dr.DxFact[daynr - 1];

            if (curdaycode == newdaycode) return;
            if (!SomeDataDefs.CanChangeDayId(curdaycode)) return;

            var currentv = dr.Vx[daynr - 1];
            var newv = currentv;
            if (!SomeDataDefs.CanFactHaveHours(newdaycode)) newv = 0.0f;
            int colnr = dgcV1.Index + daynr - 1;

            dr.BeginEdit();
            dr.DxFact[daynr - 1] = newdaycode;
            if (newv != currentv) dr.Vx[daynr - 1] = newv;
            dr.EndEdit();

            if (!SomeDataDefs.CanFactHaveHours(newdaycode))
            {
                if (jr.RowSet.FactNight != null &&
                    jr.RowSet.FactNight.XRow.Vx[daynr - 1] != 0.0f)
                {
                    jr.RowSet.FactNight.XRow.Vx[daynr - 1] = 0.0f;
                    RefreshCell(jr.RowSet.FactNight, daynr);
                }
                if (jr.RowSet.FactOvertime != null &&
                    jr.RowSet.FactOvertime.XRow.Vx[daynr - 1] != 0.0f)
                {
                    jr.RowSet.FactOvertime.XRow.Vx[daynr - 1] = 0.0f;
                    RefreshCell(jr.RowSet.FactOvertime, daynr);
                }
            }

            RefreshCell(jr, daynr);
            dgvLapa.AutoResizeColumn(colnr);
        }

        /// <summary>
        /// Sets an individual plan day's code; a code that cannot have hours zeroes the plan hours and plan night hours.
        /// </summary>
        public void ChangePlanDayCode(int daynr, EDayPlanId newdaycode)
        {
            if (bsLapa2.Count == 0 || bsLapa2.Current == null) return;
            var jr = bsLapa2.Current as TimeSheetJoinViewRow;
            var dr = jr.XRow;
            var curdaycode = dr.DxPlan[daynr - 1];

            if (curdaycode == newdaycode) return;

            var currentv = dr.Vx[daynr - 1];
            var newv = currentv;
            if (!SomeDataDefs.CanPlanHaveHours(newdaycode)) newv = 0.0f;
            int colnr = dgcV1.Index + daynr - 1;

            dr.BeginEdit();
            dr.DxPlan[daynr - 1] = newdaycode;
            if (newv != currentv) dr.Vx[daynr - 1] = newv;
            dr.EndEdit();

            if (!SomeDataDefs.CanPlanHaveHours(newdaycode))
            {
                if (jr.RowSet.PlanNight != null &&
                    jr.RowSet.PlanNight.XRow.Vx[daynr - 1] != 0.0f)
                {
                    jr.RowSet.PlanNight.XRow.Vx[daynr - 1] = 0.0f;
                    RefreshCell(jr.RowSet.PlanNight, daynr);
                }
            }

            RefreshCell(jr, daynr);
            dgvLapa.AutoResizeColumn(colnr);
        }

        /// <summary>
        /// Fact day-code menu: sets the clicked item's fact code on the current day.
        /// </summary>
        private void cmsMenuMarkDayFact_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            if (bsLapa2.Current == null || dgvLapa.CurrentCell == null || dgvLapa.CurrentRow.IsNewRow) return;
            var menuitems = new[] { miFactD, miFactB, miFactK, miFactSVVI, miFactVI, miFactN, miFactDS, miFactKS };
            var daycodes = new[] {EDayFactId.D, EDayFactId.B, EDayFactId.K,
                EDayFactId.S, EDayFactId.V, EDayFactId.N, EDayFactId.DS, EDayFactId.KS};

            int i, k = -1;
            for (i = 0; i < menuitems.Length; i++)
            {
                if (menuitems[i] != e.ClickedItem) continue;
                k = i;
                break;
            }
            if (k == -1) return;
            var newdaycode = daycodes[k];
            int colnr = dgvLapa.CurrentCell.ColumnIndex;
            int daynr = colnr - dgcV1.Index + 1;

            ChangeFactDayCode(daynr, newdaycode);
        }

        /// <summary>
        /// Plan day-code menu: sets the clicked item's plan code on the current day.
        /// </summary>
        private void cmsMenuMarkDayPlan_ItemClicked(object sender, ToolStripItemClickedEventArgs e)
        {
            if (bsLapa2.Current == null || dgvLapa.CurrentCell == null || dgvLapa.CurrentRow.IsNewRow) return;

            var menuitems = new[] { miPlanDD, miPlanBD, miPlanSD, miPlanSDDD, miPlanDDSD };
            var daycodes = new[] {EDayPlanId.DD, EDayPlanId.BD,
                EDayPlanId.SD, EDayPlanId.SDDD, EDayPlanId.DDSD };

            int i, k = -1;
            for (i = 0; i < menuitems.Length; i++)
            {
                if (menuitems[i] == e.ClickedItem)
                {
                    k = i;
                    break;
                }
            }
            if (k == -1) return;

            int colnr = dgvLapa.CurrentCell.ColumnIndex;
            int daynr = colnr - dgcV1.Index + 1;

            ChangePlanDayCode(daynr, daycodes[k]);
        }

        /// <summary>
        /// Editing a plan or fact day cell starts with the hours only (code stripped).
        /// </summary>
        private void dgvLapa_EditingControlShowing(object sender, DataGridViewEditingControlShowingEventArgs e)
        {
            int curcol = dgvLapa.CurrentCell.ColumnIndex;
            if (curcol >= dgcV1.Index && curcol <= dgcV31.Index)
            {
                float hours;

                var jr = dgvLapa.CurrentRow.DataBoundItem as TimeSheetJoinViewRow;
                var dr = jr.XRow;

                if(dr.XKind1 == EKind1.PlanIndividualDay)
                {
                    EDayPlanId daycodeplan;
                    if (!SomeDataDefs.ParsePlanDayStr(e.Control.Text, out daycodeplan, out hours)) return;
                    e.Control.Text = hours.ToString();
                    return;
                }

                if (dr.XKind1 == EKind1.Fact)
                {
                    EDayFactId daycodefact;
                    if (!SomeDataDefs.ParseFactDayStr(e.Control.Text, out daycodefact, out hours)) return;
                    e.Control.Text = hours.ToString();
                    return;
                }

            }
        }

        /// <summary>
        /// Widens a day column if the new text doesn't fit.
        /// </summary>
        private void dgvLapa_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex >= dgcV1.Index && e.ColumnIndex <= dgcV31.Index)
            {
                var cell = dgvLapa[e.ColumnIndex, e.RowIndex];
                if(cell.PreferredSize.Width > cell.Size.Width)
                    dgvLapa.AutoResizeColumn(e.ColumnIndex);
            }
        }


        /// <summary>
        /// Whole timesheet: day codes again from the plan and the events (CheckDarbaLaiksEvents with setdaycode). Every
        /// changeable fact code (D, DP, DS, B, K, KS, N, V, S) is reset to the plan's code and hours first, so days marked
        /// by hand (K, V, N) are lost unless an event sets them. Intended (owner): an extensive reset, run before marking
        /// other days by hand and followed by a manual check.
        /// </summary>
        private void tsmiSheetCheckEvents_Click(object sender, EventArgs e)
        {
            CheckEvents(sethours: false, setdaycode: true);
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>
        /// Whole timesheet: fact hours from the plan.
        /// </summary>
        private void tsmiSheetFillFact_Click(object sender, EventArgs e)
        {
            CheckEvents(sethours: true, setdaycode: false);
            dgvLapa.AutoResizeColumns();
        }


        /// <summary>
        /// Current person-position: as the whole-timesheet version (intended reset; hand-marked K, V, N are lost).
        /// </summary>
        private void tsmiPersonCheckEvents_Click(object sender, EventArgs e)
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow) return;
            var jr = dgvLapa.CurrentRow.DataBoundItem as TimeSheetJoinViewRow;
            if (jr == null) return;
            var id = jr.XObj.IDX;
            CheckEvents(id, sethours: false, setdaycode: true);
            RefreshRowSet(id);
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>
        /// Current person-position: fact hours from the plan.
        /// </summary>
        private void tsmiPersonFillFact_Click(object sender, EventArgs e)
        {
            if (dgvLapa.CurrentRow == null || dgvLapa.CurrentRow.IsNewRow) return;
            var jr = dgvLapa.CurrentRow.DataBoundItem as TimeSheetJoinViewRow;
            if (jr == null) return;
            var id = jr.XObj.IDX;
            CheckEvents(id, sethours: true, setdaycode: false);
            RefreshRowSet(id);
            dgvLapa.AutoResizeColumns();
        }

        /// <summary>
        /// Timesheet report from the grid's data (plain or with colours).
        /// </summary>
        private void MakeReportTimeSheet1(ReportTimeSheet1.ERoportType roporttype)
        {
            if (bsLapuSar.Count == 0 || bsLapuSar.Current == null) return;
            var dr = (bsLapuSar.Current as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;

            if (dlJoinView1.Count == 0)
            {
                MyMainForm.ShowWarning("Tukša atskaite.");
                return;
            }
            if (CalendarMonth == null) return;
            var tr = new ReportTimeSheet1();
            tr.MakeReport(dlJoinView1, CalendarMonth, dr.DESCR, roporttype, myStyleDefsForReport);
        }

        /// <summary>Timesheet report, plain.</summary>
        private void darbaLaikaLapaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MakeReportTimeSheet1(ReportTimeSheet1.ERoportType.Simple);
        }

        /// <summary>Timesheet report with colours.</summary>
        private void DarbaLaikaLapaArKrāsāmToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MakeReportTimeSheet1(ReportTimeSheet1.ERoportType.WithColors);
        }

        /// <summary>
        /// Timesheet totals report (ReportTimeSheet2).
        /// </summary>
        private void darbaLaikaKopsummasToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsLapuSar.Count == 0 || bsLapuSar.Current == null) return;
            var dr = (bsLapuSar.Current as DataRowView).Row as KlonsADataSet.TIMESHEET_LISTSRow;

            if (dlJoinView1.Count == 0)
            {
                MyMainForm.ShowWarning("Tukša atskaite.");
                return;
            }
            var tr = new ReportTimeSheet2();
            tr.MakeReport(dr.ID, dr.DESCR);
        }

        /// <summary>Ctrl+F1: spread hours over the current row.</summary>
        private void dgvLapa_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.F1)
                SpreadHours();
        }

    }


}
