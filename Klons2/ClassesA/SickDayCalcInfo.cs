using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// Sick pay paid by the employer (sick sheet A): day 1 unpaid, days 2–3 at 75 % and days 4–10 at 80 % of the
    /// average day rate (Aggregated: the calendar-day rate), for the planned work days of the leave as counted from
    /// the timesheets. The leaves come from the sick-leave events; a leave is paid in the month it ends (intended, so
    /// the sick sheet is final when paid). Weekday
    /// holidays don't count at all (owner, calculation version 3): they are paid as holidays.
    /// </summary>
    public class SickDayCalcInfo
    {
        /// <summary>
        /// Report mode: one row per sick leave plus totals.
        /// </summary>
        public bool PreparingReport = false;
        /// <summary>
        /// Several positions: the person-level calculation the positions' shares are taken from.
        /// </summary>
        public SickDayCalcInfo TotalSDCI = null;
        /// <summary>
        /// Report rows.
        /// </summary>
        public List<SickDayCalcRow> Rows = null;
        /// <summary>
        /// Days by tier and the sick pay of this calculation.
        /// </summary>
        public SickDayCalcRow TotalRow = null;

        /// <summary>
        /// Average-pay rates (first supplier wins, as elsewhere).
        /// </summary>
        public AvPayCalcInfo AvPayCalc = null;
        public bool IsAvPayCalcDone = false;
        public decimal AvPayRateHour = 0.0M;
        public decimal AvPayRateDay = 0.0M;
        public decimal AvPayRateCalendarDay = 0.0M;

        /// <summary>
        /// Calculation version (_CALC_VER of the row): from 3 weekday holidays don't count as sick days and a leave from the
        /// previous month continues from that part's work days; before 3, holidays counted and it continued from its
        /// calendar days.
        /// </summary>
        public int CalcVer = 0;

        /// <summary>
        /// New calculator.
        /// </summary>
        public SickDayCalcInfo(bool filllist, int calcver)
        {
            CalcVer = calcver;
            TotalRow = new SickDayCalcRow();
            TotalRow.IsTotal = true;
            PreparingReport = filllist;
            if (PreparingReport)
            {
                Rows = new List<SickDayCalcRow>();
            }
        }

        /// <summary>
        /// <para>Sick pay for a person (called by SalaryCalcTInfo). One position: as CalcSickDaysB. Several: the days and pay
        /// are calculated once for the person (CalcSickDaysA), then each position gets a share by its hours per tier, and the
        /// person's pay is the sum of the shares (days from the person level).</para>
        /// </summary>
        public ErrorList CalcSickDaysT(SalaryCalcTInfo scti)
        {
            var sr = scti.SRS.TotalRow;
            sr.CheckLinkedRows(sr.Row.IDP);

            var err = new ErrorList();

            scti.TotalSI._SICKDAYS = 0;
            scti.TotalSI._SICKDAYS_PAY = 0.0M;

            if (sr.IsSingleRow())
            {
                err = CalcSickDaysB(sr, null);
                if (err.HasErrors) return err;

                scti.TotalSI._SICKDAYS = TotalRow.DaysCount;
                scti.TotalSI._SICKDAYS_PAY = TotalRow.SickDayPay;

                if (PreparingReport) scti.LinkedSCI[0].SickDayCalc = this;
                return err;
            }

            TotalSDCI = new SickDayCalcInfo(PreparingReport, CalcVer);
            TotalSDCI.SetAvPayFrom(this);
            err = TotalSDCI.CalcSickDaysA(sr.SalarySheetRowSet);
            if (err.HasErrors) return err;
            SetAvPayFrom(TotalSDCI);

            if (TotalSDCI.TotalRow.DaysCount == 0) new ErrorList();  // no-op (missing return); harmless, the positions then count no days either


            SickDayCalcInfo[] sdcs = null;
            string[] positions = null;

            var srs = sr.SalarySheetRowSet;

            sdcs = new SickDayCalcInfo[srs.LinkedRows.Length];
            positions = new string[srs.LinkedRows.Length];

            for (int i = 0; i < srs.LinkedRows.Length; i++)
            {
                var lr = srs.LinkedRows[i];
                var sci = scti.LinkedSCI[i];
                var sdc = new SickDayCalcInfo(PreparingReport, CalcVer);
                positions[i] = lr.GetPositionTitle();
                sdcs[i] = sdc;
                sdc.SetAvPayFrom(this);

                sci.SI._SICKDAYS = 0;
                sci.SI._SICKDAYS_PAY = 0.0M;

                err = sdc.CalcSickDaysB(lr, TotalSDCI);
                if (err.HasErrors) return err;

                sci.SI._SICKDAYS = sdc.TotalRow.DaysCount;
                sci.SI._SICKDAYS_PAY = sdc.TotalRow.SickDayPay;

                if (PreparingReport) sci.SickDayCalc = sdc;
            }
            SumTotalPay(sdcs, TotalSDCI);

            scti.TotalSI._SICKDAYS = TotalRow.DaysCount;
            scti.TotalSI._SICKDAYS_PAY = TotalRow.SickDayPay;

            if (PreparingReport) PrepareListT(sdcs, positions);

            return new ErrorList();
        }

        /// <summary>
        /// Sick pay for a single-position person (SalaryCalcInfo).
        /// </summary>
        public ErrorList CalcSickDays(SalaryCalcInfo sci)
        {
            ErrorList err;
            if (!sci.SR.IsSingleRow())
                throw new Exception("Bad call.");
            SetAvPayFrom(sci);

            err = CalcSickDaysB(sci.SR, null);
            if (err.HasErrors) return err;

            SetAvPayTo(sci);

            sci.SI._SICKDAYS = TotalRow.DaysCount;
            sci.SI._SICKDAYS_PAY = TotalRow.SickDayPay;

            return err;
        }

        /// <summary>
        /// Older entry for a row (person-level calculation plus shares). Not called anywhere.
        /// </summary>
        public ErrorList CalcSickDays(SalarySheetRowInfo sr)
        {
            var err = sr.CheckLinkedRows(sr.Row.IDP);
            if (err.HasErrors) return err;

            if (sr.IsSingleRow())
            {
                err = CalcSickDaysB(sr, null);
                return err;
            }

            TotalSDCI = new SickDayCalcInfo(PreparingReport, CalcVer);
            err = TotalSDCI.CalcSickDaysA(sr.SalarySheetRowSet);
            if (err.HasErrors) return err;

            if (TotalSDCI.TotalRow.DaysCount == 0) new ErrorList();

            SetAvPayFrom(TotalSDCI);

            SickDayCalcInfo[] sdcs = null;
            string[] positions = null;

            if (sr.Row.XType == ESalarySheetRowType.Total)
            {
                var srs = sr.SalarySheetRowSet;

                sdcs = new SickDayCalcInfo[srs.LinkedRows.Length];
                positions = new string[srs.LinkedRows.Length];

                for (int i = 0; i < srs.LinkedRows.Length; i++)
                {
                    var lr = srs.LinkedRows[i];
                    var sdc = new SickDayCalcInfo(PreparingReport, CalcVer);
                    positions[i] = lr.GetPositionTitle();
                    sdcs[i] = sdc;
                    sdc.SetAvPayFrom(this);

                    err = sdc.CalcSickDaysB(lr, TotalSDCI);
                    if (err.HasErrors) return err;
                }
                SumTotalPay(sdcs, TotalSDCI);
                if (PreparingReport) PrepareListT(sdcs, positions);
            }
            else
            {
                if (PreparingReport) PrepareListA(sr.GetPositionTitle());
                err = CalcSickDaysB(sr, TotalSDCI);
                if (err.HasErrors) return err;
            }

            return new ErrorList();
        }

        /// <summary>
        /// The position's first rate period is Aggregated (then the calendar-day average rate is used).
        /// </summary>
        public bool IsAggregatedTimeRate(SalarySheetRowInfo sr)
        {
            var posr = sr.PositionsR.LinkedPeriods[0].Item1 as KlonsADataSet.POSITIONS_RRow;
            return posr.XRateType == ESalaryType.Aggregated;
        }


        /// <summary>
        /// Person-level version of CalcSickDaysB over all positions (a day counts once); see there.
        /// </summary>
        public ErrorList CalcSickDaysA(SalarySheetRowSetInfo srs)
        {
            var dt1 = srs.SalarySheet.DT1;
            var dt2 = srs.SalarySheet.DT2;
            var mdt1 = srs.SalarySheet.MDT1;
            var mdt2 = srs.SalarySheet.MDT2;
            var mdt3 = srs.SalarySheet.MDT1.AddMonths(-1);

            var ps = srs.Events.SickDays.LinkedPeriods.Where(
                d =>
                d.EEventId == EEventId.Slimības_lapa_A &&
                d.DateLast >= dt1 &&
                d.DateLast <= dt2
                ).ToArray();

            if (ps.Length == 0) return new ErrorList();

            int d1;

            SickDayCalcRow sdi = TotalRow;

            foreach (var pi in ps)
            {
                var dtp1 = pi.DateFirst;
                if (dtp1 < mdt3) continue;

                d1 = 0;

                if (PreparingReport)
                {
                    sdi = new SickDayCalcRow();
                    sdi.DateStart = pi.DateFirst;
                    sdi.DateEnd = pi.DateLast;
                    Rows.Add(sdi);
                }

                if (dtp1 < mdt1)
                {
                    var prevdlrowset = srs.GetDLRowSetList(-1);
                    if (prevdlrowset != null)
                    {
                        var dtp2 = dtp1.LastDayOfMonth();
                        d1 = prevdlrowset.CountSickDays(sdi, dtp1, dtp2, 0, CalcVer);  // work days of the previous month's part
                        if (CalcVer < KlonsData.VersionRef(3))
                            d1 = (dtp2 - dtp1).Days + 1;  // before version 3: calendar days
                        if (d1 <= 10)
                        {
                            var dlrowset = srs.GetDLRowSetList();
                            dlrowset.CountSickDays(sdi, mdt1, pi.DateLast, d1, CalcVer);
                        }
                    }
                }
                else
                {
                    var dlrowset = srs.GetDLRowSetList();
                    dlrowset.CountSickDays(sdi, pi.DateFirst, pi.DateLast, d1, CalcVer);
                }

                if (PreparingReport)
                    TotalRow.AddB(sdi);
            }

            if (PreparingReport)
            {
                Rows.Add(TotalRow);
                PrepareListA();
            }

            if (TotalRow.DaysCount == 0) return new ErrorList();

            var err = GatAvPay(srs.TotalRow);
            if (err.HasErrors) return err;

            decimal _AvPayRate = AvPayRateDay;
            if (IsAggregatedTimeRate(srs.LinkedRows[0])) _AvPayRate = AvPayRateCalendarDay;
            TotalRow.AvPayRate = _AvPayRate;

            TotalRow.SickDayPay75 = KlonsData.RoundA(_AvPayRate * TotalRow.DaysCount75 * 0.75M, 2);
            TotalRow.SickDayPay80 = KlonsData.RoundA(_AvPayRate * TotalRow.DaysCount80 * 0.8M, 2);
            TotalRow.SickDayPay = TotalRow.SickDayPay75 + TotalRow.SickDayPay80;

            return new ErrorList();
        }

        /// <summary>
        /// <para>Employer-paid sick pay (sick sheet A) for one row:</para>
        /// <list type="bullet">
        /// <item>A leave is paid in the sheet of the month it <b>ends</b> (intended: by then the sick sheet is final and
        /// won't change); leaves that started before the previous month are skipped.</item>
        /// <item>Days are counted from the timesheets (TimeSheetRowSetList.CountSickDays): planned work days of the leave,
        /// numbered from its start; day 1 unpaid, days 2–3 at 75 %, days 4–10 at 80 % of the average day rate (Aggregated:
        /// the calendar-day rate). The tiers are meant to run over work days (owner).</item>
        /// <item>A leave that started in the previous month: that month's part is counted from its timesheet, then the count
        /// continues in this month from the number of work days of that part (before version 3: its calendar days).
        /// Without a previous-month timesheet nothing is counted.</item>
        /// <item>With <paramref name="totalsdci"/> (several positions) the pay per tier is the person's pay × this position's
        /// hours / the person's hours; a tier with no hours at person level gives 0.</item>
        /// </list>
        /// </summary>
        public ErrorList CalcSickDaysB(SalarySheetRowInfo sr, SickDayCalcInfo totalsdci)
        {
            var dt1 = sr.SalarySheet.DT1;
            var dt2 = sr.SalarySheet.DT2;
            var mdt1 = sr.SalarySheet.MDT1;
            var mdt2 = sr.SalarySheet.MDT2;
            var mdt3 = sr.SalarySheet.MDT1.AddMonths(-1);

            var ps = sr.Events.SickDays.LinkedPeriods.Where(
                d =>
                d.EEventId == EEventId.Slimības_lapa_A &&
                d.DateLast >= dt1 &&
                d.DateLast <= dt2
                ).ToArray();

            if (ps.Length == 0) return new ErrorList();

            int d1;

            SickDayCalcRow sdi = TotalRow;

            foreach (var pi in ps)
            {
                var dtp1 = pi.DateFirst;
                if (dtp1 < mdt3) continue;

                d1 = 0;

                if (PreparingReport)
                {
                    sdi = new SickDayCalcRow();
                    sdi.DateStart = pi.DateFirst;
                    sdi.DateEnd = pi.DateLast;
                    Rows.Add(sdi);
                }


                if (dtp1 < mdt1)
                {
                    var prevdlrowset = sr.GetDLRowSet(-1, sr.Row.IDAM);
                    if (prevdlrowset != null)
                    {
                        var dtp2 = dtp1.LastDayOfMonth();
                        d1 = prevdlrowset.CountSickDays(sdi, dtp1, dtp2, 0, CalcVer);  // work days of the previous month's part
                        if (CalcVer < KlonsData.VersionRef(3))
                            d1 = (dtp2 - dtp1).Days + 1;  // before version 3: calendar days
                        if (d1 <= 10)
                        {
                            sr.DLRows.CountSickDays(sdi, mdt1, pi.DateLast, d1, CalcVer);
                        }
                    }
                }
                else
                {
                    sr.DLRows.CountSickDays(sdi, pi.DateFirst, pi.DateLast, d1, CalcVer);
                }

                if (PreparingReport)
                    TotalRow.AddB(sdi);
            }

            if (PreparingReport)
            {
                Rows.Add(TotalRow);
                PrepareListA();
            }

            if (TotalRow.DaysCount == 0) return new ErrorList();

            var err = GatAvPay(sr);
            if (err.HasErrors) return err;

            decimal _AvPayRate = AvPayRateDay;
            if (IsAggregatedTimeRate(sr)) _AvPayRate = AvPayRateCalendarDay;
            TotalRow.AvPayRate = _AvPayRate;

            if (totalsdci == null)
            {
                TotalRow.SickDayPay75 = KlonsData.RoundA(_AvPayRate * TotalRow.DaysCount75 * 0.75M, 2);
                TotalRow.SickDayPay80 = KlonsData.RoundA(_AvPayRate * TotalRow.DaysCount80 * 0.8M, 2);
            }
            else
            {
                // A short leave has no 80 % days (2–3 work days) or no paid days at all (1 day): that tier's share is 0.
                TotalRow.SickDayPay75 = totalsdci.TotalRow.HoursCount75 == 0 ? 0.0M :
                    (decimal)TotalRow.HoursCount75 / (decimal)totalsdci.TotalRow.HoursCount75;
                TotalRow.SickDayPay80 = totalsdci.TotalRow.HoursCount80 == 0 ? 0.0M :
                    (decimal)TotalRow.HoursCount80 / (decimal)totalsdci.TotalRow.HoursCount80;
                TotalRow.SickDayPay75 = KlonsData.RoundA(TotalRow.SickDayPay75 * totalsdci.TotalRow.SickDayPay75, 2);
                TotalRow.SickDayPay80 = KlonsData.RoundA(TotalRow.SickDayPay80 * totalsdci.TotalRow.SickDayPay80, 2);
            }
            TotalRow.SickDayPay = TotalRow.SickDayPay75 + TotalRow.SickDayPay80;

            return new ErrorList();
        }

        /// <summary>
        /// Takes average-pay rates from another calculator (first supplier wins). Doesn't copy the calendar-day rate.
        /// </summary>
        public void SetAvPayFrom(SickDayCalcInfo sc)
        {
            if (sc.AvPayCalc != null) AvPayCalc = sc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = sc.IsAvPayCalcDone;
            AvPayRateHour = sc.AvPayRateHour;
            AvPayRateDay = sc.AvPayRateDay;
        }

        /// <summary>
        /// Takes average-pay rates from a position calculation. Doesn't copy the calendar-day rate.
        /// </summary>
        public void SetAvPayFrom(SalaryCalcInfo sc)
        {
            if (sc.AvPayCalc != null) AvPayCalc = sc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = sc.IsAvPayCalcDone;
            AvPayRateHour = sc.AvPayRateHour;
            AvPayRateDay = sc.AvPayRateDay;
        }

        /// <summary>
        /// Pushes the rates to a position calculation if known.
        /// </summary>
        public void SetAvPayTo(SalaryCalcInfo sc)
        {
            if (!IsAvPayCalcDone) return;
            sc.SetAvPayFrom(AvPayCalc, AvPayRateHour, AvPayRateDay, AvPayRateCalendarDay);
        }

        /// <summary>
        /// Takes average-pay rates from the person calculation (first supplier wins).
        /// </summary>
        public void SetAvPayFrom(SalaryCalcTInfo sc)
        {
            if (sc.AvPayCalc != null) AvPayCalc = sc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = sc.IsAvPayCalcDone;
            AvPayRateHour = sc.AvPayRateHour;
            AvPayRateDay = sc.AvPayRateDay;
            AvPayRateCalendarDay = sc.AvPayRateCalendarDay;
        }

        /// <summary>
        /// Pushes the rates to the person calculation if known.
        /// </summary>
        public void SetAvPayTo(SalaryCalcTInfo sc)
        {
            if (!IsAvPayCalcDone) return;
            sc.SetAvPayFrom(AvPayCalc, AvPayRateHour, AvPayRateDay, AvPayRateCalendarDay);
        }

        /// <summary>
        /// Average-pay rates: the known ones, or a new AvPayCalcInfo over the row.
        /// </summary>
        public ErrorList GatAvPay(SalarySheetRowInfo sr)
        {
            if (IsAvPayCalcDone) return new ErrorList();
            AvPayCalc = new AvPayCalcInfo(PreparingReport);
            var err = AvPayCalc.CalcList(sr);
            if (err.HasErrors) return err;
            IsAvPayCalcDone = true;
            AvPayRateHour = AvPayCalc.RateHour;
            AvPayRateDay = AvPayCalc.RateDay;
            AvPayRateCalendarDay = AvPayCalc.RateCalendarDay;
            return new ErrorList();
        }

        /// <summary>
        /// Person totals for several positions: hours and pay summed from the positions' shares (so the pay equals the
        /// sum of the rounded shares), day counts from the person-level calculation.
        /// </summary>
        public void SumTotalPay(SickDayCalcInfo[] sdcs, SickDayCalcInfo totalsdc)
        {
            TotalRow = new SickDayCalcRow();
            for (int i = 0; i < sdcs.Length; i++)
            {
                var sr = sdcs[i].TotalRow;
                TotalRow.AddA(sr);
            }
            TotalRow.DaysCount = totalsdc.TotalRow.DaysCount;
            TotalRow.DaysCount0 = totalsdc.TotalRow.DaysCount0;
            TotalRow.DaysCount75 = totalsdc.TotalRow.DaysCount75;
            TotalRow.DaysCount80 = totalsdc.TotalRow.DaysCount80;
        }

        /// <summary>
        /// Report: date captions for each leave, "Kopā" for the total.
        /// </summary>
        public void PrepareListA()
        {
            if (Rows == null || TotalRow == null) return;
            foreach (var r in Rows)
            {
                if (r.IsTotal || r.IsTitle) continue;
                r.Caption = string.Format("{0:dd.MM.yyyy} - {1:dd.MM.yyyy}", r.DateStart, r.DateEnd);
            }
            TotalRow.Caption = "Kopā";
        }

        /// <summary>
        /// Report for one position of several: the person's rows, then a heading for the position.
        /// </summary>
        public void PrepareListA(string position)
        {
            var emptyrow = new SickDayCalcRow() { IsTitle = true };
            var r1 = new SickDayCalcRow() { Caption = "Kopā amati", IsTitle = true };
            Rows.Add(r1);
            Rows.AddRange(TotalSDCI.Rows);
            //Rows.Add(emptyrow);
            r1 = new SickDayCalcRow() { Caption = position, IsTitle = true };
            Rows.Add(r1);
        }

        /// <summary>
        /// Report for several positions: the person's rows, then each position's rows.
        /// </summary>
        public void PrepareListT(SickDayCalcInfo[] sdcs, string[] positions)
        {
            var emptyrow = new SickDayCalcRow() { IsTitle = true };

            var r1 = new SickDayCalcRow() { Caption = "Kopā amati", IsTitle = true };
            Rows.Add(r1);
            Rows.AddRange(TotalSDCI.Rows);

            for (int i = 0; i < sdcs.Length; i++)
            {
                //Rows.Add(emptyrow);
                r1 = new SickDayCalcRow() { Caption = positions[i], IsTitle = true };
                Rows.Add(r1);
                Rows.AddRange(sdcs[i].Rows);
            }
        }

    }

    /// <summary>
    /// One sick leave (or the totals): days by tier (0 = unpaid day 1, 75 %, 80 %), planned hours, rate and pay.
    /// </summary>
    public class SickDayCalcRow
    {
        public bool IsTotal { get; set; } = false;
        public bool IsTitle { get; set; } = false;
        public string Caption { get; set; } = "";
        public DateTime DateStart { get; set; }
        public DateTime DateEnd { get; set; }
        public int DaysCount { get; set; } = 0;
        public int DaysCount0 { get; set; } = 0;
        public int DaysCount75 { get; set; } = 0;
        public int DaysCount80 { get; set; } = 0;
        public float HoursCount { get; set; } = 0.0f;
        public float HoursCount75 { get; set; } = 0.0f;
        public float HoursCount80 { get; set; } = 0.0f;
        public decimal AvPayRate { get; set; } = 0.0M;
        public decimal SickDayPay { get; set; } = 0.0M;
        public decimal SickDayPay75 { get; set; } = 0.0M;
        public decimal SickDayPay80 { get; set; } = 0.0M;

        /// <summary>
        /// Resets counts and amounts.
        /// </summary>
        public void Clear()
        {
            DaysCount = 0;
            DaysCount0 = 0;
            DaysCount75 = 0;
            DaysCount80 = 0;
            HoursCount = 0.0f;
            HoursCount75 = 0.0f;
            HoursCount80 = 0.0f;
            AvPayRate = 0.0M;
            SickDayPay = 0.0M;
            SickDayPay75 = 0.0M;
            SickDayPay80 = 0.0M;
        }

        /// <summary>
        /// Adds hours and pay (not days).
        /// </summary>
        public void AddA(SickDayCalcRow sdc)
        {
            HoursCount += sdc.HoursCount;
            HoursCount75 += sdc.HoursCount75;
            HoursCount80 += sdc.HoursCount80;
            SickDayPay += sdc.SickDayPay;
            SickDayPay75 += sdc.SickDayPay75;
            SickDayPay80 += sdc.SickDayPay80;
        }

        /// <summary>
        /// Adds days and hours (not pay).
        /// </summary>
        public void AddB(SickDayCalcRow sdc)
        {
            DaysCount += sdc.DaysCount;
            DaysCount0 += sdc.DaysCount0;
            DaysCount75 += sdc.DaysCount75;
            DaysCount80 += sdc.DaysCount80;
            HoursCount += sdc.HoursCount;
            HoursCount75 += sdc.HoursCount75;
            HoursCount80 += sdc.HoursCount80;
        }

    }

}
