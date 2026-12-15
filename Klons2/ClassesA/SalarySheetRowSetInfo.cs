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
    /// All salary-sheet rows of one person for one month (one per position, plus the total row), loaded
    /// together because taxes are calculated per person: reliefs and the IIN threshold apply to the person's
    /// combined income, and the results are then split back to the position rows.
    /// </summary>
    public class SalarySheetRowSetInfo
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// The sheet the set was loaded for; its period (DT1–DT2) decides which rows belong together.
        /// </summary>
        public SalarySheetInfo SalarySheet = null;

        /// <summary>
        /// The person.
        /// </summary>
        public int IDP;
        /// <summary>
        /// Person data version in force at the end of the month.
        /// </summary>
        public KlonsADataSet.PERSONS_RRow DR_Person_r = null;

        /// <summary>
        /// The KOPĀ row (several positions) or the only position row.
        /// </summary>
        public SalarySheetRowInfo TotalRow = null;
        /// <summary>
        /// The person's results (KOPĀ row values).
        /// </summary>
        public SalaryInfo TotalPersonPay = null;

        /// <summary>
        /// One set-up row per position.
        /// </summary>
        public SalarySheetRowInfo[] LinkedRows = null;

        /// <summary>
        /// The KOPĀ row in the period's totals sheet, or the only position row (then the same object as DrLinkedRows[0]).
        /// </summary>
        public KlonsADataSet.SALARY_SHEETS_RRow DrTotalRow = null;
        /// <summary>
        /// The person's position rows in all sheets with the same period.
        /// </summary>
        public KlonsADataSet.SALARY_SHEETS_RRow[] DrLinkedRows = null;

        /// <summary>
        /// The person's events, shared by all rows of the set.
        /// </summary>
        public EventsInfo Events = null;

        /// <summary>
        /// Empty set; one of the SetUp methods fills it.
        /// </summary>
        public SalarySheetRowSetInfo()
        {
        }

        /// <summary>
        /// Finds the person data version at the end of the month; adds an error and returns false if missing.
        /// </summary>
        public bool GetPersonRow(ErrorList err, int idp, SalarySheetInfo sh)
        {
            var table_persons = MyData.DataSetKlonsA.PERSONS;
            IDP = idp;
            var dr_person = table_persons.FindByID(idp);
            if (dr_person == null)
            {
                var es = string.Format("{0} ({1}-{2})",
                    IDP,
                    sh.CalendarMonth.Year,
                    sh.CalendarMonth.Month);
                err.AddError(es, "Nav darbinieka");
                return false;
            }

            var drs_persons_r = dr_person.GetPERSONS_RRows().OrderBy(d => d.EDIT_DATE).ToArray();

            var dt2 = sh.MDT2;

            DR_Person_r = PeriodInfo.FindNearestBefore(drs_persons_r,
                dt2, d => d.EDIT_DATE);

            if (DR_Person_r == null)
            {
                var es = string.Format("{0} {1} ({2}-{3})",
                    dr_person.FNAME,
                    dr_person.LNAME,
                    sh.CalendarMonth.Year,
                    sh.CalendarMonth.Month);
                err.AddError(es, "Norādītajam periodam nav ievadīti darbinieka dati.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Sets up the set around an already set-up row (that row object is reused in the set).
        /// </summary>
        public ErrorList SetUpFromRowA(SalarySheetRowInfo sr)
        {
            if (sr?.Row == null)
                throw new Exception("Bad init.");

            var error_list = new ErrorList();

            IDP = sr.Row.IDP;
            DR_Person_r = sr.DR_Person_r;
            SalarySheet = sr.SalarySheet;
            error_list += SetUpFromRowZ();

            return error_list;
        }

        /// <summary>
        /// Sets up the set for a person in a sheet.
        /// </summary>
        public ErrorList SetUpFromRowB(SalarySheetInfo sh, int idp)
        {
            var error_list = new ErrorList();
            SalarySheet = sh;

            if (!GetPersonRow(error_list, idp, SalarySheet))
                return error_list;

            error_list += SetUpFromRowZ();
            
            return error_list;
        }

        /// <summary>
        /// <para>Links the person's rows (CheckLinkedRows), loads the events once and sets up each position row and the
        /// KOPĀ row. With no rows at all it returns no error and leaves TotalRow null (a later SalaryCalcTInfo then throws
        /// "Bad init.").</para>
        /// </summary>
        private ErrorList SetUpFromRowZ(SalarySheetRowInfo sr = null)
        {
            if ((sr != null && sr.Row == null) || DR_Person_r == null || SalarySheet == null)
                throw new Exception("Bad init.");

            var error_list = new ErrorList();
            ErrorList err;

            TotalRow = null;
            LinkedRows = new SalarySheetRowInfo[0];

            CheckLinkedRows(IDP);

            if (DrTotalRow == null || DrLinkedRows.Length == 0)
                return error_list;

            LinkedRows = new SalarySheetRowInfo[DrLinkedRows.Length];

            var error_source = string.Format("{0} {1} ({2}-{3})",
                DR_Person_r.FNAME,
                DR_Person_r.LNAME,
                SalarySheet.CalendarMonth.Year,
                SalarySheet.CalendarMonth.Month);

            GetEventList(error_list, IDP);

            if (error_list.Count > 0)
            {
                return error_list;
            }

            for (int i = 0; i < DrLinkedRows.Length; i++)
            {
                var dr = DrLinkedRows[i];
                if (dr == sr?.Row)
                {
                    LinkedRows[i] = sr;
                    sr.SalarySheetRowSet = this;
                    sr.Events = Events;
                    continue;
                }
                var lr = new SalarySheetRowInfo(SalarySheet, dr);
                LinkedRows[i] = lr;
                lr.SalarySheetRowSet = this;
                lr.Events = Events;
                err = lr.SetUpFromRow(dr);
                error_list += err;
            }

            if (IsSingleRow())
            {
                TotalRow = LinkedRows[0];
            }
            else
            {
                if(DrTotalRow == sr?.Row)
                {
                    TotalRow = sr;
                    TotalRow.SalarySheetRowSet = this;
                }
                else
                {
                    TotalRow = new SalarySheetRowInfo(SalarySheet, DrTotalRow);
                    TotalRow.SalarySheetRowSet = this;
                    TotalRow.Events = Events;
                    error_list += TotalRow.SetUpT(IDP);
                }
            }

            if (error_list.HasErrors) return error_list;

            if (TotalRow?.TotalPositionPay != null)
                TotalPersonPay = TotalRow.TotalPositionPay;

            if (error_list.HasErrors)
            {
                LinkedRows = null;
                return error_list;
            }

            return error_list;
        }


        /// <summary>
        /// Sets up the set from any of the person's rows (loads the sheet first).
        /// </summary>
        public ErrorList SetUpFromRowX(KlonsADataSet.SALARY_SHEETS_RRow dr_r)
        {
            var dr_sar1 = dr_r.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDS;
            var ssh = new SalarySheetInfo(dr_sar1);
            var er = ssh.SetUpLightFromSarRow(dr_sar1);
            if (er != "OK")
                return new ErrorList("", er);
            return SetUpFromRowB(ssh, dr_r.IDP);
        }

        /// <summary>
        /// The person's set in the month addmonth away (via a row without position); true with null if none, false on
        /// set-up errors.
        /// </summary>
        public bool GetRow(int addmonth, out SalarySheetRowSetInfo row)
        {
            row = null;
            var table_sar = MyData.DataSetKlonsA.SALARY_SHEETS;
            var table_sar_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            int yr = SalarySheet.YR;
            int mt = SalarySheet.MT;
            Utils.AddMonths(ref yr, ref mt, addmonth);

            int idp = IDP;

            var drs = table_sar_r.WhereX(
                d =>
                {
                    var dr_sar = d.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDS;
                    return
                        d.IDP == idp &&
                        d.IsIDAMNull() &&
                        dr_sar.YR == yr &&
                        dr_sar.MT == mt;
                }).ToArray();

            if (drs.Length == 0) return true;
            var dr = drs[0];

            var shr = new SalarySheetRowSetInfo();
            var err = shr.SetUpFromRowX(dr);
            if (err != null && err.Count > 0)
            {
                return false;
            }

            row = shr;

            return true;
        }

        /// <summary>
        /// Creates the person's KOPĀ row in the period's totals sheet (IDAM empty, IDSX = its own ID).
        /// </summary>
        public void MakeTotalsRow(int idp)
        {
            if (SalarySheet == null || SalarySheet.TotalsList == null)
                throw new Exception("Bad init.");

            var table_sar_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            var new_dr_sar_r = table_sar_r.NewSALARY_SHEETS_RRow();

            new_dr_sar_r.ID = (int)MyData.KlonsAQueriesTableAdapter.SP_A_GEN_SALARY_SHEETS_R_ID();
            new_dr_sar_r.IDS = SalarySheet.TotalsList.ID;
            new_dr_sar_r.IDSX = new_dr_sar_r.ID;
            new_dr_sar_r.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDST = SalarySheet.TotalsList;
            new_dr_sar_r.IDST = SalarySheet.TotalsList.ID;
            new_dr_sar_r.IDP = idp;
            new_dr_sar_r["IDAM"] = DBNull.Value;
            new_dr_sar_r.XType = ESalarySheetRowType.Total;
            new_dr_sar_r.FNAME = DR_Person_r.FNAME;
            new_dr_sar_r.LNAME = DR_Person_r.LNAME;
            new_dr_sar_r.POSITION_TITLE = "KOPĀ";
            new_dr_sar_r.IS_TEMP = SalarySheet.TotalsList.IS_TEMP;
            new_dr_sar_r.CALC_VER = KlonsData.CalcVersion;

            table_sar_r.Rows.Add(new_dr_sar_r);

            DrTotalRow = new_dr_sar_r;
        }


        private void SetIntValue(ref int rec, int src)
        {
            if (rec != src) rec = src;
        }

        /// <summary>
        /// <para>Links the person's rows of all sheets with the same period (DT1–DT2) and keeps the KOPĀ row consistent:</para>
        /// <list type="bullet">
        /// <item>no position rows: KOPĀ rows are deleted;</item>
        /// <item>one position row: KOPĀ rows are deleted; the row becomes OnlyOne, its own IDSX, linked to the totals sheet
        /// (IDST). The KOPĀ rows' additions are moved to the row first (deleting would cascade to them);</item>
        /// <item>several: one KOPĀ row is kept or created in the totals sheet, extra ones deleted; every position row gets
        /// IDSX = KOPĀ row ID and becomes OneOfMany. Additions on the extra KOPĀ rows and on the position rows (made
        /// while the person had one position) are moved to the KOPĀ row.</item>
        /// </list>
        /// </summary>
        // seperate totalrow is used only when there are more than one linked rows
        public void CheckLinkedRows(int idp)
        {
            if (SalarySheet == null || SalarySheet.TotalsList == null)
                throw new Exception("No totals sheet.");

            var table_lapas_r = MyData.DataSetKlonsA.SALARY_SHEETS_R;

            var dt1 = SalarySheet.DT1;
            var dt2 = SalarySheet.DT2;

            var drs_lapas_r = table_lapas_r.WhereX(
                d =>
                d.IDP == IDP &&
                d.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDS.DT1 == dt1 &&
                d.SALARY_SHEETSRowByFK_SALARY_SHEETS_R_IDS.DT2 == dt2
            ).ToArray();

            var drs_total_r = drs_lapas_r.Where(
                d =>
                d.XType == ESalarySheetRowType.Total
            ).ToArray();

            var drs_linked_r = drs_lapas_r.Where(
                d =>
                d.XType != ESalarySheetRowType.Total
            ).ToArray();

            if (drs_linked_r.Length == 0)
            {
                foreach (var dr in drs_total_r)
                    dr.Delete();
                this.DrTotalRow = null;
                this.DrLinkedRows = new KlonsADataSet.SALARY_SHEETS_RRow[0];
            }
            else if (drs_linked_r.Length == 1)
            {
                var dr0 = drs_linked_r[0];

                foreach (var dr in drs_total_r)
                {
                    MoveAlgasPSRows(dr, dr0.ID);
                    dr.Delete();
                }

                this.DrTotalRow = dr0;

                if (dr0.IsIDSTNull() || dr0.IDST != SalarySheet.TotalsList.ID)
                    dr0["IDST"] = SalarySheet.TotalsList.ID;
                if (dr0.IDSX != dr0.ID)
                    dr0.IDSX = dr0.ID;
                if (dr0.XType != ESalarySheetRowType.OnlyOne)
                    dr0.XType = ESalarySheetRowType.OnlyOne;

                this.DrLinkedRows = new KlonsADataSet.SALARY_SHEETS_RRow[1];
                this.DrLinkedRows[0] = this.DrTotalRow;
            }
            else
            {
                if (drs_total_r.Length == 0)
                {
                    MakeTotalsRow(idp);
                }
                else
                {
                    DrTotalRow = drs_total_r[0];
                }

                for (int i = 1; i < drs_total_r.Length; i++)
                {
                    MoveAlgasPSRows(drs_total_r[i], DrTotalRow.ID);
                    drs_total_r[i].Delete();
                }

                foreach (var dr in drs_linked_r)
                {
                    MoveAlgasPSRows(dr, DrTotalRow.ID);
                    if (dr.IDSX != DrTotalRow.ID)
                        dr.IDSX = DrTotalRow.ID;
                    if (dr["IDST"] != DBNull.Value)
                        dr["IDST"] = DBNull.Value;
                    if (dr.XType != ESalarySheetRowType.OneOfMany)
                        dr.XType = ESalarySheetRowType.OneOfMany;
                }

                DrLinkedRows = drs_linked_r;
            }
        }


        /// <summary>
        /// Additions/deductions defined in the employee's data whose dates overlap the month.
        /// </summary>
        public KlonsADataSet.POSITIONS_PLUSMINUSRow[] GetRelevantPersonPSRows()
        {
            var dt1 = SalarySheet.MDT1;
            var dt2 = SalarySheet.MDT2;

            var drs_amps = DR_Person_r.PERSONSRow.GetPOSITIONS_PLUSMINUSRows().Where(
                d =>
                d.RowState != DataRowState.Deleted &&
                d.DATE1 <= dt2 &&
                d.DATE2 >= dt1
                ).ToArray();

            return drs_amps;
        }

        /// <summary>
        /// The person's additions in the sheet: those on the KOPĀ row plus any left on a position row. For one position
        /// the KOPĀ row is the position row, so duplicates are removed.
        /// </summary>
        public KlonsADataSet.SALARY_PLUSMINUSRow[] GetAlgasAllPSRows()
        {
            if (DrTotalRow == null)
                throw new Exception("Bad init.");
            var drst = DrTotalRow.GetSALARY_PLUSMINUSRows();
            var drsl = DrLinkedRows.SelectMany(d => d.GetSALARY_PLUSMINUSRows());
            var drsz = drst.Concat(drsl).Distinct();
            return drsz.ToArray();
        }

        /// <summary>
        /// Additions on the KOPĀ row only.
        /// </summary>
        public KlonsADataSet.SALARY_PLUSMINUSRow[] GetAlgasPSRowsT()
        {
            if (DrTotalRow == null)
                throw new Exception("Bad init.");
            var drst = DrTotalRow.GetSALARY_PLUSMINUSRows();
            return drst.ToArray();
        }

        /// <summary>
        /// Additions tied to a position.
        /// </summary>
        public KlonsADataSet.SALARY_PLUSMINUSRow[] GetAlgasPSRows(int ida)
        {
            return GetAlgasAllPSRows().Where(
                d =>
                !d.IsIDANull() &&
                d.IDA == ida
                ).ToArray();
        }

        /// <summary>
        /// Person-level version of SalarySheetRowInfo.CheckAlgasPS (same sync with the employee's data, same A-30). With
        /// the duplicated list of A-31, a row deleted in the first loop is read again and throws.
        /// </summary>
        public void CheckAlgasPS()
        {
            var table_algas_papildsummas = MyData.DataSetKlonsA.SALARY_PLUSMINUS;
            var dt1 = SalarySheet.MDT1;
            var dt2 = SalarySheet.MDT2;

            var drs_amps = GetRelevantPersonPSRows();
            var drs_algasps = GetAlgasAllPSRows();

            // delete rows without template
            foreach (var dr in drs_algasps)
            {
                if (dr.IsIDAPNull()) continue;
                var dr2 = drs_amps.Where(
                    d =>
                    d.RowState != DataRowState.Deleted &&
                    d.ID == dr.IDAP
                    ).FirstOrDefault();
                if (dr2 == null)
                {
                    dr.Delete();
                }
            }

            // add rows from template
            // and update rows
            foreach (var dr in drs_amps)
            {
                var dr2 = drs_algasps.Where(
                    d =>
                    d.RowState != DataRowState.Deleted &&
                    !d.IsIDAPNull() &&
                    d.IDAP == dr.ID
                    ).FirstOrDefault();
                bool isnew = dr2 == null;
                if (isnew)
                {
                    dr2 = table_algas_papildsummas.NewSALARY_PLUSMINUSRow();
                    dr2.IDAP = dr.ID;
                    dr2.IDSX = DrTotalRow.IDSX;
                    dr2.IDP = DrTotalRow.IDP;
                }

                if (!Equals(dr2["IDA"], dr["IDA"])) dr2["IDA"] = dr["IDA"];
                if (dr2.IDSV != dr.IDSV) dr2.IDSV = dr.IDSV;
                if (dr2.IDNO != dr.IDNO) dr2.IDNO = dr.IDNO;
                if (dr2.DESCR != dr.DESCR) dr2.DESCR = dr.DESCR;
                if (dr2.RATE != dr.RATE) dr2.RATE = dr.RATE;
                if (dr2.RATE_TYPE != dr.RATE_TYPE) dr2.RATE_TYPE = dr.RATE_TYPE;
                if (dr2.IS_PAID != dr.IS_PAID) dr2.IS_PAID = dr.IS_PAID;
                if (dr2.IS_INAVPAY != dr.IS_INAVPAY) dr2.IS_INAVPAY = dr.IS_INAVPAY;
                if (isnew) table_algas_papildsummas.AddSALARY_PLUSMINUSRow(dr2);
            }
        }

        /// <summary>
        /// Moves the additions hanging on sheet row <paramref name="from"/> to the row <paramref name="to_idsx"/>
        /// (used before a KOPĀ row is deleted and when the person goes from one position to several). The save sends
        /// updates before deletes, so the moved rows are stored before the old row is deleted.
        /// </summary>
        private static void MoveAlgasPSRows(KlonsADataSet.SALARY_SHEETS_RRow from, int to_idsx)
        {
            if (from.ID == to_idsx) return;
            foreach (var dr in from.GetSALARY_PLUSMINUSRows())
            {
                if (dr.IDSX != to_idsx)
                    dr.IDSX = to_idsx;
            }
        }

        /// <summary>
        /// Re-links the KOPĀ row's additions to new_idsx. Not called.
        /// </summary>
        public void ChangeIDSXForAlgasPSRows(int new_idsx)
        {
            if (DrTotalRow == null) return;
            var drs_ps = DrTotalRow.GetSALARY_PLUSMINUSRows();
            foreach (var dr in drs_ps)
            {
                if(dr.IDSX != new_idsx)
                    dr.IDSX = new_idsx;
            }
        }

        /// <summary>
        /// Deletes the additions on the KOPĀ row.
        /// </summary>
        public void DeleteAlgasPSRows()
        {
            if (DrTotalRow == null)
                throw new Exception("Bad init.");
            var drs_ps = DrTotalRow.GetSALARY_PLUSMINUSRows();
            foreach (var dr in drs_ps)
            {
                dr.Delete();
            }
        }

        /// <summary>
        /// Loads the person's events for the sheet period.
        /// </summary>
        public bool GetEventList(ErrorList errorlist, int idp)
        {
            Events = new EventsInfo();
            string ret = Events.ProcessData(idp, SalarySheet.DT1, SalarySheet.DT2);
            if (ret == "OK") return true;
            errorlist.AddPersonError(idp, ret);
            return false;
        }

        /// <summary>
        /// The person has one position in the period.
        /// </summary>
        public bool IsSingleRow()
        {
            return LinkedRows.Length == 1;
        }

        /// <summary>
        /// Calculates the person (SalaryCalcTInfo) and writes the rows if there were no errors.
        /// </summary>
        public ErrorList FillRow()
        {
            var dt1 = SalarySheet.DT1;
            var dt2 = SalarySheet.DT2;

            TotalPersonPay = new SalaryInfo();
            var sci = new SalaryCalcTInfo(this, TotalPersonPay, false);

            var err_list = sci.FillRow();
            if (err_list.HasErrors) return err_list;

            sci.WriteData();
            return err_list;
        }

        /// <summary>
        /// Calendar days of employment in the sheet period.
        /// </summary>
        public int CountCalendarDays()
        {
            return this.Events.HireFire.CountDates(SalarySheet.DT1, SalarySheet.DT2);
        }

        /// <summary>
        /// Timesheet rows of every position addmt months ahead; null entries where a month has no timesheet.
        /// </summary>
        public TimeSheetRowSetList GetDLRowSetList(int addmt = 0)
        {
            var ret = new TimeSheetRowSetList();
            foreach (var lr in LinkedRows)
                ret.Add(lr.GetDLRowSet(addmt, lr.Row.IDAM));
            return ret;
        }
    }

}