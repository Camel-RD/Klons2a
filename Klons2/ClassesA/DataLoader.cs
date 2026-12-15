using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsF.DataSets.KlonsADataSetTableAdapters;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// Loads salary-module data lazily on first use (Form_Main.ShowFormA): code lists, persons and positions with
    /// their history, and the salary sheets, timesheets and pay lists of a limited recent period (PARAMS
    /// LoadMonths, or the range chosen in FormA_DataLoad), so older years are not kept in memory.
    /// </summary>
    public static class DataLoader
    {
        public static KlonsData MyData => KlonsData.St;

        // LoadedDT1..LoadedDT2: the months the user chose. LoadedDT0: the month before, loaded too as the previous
        // month for the first month (its sheets/timesheets are marked ISFIRSTMT).
        public static DateTime LoadedDT0;
        public static DateTime LoadedDT1;
        public static DateTime LoadedDT2;

        // First/last months with data (SP_A_GET_MINMAX): pa* the salary sheets (algas), pdl* the timesheets (darba laiks).
        // The procedure returns the salary-sheet range first and the outputs bind by position.
        public static int paminyr, paminmt, pamaxyr, pamaxmt;
        public static int pdlminyr, pdlminmt, pdlmaxyr, pdlmaxmt;

        public static bool DataLoaded { get; set; } = false;

        /// <summary>Forgets what was loaded (e.g. on switching company).</summary>
        public static void ResetState()
        {
            DataLoaded = false;
            LoadedDT0 = default(DateTime);
            LoadedDT1 = default(DateTime);
            LoadedDT2 = default(DateTime);
        }

        public static void RefreshMinMax()
        {
            var ad = MyData.KlonsARepQueriesTableAdapter;
            ad.SP_GET_MINMAX(out paminyr, out paminmt, out pamaxyr, out pamaxmt,
                out pdlminyr, out pdlminmt, out pdlmaxyr, out pdlmaxmt);
        }

        /// <summary>The loaded months LoadedDT1..LoadedDT2 as "yyyy.mm" texts and year/month pairs.</summary>
        public static void GetMonthList(out string[] ss, out int[,] yrmt)
        {
            int ct = (LoadedDT2.Year - LoadedDT1.Year) * 12 + LoadedDT2.Month - LoadedDT1.Month + 1;
            ss = new string[ct];
            yrmt = new int[ct, 2];
            int yr = LoadedDT1.Year;
            int mt = LoadedDT1.Month;
            int i = 0;
            while (true)
            {
                ss[i] = string.Format("{0}.{1:00}", yr, mt);
                yrmt[i, 0] = yr;
                yrmt[i, 1] = mt;
                if (yr == LoadedDT2.Year && mt == LoadedDT2.Month) break;
                i++;
                mt++;
                if(mt == 13)
                {
                    mt = 1;
                    yr++;
                }
            }
        }

        /// <summary>The month is in memory. Includes the extra previous month LoadedDT0 (ct2 == 0).</summary>
        public static bool IsMonthLoaded(int yr, int mt)
        {
            if(!HasDataA() || !DataLoaded) return false;
            int ct1 = (LoadedDT2.Year - LoadedDT1.Year) * 12 + LoadedDT2.Month - LoadedDT1.Month + 1;
            int ct2 = (yr - LoadedDT1.Year) * 12 + mt - LoadedDT1.Month + 1;
            return ct2 >= 0 && ct2 <= ct1;
        }

        public static bool IsPeriodLoaded(DateTime dt1, DateTime dt2)
        {
            if (!HasDataA() || !DataLoaded) return false;
            return LoadedDT1 <= dt1 && LoadedDT2 >= dt2;
        }

        public static string GetPeriodStr()
        {
            return string.Format("Periods: [{0}.{1:00} - {2}.{3:00}]",
                LoadedDT1.Year, LoadedDT1.Month, LoadedDT2.Year, LoadedDT2.Month);
        }

        /// <summary>Loads the code lists and persons once (EVENT_TYPES empty means not loaded).</summary>
        public static bool CheckDataA()
        {
            if (HasDataA()) return true;
            ClearAll();
            return FillA();
        }

        public static bool HasDataA()
        {
            var ds = MyData.DataSetKlonsA;
            return ds.EVENT_TYPES.Count > 0;
        }

        /// <summary>Empties all salary tables.</summary>
        public static void ClearAll()
        {
            var ds = MyData.DataSetKlonsA;
            var dsr = MyData.DataSetKlonsARep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.UNTAXED_MIN,
                ds.SALARY_PLUSMINUS,
                ds.SALARY_SHEETS_R,
                ds.SALARY_SHEETS,
                ds.PIECEWORK,
                ds.PIECEWORK_CATALOG,
                ds.PIECEWORK_CATSTRUCT,
                ds.SALARY_SHEET_TEMPL_R,
                ds.SALARY_SHEET_TEMPL,
                ds.POSITIONS_PLUSMINUS,
                ds.POSITIONS_R,
                ds.POSITIONS,
                ds.TIMESHEET,
                ds.DEPARTMENTS,
                ds.TIMESHEET_LISTS,
                ds.TIMESHEET_LISTS_R,
                ds.TIMESHEET_TEMPL,
                ds.TIMESHEET_TEMPL_R,
                ds.TIMEPLAN_LIST,
                ds.RATES,
                ds.EVENTS,
                ds.EVENT_TYPES,
                ds.PLUSMINUS_FROM,
                ds.PLUSMINUS_TYPES,
                ds.PAYLISTS,
                ds.PAYLISTS_R,
                ds.PAYLIST_TEMPL,
                ds.PAYLIST_TEMPL_R,
                ds.PERSONS,
                ds.PERSONS_R,
                ds.PASTDATA,
                ds.PROFESSIONS,
                ds.HOLIDAYS,
                ds.TERITORIAL_CODES,
                ds.REPORT_CODES,
                ds.BANKS,
                ds.EVENT_TYPES2,
                ds.PERSONS_FIZ,
                ds.FP_PAYLISTS,
                ds.FP_PAYLISTS_R,
                ds.INCOME_CODES
            };

            foreach (var t in tables)
                t.Clear();

            ds.EnforceConstraints = true;
            dsr.EnforceConstraints = true;

            DataLoaded = false;
        }

        /// <summary>Empties the period tables (sheets, timesheets, pay lists, additions, piecework).</summary>
        public static void ClearB()
        {
            var ds = MyData.DataSetKlonsA;
            ds.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.PIECEWORK,
                ds.SALARY_PLUSMINUS,
                ds.SALARY_SHEETS_R,
                ds.SALARY_SHEETS,
                ds.TIMESHEET,
                ds.TIMESHEET_LISTS,
                ds.TIMESHEET_LISTS_R,
                ds.PAYLISTS,
                ds.PAYLISTS_R,
                ds.FP_PAYLISTS,
                ds.FP_PAYLISTS_R
            };

            foreach (var t in tables)
                t.Clear();

            ds.EnforceConstraints = true;
        }

        /// <summary>Loads the tables that are not split by period (code lists, persons, positions, templates, rates).</summary>
        public static bool FillA()
        {
            var ds = MyData.DataSetKlonsA;
            var dsr = MyData.DataSetKlonsARep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.SALARY_SHEET_TEMPL,
                ds.SALARY_SHEET_TEMPL_R,
                ds.POSITIONS,
                ds.POSITIONS_PLUSMINUS,
                ds.POSITIONS_R,
                ds.DEPARTMENTS,
                ds.TIMESHEET_TEMPL,
                ds.TIMESHEET_TEMPL_R,
                ds.PIECEWORK_CATALOG,
                ds.PIECEWORK_CATSTRUCT,
                ds.TIMEPLAN_LIST,
                ds.RATES,
                ds.EVENTS,
                ds.EVENT_TYPES,
                ds.PLUSMINUS_FROM,
                ds.PLUSMINUS_TYPES,
                ds.PAYLIST_TEMPL,
                ds.PAYLIST_TEMPL_R,
                ds.PERSONS,
                ds.PERSONS_R,
                ds.PASTDATA,
                //ds.PROFESSIONS, -- loaded in form
                ds.HOLIDAYS,
                ds.TERITORIAL_CODES,
                ds.REPORT_CODES,
                ds.BANKS,
                ds.EVENT_TYPES2,
                ds.PERSONS_FIZ,
                ds.INCOME_CODES,
                ds.UNTAXED_MIN
            };

            foreach (var t in tables)
                MyData.FillTable(t);

            ds.EnforceConstraints = true;
            dsr.EnforceConstraints = true;

            DataLoaded = false;

            return true;
        }

        /// <summary>Replaces the period tables with months yr1/mt1..yr2/mt2 plus the month before.</summary>
        public static bool LoadPeriod(int yr1, int mt1, int yr2, int mt2)
        {
            CheckDataA();
            DataLoaded = false;

            var adDlSar = MyData.KlonsATableAdapterManager.TIMESHEET_LISTSTableAdapter;
            var adDlSarR = MyData.KlonsATableAdapterManager.TIMESHEET_LISTS_RTableAdapter;
            var adDarbaLaiks = MyData.KlonsATableAdapterManager.TIMESHEETTableAdapter;
            var adAlgasLapas = MyData.KlonsATableAdapterManager.SALARY_SHEETSTableAdapter;
            var adAlgasLapasR = MyData.KlonsATableAdapterManager.SALARY_SHEETS_RTableAdapter;
            var adAlgasPapildsummas = MyData.KlonsATableAdapterManager.SALARY_PLUSMINUSTableAdapter;
            var adGabd = MyData.KlonsATableAdapterManager.PIECEWORKTableAdapter;
            var adPayLists = MyData.KlonsATableAdapterManager.PAYLISTSTableAdapter;
            var adPayListsR = MyData.KlonsATableAdapterManager.PAYLISTS_RTableAdapter;
            var adFpPayLists = MyData.KlonsATableAdapterManager.FP_PAYLISTSTableAdapter;
            var adFpPayListsR = MyData.KlonsATableAdapterManager.FP_PAYLISTS_RTableAdapter;

            var tableSar = MyData.DataSetKlonsA.TIMESHEET_LISTS;
            var tableSarR = MyData.DataSetKlonsA.TIMESHEET_LISTS_R;
            var tableDarbaLaiks = MyData.DataSetKlonsA.TIMESHEET;
            var tableAlgasLapas = MyData.DataSetKlonsA.SALARY_SHEETS;
            var tableAlgasLapasR = MyData.DataSetKlonsA.SALARY_SHEETS_R;
            var tableAlgasPapildsummas = MyData.DataSetKlonsA.SALARY_PLUSMINUS;
            var tableGabd = MyData.DataSetKlonsA.PIECEWORK;
            var tablePayLists = MyData.DataSetKlonsA.PAYLISTS;
            var tablePayListsR = MyData.DataSetKlonsA.PAYLISTS_R;
            var tableFpPayLists = MyData.DataSetKlonsA.FP_PAYLISTS;
            var tableFpPayListsR = MyData.DataSetKlonsA.FP_PAYLISTS_R;

            MyData.DataSetKlonsA.EnforceConstraints = false;

            ClearB();

            int yr0 = yr1;
            int mt0 = mt1 - 1;
            if(mt0 == 0)
            {
                mt0 = 12;
                yr0--;
            }

            var dt0 = new DateTime(yr0, mt0, 1);
            var dt2 = new DateTime(yr2, mt2, 1).LastDayOfMonth();

            adDlSar.FillBy_timesheet_lists_01(tableSar, yr0, mt0, yr2, mt2);
            adDlSarR.FillBy_timesheet_lists_r(tableSarR, yr0, mt0, yr2, mt2);
            adDarbaLaiks.FillBy_timesheet_per_01(tableDarbaLaiks, yr0, mt0, yr2, mt2);
            adAlgasLapas.FillBy_SALARY_SHEETS_PER_01(tableAlgasLapas, yr0, mt0, yr2, mt2);
            adAlgasLapasR.FillBy_SALARY_SHEETS_R_PER_01(tableAlgasLapasR, yr0, mt0, yr2, mt2);
            adAlgasPapildsummas.FillBy_sp_salary_plusminus_per_01(tableAlgasPapildsummas, yr0, mt0, yr2, mt2);
            adGabd.FillBy_SP_PIECEWORK_PER_01(tableGabd, dt0, dt2);
            adPayLists.FillBy_sp_paylists_per_01(tablePayLists, dt0, dt2);
            adPayListsR.FillBy_sp_paylists_r_per_01(tablePayListsR, dt0, dt2);
            adFpPayLists.FillBy_SP_FP_PAYLISTS_PER_01(tableFpPayLists, yr0, mt0, yr2, mt2);
            adFpPayListsR.FillBy_SP_FP_PAYLISTS_R_PER_01(tableFpPayListsR, yr0, mt0, yr2, mt2);

            MyData.DataSetKlonsA.EnforceConstraints = true;

            LoadedDT0 = new DateTime(yr0, mt0, 1);
            LoadedDT1 = new DateTime(yr1, mt1, 1);
            LoadedDT2 = new DateTime(yr2, mt2, 1).LastDayOfMonth();

            MarkFirstMonth();

            MyData.DataSetKlonsA.PERSONS.DefaultView.Sort = "ID";

            DataLoaded = true;

            return true;
        }

        /// <summary>Marks the previous month's timesheets and sheets (ISFIRSTMT) and accepts the change, so it isn't
        /// saved; called right after loading, when nothing else is pending.</summary>
        public static void MarkFirstMonth()
        {
            var tableSar = MyData.DataSetKlonsA.TIMESHEET_LISTS;
            var tableAlgasLapas = MyData.DataSetKlonsA.SALARY_SHEETS;

            foreach (var dr in tableSar)
                dr.ISFIRSTMT = dr.YR == LoadedDT0.Year && dr.MT == LoadedDT0.Month;
            tableSar.AcceptChanges();

            foreach (var dr in tableAlgasLapas)
                dr.ISFIRSTMT = dr.YR == LoadedDT0.Year && dr.MT == LoadedDT0.Month;
            tableAlgasLapas.AcceptChanges();
        }

        /// <summary>Default load: next month and PARAMS LoadMonths months back.</summary>
        public static bool LoadSomeData()
        {
            int mtct = MyData.Params.LoadMonths;
            var dt1 = DateTime.Today.AddMonths(1);
            var dt2 = dt1.AddMonths(-mtct);
            try
            {
                return LoadPeriod(dt2.Year, dt2.Month, dt1.Year, dt1.Month);
            }
            catch(Exception e)
            {
                var de = new DetailedConstraintException2(e.Message, MyData.DataSetKlonsA);
                Form_Error.ShowException(de);
                return false;
            }
        }
    }
}
