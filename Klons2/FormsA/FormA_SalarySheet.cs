using System;
using System.IO;
using System.Diagnostics;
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
using KlonsLIB.MySourceGrid.GridRows;
using System.Threading.Tasks;

namespace KlonsA.Forms
{
    /// <summary>
    /// Salary calculation sheet (Algu aprēķins): rows per person/position for one sheet, with the calculation
    /// detail panel. Recalculates single rows or the whole sheet (DataTasks.CalcSalarySheetRow/CalcSalarySheet),
    /// shows the calculation breakdown report, and keeps history snapshots of recalculated rows
    /// (A_SALARY_SHEETS_R_HIST, at most one per KlonsData.SalaryCalcHistoryInterval days).
    /// </summary>
    public partial class FormA_SalarySheet : MyFormBaseF
    {
        /// <summary>
        /// Builds the form; with the HideTotalSheets setting only ordinary sheets (KIND 0) of the work
        /// period are listed: ISFIRSTMT marks sheets of the extra month before the period, loaded for reference
        /// (DataLoader.MarkFirstMonth).
        /// </summary>
        public FormA_SalarySheet()
        {
            //var sw = new Stopwatch();
            //sw.Start();

            try
            {
                InitializeComponent();
                if (MyData.Params.HideTotalSheets)
                    bsLapas.Filter = "KIND = 0 AND ISFIRSTMT = FALSE";
            }
            catch (Exception e)
            {
                Form_Error.ShowException(e);
            }
            CheckMyFontAndColors();

            tslPeriod.Text = DataLoader.GetPeriodStr();

            dgcPsRateType.DataSource = SomeDataDefs.ProcOrEuro;
            dgcPsRateType.DisplayMember = "Val";
            dgcPsRateType.ValueMember = "Key";

            try
            {
                MakeGrid();
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex);
            }

            tabControl1.SelectedIndex = 0;

            ShowBonusList(!MyData.Params.HideBonusList);
            ShowDataPanel(!MyData.Params.SalarySheetHideDetailPanel);
            ShowPositionTitleColumn(MyData.Params.SalarySheetShowPositionTitle);

            LoadColumnWidthsFromSettings();

            //sw.Stop();
            //MessageBox.Show("" + sw.ElapsedMilliseconds);
        }

        /// <summary>
        /// Which list the New/Delete buttons act on: 0 = sheet rows, 1 = additions/deductions.
        /// </summary>
        public int ActiveList = 0;

        /// <summary>
        /// Hooks SALARY_PLUSMINUS column changes and shows the current sheet and row.
        /// </summary>
        private void Form_SalarySheet_Load(object sender, EventArgs e)
        {
            SetupToolStrips();

            MyData.DataSetKlonsA.SALARY_PLUSMINUS.ColumnChanged += SALARY_PLUSMINUS_ColumnChanged;

            WindowState = FormWindowState.Maximized;
            splitContainer2.SplitterDistance = splitContainer2.Height
                - (int)((float)80 * ScaleFactor.Height);
            //splitContainer2.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;

            IsLoading = false;
            OnSheetsCurrentChanged();
            OnSheetRowCurrentChanged();
            dgvLapa.Select();
        }

        /// <summary>
        /// Column widths of both grids from the user settings.
        /// </summary>
        private void LoadColumnWidthsFromSettings()
        {
            string scw = MyData.Settings.ColumnWidths_SalarySheet;
            (int ver, int[] cw) = dgvLapa.ParseColumnWidths(scw);
            if (ver == 1 && cw != null && cw.Length > 0)
                dgvLapa.SetColumnWidths(cw);

            scw = MyData.Settings.ColumnWidths_SalaryBonus;
            (ver, cw) = dgvPapildsummas.ParseColumnWidths(scw);
            if (ver == 1 && cw != null && cw.Length > 0)
                dgvPapildsummas.SetColumnWidths(cw);
        }

        /// <summary>
        /// Stores the column widths of both grids.
        /// </summary>
        private void SaveColumnWidthsToSettings()
        {
            MyData.Settings.ColumnWidths_SalarySheet = dgvLapa.GetColumnWidths2(10f, 1);
            MyData.Settings.ColumnWidths_SalaryBonus = dgvPapildsummas.GetColumnWidths2(10f, 1);
        }

        /// <summary>Stores the column widths when the settings are saved.</summary>
        public override void SaveParams()
        {
            SaveColumnWidthsToSettings();
        }

        /// <summary>
        /// Unhooks the SALARY_PLUSMINUS handler.
        /// </summary>
        private void Form_SalarySheet_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsA.SALARY_PLUSMINUS.ColumnChanged -= SALARY_PLUSMINUS_ColumnChanged;
        }


        /// <summary>
        /// When an addition's type (IDSV) changes, keeps its base (IDNO) valid: cleared if the type has no base,
        /// set to the first allowed one if the current one isn't allowed.
        /// </summary>
        private void SALARY_PLUSMINUS_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (e.Column == MyData.DataSetKlonsA.SALARY_PLUSMINUS.IDSVColumn)
            {
                var dr = e.Row as KlonsADataSet.SALARY_PLUSMINUSRow;
                if (e.ProposedValue == null || e.ProposedValue == DBNull.Value)
                {
                    if (dr.IsIDNONull()) return;
                    dr["IDNO"] = DBNull.Value;
                    dr.EndEdit();
                    return;
                }
                var bonustype = (EBonusType)e.ProposedValue;
                var allowed = SomeDataDefs.GetAllowedEBonusFrom(bonustype);
                var list = SomeDataDefs.GetBonusFromItems(allowed);
                if (list == null || list.Length == 0)
                {
                    dr["IDNO"] = DBNull.Value;
                    dr.EndEdit();
                    return;
                }
                if (dr.XBonusFrom == EBonusFrom.None || !allowed.Contains(dr.XBonusFrom))
                {
                    dr.XBonusFrom = allowed[0];
                    dr.EndEdit();
                    return;
                }
            }
        }

        /// <summary>Puts the sheet picker and the position picker into the toolbars.</summary>
        private void SetupToolStrips()
        {
            InsertInToolStrip(toolStrip1, cbLapas, 1);
            InsertInToolStrip(toolStrip2, cbAmati, -1);
        }

        /// <summary>
        /// Builds the detail grids (calculation, addition).
        /// </summary>
        private void MakeGrid()
        {
            sgrAprekins.MakeGrid();
            sgrAprekins.LinkGrid();

            sgrBonus.MakeGrid();
            grbIDSV.DataCell.Editor.DefaultValue = (int)1;
            sgrBonus.LinkGrid();

            ColapseGrid();
            //sgrAprekins.ArrangeLinkedControls();
        }

        /// <summary>
        /// Collapses the groups of the calculation detail grid.
        /// </summary>
        private void ColapseGrid()
        {
            grPlanTitle.Expanded = false;
            grFactTitle.Expanded = false;
            grAvPayTimeTitle.Expanded = false;
            grSalaryTitle.Expanded = false;
            grSalaryAvPayTitle.Expanded = false;
            grVacationTitle.Expanded = false;
            grSickDaysTitle.Expanded = false;
            grVSAOITitle.Expanded = false;
            grPlusMinusTitle.Expanded = false;
            grIINExemptsTitle.Expanded = false;
            grReverseTitle.Expanded = false;
            grIINTitle.Expanded = false;
        }

        /// <summary>
        /// Moves to the sheet with this ID.
        /// </summary>
        public void SelectSheet(int id)
        {
            for(int i = 0; i < bsLapas.Count; i++)
            {
                var dr = (bsLapas[i] as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
                if(dr.ID == id)
                {
                    bsLapas.Position = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Ordinary sheet: rows by IDS; total sheet (KIND ≠ 0): rows by IDST, without the number column.
        /// </summary>
        private void OnSheetsCurrentChanged()
        {
            if (bsLapas.Current == null) return;
            var dr = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            if (dr.KIND == 0)
            {
                bsSarR.DataMember = "FK_SALARY_SHEETS_R_IDS";
                dgcSarSnr.Visible = true;
            }
            else
            {
                bsSarR.DataMember = "FK_SALARY_SHEETS_R_IDST";
                dgcSarSnr.Visible = false;
            }
        }

        /// <summary>
        /// For the current row: the person's rows (IDSX) for the position picker, shown when there are several, and the
        /// person's positions for the additions' position column.
        /// </summary>
        private void OnSheetRowCurrentChanged()
        {
            DataView drv;
            if (bsSarR.Current == null)
            {
                drv = new DataView(MyData.DataSetKlonsA.SALARY_SHEETS_R, null, null, DataViewRowState.None);
                bsSarR2.DataSource = drv;
                sgrAprekins.Visible = false;
                return;
            }
            sgrAprekins.Visible = true;
            var dr = (bsSarR.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
            var filter = string.Format("IDSX = {0}", dr.IDSX);
            var dv = new DataView(MyData.DataSetKlonsA.SALARY_SHEETS_R, filter, null, DataViewRowState.CurrentRows);
            bsSarR2.DataSource = dv;

            if (bsSarR2.Count > 1)
            {
                tslAmati.Visible = true;
                cbAmati.Visible = true;
                for (int i = 0; i < bsSarR2.Count; i++)
                {
                    var dr2 = (bsSarR2[i] as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
                    if (dr2.ID == dr.ID)
                    {
                        bsSarR2.Position = i;
                        break;
                    }
                }
            }
            else
            {
                tslAmati.Visible = false;
                cbAmati.Visible = false;
            }

            var drvs_pers = MyData.DataSetKlonsA.PERSONS.DefaultView.FindRows(dr.PERSONSRow.ID);
            if (drvs_pers.Length == 0) return;

            var drv_pers = drvs_pers[0];
            var dv_am = drv_pers.CreateChildView("FK_POSITIONS_IDP");
            bsAmati.DataSource = dv_am;
            
            //dgcPsIDA.DataSource = dv_am;
            //dgcPsIDA.ValueMember = "ID";
            //dgcPsIDA.DisplayMember = "TITLE";

            if (grbIDA.ComboBoxEditor != null)
            {
                grbIDA.ComboBoxEditor.Control.SetListBinding(dv_am, "TITLE", "ID", grbIDA.ComboBoxEditor.Control.ColumnNames);
            }
        }

        /// <summary>Another sheet: rebinds the rows.</summary>
        private void bsLapas_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            OnSheetsCurrentChanged();
        }

        /// <summary>Another row: rebinds the detail panel and the position lists.</summary>
        private void bsSarR_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            OnSheetRowCurrentChanged();
        }

        /// <summary>Another addition: enables or disables the addition detail grid.</summary>
        private void bsAlgasPapildsummas_CurrentChanged(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckEnableSGR();
        }

        /// <summary>
        /// Detail grids enabled only with a current row (additions grid: with a current addition).
        /// </summary>
        private void CheckEnableSGR()
        {
            bool b1 = bsSarR.Count > 0 && bsSarR.Current != null;
            bool b2 = b1 && bsAlgasPapildsummas.Current != null;
            SetControlEnabled(sgrAprekins, b1);
            SetControlEnabled(sgrBonus, b2);
        }

        /// <summary>
        /// Sheet picker text: "YYYY.MM nr. description".
        /// </summary>
        private void cbLapas_Format(object sender, ListControlConvertEventArgs e)
        {
            var drv = e.ListItem as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.SALARY_SHEETSRow;
            if (dr == null) return;
            if (dr.RowState == DataRowState.Deleted || dr.RowState == DataRowState.Detached)
                e.Value = "?";
            else
                e.Value = string.Format("{0}.{1:00} {2}. {3}", dr.YR, dr.MT, dr.SNR, dr.DESCR.Nz());
        }

        /// <summary>
        /// Rows list active; saves pending changes.
        /// </summary>
        private void dgvLapa_Enter(object sender, EventArgs e)
        {
            ActiveList = 0;
            tslLabel.Text = "Aprēķins:";
            if (tabControl1.SelectedIndex != 0)
                tabControl1.SelectedIndex = 0;

            if (!IsLoading && CheckSave()) SaveData();
        }

        /// <summary>Additions list active (for New/Delete); shows the addition tab.</summary>
        private void dgvPapildsummas_Enter(object sender, EventArgs e)
        {
            dgvPapildsummas.Focus();
            ActiveList = 1;
            tslLabel.Text = "Papildsummas:";
            if (tabControl1.SelectedIndex != 1)
                tabControl1.SelectedIndex = 1;
            CheckEnableSGR();
        }

        /// <summary>Rows list active (for New/Delete). Not hooked up in the designer.</summary>
        private void sgrAprekins_Enter(object sender, EventArgs e)
        {
            ActiveList = 0;
            tslLabel.Text = "Aprēķins:";
        }

        /// <summary>Rows area entered: calculation tab.</summary>
        private void splitContainer2_Panel1_Enter(object sender, EventArgs e)
        {
            if(tabControl1.SelectedIndex != 0)
                tabControl1.SelectedIndex = 0;
        }

        /// <summary>Additions area entered: addition tab.</summary>
        private void splitContainer2_Panel2_Enter(object sender, EventArgs e)
        {
            if (tabControl1.SelectedIndex != 1)
                tabControl1.SelectedIndex = 1;
        }

        private int IsSaveButtonRed = -1;
        /// <summary>
        /// Red save icon while there are unsaved changes.
        /// </summary>
        private void SetSaveButton(bool red)
        {
            int isred = red ? 1 : 0;
            if (isred == IsSaveButtonRed) return;
            IsSaveButtonRed = isred;
            Image im = null;
            if (red)
                im = global::KlonsF.Properties.Resources.Save2;
            else
                im = global::KlonsF.Properties.Resources.Save1;
            tsbSave.Image = im;
        }

        /// <summary>
        /// Ends edits, assigns real IDs to new rows (DataTasks.SetNewIDs) and saves all tables.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvLapa.EndEditX()) return false;
            if (!dgvPapildsummas.EndEditX()) return false;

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
        /// Unsaved changes? Updates the save icon.
        /// </summary>
        private bool CheckSave()
        {
            bool ret = myAdapterManager1.HasChanges();
            SetSaveButton(ret);
            return ret;
        }

        /// <summary>Nothing: saving happens when the rows grid is entered.</summary>
        private void dgvLapa_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            // its done in dgvLapa_Enter
            //if (CheckSave()) SaveData();
        }

        /// <summary>Saves if there are changes.</summary>
        private void tsbSave_Click(object sender, EventArgs e)
        {
            if (CheckSave()) SaveData();
            CheckSave();
        }

        /// <summary>Rows changed: updates the save icon.</summary>
        private void bsSarR_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (e.ListChangedType == ListChangedType.Reset) return;
            CheckSave();
        }

        /// <summary>Additions changed: updates the save icon.</summary>
        private void bsAlgasPapildsummas_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (e.ListChangedType == ListChangedType.Reset) return;
            CheckSave();
        }

        /// <summary>
        /// Adds a person-position to the sheet (not a total sheet): dialog, check that the person-position has no row
        /// for the same dates, DataTasks.MakeSalarySheetRow, save.
        /// </summary>
        public void AddNew()
        {
            if (bsLapas.Current == null) return;
            var dr_lapa = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            int ids = dr_lapa.ID;
            int snr = bsSarR.Count + 1;
            int idp, idam;

            if(dr_lapa.XKind == ESalarySheetKind.Total)
            {
                MyMainForm.ShowWarning("Koplapa nav rediģējama.");
                return;
            }

            var f = new FormA_SalarySheetNewRow();
            var ret = f.Execute(ids, ref snr, out idp, out idam);
            if (!ret) return;

            if (DataTasks.HaveSalaryRRow(dr_lapa.DT1, dr_lapa.DT2, idp, idam))
            {
                MyMainForm.ShowWarning("Šim darbiniekam-amatam algas aprēķins jau ir izveidots.");
                return;
            }

            var err = DataTasks.MakeSalarySheetRow(dr_lapa, idp, idam, snr);
            if (err != null && err.Count > 0)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
            }

            SaveData();
        }

        /// <summary>
        /// Deletes the current row (DataTasks.DeleteSalarySheetRow) and saves. For a person with several positions it
        /// asks first (Yes deletes).
        /// </summary>
        public void DeleteAlgasR()
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r.XType == ESalarySheetRowType.OneOfMany)
            {
                var rt = MyMessageBox.Show(
                    "Šim darbiniekam ir algas aprēķini vairākiem amatiem. " +
                    "Dzēšot šo aprēķinu, pārējie var mainīties." +
                    "\nVai dzēst šo aprēķinu?",
                    "",
                    MessageBoxButtons.YesNoCancel,
                    MessageBoxIcon.Warning);
                if (rt != DialogResult.Yes)
                    return;
            }
            DataTasks.DeleteSalarySheetRow(dr_lapas_r);
            SaveData();
        }

        /// <summary>
        /// New sheet row or new addition, by the active list; not in a total sheet.
        /// </summary>
        private void tsbNew_Click(object sender, EventArgs e)
        {
            if (!Validate()) return;
            if (bsLapas.Current == null) return;
            var dr_lapa = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            if (dr_lapa.XKind == ESalarySheetKind.Total)
            {
                MyMainForm.ShowWarning("Koplapa nav rediģējama.");
                return;
            }

            if (ActiveList == 0)
            {
                AddNew();
                return;
            }
            if (ActiveList == 1)
            {
                AddNewBonusRow();
                return;
            }
        }

        /// <summary>
        /// New addition/deduction for the current row: its person, position, and IDSX = the row's ID.
        /// </summary>
        public void AddNewBonusRow()
        {
            var drv = bsSarR.Current as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            var table_ps = MyData.DataSetKlonsA.SALARY_PLUSMINUS;
            var new_dr = table_ps.NewSALARY_PLUSMINUSRow();
            new_dr.IDP = dr.IDP;
            new_dr.IDSX = dr.ID;
            if (!dr.IsIDAMNull())
                new_dr.IDA = dr.IDAM;
            table_ps.Rows.Add(new_dr);
            bsAlgasPapildsummas.Position = bsAlgasPapildsummas.Count - 1;
        }

        /// <summary>
        /// Deletes the current addition or sheet row, by the active list; not in a total sheet.
        /// </summary>
        private void tsbDelete_Click(object sender, EventArgs e)
        {
            if (!Validate()) return;
            if (bsLapas.Current == null) return;
            var dr_lapa = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            if (dr_lapa.XKind == ESalarySheetKind.Total)
            {
                MyMainForm.ShowWarning("Koplapa nav rediģējama.");
                return;
            }
            if (ActiveList == 1)
            {
                bsAlgasPapildsummas.RemoveCurrent();
                return;
            }
            DeleteAlgasR();
        }

        /// <summary>
        /// Base column (IDNO): the list is narrowed to the bases allowed for the addition's type; no edit if none.
        /// </summary>
        private void dgvPapildsummas_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            if (e.ColumnIndex == dgcPsIDNO.Index)
            {
                if (e.RowIndex == dgvPapildsummas.NewRowIndex)
                {
                    e.Cancel = true;
                    return;
                }
                var cell = dgvPapildsummas[e.ColumnIndex, e.RowIndex] as DataGridViewComboBoxCell;
                var drv = dgvPapildsummas.Rows[e.RowIndex].DataBoundItem as DataRowView;
                var dr = drv.Row as KlonsADataSet.SALARY_PLUSMINUSRow;

                var allowed = SomeDataDefs.GetAllowedEBonusFrom(dr.XBonusType);
                if (allowed.Length == 0)
                {
                    e.Cancel = true;
                    return;
                }
                var list = SomeDataDefs.GetBonusFromItems(allowed);
                cell.DataSource = list;
                cell.DisplayMember = "Val";
                cell.ValueMember = "Key";
            }
        }

        /// <summary>
        /// Restores the base column's full list (for display).
        /// </summary>
        private void dgvPapildsummas_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgcPsIDNO.Index)
            {
                var cell = dgvPapildsummas[e.ColumnIndex, e.RowIndex] as DataGridViewComboBoxCell;
                cell.DataSource = bsPapildsummaNo;
                cell.DisplayMember = "DESCR";
                cell.ValueMember = "ID";
            }
        }

        /// <summary>
        /// As dgvPapildsummas_CellBeginEdit, for the addition detail grid.
        /// </summary>
        private void sgrBonus_EditStarting(object sender, CancelEventArgs e)
        {
            var gridrow = sender as MyGridRowComboBoxB;
            if (gridrow != grbIDNO || bsAlgasPapildsummas.Count == 0 || bsAlgasPapildsummas.Current == null) return;

            var drv = bsAlgasPapildsummas.Current as DataRowView;
            var dr = drv.Row as KlonsADataSet.SALARY_PLUSMINUSRow;

            var allowed = SomeDataDefs.GetAllowedEBonusFrom(dr.XBonusType);
            if (allowed.Length == 0)
            {
                e.Cancel = true;
                return;
            }
            var list = SomeDataDefs.GetBonusFromItems(allowed);
            var c = gridrow.ComboBoxEditor.Control;
            c.SetListBinding(list, "Val", "Key", new[] { "Key", "Val" });
        }

        /// <summary>
        /// As dgvPapildsummas_CellEndEdit, for the addition detail grid.
        /// </summary>
        private void sgrBonus_EditEnded(object sender, EventArgs e)
        {
            var gridrow = sender as MyGridRowComboBoxB;
            if (gridrow != grbIDNO) return;
            var c = gridrow.ComboBoxEditor.Control;
            c.SetListBinding(bsPapildsummaNo, "DESCR", "ID", new[] { "ID", "DESCR" });
        }

        /// <summary>
        /// A new addition typed into the grid gets the current row's person.
        /// </summary>
        private void dgvPapildsummas_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            var drv = bsSarR.Current as DataRowView;
            if (drv == null) return;
            var dr = drv.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            e.Row.Cells[dgcPsIDP.Index].Value = dr.IDP;
        }

        private int titlePlanDays = int.MinValue;
        private float titlePlanHours = float.MinValue;
        private int titleFactDays = int.MinValue;
        private float titleFactHours = float.MinValue;
        private int titleAvPayDays = int.MinValue;
        private float titleAvPayHours = float.MinValue;
        private decimal titleSalary = decimal.MinValue;
        private decimal titleSalaryAvPay = decimal.MinValue;
        private decimal titleVacation = decimal.MinValue;
        private decimal titleSickDays = decimal.MinValue;
        private decimal titleVSAOI = decimal.MinValue;
        private decimal titlePlusMinus = decimal.MinValue;
        private decimal titleIINExempts = decimal.MinValue;
        private decimal titleReverseSN = decimal.MinValue;
        private decimal titleReverseIIN = decimal.MinValue;
        private decimal titleIIN = decimal.MinValue;

        /// <summary>
        /// Totals in the group headers of the detail grid (days/hours, pay parts, taxes), updated only when changed.
        /// </summary>
        private void UpdateTitleData()
        {
            if (titlePlanDays != salaryData1._PLAN_DAYS ||
                titlePlanHours != salaryData1._PLAN_HOURS)
            {
                titlePlanDays = salaryData1._PLAN_DAYS;
                titlePlanHours = salaryData1._PLAN_HOURS;
                grPlanTitle.ValueStr = string.Format("{0}; {1}", titlePlanDays, titlePlanHours);
            }

            if (titleFactDays != salaryData1._FACT_DAYS ||
                titleFactHours != salaryData1._FACT_HOURS)
            {
                titleFactDays = salaryData1._FACT_DAYS;
                titleFactHours = salaryData1._FACT_HOURS;
                grFactTitle.ValueStr = string.Format("{0}; {1}", titleFactDays, titleFactHours);
            }

            int newtitleAvPayDays = salaryData1._FACT_AVPAY_FREE_DAYS + salaryData1._FACT_AVPAY_WORK_DAYS;
            float newtitleAvPayHours = salaryData1._FACT_AVPAY_FREE_HOURS + salaryData1._FACT_AVPAY_HOURS;
            if (titleAvPayDays != newtitleAvPayDays ||
                titleAvPayHours != newtitleAvPayHours)
            {
                titleAvPayDays = newtitleAvPayDays;
                titleAvPayHours = newtitleAvPayHours;
                grAvPayTimeTitle.ValueStr = string.Format("{0}; {1}", titleAvPayDays, titleAvPayHours);
            }

            if (titleSalary != salaryData1._SALARY)
            {
                titleSalary = salaryData1._SALARY;
                grSalaryTitle.ValueStr = string.Format("{0:N2}", titleSalary);
            }

            var newtitleSalaryAvPay = salaryData1._SALARY_AVPAY_FREE_DAYS +
                salaryData1._SALARY_AVPAY_WORK_DAYS;
            if (titleSalaryAvPay != newtitleSalaryAvPay)
            {
                titleSalaryAvPay = newtitleSalaryAvPay;
                grSalaryAvPayTitle.ValueStr = string.Format("{0:N2}", titleSalaryAvPay);
            }
            
            if (titleVacation != salaryData1._VACATION_PAY_CURRENT)
            {
                titleVacation = salaryData1._VACATION_PAY_CURRENT;
                grVacationTitle.ValueStr = titleVacation.ToString("N2");
            }
            
            if (titleSickDays != salaryData1._SICKDAYS_PAY)
            {
                titleSickDays = salaryData1._SICKDAYS_PAY;
                grSickDaysTitle.ValueStr = titleSickDays.ToString("N2");
            }
            
            if (titleVSAOI != salaryData1._DNSN_AMOUNT)
            {
                titleVSAOI = salaryData1._DNSN_AMOUNT;
                grVSAOITitle.ValueStr = titleVSAOI.ToString("N2");
            }

            var newtitleIINExempts = salaryData1._IIN_EXEMPT_DEPENDANTS +
                salaryData1._IIN_EXEMPT_EXPENSES +
                salaryData1._IIN_EXEMPT_INVALIDITY +
                salaryData1._IIN_EXEMPT_NATIONAL_MOVEMENT +
                salaryData1._IIN_EXEMPT_RETALIATION +
                salaryData1._IIN_EXEMPT_UNTAXED_MINIMUM;
            if (titleIINExempts != newtitleIINExempts)
            {
                titleIINExempts = newtitleIINExempts;
                grIINExemptsTitle.ValueStr = titleIINExempts.ToString("N2");
            }

            if (titleIIN != salaryData1._IIN_AMOUNT)
            {
                titleIIN = salaryData1._IIN_AMOUNT;
                grIINTitle.ValueStr = titleIIN.ToString("N2");
            }

            if(titleReverseSN != (salaryData1._DNSN_AMOUNT_REVERSE + salaryData1._DDSN_AMOUNT_REVERSE) || 
                titleReverseIIN != salaryData1._IIN_AMOUNT_REVERSE)
            {
                titleReverseSN = salaryData1._DNSN_AMOUNT_REVERSE + salaryData1._DDSN_AMOUNT_REVERSE;
                titleReverseIIN = salaryData1._IIN_AMOUNT_REVERSE;
                grReverseTitle.ValueStr = string.Format("{0:N0}; {1:N0}", titleReverseSN, titleReverseIIN);
            }

            var newtitlePlusMinus = salaryData1._PLUS_AUTHORS_FEES +
                salaryData1._PLUS_HI_NOTTAXED +
                salaryData1._PLUS_HI_TAXED +
                salaryData1._PLUS_LI_NOTTAXED +
                salaryData1._PLUS_LI_TAXED +
                salaryData1._PLUS_NOSAI +
                salaryData1._PLUS_NOTTAXED +
                salaryData1._PLUS_NOT_PAID +
                salaryData1._PLUS_PF_NOTTAXED +
                salaryData1._PLUS_PF_TAXED +
                salaryData1._PLUS_TAXED -
                salaryData1._MINUS_BEFORE_IIN;

            if (titlePlusMinus != newtitlePlusMinus)
            {
                titlePlusMinus = newtitlePlusMinus;
                grPlusMinusTitle.ValueStr = titlePlusMinus.ToString("N2");
            }
        }

        /// <summary>Detail value changed: updates the group header totals.</summary>
        private void sgrAprekins_ValueChanged(object sender, EventArgs e)
        {
            UpdateTitleData();
        }

        /// <summary>
        /// Computed columns: average-pay part of the salary, all additions, all fact hours.
        /// </summary>
        private void dgvLapa_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex > bsSarR.Count) return;
            if (e.ColumnIndex == dgcSarWorkAvPay.Index)
            {
                var dr = (bsSarR[e.RowIndex] as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
                if (dr == null) return;
                decimal val = 
                    dr.SALARY_AVPAY_WORK_DAYS +
                    dr.SALARY_AVPAY_WORK_DAYS_OVERTIME +
                    dr.SALARY_AVPAY_HOLIDAYS +
                    dr.SALARY_AVPAY_HOLIDAYS_OVERTIME;
                e.Value = val.ToString("# ##0.00;-# ##0.00;\"\"");
                e.FormattingApplied = true;
                return;
            }
            if (e.ColumnIndex == dgcSarPlusTotal.Index)
            {
                var dr = (bsSarR[e.RowIndex] as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
                if (dr == null) return;
                decimal val =
                    dr.PLUS_AUTHORS_FEES +
                    dr.PLUS_TAXED +
                    dr.PLUS_NOSAI +
                    dr.PLUS_NOTTAXED +
                    dr.PLUS_HI_NOTTAXED +
                    dr.PLUS_HI_TAXED +
                    dr.PLUS_LI_NOTTAXED +
                    dr.PLUS_LI_TAXED +
                    dr.PLUS_PF_NOTTAXED +
                    dr.PLUS_PF_TAXED;
                e.Value = val.ToString("# ##0.00;-# ##0.00;\"\"");
                e.FormattingApplied = true;
                return;
            }
            if (e.ColumnIndex == dgcSarsFactHours.Index)
            {
                var dr = (bsSarR[e.RowIndex] as DataRowView).Row as KlonsADataSet.SALARY_SHEETS_RRow;
                if (dr == null) return;
                float val =
                    dr.FACT_WORK_HOURS +
                    dr.FACT_WORK_HOURS_NIGHT +
                    dr.FACT_WORK_HOURS_OVERTIME;
                e.Value = val.ToString();
                e.FormattingApplied = true;
                return;
            }
        }


        /// <summary>
        /// <para>History snapshots before saving a recalculation or restore (A_SALARY_SHEETS_R_HIST, SP_MAKE_SALARY_SHEET_R_HIST,
        /// which copies the row as stored in the database). Deleted rows are always offered (their ID read from the original
        /// version). Changed rows: DT_EDITED is set to
        /// now, and the stored version is offered only if it was calculated at least SalaryCalcHistoryInterval days ago,
        /// so a version that stood for a while is kept, quick recalculations are not. A person with several positions is
        /// snapshotted as a whole (_2 procedure). The procedure also skips it if the last snapshot is newer than the
        /// interval.</para>
        /// <para>A row whose stored DT_EDITED is empty (never calculated) has no earlier version worth keeping: skipped.</para>
        /// </summary>
        private void SaveHistory()
        {
            var table = MyData.DataSetKlonsA.SALARY_SHEETS_R;
            int dt_fieldnr = table.Columns["DT_EDITED"].Ordinal;
            var dt = DateTime.Now;
            var rows = table.Select(null, null, DataViewRowState.Deleted) as KlonsADataSet.SALARY_SHEETS_RRow[];
            foreach (var row in rows)
            {
                var id = (int)row["ID", DataRowVersion.Original];
                MyData.KlonsAQueriesTableAdapter.SP_MAKE_SALARY_SHEET_R_HIST(id, dt, MyData.SalaryCalcHistoryInterval);
            }
            rows = table.Select(null, null, DataViewRowState.ModifiedCurrent) as KlonsADataSet.SALARY_SHEETS_RRow[];
            rows = rows
                .Where(d =>
                    d.RowState != DataRowState.Deleted && 
                    d.RowState != DataRowState.Detached)
                .ToArray();
            var idsx_saved = new HashSet<int>();
            foreach (var row in rows)
            {
                if (!(row.HasVersion(DataRowVersion.Current) &&
                    row.HasVersion(DataRowVersion.Original))) continue;
                row.DT_EDITED = dt;
                var old_dt = row[dt_fieldnr, DataRowVersion.Original];
                if (old_dt == null || old_dt == DBNull.Value) continue;
                if (dt > (DateTime)old_dt &&
                    dt < ((DateTime)old_dt).AddDays(MyData.SalaryCalcHistoryInterval)) continue;
                if(row.XType == ESalarySheetRowType.OnlyOne)
                {
                    MyData.KlonsAQueriesTableAdapter.SP_MAKE_SALARY_SHEET_R_HIST(row.ID, dt, MyData.SalaryCalcHistoryInterval);
                }
                else
                {
                    if (idsx_saved.Contains(row.IDSX)) continue;
                    MyData.KlonsAQueriesTableAdapter.SP_MAKE_SALARY_SHEET_R_HIST_2(row.IDSX, dt, MyData.SalaryCalcHistoryInterval);
                    idsx_saved.Add(row.IDSX);
                }
            }
        }

        /// <summary>
        /// Asks before overwriting a calculation. The callers ask only for rows calculated longer ago than the history
        /// interval, which are exactly the ones SaveHistory snapshots; a recent calculation (not snapshotted, so really
        /// not restorable) is overwritten without asking. The message text suggests the opposite; intent not confirmed.
        /// </summary>
        private bool ConfirmRecalc()
        {
            var rt = MyMessageBox.Show(
                "Veicot pārrēķinu pašreizējie aprēķina dati var nebūt atjaunojami.\n" +
                "Vai tiešām vēlaties veikt pārrēķinu?", "",
                MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
            return rt == DialogResult.Yes;
        }

        /// <summary>
        /// Recalculates the current row (DataTasks.CalcSalarySheetRow; asks first if it is older than the history
        /// interval), saves history and data.
        /// </summary>
        private void pārrēķinātDarbiniekamToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;
            if (!dr_lapas_r.IsDT_EDITEDNull() && 
                dr_lapas_r.DT_EDITED.AddDays(MyData.SalaryCalcHistoryInterval) < DateTime.Now)
            {
                if (!ConfirmRecalc()) return;
            }
            var err = DataTasks.CalcSalarySheetRow(dr_lapas_r.ID);
            if(err.HasErrors)
                Form_ErrorList.ShowErrorList(MyMainForm, err);
            SaveHistory();
            SaveData();
        }

        /// <summary>
        /// Any row of the sheet calculated longer ago than the history interval?
        /// </summary>
        private bool RecalcPossible()
        {
            foreach(DataRowView drv in bsSarR)
            {
                var dr = drv.Row as KlonsADataSet.SALARY_SHEETS_RRow;
                if (!dr.IsDT_EDITEDNull() &&
                    dr.DT_EDITED.AddDays(MyData.SalaryCalcHistoryInterval) < DateTime.Now)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Recalculates the sheet of the current row (DataTasks.CalcSalarySheet(row.IDS)). Refused on a total sheet (owner):
        /// its rows belong to several sheets, which are recalculated each on their own.
        /// </summary>
        private void pārrēķinātVisiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsLapas.Current == null || bsSarR.Current == null) return;
            var dr_lapa = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            if (dr_lapa.XKind == ESalarySheetKind.Total)
            {
                MyMainForm.ShowWarning("Koplapa nav rediģējama.");
                return;
            }
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;
            if (RecalcPossible())
            {
                if (!ConfirmRecalc()) return;
            }
            var err = DataTasks.CalcSalarySheet(dr_lapas_r.IDS);
            if (err.HasErrors)
                Form_ErrorList.ShowErrorList(MyMainForm, err);
            SaveHistory();
            SaveData();
        }

        /// <summary>
        /// Copies all columns of a history snapshot into the row (except IDH); false if that fails.
        /// </summary>
        public bool RestoreRow(KlonsADataSet.SALARY_SHEETS_RRow row_cur, 
            KlonsADataSet.SALARY_SHEETS_R_HISTRow row_hist)
        {
            row_cur.BeginEdit();
            try
            {
                foreach (DataColumn cm in row_hist.Table.Columns)
                {
                    if (cm.ColumnName == "IDH") continue;
                    row_cur[cm.ColumnName] = row_hist[cm.ColumnName];
                }
                row_cur.EndEditX();
            }
            catch (Exception )
            {
                row_cur.CancelEdit();
                return false;
            }
            return true;
        }

        /// <summary>
        /// The amounts compared by TestHistSum, in a fixed order.
        /// </summary>
        private IEnumerable<decimal> GetEnumetatedHistRowData(KlonsADataSet.SALARY_SHEETS_R_HISTRow row)
        {
            yield return row.SALARY;
            yield return row.SALARY_AVPAY_FREE_DAYS;
            yield return row.SALARY_AVPAY_HOLIDAYS;
            yield return row.SALARY_AVPAY_HOLIDAYS_OVERTIME;
            yield return row.SALARY_AVPAY_WORK_DAYS;
            yield return row.SALARY_AVPAY_WORK_DAYS_OVERTIME;
            yield return row.SALARY_DAY;
            yield return row.SALARY_NIGHT;
            yield return row.SALARY_OVERTIME;
            yield return row.SALARY_PIECEWORK;
            yield return row.SICKDAYS_PAY;
            yield return row.VACATION_PAY_CURRENT;

            yield return row.PLUS_AUTHORS_FEES;
            yield return row.PLUS_HI_NOTTAXED;
            yield return row.PLUS_HI_TAXED;
            yield return row.PLUS_LI_NOTTAXED;
            yield return row.PLUS_LI_TAXED;
            yield return row.PLUS_NOSAI;
            yield return row.PLUS_NOTTAXED;
            yield return row.PLUS_NOT_PAID;
            yield return row.PLUS_NP_NOSAI;
            yield return row.PLUS_NP_NOTTAXED;
            yield return row.PLUS_NP_TAXED;
            yield return row.PLUS_PF_NOTTAXED;
            yield return row.PLUS_PF_TAXED;
            yield return row.PLUS_TAXED;

            yield return row.TOTAL_BEFORE_TAXES;
            yield return row.AMOUNT_BEFORE_SN;
            yield return row.AMOUNT_BEFORE_IIN;

            yield return row.DNSN_AMOUNT;
            yield return row.DDSN_AMOUNT;

            yield return row.IIN_AMOUNT;
            yield return row.IIN_EXEMPT_2;
            yield return row.IIN_EXEMPT_DEPENDANTS;
            yield return row.IIN_EXEMPT_UNTAXED_MINIMUM;

            yield return row.ADVANCE;
            yield return row.PAY;
            yield return row.PAYT;
        }

        /// <summary>
        /// Do the snapshots of the positions add up to the total row's snapshot (amounts of GetEnumetatedHistRowData)?
        /// </summary>
        private bool TestHistSum(KlonsADataSet.SALARY_SHEETS_R_HISTRow row_total,
            KlonsADataSet.SALARY_SHEETS_R_HISTRow[] rows_linked)
        {
            var enumeratort = GetEnumetatedHistRowData(row_total);
            var enumerators = rows_linked
                .Select(d => GetEnumetatedHistRowData(d).GetEnumerator())
                .ToArray();
            foreach(decimal dt in enumeratort)
            {
                decimal sum = 0.0M;
                foreach (var enumeratorx in enumerators)
                {
                    if (!enumeratorx.MoveNext()) return false;
                    sum += enumeratorx.Current;
                }
                if (dt != sum) return false;
            }
            return true;
        }

        /// <summary>
        /// Restore for a person with several positions: for each row of the person the snapshot nearest to the current
        /// row's DT_EDITED; restored only if the positions add up to the total.
        /// </summary>
        private bool RestoreRowsX(KlonsADataSet.SALARY_SHEETS_RRow row_cur,
            KlonsADataSet.SALARY_SHEETS_R_HISTDataTable table_hist)
        {
            if (row_cur.XType == ESalarySheetRowType.OnlyOne) return false;

            var table_lapas_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            var drs_lapas_r = table_lapas_r.WhereX(
                d =>
                d.IDSX == row_cur.IDSX
            ).ToArray();

            var drs_total_r = drs_lapas_r.Where(
                d =>
                d.XType == ESalarySheetRowType.Total
            ).ToArray();

            var drs_linked_r = drs_lapas_r.Where(
                d =>
                d.XType != ESalarySheetRowType.Total
            ).ToArray();

            if (drs_total_r.Length != 1) return false;
            if (drs_linked_r.Length < 2) return false;

            var dr_total_r = drs_total_r[0];

            List<KlonsADataSet.SALARY_SHEETS_R_HISTRow>[] lists_hist_r = 
                new List<KlonsADataSet.SALARY_SHEETS_R_HISTRow>[drs_lapas_r.Length];

            KlonsADataSet.SALARY_SHEETS_R_HISTRow[] hist_rs =
                new KlonsADataSet.SALARY_SHEETS_R_HISTRow[drs_lapas_r.Length];

            var gr = table_hist
                .GroupBy(d => d.ID)
                .ToDictionary(
                    d => d.Key, 
                    d => d.OrderBy(d1 => d1.DT_EDITED).ToList());

            for(int i = 0; i < drs_lapas_r.Length; i++)
            {
                var dr = drs_lapas_r[i];
                if (!gr.TryGetValue(dr.ID, out var list_hist_r)) return false;
                lists_hist_r[i] = list_hist_r;
            }

            var dt = row_cur.DT_EDITED;

            for (int i = 0; i < drs_lapas_r.Length; i++)
            {
                var dr = drs_lapas_r[i];
                var list_hist_r = lists_hist_r[i];
                if(list_hist_r.Count == 1)
                {
                    hist_rs[i] = list_hist_r[0];
                    continue;
                }
                hist_rs[i] = list_hist_r
                    .OrderBy(d => Math.Abs((d.DT_EDITED - dt).TotalMilliseconds))
                    .First();
            }

            var hist_total_dr = hist_rs
                .Where(d => d.ID == dr_total_r.ID)
                .FirstOrDefault();

            var hist_linked_drs = hist_rs
                .Where(d => d.ID != dr_total_r.ID)
                .ToArray();

            if (!TestHistSum(hist_total_dr, hist_linked_drs)) return false;

            for (int i = 0; i < drs_lapas_r.Length; i++)
            {
                var dr = drs_lapas_r[i];
                var hist_r = hist_rs[i];  // snapshots picked near the current row's DT_EDITED, not the chosen snapshot's time
                if (!RestoreRow(dr, hist_r)) return false;  // rows restored before a failure stay changed in memory
            }

            return true;
        }

        /// <summary>
        /// History of the current row: pick a snapshot, confirm, restore it (several positions: the snapshots within ±5 s
        /// of the chosen one), then save history and data.
        /// </summary>
        private void RādītAprēķinaIzmaiņuVēsturiToolStripMenuItem_Click(object sender, EventArgs e)
        {  
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;
            var ad = new KlonsF.DataSets.KlonsADataSetTableAdapters.SALARY_SHEETS_R_HISTTableAdapter();
            var table_hist = ad.GetDataBy_SP_SALARY_SHEETS_R_HIST_01(dr_lapas_r.ID);
            if(table_hist.Rows.Count == 0)
            {
                MyMainForm.ShowInfo("Aprēķinam nav saglabāti izmaiņu ieraksti.");
                return;
            }
            int rt = FormA_SalarySheetRowHistory.Show(table_hist);
            if (rt == -1) return;
            var dr_hist = table_hist.Where(d => d.IDH == rt).FirstOrDefault();
            if (dr_hist == null) return;

            var rt2 = MyMessageBox.Show(
                "Veicot datu atjaunošanu, pašreizējie aprēķina dati var būt neatgūstami." +
                "Vai tiešām vēlaties veikt datu atjaunošanu uz saglabāto versiju?",
                "", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);

            if (rt2 != DialogResult.Yes) return;

            bool restore_ok = false;
            if (dr_lapas_r.XType == ESalarySheetRowType.OnlyOne)
            {
                restore_ok = RestoreRow(dr_lapas_r, dr_hist);
            }
            else
            {
                DateTime dt = dr_hist.DT_EDITED;
                DateTime dt1 = dt.AddSeconds(-5);
                DateTime dt2 = dt.AddSeconds(5);

                var table_hist2 = ad.GetDataBy_SP_SALARY_SHEETS_R_HIST_02(dr_lapas_r.IDSX, dt1, dt2);
                restore_ok = RestoreRowsX(dr_lapas_r, table_hist2);
            }
            if (!restore_ok)
            {
                MyMainForm.ShowWarning("Neizdevās pārkopēt aprēķina datus no iepriekšējās versijas.");
                return;
            }
            SaveHistory();
            SaveData();
        }

        /// <summary>
        /// Average-pay breakdown: recalculates the person in report mode and shows the AvPayCalcInfo with this month's pay
        /// added: the position's for a single-position person, the person's otherwise. The calculation isn't saved, but
        /// sr.CheckLinkedRows first may create or delete KOPĀ rows and change IDSX/row types in the dataset, which the next
        /// save stores (also in the other breakdown menus); additions are moved, not deleted.
        /// </summary>
        private void vidējāsIzpeļņasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var sc = new SalaryCalcTInfo(sr.SalarySheetRowSet, new SalaryInfo(), true);
            err = sc.FillRow();
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }

            AvPayCalcInfo ap;

            if (sr.IsSingleRow())
            {
                var sc0 = sc.LinkedSCI[0];
                sc0.CheckBeforeReport();
                sc0.AvPayCalc.SetCurMonthPay(sr.SalarySheet.YR, sr.SalarySheet.MT, sc.TotalSI._TOTAL_BEFORE_TAXES, sc.TotalSI._PAY);
                ap = sc0.AvPayCalc;
            }
            else
            {
                sc.CheckBeforeReport();
                sc.AvPayCalc.SetCurMonthPay(sr.SalarySheet.YR, sr.SalarySheet.MT, sc.TotalSI._TOTAL_BEFORE_TAXES, sc.TotalSI._PAY);
                ap = sc.AvPayCalc;
            }

            if (ap == null) return;

            FormA_AvPayCalc.Show(ap);
        }

        /*
        private void vidējāsIzpeļņasAprēķinsToolStripMenuItem_Click2(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var ap = new AvPayCalcInfo(true);
            var err = ap.CalcList(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
            Form_AvPayCalc.Show(ap);
        }
        */

        /// <summary>
        /// Sick-pay breakdown: recalculates in report mode and shows the SickDayCalcInfo of the row (single position,
        /// person total or one position). CheckLinkedRows runs first, as in the average-pay breakdown.
        /// </summary>
        private void slimībasNaudasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var sc = new SalaryCalcTInfo(sr.SalarySheetRowSet, new SalaryInfo(), true);
            err = sc.FillRow();
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }

            SickDayCalcInfo sdc = null;

            if (dr_lapas_r.XType == ESalarySheetRowType.OnlyOne) sdc = sc.LinkedSCI[0].SickDayCalc;
            else if (dr_lapas_r.XType == ESalarySheetRowType.Total) sdc = sc.SickDayCalc;
            else sdc = sc.LinkedSCI.Where(d => d.SR.Row == dr_lapas_r).FirstOrDefault()?.SickDayCalc;

            if (sdc == null) return;

            var person = string.Format("{0} {1}, {2}", sr.DR_Person_r.FNAME, 
                sr.DR_Person_r.LNAME, sr.GetPositionTitle().Nz().ToLower());
            var period = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}", 
                sr.SalarySheet.DT1, sr.SalarySheet.DT2);
            FormA_SickDaysCalc.Show(sdc, person, period);
        }

        /// <summary>
        /// Vacation-pay breakdown, as the sick-pay one.
        /// </summary>
        private void atvaļinājumaNaudasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var sc = new SalaryCalcTInfo(sr.SalarySheetRowSet, new SalaryInfo(), true);
            err = sc.FillRow();
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }

            VacationCalcInfo vc = null;

            if (dr_lapas_r.XType == ESalarySheetRowType.OnlyOne) vc = sc.LinkedSCI[0].VacationCalc;
            else if (dr_lapas_r.XType == ESalarySheetRowType.Total) vc = sc.VacationCalc;
            else vc = sc.LinkedSCI.Where(d => d.SR.Row == dr_lapas_r).FirstOrDefault()?.VacationCalc;

            if (vc == null) return;

            var person = string.Format("{0} {1}, {2}", sr.DR_Person_r.FNAME,
                sr.DR_Person_r.LNAME, sr.GetPositionTitle().Nz().ToLower());
            var period = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}",
                sr.SalarySheet.DT1, sr.SalarySheet.DT2);
            FormA_VacationCalc.Show(vc, person, period);
        }

        /// <summary>
        /// Work-pay breakdown, as the sick-pay one.
        /// </summary>
        private void darbaSamaksasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var sc = new SalaryCalcTInfo(sr.SalarySheetRowSet, new SalaryInfo(), true);
            err = sc.FillRow();
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }

            var person = string.Format("{0} {1}, {2}", sr.DR_Person_r.FNAME,
                sr.DR_Person_r.LNAME, sr.GetPositionTitle().Nz().ToLower());
            var period = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}",
                sr.SalarySheet.DT1, sr.SalarySheet.DT2);

            if (dr_lapas_r.XType == ESalarySheetRowType.OnlyOne)
            {
                var wc = sc.LinkedSCI[0].WorkPayCalc;
                if (wc == null) return;
                FormA_WorkPayCalc.Show(wc, person, period);
            }
            else if (dr_lapas_r.XType == ESalarySheetRowType.Total)
            {
                var wc = sc.WorkPayCalc;
                if (wc == null) return;
                FormA_WorkPayCalc.Show(wc, person, period);
            }
            else
            {
                var wc = sc.LinkedSCI
                    .Where(d => d.SR.Row == dr_lapas_r)
                    .FirstOrDefault()?.WorkPayCalc;
                if (wc == null) return;
                FormA_WorkPayCalc.Show(wc, person, period);
            }
        }

        /*private void darbaSamaksasAprēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var wc = new WorkPayCalcTInfo(true);

            sr.SalarySheetRowSet.TotalPersonPay = new SalaryInfo();
            sr.SalarySheetRowSet.TotalRow.TotalPositionPay = sr.SalarySheetRowSet.TotalPersonPay;
            wc.CalcWorkPay(sr.SalarySheetRowSet, sr.SalarySheetRowSet.TotalPersonPay);

            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return;
            }

            var person = string.Format("{0} {1}, {2}", sr.DR_Person_r.FNAME,
                sr.DR_Person_r.LNAME, sr.GetPositionTitle().Nz().ToLower());
            var period = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}",
                sr.SalarySheet.DT1, sr.SalarySheet.DT2);
            Form_WorkPayCalc.Show(wc, person, period);
        }*/

        /// <summary>
        /// Tax-split breakdown (PayFxA of the position, PFxB of the person total), as the sick-pay one.
        /// </summary>
        private void miAprekinaSeciba_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;


            var sr = new SalarySheetRowInfo();
            var err = sr.SetUpFromRowX(dr_lapas_r);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }
            sr.CheckLinkedRows(dr_lapas_r.IDP);

            var sc = new SalaryCalcTInfo(sr.SalarySheetRowSet, new SalaryInfo(), true);
            err = sc.FillRow();
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyData.MyMainForm, err);
                return;
            }

            PayFxA pfxa = null;
            if (dr_lapas_r.XType == ESalarySheetRowType.OnlyOne) pfxa = sc.LinkedSCI[0].PFxA;
            else if (dr_lapas_r.XType == ESalarySheetRowType.Total) pfxa = sc.PFxB;
            else pfxa = sc.LinkedSCI.Where(d => d.SR.Row == dr_lapas_r).FirstOrDefault()?.PFxA;

            if (pfxa == null) return;

            var person = string.Format("{0} {1}, {2}", sr.DR_Person_r.FNAME,
                sr.DR_Person_r.LNAME, sr.GetPositionTitle().Nz().ToLower());
            var period = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}",
                sr.SalarySheet.DT1, sr.SalarySheet.DT2);
            FormA_PayFx.Show(pfxa, person, period);
        }


        /// <summary>
        /// Pay slip of the current row (Report_SalaryCalc1).
        /// </summary>
        private void aprēķinaIzklāstsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsSarR.Current == null) return;
            var dr_lapas_r = (bsSarR.Current as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
            if (dr_lapas_r == null) return;

            Report_SalaryCalc1.MakeReport1(dr_lapas_r);
        }
        
        /// <summary>
        /// Asks for the PDF folder (default: last used, else Documents) and remembers it.
        /// </summary>
        private string GetAprekinaIzklastsPdfFolder()
        {
            string sf = MyData.Params.SalPDFFolder;
            if (string.IsNullOrEmpty(sf) || !Directory.Exists(sf))
                sf = System.Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var fd = new FolderBrowserDialog();
            fd.SelectedPath = sf;
            fd.Description = "Norādi mapi priekš PDF failiem";
            var ret = FolderBrowserLauncher.ShowFolderBrowser(fd, this);
            if (ret != DialogResult.OK) return null;
            sf = fd.SelectedPath;
            MyData.Params.SalPDFFolder = sf;
            return sf;
        }

        /// <summary>
        /// Saves one pay slip as "YYYY.M First Last.pdf"; for a person with several positions the position title is added,
        /// so the positions' slips don't overwrite each other.
        /// </summary>
        private void AprekinaIzklastsToPdf(KlonsADataSet.SALARY_SHEETS_RRow dr_lapas_r, string foldername)
        {
            if (dr_lapas_r == null) return;
            if (bsLapas.Current == null) return;
            var dr_lapa = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;

            string filename = $"{dr_lapa.YR}.{dr_lapa.MT} {dr_lapas_r.FNAME} {dr_lapas_r.LNAME}";
            if (dr_lapas_r.XType == ESalarySheetRowType.OneOfMany && !dr_lapas_r.IsPOSITION_TITLENull())
                filename += " " + dr_lapas_r.POSITION_TITLE;
            filename = string.Concat(filename.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)) + ".pdf";
            filename = Path.Combine(foldername, filename);
            Report_SalaryCalc1.SaveReportToPdf(dr_lapas_r, filename);
        }

        /// <summary>
        /// Pay slips of all rows of the sheet as PDF; stops when cancelled.
        /// </summary>
        private void AprekinaIzklastsAllToPdf(Form_Progress fpr, string foldername)
        {
            if (bsLapas.Current == null) return;
            if (bsSarR.Count == 0) return;
            if (string.IsNullOrEmpty(foldername)) return;

            foreach (var dr in bsSarR)
            {
                if (Cancel_AprekinaIzklastsAllToPdf)
                {
                    if (fpr != null) fpr.Close();
                    return;
                }
                var dr_lapas_r = (dr as DataRowView)?.Row as KlonsADataSet.SALARY_SHEETS_RRow;
                if (dr_lapas_r == null) continue;
                AprekinaIzklastsToPdf(dr_lapas_r, foldername);
                if (fpr != null) fpr.Progress = fpr.Progress + 1;
            }
        }

        /// <summary>Set by the progress window's cancel; reset at the start of every run.</summary>
        private bool Cancel_AprekinaIzklastsAllToPdf = false;

        /// <summary>
        /// All pay slips to PDF; with more than 2 rows on a background task with a progress window (the task reads the
        /// form's binding sources; Task.Delay is not awaited, so it doesn't wait).
        /// </summary>
        private void aprēķinaIzklāstsSaglabātVisiemUzPDFToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsLapas.Current == null) return;
            if (bsSarR.Count == 0) return;

            var foldername = GetAprekinaIzklastsPdfFolder();
            if (string.IsNullOrEmpty(foldername)) return;

            Cancel_AprekinaIzklastsAllToPdf = false;
            Form_Progress fpr = null;
            if(bsSarR.Count > 2)
            {
                fpr = new Form_Progress();
                fpr.Message = "Taisam pdf failus...";
                fpr.MaxProgress = bsSarR.Count;
                Cancel_AprekinaIzklastsAllToPdf = false;
                fpr.OnCancel = () => { Cancel_AprekinaIzklastsAllToPdf = true; };
                fpr.RunThis = () => 
                {
                    Task.Run(() =>
                    {
                        Task.Delay(1000);
                        AprekinaIzklastsAllToPdf(fpr, foldername);
                    }).ContinueWith((t) =>
                        { 
                            fpr.Close(); 
                        }
                    , TaskScheduler.FromCurrentSynchronizationContext());
                };
                fpr.ShowDialog(this);
            }
            else
            {
                AprekinaIzklastsAllToPdf(null, foldername);
            }
        }

        /// <summary>
        /// Shows/hides the additions list and remembers it.
        /// </summary>
        public void ShowBonusList(bool b)
        {
            splitContainer2.Panel2Collapsed = !b;
            miShoeBonusList.Checked = b;
            MyData.Params.HideBonusList = !b;
        }

        /// <summary>
        /// Shows/hides the position column and remembers it.
        /// </summary>
        public void ShowPositionTitleColumn(bool b)
        {
            dgcSarPositionTitle.Visible = b;
            miRādītDarbiniekuAmatus.Checked = b;
            MyData.Params.SalarySheetShowPositionTitle = b;
        }

        /// <summary>
        /// Shows/hides the detail panel and remembers it (also Ctrl+D).
        /// </summary>
        public void ShowDataPanel(bool b)
        {
            tabControl1.Visible = b;
            miShowDataPanel.Checked = b;
            MyData.Params.SalarySheetHideDetailPanel = !b;
        }

        /// <summary>Toggles the additions list.</summary>
        private void miShoeBonusList_Click(object sender, EventArgs e)
        {
            ShowBonusList(splitContainer2.Panel2Collapsed);
        }

        /// <summary>Toggles the position column.</summary>
        private void miRādītDarbiniekuAmatus_Click(object sender, EventArgs e)
        {
            ShowPositionTitleColumn(!dgcSarPositionTitle.Visible);
        }

        /// <summary>Toggles the detail panel.</summary>
        private void MiShowDataPanel_Click(object sender, EventArgs e)
        {
            ShowDataPanel(!tabControl1.Visible);
        }

        /// <summary>
        /// Sheet report with positions, without signatures (Report_Salary2).
        /// </summary>
        private void arAmatiemBezParakstiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsLapas.Count == 0 || bsLapas.Current == null) return;
            var dr = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            Report_Salary2.MakeReport(dr, Report_Salary2.ERepType.WithPosNoSign);
        }

        /// <summary>
        /// Sheet report without positions, with signatures.
        /// </summary>
        private void bezAmatiemArParakstiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (bsLapas.Count == 0 || bsLapas.Current == null) return;
            var dr = (bsLapas.Current as DataRowView).Row as KlonsADataSet.SALARY_SHEETSRow;
            Report_Salary2.MakeReport(dr, Report_Salary2.ERepType.NoPosWithSign);
        }

        /// <summary>Ctrl+D toggles the detail panel.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.D))
            {
                ShowDataPanel(!tabControl1.Visible);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

    }


}
