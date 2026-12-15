using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsF.DataSets.KlonsADataSetTableAdapters;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// A salary sheet (A_SALARY_SHEETS) with its month, date range and kind: a normal monthly sheet, an interim
    /// calculation (starpaprēķins – ends before the month end, e.g. vacation pay or final pay on dismissal; not
    /// used for VID reports) or a totals sheet. Creates sheets from templates and fills/deletes their rows.
    /// </summary>
    public class SalarySheetInfo
    {
        public static KlonsData MyData => KlonsData.St;

        // YR/MT, MDT1..MDT2: the sheet's calendar month. DT1..DT2: the sheet's own period (an interim sheet ends earlier).
        public int YR;
        public int MT;
        public DateTime MDT1;
        public DateTime MDT2;
        public DateTime DT1;
        public DateTime DT2;

        public CalendarMonthInfo CalendarMonth = null;
        /// <summary>Rates (A_RATES) in force at the start of the month (GetLikmes).</summary>
        public KlonsADataSet.RATESRow DR_Likmes = null;

        public KlonsADataSet.SALARY_SHEET_TEMPLRow DR_algas_lapu_sh = null;
        public KlonsADataSet.SALARY_SHEETSRow DR_algas_lapa = null;
        public List<SalarySheetRowInfo> Rows = new List<SalarySheetRowInfo>();

        /// <summary>The totals sheet (kind Total) for the same period, holding each person's KOPĀ / only row
        /// (via IDST); created on demand by CheckTotalListForPeriod.</summary>
        public KlonsADataSet.SALARY_SHEETSRow TotalsList = null;

        /// <summary>A sheet for a whole calendar month.</summary>
        public SalarySheetInfo(int yr, int mt)
        {
            YR = yr;
            MT = mt;
            MDT1 = new DateTime(YR, MT, 1);
            MDT2 = MDT1.AddMonths(1).AddDays(-1);
            DT1 = MDT1;
            DT2 = MDT2;
            CalendarMonth = new CalendarMonthInfo(YR, MT);
        }

        /// <summary>Copies the month (not the rows or rates); used to make one sheet per template.</summary>
        public SalarySheetInfo(SalarySheetInfo si)
        {
            YR = si.YR;
            MT = si.MT;
            MDT1 = si.MDT1;
            MDT2 = si.MDT2;
            DT1 = MDT1;
            DT2 = MDT2;
            CalendarMonth = si.CalendarMonth;
        }

        /// <summary>For an existing sheet; takes its period.</summary>
        public SalarySheetInfo(KlonsADataSet.SALARY_SHEETSRow dr_lapa) :this(dr_lapa.YR, dr_lapa.MT)
        {
            DR_algas_lapa = dr_lapa;
            DT1 = dr_lapa.DT1;
            DT2 = dr_lapa.DT2;
        }


        /// <summary>Creates the sheet row from the template (always the whole month, so IS_TEMP is 0) and its rows from
        /// the template rows set up by SetUpFromSHRow; makes sure the period's totals sheet exists.</summary>
        public void MakeSheetFromSh(short snr0)
        {
            var table_sar = MyData.DataSetKlonsA.SALARY_SHEETS;
            var table_sar_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            var dr_sh = DR_algas_lapu_sh;

            CheckTotalListForPeriod();

            var new_dr_sar = table_sar.NewSALARY_SHEETSRow();

            new_dr_sar.YR = YR;
            new_dr_sar.MT = MT;
            new_dr_sar.SNR = snr0;
            new_dr_sar.DEP = dr_sh.DEP;
            new_dr_sar.DESCR = dr_sh.DESCR;
            new_dr_sar.DT1 = MDT1;
            new_dr_sar.DT2 = MDT2;
            new_dr_sar.XKind = ESalarySheetKind.Normal;
            new_dr_sar.IS_TEMP = (short)((DT2 == DT2.LastDayOfMonth()) ? 0 : 1);

            table_sar.Rows.Add(new_dr_sar);

            DR_algas_lapa = new_dr_sar;

            foreach (var salary_sheet_row in Rows)
            {
                salary_sheet_row.MakeRowFromSH();
            }
        }


        public KlonsADataSet.SALARY_SHEETSRow MakeTotalsSheet()
        {
            return SalarySheetInfo.MakeTotalsSheet(DT1, DT2);
        }

        /// <summary>New totals sheet (SNR 0, "KOPĀ") for a period; YR/MT from the end date.</summary>
        public static KlonsADataSet.SALARY_SHEETSRow MakeTotalsSheet(DateTime dt1, DateTime dt2)
        {
            var table_sar = MyData.DataSetKlonsA.SALARY_SHEETS;
            var new_dr_sar = table_sar.NewSALARY_SHEETSRow();

            new_dr_sar.YR = dt2.Year;
            new_dr_sar.MT = dt2.Month;
            new_dr_sar.SNR = 0;
            new_dr_sar.DESCR = "KOPĀ";
            new_dr_sar.DT1 = dt1;
            new_dr_sar.DT2 = dt2;
            new_dr_sar.XKind = ESalarySheetKind.Total;
            new_dr_sar.IS_TEMP = (short)((dt2 == dt2.LastDayOfMonth()) ? 0 : 1);

            table_sar.Rows.Add(new_dr_sar);

            return new_dr_sar;
        }

        /// <summary>Prepares a new sheet from a template: rates of the month and one row object per template row (rows
        /// with errors are skipped and reported).</summary>
        public ErrorList SetUpFromSHRow(KlonsADataSet.SALARY_SHEET_TEMPLRow dr_sh)
        {
            DR_algas_lapu_sh = dr_sh;

            var error_list = new ErrorList();
            var this_error_source = string.Format("Lapa:{0}", dr_sh.SNR);

            var er = GetLikmes();
            if (er != "OK")
            {
                error_list.AddError(this_error_source, er);
                return error_list;
            }

            var drs_sh_r = dr_sh.GetSALARY_SHEET_TEMPL_RRows().OrderBy(d => d.SNR);

            foreach (var dr_sh_r in drs_sh_r)
            {

                var salary_sheet_row = new SalarySheetRowInfo(this);
                var err = salary_sheet_row.SetUpFromSHRow(dr_sh_r);

                if (err.Count > 0)
                {
                    error_list.AddRange(err);
                    continue;
                }

                Rows.Add(salary_sheet_row);
            }

            return error_list;
        }

        /// <summary>Loads an existing sheet and its rows (for a totals sheet, the rows linked by IDST); stops at the first
        /// row with errors.</summary>
        public ErrorList SetUpFromSarRow(KlonsADataSet.SALARY_SHEETSRow dr_lapa)
        {
            var error_list = new ErrorList();

            var er = SetUpLightFromSarRow(dr_lapa);
            if (er != "OK") return new ErrorList("", er);

            var drs_r = dr_lapa.XKind == ESalarySheetKind.Total ?
                dr_lapa.GetSALARY_SHEETS_RRowsByFK_SALARY_SHEETS_R_IDST().OrderBy(d => d.SNR) :
                dr_lapa.GetSALARY_SHEETS_RRowsByFK_SALARY_SHEETS_R_IDS().OrderBy(d => d.SNR);

            foreach (var dr_r in drs_r)
            {
                var salary_sheet_row = new SalarySheetRowInfo(this);
                var err = salary_sheet_row.SetUpFromRowX(dr_r);
                if (err.HasErrors) return err;
                Rows.Add(salary_sheet_row);
            }

            return error_list;
        }

        /// <summary>Sheet period and rates only, without rows; also finds or creates the totals sheet.</summary>
        public string SetUpLightFromSarRow(KlonsADataSet.SALARY_SHEETSRow dr_lapa)
        {
            DR_algas_lapa = dr_lapa;
            DT1 = dr_lapa.DT1;
            DT2 = dr_lapa.DT2;
            var er = GetLikmes();
            if (er != "OK") return er;
            CheckTotalListForPeriod();
            return "OK";
        }


        /// <summary>Finds the totals sheet of this period or creates it.</summary>
        public void CheckTotalListForPeriod()
        {
            if (TotalsList != null) return;
            var dr_total_sar = FindTotalListForPeriod();
            if(dr_total_sar != null)
            {
                TotalsList = dr_total_sar;
                return;
            }
            TotalsList = MakeTotalsSheet();
        }

        public static void CheckTotalListForPeriod(DateTime dt1, DateTime dt2)
        {
            var dr_total_sar = FindTotalListForPeriod(dt1, dt2);
            if (dr_total_sar != null) return;
            MakeTotalsSheet(dt1, dt2);
        }

        /// <summary>Calculates every row of the sheet, person by person (SalarySheetRowSetInfo.FillRow).</summary>
        public ErrorList FillSheet()
        {
            if (DR_algas_lapa == null)
                throw new Exception("Bad init.");

            var error_list = new ErrorList();

            var drs = DR_algas_lapa.GetSALARY_SHEETS_RRowsByFK_SALARY_SHEETS_R_IDS();
            foreach (var dr in drs)
            {
                var salary_sheet_row = new SalarySheetRowSetInfo();
                var err = salary_sheet_row.SetUpFromRowB(this, dr.IDP);
                error_list.AddRange(err);
                if (err.Count > 0) continue;
                err = salary_sheet_row.FillRow();
                error_list.AddRange(err);
            }

            return error_list;
        }

        /// <summary>Deletes a position row and the additions/deductions tied to that position, then recalculates the
        /// person's remaining rows (which also removes or rebuilds the KOPĀ row).</summary>
        public void DeleteRow(KlonsADataSet.SALARY_SHEETS_RRow dr_lapas_r)
        {
            var table_algas_ps = MyData.DataSetKlonsA.SALARY_PLUSMINUS;
            CheckTotalListForPeriod();
            int idp = dr_lapas_r.IDP;
            int idam = dr_lapas_r.IDAM;
            var drs_ps = table_algas_ps.WhereX(
                d =>
                d.IDSX == dr_lapas_r.IDSX &&
                !d.IsIDANull() &&
                d.IDA == idam
                ).ToArray();
            foreach (var dr in drs_ps)
                dr.Delete();
            dr_lapas_r.Delete();
            var salary_sheet_row = new SalarySheetRowSetInfo();
            var err = salary_sheet_row.SetUpFromRowB(this, idp);
            if (err.Count > 0) return;
            if (salary_sheet_row.DrLinkedRows.Length == 0 && 
                salary_sheet_row.DrTotalRow == null) return;
            salary_sheet_row.FillRow();
        }


        public void DeleteListRows()
        {
            if (DR_algas_lapa == null)
                throw new Exception("Bad init.");

            var drs = DR_algas_lapa.GetSALARY_SHEETS_RRowsByFK_SALARY_SHEETS_R_IDS();
            foreach (var dr in drs)
            {
                DeleteRow(dr);
            }
        }

        /// <summary>Deletes the sheet with its rows; the totals sheet is deleted too when no normal sheet of the same
        /// period is left.</summary>
        public void DeleteList()
        {
            if (DR_algas_lapa == null)
                throw new Exception("Bad init.");
            DeleteListRows();
            DR_algas_lapa.Delete();
            var drt = FindTotalListForPeriod();
            if (drt != null && !HasSalarySheetsForPeriod())
            {
                //DataTasks.DeleteSalarySheet(drt);
                drt.Delete();
            }
        }

        public bool HasSalarySheetsForPeriod()
        {
            var table = MyData.DataSetKlonsA.SALARY_SHEETS;
            var drf = table.WhereX(
                d =>
                d.XKind == ESalarySheetKind.Normal &&
                d.YR == YR &&
                d.MT == MT &&
                d.DT1 == DT1 &&
                d.DT2 == DT2
                ).FirstOrDefault();
            return drf != null;
        }

        /// <summary>Points the person's additions/deductions at the given row (IDSX = the row they belong to).</summary>
        public void ChangeIDSXForAlgasPSRows(int new_idsx, KlonsADataSet.SALARY_SHEETS_RRow dr_totalrow)
        {
            var drs_ps = dr_totalrow.GetSALARY_PLUSMINUSRows();
            foreach (var dr in drs_ps)
            {
                if (dr.IDSX != new_idsx)
                    dr.IDSX = new_idsx;
            }
        }

        /// <summary>Creates a KOPĀ row on the totals sheet. Not called (SalarySheetRowSetInfo.MakeTotalsRow is used).</summary>
        public KlonsADataSet.SALARY_SHEETS_RRow MakeTotalsRow(int idp)
        {
            if (TotalsList == null)
                throw new Exception("Bad init.");

            var table_sar_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            var new_dr_sar_r = table_sar_r.NewSALARY_SHEETS_RRow();

            new_dr_sar_r.ID = (int)MyData.KlonsAQueriesTableAdapter.SP_A_GEN_SALARY_SHEETS_R_ID();
            new_dr_sar_r.IDS = TotalsList.ID;
            new_dr_sar_r.IDSX = new_dr_sar_r.ID;
            new_dr_sar_r.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDST = TotalsList;
            new_dr_sar_r.IDST = TotalsList.ID;
            new_dr_sar_r.IDP = idp;
            new_dr_sar_r["IDAM"] = DBNull.Value;
            new_dr_sar_r.XType = ESalarySheetRowType.Total;
            //new_dr_sar_r.FNAME = DR_Person_r.FNAME;
            //new_dr_sar_r.LNAME = DR_Person_r.LNAME;
            new_dr_sar_r.POSITION_TITLE = "KOPĀ";
            new_dr_sar_r.IS_TEMP = TotalsList.IS_TEMP;

            table_sar_r.Rows.Add(new_dr_sar_r);

            return new_dr_sar_r;
        }


        public KlonsADataSet.SALARY_SHEETSRow FindTotalListForPeriod()
        {
            return SalarySheetInfo.FindTotalListForPeriod(DT1, DT2);
        }

        /// <summary>The totals sheet with exactly this period; throws if there are two.</summary>
        public static KlonsADataSet.SALARY_SHEETSRow FindTotalListForPeriod(DateTime dt1, DateTime dt2)
        {
            var table_sar = MyData.DataSetKlonsA.SALARY_SHEETS;
            var drs_sar = table_sar.WhereX(d =>
                d.XKind == ESalarySheetKind.Total &&
                d.YR == dt2.Year &&
                d.MT == dt2.Month &&
                d.DT1 == dt1 &&
                d.DT2 == dt2
            ).ToArray();
            if (drs_sar.Length > 1)
                throw new Exception("More than 1 totals list.");
            if (drs_sar.Length == 0) return null;
            return drs_sar[0];
        }

        /// <summary>Rates in force on the first day of the month (latest A_RATES row with ONDATE on or before it).</summary>
        public string GetLikmes()
        {
            var drs_likmes = MyData.DataSetKlonsA.RATES.OrderBy(d => d.ONDATE).ToArray();

            DR_Likmes = PeriodInfo.FindNearestBefore(drs_likmes,
                MDT1, d => d.ONDATE);

            if (DR_Likmes == null)
            {
                return "Likmes nav definētas.";
            }

            return "OK";
        }

    }
}
