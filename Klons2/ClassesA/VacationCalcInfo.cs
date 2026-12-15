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
    /// <para>
    /// Calculates the <b>vacation pay</b> ("atvaļinājuma nauda", "vidējās izpeļņas dienas") for the salary
    /// period. Vacation pay is based on the <b>average pay</b> rate, not on the tariff, and the days themselves
    /// are taken from the timesheet (planned working days inside the vacation event).
    /// </para>
    /// <para>
    /// The result is split into four blocks (the A/B/C/D captions are the printed headings):
    /// </para>
    /// <list type="table">
    /// <item><term>A - <see cref="F:KlonsA.Classes.VacationCalcInfo.VcrPrevCurrent"/> "izmaksāts iepriekš"</term>
    /// <description>vacation <b>used</b> in this period whose <c>A_EVENTS.DATE3</c> (the payment date) lies
    /// <b>before</b> the period - it was paid in advance earlier. A is part of B (below), kept separately for the
    /// report and for <c>_VACATION_PAY_PREV</c>; <c>PayFxA</c> computes its tax for information only.</description></item>
    /// <item><term>B - <see cref="F:KlonsA.Classes.VacationCalcInfo.VcrCurrent"/> "šajā periodā"</term>
    /// <description><b>all</b> vacation used in this period, whatever its payment date - so B includes A. B is the
    /// vacation income of this month (<c>_VACATION_PAY_CURRENT</c>, with D): social insurance and IIN are computed
    /// on it now, and the advance paid earlier for A is netted off the payout through
    /// <c>_VACATION_ADVANCE_PREV</c> / <c>_VACATION_ADVANCE_CURRENT</c>.</description></item>
    /// <item><term>C - <see cref="F:KlonsA.Classes.VacationCalcInfo.VcrNext"/> "aprēķināts avansā"</term>
    /// <description>vacation <b>used after</b> the period ends but whose payment date falls <b>inside</b> the
    /// period - i.e. an <b>advance</b> for the following month. Because it may cover several following months it
    /// is kept per month (<see cref="VacationNextCalcRow.PerMonth"/>) and each month is taxed separately.</description></item>
    /// <item><term>D - <see cref="F:KlonsA.Classes.VacationCalcInfo.VcrCompensation"/> "kompensācija"</term>
    /// <description>compensation for <b>unused</b> vacation days when the person is dismissed (the days come
    /// from the fire event's <c>DAYS</c>/<c>DAYS2</c> depending on the calculation version) - always at the
    /// <b>calendar-day</b> average pay rate.</description></item>
    /// </list>
    /// <para>
    /// <see cref="F:KlonsA.Classes.VacationCalcInfo.VcrPrev"/> holds what was carried in from the <b>previous</b>
    /// period's row (the advance paid then: <c>_VACATION_PAY_NEXT</c> etc.). It is only filled and balanced; nothing
    /// reads it afterwards. The earlier advance reaches this period through <see cref="AdvancePrev"/>.
    /// </para>
    /// <para>
    /// <b>Several positions.</b> The days and the pay are counted once for the whole person and then meant to be
    /// split to the positions by their share of the counted <b>hours</b> (equally when there are no hours at all,
    /// and always equally for block D); the rounded shares are made to add up to the person's amount
    /// (SplitToPositions), and <see cref="EnsureExactSum(VacationCalcInfo[])"/> balances the money fields. Only the KOPĀ row may be
    /// calculated this way (<see cref="M:KlonsA.Classes.VacationCalcInfo.CalcVacationDays2(KlonsA.Classes.SalarySheetRowInfo,KlonsA.Classes.VacationCalcInfo[],int)"/>
    /// throws otherwise).
    /// </para>
    /// <para>
    /// For blocks A, B and D only the <b>social insurance</b> is computed here: DNS is <c>RateDNSN% x pay</c>
    /// via <see cref="CalcRInfo"/>, and "cash" is pay minus DNS. Their IIN is computed later, together with the
    /// rest of the month's income, by <c>PayFxA.DoPayFxA_Vacation</c> / <c>PayFxB.DoPayFxB_Vacation*</c>.
    /// Block C is different: the advance belongs to later months, so its DNS, IIN and net cash are computed
    /// here, month by month (<see cref="VacationNextCalcRow.CalcAll(SalarySheetRowInfo, VacationCalcInfo[], int)"/>).
    /// </para>
    /// </summary>
    public class VacationCalcInfo
    {
        /// <summary>True in report preparation mode - the per-vacation rows are collected for printing.</summary>
        public bool PreparingReport = false;
        /// <summary>Calculation version in force (<c>_CALC_VER</c>) - it selects tax rules and which event day count is used.</summary>
        public int CalcVer = 0;
        /// <summary>Report mode: the printed rows - one per vacation, then the A/B/C/D subtotals.</summary>
        public List<VacationCalcRow> Rows = null;
        /// <summary>
        /// What was carried over from the previous period (the advance paid then). Only filled and balanced
        /// here; nothing reads it afterwards (not written by <see cref="WriteTo"/>, not printed).
        /// </summary>
        public VacationCalcRow VcrPrev = new VacationCalcRow();
        /// <summary>Block A - vacation used in this period that was paid in advance earlier (a part of B).</summary>
        public VacationCalcRow VcrPrevCurrent = new VacationCalcRow("A: izmaksāts iepriekš");
        /// <summary>Block B - all vacation used in this period (includes A); taxed this month.</summary>
        public VacationCalcRow VcrCurrent = new VacationCalcRow("B: šajā periodā");
        /// <summary>Block C - advance for vacation used after this period, kept per month.</summary>
        public VacationNextCalcRow VcrNext = new VacationNextCalcRow("C: aprēķināts avansā");
        /// <summary>Block D - compensation for unused vacation days on dismissal.</summary>
        public VacationCalcRow VcrCompensation = new VacationCalcRow("D: kompensācija");

        /// <summary>
        /// IIN that is to be <b>reversed</b> for the vacation advance carried to the next period
        /// (written to <c>_VACATION_IIN_REDUCE_NEXT</c>). Nothing in this class assigns it, so the column is
        /// always written as 0.
        /// </summary>
        public decimal IINReverse = 0.0M;

        /// <summary>The advance already paid for the next period (<c>_VACATION_ADVANCE_NEXT</c> of the previous row).</summary>
        public decimal AdvancePrev = 0.0M;

        /// <summary>The average pay calculator that supplied the rates, kept for the report.</summary>
        public AvPayCalcInfo AvPayCalc = null;
        /// <summary>True once the average pay rates have been obtained.</summary>
        public bool IsAvPayCalcDone = false;
        /// <summary>Average pay per hour.</summary>
        public decimal AvPayRateHour = 0.0M;
        /// <summary>Average pay per worked day - the rate used for vacation days (except aggregated time rates and block D).</summary>
        public decimal AvPayRateDay = 0.0M;
        /// <summary>Average pay per planned (calendar) day - used for aggregated time rates and for the compensation (block D).</summary>
        public decimal AvPayRateCalendarDay = 0.0M;

        /// <summary>New calculator; <paramref name="filllist"/> = report mode (collect the printed rows).</summary>
        public VacationCalcInfo(bool filllist, int calcver)
        {
            PreparingReport = filllist;
            CalcVer = calcver;
            if (PreparingReport)
                Rows = new List<VacationCalcRow>();
        }

        /// <summary>
        /// Vacation pay for ONE position (the set must be a single row). Takes the average pay rates from the
        /// position, calculates, pushes them back and writes the result onto the position's
        /// <see cref="SalaryInfo"/>.
        /// </summary>
        public ErrorList CalcVacationDays(SalaryCalcInfo sci)
        {
            ErrorList err;
            if (!sci.SR.IsSingleRow())
                throw new Exception("Bad call.");

            SetAvPayFrom(sci);

            err = CalcVacationDays2(sci.SR, null, sci.SI._CALC_VER);
            if (err.HasErrors) return err;

            SetAvPayTo(sci);
            WriteTo(sci.SI);

            return err;
        }

        /// <summary>
        /// <para>
        /// Vacation pay for a whole person. A single-position set is delegated to
        /// <see cref="CalcVacationDays"/> and the result is written to both the position and the person total.
        /// </para>
        /// <para>
        /// For a multi-position person: one calculator is created per position (all sharing this instance's
        /// average pay basis), the person-wide calculation runs with them attached, then the parts are made to
        /// add up exactly (<see cref="EnsureExactSum"/>) and every position gets its own calculator for
        /// printing and for writing to <c>SalaryInfo</c>. The person total is written last, from the
        /// person-wide rows.
        /// </para>
        /// </summary>
        public ErrorList CalcVacationDaysT(SalaryCalcTInfo scti)
        {
            ErrorList err;
            var sr = scti.SRS.TotalRow;

            sr.CheckLinkedRows(sr.Row.IDP);
            SetAvPayFrom(scti);

            if (sr.IsSingleRow())
            {
                var lsci = scti.LinkedSCI[0];

                err = CalcVacationDays(lsci);
                if (err.HasErrors) return err;

                SetAvPayTo(scti);
                SetAvPayTo(lsci);
                WriteTo(lsci.SI);
                WriteTo(scti.TotalSI);
                if (PreparingReport) scti.LinkedSCI[0].VacationCalc = this;
                return err;
            }

            if (sr.Row.XType != ESalarySheetRowType.Total)
                throw new Exception("Bad call");

            GetAvPayCalc(scti.SRS.TotalRow);

            var vcs = new VacationCalcInfo[scti.LinkedSCI.Length];

            for (int i = 0; i < scti.LinkedSCI.Length; i++)
            {
                var vc = new VacationCalcInfo(PreparingReport, CalcVer);
                vcs[i] = vc;
                vc.SetAvPayFrom(this);
            }

            err = CalcVacationDays2(scti.SRS.TotalRow, vcs, scti.TotalSI._CALC_VER);
            if (err.HasErrors) return err;

            SetAvPayTo(scti);

            EnsureExactSum(vcs);

            for (int i = 0; i < scti.LinkedSCI.Length; i++)
            {
                var lsci = scti.LinkedSCI[i];
                var lr = scti.SRS.LinkedRows[i];
                var vc = vcs[i];
                lsci.VacationCalc = vc;
                vc.WriteTo(lsci.SI);
            }

            WriteTo(scti.TotalSI);

            if (PreparingReport)
            {
                var positions = new string[scti.LinkedSCI.Length];
                for (int i = 0; i < scti.LinkedSCI.Length; i++)
                {
                    var lsci = scti.LinkedSCI[i];
                    positions[i] = lsci.PositionTitle;
                }
                PrepareListT(vcs, positions, this);
            }

            return err;
        }



        /// <summary>
        /// Report mode: appends a copy of a counted vacation as a printed row, tagged with its block
        /// (<c>"A"</c>/<c>"B"</c>/<c>"C"</c>/<c>"D"</c>) and the position it belongs to.
        /// </summary>
        private VacationCalcRow AddRepRow(VacationCalcRow pvr, string ptype, string ppos)
        {
            var vr = new VacationCalcRow();
            vr.SetFrom(pvr);
            vr.Type = ptype;
            vr.Position = ppos;
            Rows.Add(vr);
            return vr;
        }

        /// <summary>
        /// True when the position has an <b>aggregated time rate</b> (<c>POSITIONS_R.XRateType == Aggregated</c>),
        /// in which case the calendar-day average pay rate is used. Works for a row or for a whole row set.
        /// </summary>
        public bool IsAggregatedTimeRate(SalarySheetRowInfo srs)
        {
            var sr = srs.IsSingleRow() ? srs : srs.SalarySheetRowSet.LinkedRows[0];
            var posr = sr.PositionsR.LinkedPeriods[0].Item1 as KlonsADataSet.POSITIONS_RRow;
            return posr.XRateType == ESalaryType.Aggregated;
        }

        /// <summary>
        /// <para>
        /// The actual calculation. It selects the vacation events that matter for this period - a paid vacation
        /// event either <b>overlaps</b> the period or has its <c>DATE3</c> (payment date) inside it - and counts
        /// them into the blocks: B = the part inside the period, A = the part of B paid before the period,
        /// C = the part after the period paid inside it; then the compensation days from the fire events (D).
        /// A vacation event without a payment date (<c>DATE3</c>) is ignored, i.e. gets no pay at all.
        /// </para>
        /// <para>
        /// Days are counted from the timesheet (<c>TimeSheetRowSetList.CountVacationTime</c>): days whose fact code is
        /// paid vacation and whose plan is a work day, including public holidays on weekdays (plan SDDD). That is
        /// intended: holidays inside a vacation are paid as vacation days; the number of vacation days used (balance)
        /// is entered by hand in the event (DAYS) and does not count them. The amount is <b>rate x days</b>, with DNS at
        /// <c>CalcRInfo.RateDNSN</c>. Block C is walked <b>month by month</b> (it may run past the end of the
        /// period into several following months, and each month has its own timesheet and its own
        /// <see cref="CalcRInfo"/>).
        /// </para>
        /// <para>
        /// When <paramref name="vcs"/> is given (per-position calculators), the same periods are counted again
        /// per position and the person-wide amount is split by the share of hours (SplitToPositions).
        /// </para>
        /// </summary>
        /// <param name="srs">The KOPĀ row of the person (required when <paramref name="vcs"/> is given).</param>
        /// <param name="vcs">One calculator per position, or null for a person-wide only calculation.</param>
        /// <param name="calcver">Calculation version - passed to every <see cref="CalcRInfo"/>.</param>
        public ErrorList CalcVacationDays2(SalarySheetRowInfo srs, VacationCalcInfo[] vcs, int calcver)
        {
            var error_list = new ErrorList();

            if (vcs != null && srs != srs?.SalarySheetRowSet?.TotalRow)
                throw new ArgumentException("Bad call.");

            var dt1 = srs.SalarySheet.DT1;
            var dt2 = srs.SalarySheet.DT2;
            var mdt1 = srs.SalarySheet.MDT1;
            var mdt2 = srs.SalarySheet.MDT2;

            var ps = srs.Events.Vacations.LinkedPeriods.Where(
                d =>
                {
                    if (!SomeDataDefs.IsEventPaidVacation(d.EEventId)) return false;

                    var dr_not = (d.Item1 as KlonsADataSet.EVENTSRow);
                    if (dr_not.IsDATE3Null()) return false;

                    return (d.DateFirst <= dt2 && d.DateLast >= dt1) ||
                        (dr_not.DATE3 >= dt1 && dr_not.DATE3 <= dt2);
                }).ToArray();


            // kompensācija atlaižot
            var fire_evs = srs.Events.HireFire.LinkedPeriods
                .Where(d => d.DateLast >= dt1 && d.DateLast <= dt2)
                .ToArray();

            if (ps.Length == 0 && fire_evs.Length == 0) return error_list;

            var ps_cur = ps.Where(
                d =>
                d.DateFirst <= dt2 && d.DateLast >= dt1
                ).ToArray();

            var ps_next = ps.Where(
                d =>
                {
                    var dr_not = (d.Item1 as KlonsADataSet.EVENTSRow);
                    if (dr_not.IsDATE3Null()) return false;
                    return (d.DateLast > dt2) &&
                        (dr_not.DATE3 >= dt1 && dr_not.DATE3 <= dt2);
                }).ToArray();

            var ps_prev = ps_cur.Where(
                d =>
                {
                    var dr_not = (d.Item1 as KlonsADataSet.EVENTSRow);
                    if (dr_not.IsDATE3Null()) return false;
                    return dr_not.DATE3 < dt1;
                }).ToArray();



            SalaryInfo prevsi = srs.GetPrevRow();
            if (prevsi != null)
            {
                VcrPrev.Pay = prevsi._VACATION_PAY_NEXT;
                VcrPrev.DNS = prevsi._VACATION_DNS_NEXT;
                VcrPrev.IIN = prevsi._VACATION_IIN_NEXT;
                AdvancePrev = prevsi._VACATION_ADVANCE_NEXT;

                if (vcs != null)
                {
                    for (int i = 0; i < vcs.Length; i++)
                    {
                        var vci = vcs[i];
                        if (vci == null) continue;
                        var sr = srs.SalarySheetRowSet.LinkedRows[i];
                        var prevsi2 = sr.GetPrevRow();
                        if (prevsi2 == null) continue;
                        // this position's own previous row (AdvancePrev feeds the position's _PAYT)
                        vci.VcrPrev.Pay = prevsi2._VACATION_PAY_NEXT;
                        vci.VcrPrev.DNS = prevsi2._VACATION_DNS_NEXT;
                        vci.VcrPrev.IIN = prevsi2._VACATION_IIN_NEXT;
                        vci.AdvancePrev = prevsi2._VACATION_ADVANCE_NEXT;
                    }
                }
            }

            error_list += GetAvPayCalc(srs);
            if (error_list.HasErrors) return error_list;

            float caldays = 0;  // counted below but never used
            VacationCalcRow vt = new VacationCalcRow();
            TimeSheetRowSetList dlrowsetT = null;

            decimal _AvPayRate = AvPayRateDay;
            if (IsAggregatedTimeRate(srs)) _AvPayRate = AvPayRateCalendarDay;
            vt.AvPayRate = _AvPayRate;

            caldays = 0;
            foreach (var pi in ps_prev)
            {
                vt.DateStart = pi.DateFirst;
                vt.DateEnd = pi.DateLast;
                if (vt.DateStart < dt1) vt.DateStart = dt1;
                if (vt.DateEnd > dt2) vt.DateEnd = dt2;

                if (dlrowsetT == null) dlrowsetT = srs.GetDLRowSetList();
                dlrowsetT.CountVacationTime(vt);
                caldays += (vt.DateEnd - vt.DateStart).Days + 1;
                VcrPrevCurrent.CalcAndAdd(srs, vt, _AvPayRate, CalcVer);

                if (PreparingReport) AddRepRow(vt, "A", "Kopā");

                if(vcs != null)
                {
                    var vs = SplitToPositions(vt, vcs, (i, vi) => dlrowsetT[i].CountVacationTime(vi));
                    for (int i = 0; i < vcs.Length; i++)
                    {
                        var vci = vcs[i];
                        if (vci == null) continue;
                        var sr = srs.SalarySheetRowSet.LinkedRows[i];
                        vci.VcrPrevCurrent.CalcAndAddSplit(sr, vs[i], CalcVer);
                        if (PreparingReport) vci.AddRepRow(vs[i], "A", sr.GetPositionTitle());
                    }
                }
            }

            caldays = 0;
            foreach (var pi in ps_cur)
            {
                vt.DateStart = pi.DateFirst;
                vt.DateEnd = pi.DateLast;
                if (vt.DateStart < dt1) vt.DateStart = dt1;
                if (vt.DateEnd > dt2) vt.DateEnd = dt2;

                if (dlrowsetT == null) dlrowsetT = srs.GetDLRowSetList();
                dlrowsetT.CountVacationTime(vt);
                caldays += (vt.DateEnd - vt.DateStart).Days + 1;
                VcrCurrent.CalcAndAdd(srs, vt, _AvPayRate, CalcVer);

                if (PreparingReport) AddRepRow(vt, "B", "Kopā");

                if (vcs != null)
                {
                    var vs = SplitToPositions(vt, vcs, (i, vi) => dlrowsetT[i].CountVacationTime(vi));
                    for (int i = 0; i < vcs.Length; i++)
                    {
                        var vci = vcs[i];
                        if (vci == null) continue;
                        var sr = srs.SalarySheetRowSet.LinkedRows[i];
                        vci.VcrCurrent.CalcAndAddSplit(sr, vs[i], CalcVer);
                        if (PreparingReport) vci.AddRepRow(vs[i], "B", sr.GetPositionTitle());
                    }
                }
            }

            foreach (var pi in ps_next)
            {
                vt.DateStart = dt2.AddDays(1);
                vt.DateEnd = pi.DateLast;
                if (vt.DateStart < pi.DateFirst) vt.DateStart = pi.DateFirst;
                var dtpe = vt.DateStart.LastDayOfMonth();
                if (vt.DateEnd > dtpe) vt.DateEnd = dtpe;

                while (true)
                {
                    int addmt = Utils.MonthDiff(dt1, vt.DateStart);

                    var nextdlrowsetT = srs.GetDLRowSetList(addmt);
                    if (nextdlrowsetT.Count == 0) break;  // never true: the list has one entry per position (null if that month has no timesheet)

                    nextdlrowsetT.CountVacationTime(vt);
                    caldays += (vt.DateEnd - vt.DateStart).Days + 1;
                    VcrNext.CalcAndAddNext(srs, vt, _AvPayRate);

                    if (PreparingReport) AddRepRow(vt, "C", "Kopā");


                    if (vcs != null)
                    {
                        // a position without a timesheet that month counts no time (a missing plan is normally caught
                        // earlier in SalarySheetRowInfo)
                        var vs = SplitToPositions(vt, vcs, (i, vi) => nextdlrowsetT[i]?.CountVacationTime(vi));
                        for (int i = 0; i < vcs.Length; i++)
                        {
                            var vci = vcs[i];
                            if (vci == null) continue;
                            var sr = srs.SalarySheetRowSet.LinkedRows[i];
                            vci.VcrNext.CalcAndAddNextA(sr, vs[i]);
                            if (PreparingReport) vci.AddRepRow(vs[i], "C", sr.GetPositionTitle());
                        }
                    }

                    if (vt.DateEnd == pi.DateLast) break;
                    vt.DateStart = dtpe.AddDays(1);
                    vt.DateEnd = pi.DateLast;
                    dtpe = dtpe.AddDays(1).LastDayOfMonth();
                    if (vt.DateEnd > dtpe) vt.DateEnd = dtpe;
                }

            }

            // kompensācija atlaižot
            vt.Days = 0;
            foreach (var fe in fire_evs)
            {
                var dr_ev = fe.Item2 as KlonsADataSet.EVENTSRow;
                if (dr_ev == null) continue;
                if(calcver == KlonsData.VersionRef(0))
                    vt.Days += dr_ev.DAYS;
                else
                    vt.Days += dr_ev.DAYS2;
            }
            if (vt.Days > 0)
            {
                error_list += GetAvPayCalc(srs);
                if (error_list.HasErrors) return error_list;

                vt.DateStart = srs.SalarySheet.DT1;
                vt.DateEnd = srs.SalarySheet.DT2;
                caldays = vt.Days;
                vt.Hours = 0.0f;

                VcrCompensation.CalcAndAdd(srs, vt, AvPayRateCalendarDay, CalcVer);

                if (PreparingReport) AddRepRow(vt, "D", "Kopā");

                if (vcs != null)
                {
                    var vs = SplitToPositions(vt, vcs, null);  // equal shares, each with the person's days
                    for (int i = 0; i < vcs.Length; i++)
                    {
                        var vci = vcs[i];
                        if (vci == null) continue;
                        var sr = srs.SalarySheetRowSet.LinkedRows[i];
                        vci.VcrCompensation.CalcAndAddSplit(sr, vs[i], CalcVer);
                        if (PreparingReport) vci.AddRepRow(vs[i], "D", sr.GetPositionTitle());
                    }
                }
            }

            VcrNext.CalcAll(srs, vcs, CalcVer);

            if (PreparingReport) PrepareRows();
            return error_list;
        }

        /// <summary>
        /// Rebuilds the A/B/C/D subtotals of this (person-wide) instance by summing the per-position ones,
        /// then overwrites the <b>day counts</b> with the person-wide figures - days must not be counted once
        /// per position. Currently not called anywhere.
        /// </summary>
        public void SumTotals(VacationCalcInfo[] vcs, VacationCalcInfo totalvc)
        {
            VcrPrevCurrent = new VacationCalcRow("A: izmaksāts iepriekš");
            VcrCurrent = new VacationCalcRow("B: šajā periodā");
            VcrNext = new VacationNextCalcRow("C: aprēķināts avansā");
            VcrCompensation = new VacationCalcRow("D: kompensācija");

            foreach (var vc in vcs)
            {
                VcrPrevCurrent.Add(vc.VcrPrevCurrent);
                VcrCurrent.Add(vc.VcrCurrent);
                VcrCompensation.Add(vc.VcrCompensation);
                VcrNext.Add(vc.VcrNext);
            }

            VcrPrevCurrent.Days = totalvc.VcrPrevCurrent.Days;
            VcrCurrent.Days = totalvc.VcrCurrent.Days;
            VcrCompensation.Days = totalvc.VcrCompensation.Days;
            VcrNext.Days = totalvc.VcrNext.Days;
        }

        /// <summary>
        /// Splits one piece of the person's vacation (<paramref name="vt"/>) to the positions. Each position gets its own
        /// row with the piece's dates and its own days and hours (<paramref name="fcount"/>; null: equal shares, each
        /// with vt's days, as for block D); pay = vt.Pay × its hours / vt's hours (equal shares when vt has no hours),
        /// rounded, and the shares are made to add up to vt.Pay. Null where the position has no calculator.
        /// </summary>
        private static VacationCalcRow[] SplitToPositions(VacationCalcRow vt, VacationCalcInfo[] vcs,
            Action<int, VacationCalcRow> fcount)
        {
            var rows = new VacationCalcRow[vcs.Length];
            int ct = vcs.Count(d => d != null);
            for (int i = 0; i < vcs.Length; i++)
            {
                if (vcs[i] == null) continue;
                var v = new VacationCalcRow();
                v.DateStart = vt.DateStart;
                v.DateEnd = vt.DateEnd;
                if (fcount != null)
                {
                    fcount(i, v);
                }
                else
                {
                    v.Days = vt.Days;
                    v.Hours = 0.0f;
                }
                decimal r = (fcount == null || vt.Hours == 0.0f) ?
                    1.0M / (decimal)ct :
                    (decimal)(v.Hours / vt.Hours);
                v.Pay = KlonsData.RoundA(vt.Pay * r, 2);
                rows[i] = v;
            }
            Utils.MakeExactSum(vt.Pay, rows.Where(d => d != null).ToArray(),
                d => d.Pay, (d, val) => d.Pay = val);
            return rows;
        }

        /// <summary>
        /// Makes the per-position parts add up to the person-wide figures for <see cref="VcrPrev"/> and blocks
        /// A–D. Only the money fields are balanced, not days and hours.
        /// </summary>
        private void EnsureExactSum(VacationCalcInfo[] vx)
        {
            EnsureExactSum(vx, d => d.VcrPrev);
            EnsureExactSum(vx, d => d.VcrPrevCurrent);
            EnsureExactSum(vx, d => d.VcrCurrent);
            EnsureExactSum(vx, d => d.VcrNext);
            EnsureExactSum(vx, d => d.VcrCompensation);
        }

        /// <summary>
        /// Ensures an exact sum for the money fields of one block: the whole residue goes to the <b>first</b>
        /// non-zero part, so the parts add up exactly to <c>this</c> (the person-wide calculator). The residue is
        /// a rounding cent. The outer loop repeats the same
        /// work once per position; after the first pass the residue is 0, so the repeats change nothing.
        /// </summary>
        private void EnsureExactSum(VacationCalcInfo[] vx,
            Func<VacationCalcInfo, VacationCalcRow> fget)
        {
            foreach (var vi in vx)
            {
                EnsureExactSum(fget(this), vx, fget, d => d.Pay, (d, s) => d.Pay = s);
                EnsureExactSum(fget(this), vx, fget, d => d.DNS, (d, s) => d.DNS = s);
                EnsureExactSum(fget(this), vx, fget, d => d.BeforeIINEX, (d, s) => d.BeforeIINEX = s);
                EnsureExactSum(fget(this), vx, fget, d => d.IINEX, (d, s) => d.IINEX = s);
                EnsureExactSum(fget(this), vx, fget, d => d.Cash, (d, s) => d.Cash = s);
            }
        }

        /// <summary>One money field: residue = total − sum of the parts, added to the first non-zero part.</summary>
        private void EnsureExactSum(VacationCalcRow v, VacationCalcInfo[] vx,
            Func<VacationCalcInfo, VacationCalcRow> fgetx,
            Func<VacationCalcRow, decimal> fget, Action<VacationCalcRow, decimal> fset)
        {
            VacationCalcRow v0 = null;
            decimal s = fget(v);
            foreach (var vi in vx)
            {
                var vj = fgetx(vi);
                decimal d = fget(vj);
                s -= d;
                if (v0 == null && d != 0.0M) v0 = vj;
            }
            if (v0 != null) fset(v0, fget(v0) + s);
        }

        /// <summary>
        /// Report mode: sets the printed captions ("<c>type: start - end</c>") for the vacation rows and
        /// appends the four A/B/C/D subtotals, separated by an empty row.
        /// </summary>
        private void PrepareRows()
        {
            foreach (var r in Rows)
            {
                r.Caption = string.Format("{0}: {1:dd.MM.yyyy} - {2:dd.MM.yyyy}",
                    r.Type, r.DateStart, r.DateEnd);
            }

            Rows.Add(new VacationCalcRow());
            Rows.Add(VcrPrevCurrent);
            Rows.Add(VcrCurrent);
            Rows.Add(VcrNext);
            Rows.Add(VcrCompensation);
        }

        /// <summary>
        /// Report mode, single position of a multi-position set: puts the person-wide rows under a "Kopā"
        /// heading and this position's rows under its own name. No-op when there is nothing person-wide.
        /// Currently not called anywhere (<see cref="PrepareListT"/> is used).
        /// </summary>
        private void PrepareListB(SalarySheetRowInfo sr, VacationCalcInfo totalvc)
        {
            if (totalvc.Rows.Count == 0) return;
            var rows2 = new List<VacationCalcRow>();
            var r1 = new VacationCalcRow();
            r1.Caption = "Kopā";
            rows2.Add(r1);
            rows2.AddRange(totalvc.Rows);

            rows2.Add(new VacationCalcRow());

            r1 = new VacationCalcRow();
            r1.Caption = sr.GetPositionTitle();
            rows2.Add(r1);
            rows2.AddRange(Rows);
            Rows = rows2;
        }

        /// <summary>
        /// Report mode, whole person: a "Kopsummas" heading with the person-wide rows, then one empty row +
        /// position name + that position's rows per position.
        /// </summary>
        private void PrepareListT(VacationCalcInfo[] vcs, string[] positions, VacationCalcInfo totalvc)
        {
            if (totalvc.Rows.Count == 0) return;

            var Rows2 = new List<VacationCalcRow>();

            Rows2.Add(new VacationCalcRow() { Caption = "Kopsummas" });
            Rows2.AddRange(totalvc.Rows);

            var emptyrow = new VacationCalcRow() { };
            for (int i = 0; i < vcs.Length; i++)
            {
                Rows2.Add(emptyrow);
                Rows2.Add(new VacationCalcRow() { Caption = positions[i] });
                Rows2.AddRange(vcs[i].Rows);
            }
            Rows = Rows2;
        }

        /// <summary>
        /// Takes the average pay rates from another vacation calculator. First caller wins - once
        /// <see cref="P:KlonsA.Classes.VacationCalcInfo.IsAvPayCalcDone"/> is set the rates are frozen, which is
        /// what keeps all positions of a person on one average-pay basis.
        /// </summary>
        public void SetAvPayFrom(VacationCalcInfo vc)
        {
            if(vc.AvPayCalc != null) AvPayCalc = vc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = vc.IsAvPayCalcDone;
            AvPayRateHour = vc.AvPayRateHour;
            AvPayRateDay = vc.AvPayRateDay;
            AvPayRateCalendarDay = vc.AvPayRateCalendarDay;
        }

        /// <summary>Takes the average pay rates from a position calculation (same first-caller-wins rule).</summary>
        public void SetAvPayFrom(SalaryCalcInfo sc)
        {
            if (sc.AvPayCalc != null) AvPayCalc = sc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = sc.IsAvPayCalcDone;
            AvPayRateHour = sc.AvPayRateHour;
            AvPayRateDay = sc.AvPayRateDay;
            AvPayRateCalendarDay = sc.AvPayRateCalendarDay;
        }

        /// <summary>Pushes the rates into a position calculation, but only if this side has established them.</summary>
        public void SetAvPayTo(SalaryCalcInfo sc)
        {
            if (!IsAvPayCalcDone) return;
            sc.SetAvPayFrom(AvPayCalc, AvPayRateHour, AvPayRateDay, AvPayRateCalendarDay);
        }

        /// <summary>Takes the average pay rates from the person calculation (same first-caller-wins rule).</summary>
        public void SetAvPayFrom(SalaryCalcTInfo sc)
        {
            if (sc.AvPayCalc != null) AvPayCalc = sc.AvPayCalc;
            if (IsAvPayCalcDone) return;
            IsAvPayCalcDone = sc.IsAvPayCalcDone;
            AvPayRateHour = sc.AvPayRateHour;
            AvPayRateDay = sc.AvPayRateDay;
            AvPayRateCalendarDay = sc.AvPayRateCalendarDay;
        }

        /// <summary>Pushes the rates into the person calculation, but only if this side has established them.</summary>
        public void SetAvPayTo(SalaryCalcTInfo sc)
        {
            if (!IsAvPayCalcDone) return;
            sc.SetAvPayFrom(AvPayCalc, AvPayRateHour, AvPayRateDay, AvPayRateCalendarDay);
        }

        /// <summary>
        /// Gets the average pay rates: keeps the ones already supplied, otherwise runs a fresh
        /// <see cref="AvPayCalcInfo"/> over the row.
        /// </summary>
        public ErrorList GetAvPayCalc(SalarySheetRowInfo sr)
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
        /// <para>
        /// Writes the result onto a <see cref="SalaryInfo"/> (a position's, or the person total's), i.e. onto
        /// the <c>_VACATION_*</c> columns of the salary row.
        /// </para>
        /// <para>
        /// Note how the blocks map: block A goes to the "PREV" columns (information: vacation of this month paid
        /// earlier; <c>_VACATION_IIN_PREV</c> is written again by CorrectVacCash once A's IIN is known),
        /// block B plus D to the "CURRENT" columns (days = B days + compensation days), and block C to
        /// the "NEXT" columns - that is the advance which the <b>following</b> period will pick up through
        /// <see cref="AdvancePrev"/> and <see cref="VcrPrev"/>.
        /// </para>
        /// <para>
        /// The advance columns are only initialised here: <c>SalaryCalcInfo</c> / <c>SalaryCalcTInfo</c> later set
        /// <c>_VACATION_ADVANCE_CURRENT = -_VACATION_ADVANCE_PREV</c> (the earlier advance is netted off this
        /// payout) and <c>_VACATION_ADVANCE_NEXT = _VACATION_CASH_NEXT</c> (the net advance paid now).
        /// </para>
        /// </summary>
        public void WriteTo(SalaryInfo si)
        {
            si._VACATION_ADVANCE_PREV = AdvancePrev;
            si._VACATION_CASH_NEXT = VcrNext.Cash;
            si._VACATION_ADVANCE_CURRENT = 0.0M;
            si._VACATION_ADVANCE_NEXT = 0.0M;

            si._VACATION_PAY_PREV = VcrPrevCurrent.Pay;
            si._VACATION_DNS_PREV = VcrPrevCurrent.DNS;
            //si._VACATION_DDS_PREV = VcrPrevCurrent.DDS;
            si._VACATION_IIN_PREV = VcrPrevCurrent.IIN;

            si._VACATION_DAYS_CURRENT = VcrCurrent.Days + VcrCompensation.Days;
            si._VACATION_HOURS_CURRENT = VcrCurrent.Hours;
            si._VACATION_PAY_CURRENT = VcrCurrent.Pay + VcrCompensation.Pay;

            si._VACATION_DAYS_NEXT = VcrNext.Days;
            si._VACATION_HOURS_NEXT = VcrNext.Hours;
            si._VACATION_PAY_NEXT = VcrNext.Pay;
            si._VACATION_DNS_NEXT = VcrNext.DNS;
            //si._VACATION_DDS_NEXT = VcrNext.DDS;
            si._VACATION_IIN_NEXT = VcrNext.IIN;
            si._VACATION_IIN_REDUCE_NEXT = IINReverse;

            si._VACATION_DAYS_COMP = VcrCompensation.Days;
            si._VACATION_PAY_COMP = VcrCompensation.Pay;
        }

    }

    /// <summary>
    /// Block C - the vacation <b>advance</b> for vacation used after the current period. Because it can cover
    /// several following months, the pieces are kept per month (key = <c>year * 12 + month - 1</c>) and each
    /// month is counted and taxed on its own, since the following months have their own timesheets and their
    /// own <see cref="CalcRInfo"/> (rates and exemptions).
    /// </summary>
    public class VacationNextCalcRow : VacationCalcRow
    {
        /// <summary>The per-month pieces, keyed by <c>year * 12 + month - 1</c>.</summary>
        public Dictionary<int, VacationCalcRow> PerMonth = new Dictionary<int, VacationCalcRow>();

        /// <summary>Empty block C row with its printed caption.</summary>
        public VacationNextCalcRow(string caption = "")
        {
            Caption = caption;
        }

        /// <summary>
        /// Calculates one month's piece of the advance (pay = rate x days), adds it to this row and to that
        /// month's piece, creating the month piece if needed.
        /// </summary>
        public void CalcAndAddNext(SalarySheetRowInfo sr, VacationCalcRow v,
            decimal AvPayRateDay)
        {
            v.AvPayRate = AvPayRateDay;
            v.Pay = KlonsData.RoundA(AvPayRateDay * (decimal)v.Days, 2);
            Add(v);
            VacationCalcRow vcmt = null;
            int yrmt = v.DateStart.Year * 12 + v.DateStart.Month - 1;
            if(!PerMonth.TryGetValue(yrmt, out vcmt))
            {
                vcmt = new VacationCalcRow();
                vcmt.DateStart = v.DateStart;
                vcmt.DateEnd = v.DateEnd;
                //vcmt.DateStart = new DateTime(v.DateStart.Year, v.DateStart.Month, 1);
                //vcmt.DateEnd = vcmt.DateStart.LastDayOfMonth();
                PerMonth[yrmt] = vcmt;
            }
            vcmt.Add(v);
        }

        /// <summary>
        /// Same as <see cref="CalcAndAddNext"/> but for a piece whose <b>pay is already fixed</b> (the
        /// per-position split) - only the accumulation happens here, not the rate calculation.
        /// </summary>
        public void CalcAndAddNextA(SalarySheetRowInfo sr, VacationCalcRow v)
        {
            Add(v);
            VacationCalcRow vcmt = null;
            int yrmt = v.DateStart.Year * 12 + v.DateStart.Month - 1;
            if (!PerMonth.TryGetValue(yrmt, out vcmt))
            {
                vcmt = new VacationCalcRow();
                vcmt.DateStart = v.DateStart;
                vcmt.DateEnd = v.DateEnd;
                //vcmt.DateStart = new DateTime(v.DateStart.Year, v.DateStart.Month, 1);
                //vcmt.DateEnd = vcmt.DateStart.LastDayOfMonth();
                PerMonth[yrmt] = vcmt;
            }
            vcmt.Add(v);
        }

        /// <summary>
        /// <para>
        /// Finishes block C: recomputes the totals from the per-month pieces, then computes DNS / used IIN
        /// exemptions / IIN / cash for every month separately (a month may fall in a different tax year or have
        /// different exemptions), and finally splits those amounts across the positions
        /// in proportion to their block C pay (<c>PayFx.SplitAndRound</c>), into the positions' block C rows.
        /// </para>
        /// <para>
        /// For a single row (or for the person-wide instance when <paramref name="vcs"/> is null) the splitting
        /// step is skipped.
        /// </para>
        /// </summary>
        public void CalcAll(SalarySheetRowInfo sr, VacationCalcInfo[] vcs, int calcver)
        {
            Days = 0.0f;
            Hours = 0.0f;
            Pay = 0.0M;
            DNS = 0.0M;
            IINEX = 0.0M;
            IIN = 0.0M;
            Cash = 0.0M;

            foreach (var v in PerMonth)
            {
                CalcAll(sr, v.Value, calcver);
                Add(v.Value);
            }

            if (vcs == null) return;


            var pfx = new PayFx();
            pfx.Pay = Pay;
            pfx.DNS = DNS;
            pfx.UsedIinEx = IINEX;
            pfx.IIN = IIN;
            pfx.Cash = Cash;

            var vcrms = new VacationCalcRow[vcs.Length];
            var pfxs = new PayFx[vcs.Length];
            for (int i = 0; i < vcs.Length; i++)
            {
                var vci = vcs[i];
                if (vci == null) continue;
                var vcri = vci.VcrNext;
                vcrms[i] = vcri;
                var pfx1 = new PayFx();
                pfx1.Pay = vcri.Pay;
                pfxs[i] = pfx1;
            }

            PayFx.SplitAndRound(pfx, pfxs);

            for (int i = 0; i < vcs.Length; i++)
            {
                var vci = vcs[i];
                if (vci == null) continue;
                var vcrm = vcrms[i];
                var pfx1 = pfxs[i];
                vcrm.DNS = pfx1.DNS;
                vcrm.IINEX = pfx1.UsedIinEx;
                vcrm.IIN = pfx1.IIN;
                vcrm.Cash = pfx1.Cash;
            }

        }

        /// <summary>
        /// Computes the DNS/IIN/cash of ONE piece of the advance (usually one month) with its own
        /// <see cref="CalcRInfo"/> over the piece's date range, and stores them on the piece.
        /// Progressive-rate periods get no IIN exemptions applied here.
        /// </summary>
        public PayFx CalcAll(SalarySheetRowInfo sr, VacationCalcRow v, int calcver)
        {
            var cri = new CalcRInfo(false, calcver);
            cri.CalcR(sr, v.DateStart, v.DateEnd);
            var pfx = new PayFx(cri);
            if (cri.UseProgresiveIINRate)
            {
                pfx.IinEx = 0.0M;
            }
            else
            {
                pfx.IinEx = cri.ExMax2.SumIINExempts();
            }
            pfx.Pay = v.Pay;
            pfx.CalcAllAndRound();
            v.DNS = pfx.DNS;
            v.IINEX = pfx.UsedIinEx;
            v.IIN = pfx.IIN;
            v.Cash = pfx.Cash;
            return pfx;
        }

    }


    /// <summary>
    /// One counted vacation - either a single vacation in the report, or one of the A/B/C/D subtotals.
    /// <see cref="Days"/> is the number of plan work days (including weekday public holidays, ISSUES.md #A-35) inside
    /// the vacation (counted from the timesheet), <see cref="Hours"/> the planned hours of those days - the hours are what the per-position
    /// split is based on.
    /// </summary>
    public class VacationCalcRow
    {
        /// <summary>True for a totals row.</summary>
        public bool IsTotal = false;
        /// <summary>Position this row belongs to (report mode).</summary>
        public string Position { get; set; } = "";
        /// <summary>Block letter in the report - "A"/"B"/"C"/"D".</summary>
        public string Type { get; set; } = "";
        /// <summary>Printed caption.</summary>
        public string Caption { get; set; } = "";
        /// <summary>First day of the vacation part.</summary>
        public DateTime DateStart { get; set; }
        /// <summary>Last day of the vacation part.</summary>
        public DateTime DateEnd { get; set; }
        /// <summary>Counted vacation days (plan work days and weekday public holidays).</summary>
        public float Days { get; set; } = 0.0f;
        /// <summary>Planned hours of those days - the basis of the per-position split.</summary>
        public float Hours { get; set; } = 0.0f;
        /// <summary>The average pay rate used (day or calendar-day rate).</summary>
        public decimal AvPayRate { get; set; } = 0.0M;
        /// <summary>Vacation pay (rate x days).</summary>
        public decimal Pay { get; set; } = 0.0M;
        /// <summary>Employee SSI contribution on it (<c>RateDNSN%</c> of the pay).</summary>
        public decimal DNS { get; set; } = 0.0M;
        /// <summary>IIN exemptions available before using them.</summary>
        public decimal BeforeIINEX { get; set; } = 0.0M;
        /// <summary>IIN exemptions actually used.</summary>
        public decimal IINEX { get; set; } = 0.0M;
        /// <summary>IIN withheld.</summary>
        public decimal IIN { get; set; } = 0.0M;
        /// <summary>Net amount paid.</summary>
        public decimal Cash { get; set; } = 0.0M;

        /// <summary>Empty row with its printed caption.</summary>
        public VacationCalcRow(string caption = "")
        {
            Caption = caption;
        }

        /// <summary>Copies every field from another row.</summary>
        public void SetFrom(VacationCalcRow vr)
        {
            IsTotal = vr.IsTotal;
            Position = vr.Position;
            this.Type = vr.Type;
            Caption = vr.Caption;
            DateStart = vr.DateStart;
            DateEnd = vr.DateEnd;
            Days = vr.Days;
            Hours = vr.Hours;
            AvPayRate = vr.AvPayRate;
            Pay = vr.Pay;
            DNS = vr.DNS;
            BeforeIINEX = vr.BeforeIINEX;
            IINEX = vr.IINEX;
            IIN = vr.IIN;
            Cash = vr.Cash;
        }

        /// <summary>Adds all the numbers of another row into this one.</summary>
        public void Add(VacationCalcRow vr)
        {
            Days += vr.Days;
            Hours += vr.Hours;
            Pay += vr.Pay;
            DNS += vr.DNS;
            BeforeIINEX += vr.BeforeIINEX;
            IINEX += vr.IINEX;
            IIN += vr.IIN;
            Cash += vr.Cash;
        }


        /// <summary>
        /// Calculates the pay of a counted vacation from scratch (<b>rate x days</b>), derives the DNS from
        /// <c>CalcRInfo.RateDNSN</c> for the vacation's date range, and accumulates it into this row.
        /// Used for the person-wide rows of blocks A, B and D.
        /// </summary>
        public void CalcAndAdd(SalarySheetRowInfo sr, VacationCalcRow v,
            decimal AvPayRateDay, int calcver)
        {
            v.AvPayRate = AvPayRateDay;
            v.Pay = KlonsData.RoundA(AvPayRateDay * (decimal)v.Days, 2);
            var pcri = new CalcRInfo(false, calcver);
            pcri.CalcR(sr, v.DateStart, v.DateEnd);
            v.DNS = KlonsData.RoundA(pcri.RateDNSN * v.Pay / 100.0M, 2);
            v.Cash = v.Pay - v.DNS;
            Add(v);
        }

        /// <summary>
        /// Like <see cref="CalcAndAdd"/> but the <b>pay is already fixed</b> (the per-position split of the
        /// person-wide amount), so only the DNS/cash are derived here.
        /// </summary>
        public void CalcAndAddSplit(SalarySheetRowInfo sr, VacationCalcRow v, int calcver)
        {
            var pcri = new CalcRInfo(false, calcver);
            pcri.CalcR(sr, v.DateStart, v.DateEnd);
            v.DNS = KlonsData.RoundA(pcri.RateDNSN * v.Pay / 100.0M, 2);
            v.Cash = v.Pay - v.DNS;
            Add(v);
        }

    }

}
