using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using DataObjectsA;
using KlonsF.Classes;
using KlonsLIB;

namespace KlonsA.Classes
{
    /// <summary>
    /// A person's timesheet rows for a month across positions: planned vs. actual days/hours, sick days, vacation
    /// days and time, and the day codes – the time input of the salary calculation.
    /// </summary>
        /// <remarks>
        /// One entry per position (plan, fact, night, overtime rows). The counting methods walk the days of a range and
        /// count a day once for the person even when several positions have it, while hours are summed over positions.
        /// Day codes: plan DD work day, BD day off, SD holiday on a day off, SDDD holiday on a weekday (generated plans give it the normal day's
    /// hours, see CalendarMonthInfo.MakeHours), DDSD
        /// work planned on a holiday; fact codes are listed in SomeDataDefsA.EDayFactId (X = not employed).
        /// The methods differ on whether SDDD counts as a work day: vacation days include it (intended); sick days include
        /// it while the time sheet still marks it as sick (before calculation version 3 always), not once it is S.
        /// </remarks>
    public class TimeSheetRowSetList : List<TimeSheetRowSet>
    {

        /// <summary>
        /// Checks that all positions have the same plan day codes and agree on whether a day is sick/vacation/absent, and
        /// that the first position's fact code fits its plan. Not called anywhere.
        /// </summary>
        public ErrorList CheckDays(SalaryInfo wt, DateTime dt1, DateTime dt2, int idp)
        {
            var error_list = new ErrorList();
            string errstr = string.Format("{0}.{1}", dt1.Year, dt1.Month);
            int i, j;
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            EDayPlanId daycodeplan = EDayPlanId.None;
            EDayFactId daycodefact = EDayFactId.None;
            EDayPlanId daycodeplan2 = EDayPlanId.None;
            EDayFactId daycodefact2 = EDayFactId.None;
            bool iscodeset;

            for (i = i1; i <= i2; i++)
            {
                iscodeset = false;
                for (j = 0; j < this.Count; j++)
                {
                    daycodeplan = this[j].Plan.DxPlan[i - 1];
                    if (!iscodeset)
                    {
                        daycodeplan2 = daycodeplan;
                        iscodeset = true;
                        continue;
                    }
                    if (daycodeplan != daycodeplan2)
                    {
                        var errs = string.Format("{0} nesakrīt darba laika plāna dati dažādiem amatiem dienai: {1}", errstr, i);
                        error_list.AddPersonError(idp, errs);
                    }
                }
                iscodeset = false;
                for (j = 0; j < this.Count; j++)
                {
                    daycodefact = this[j].Fact.DxFact[i - 1];
                    daycodeplan = this[j].Plan.DxPlan[i - 1];
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;
                    if (!iscodeset)
                    {
                        daycodefact2 = daycodefact;
                        daycodeplan2 = daycodeplan;
                        iscodeset = true;

                        if (!SomeDataDefs.CanPlanHaveFact(daycodeplan, daycodefact))
                        {
                            var errs = string.Format("{0} nekorekts faktiski nostrādās dienas kods: {1}", errstr, i);
                            error_list.AddPersonError(idp, errs);
                        }

                        continue;
                    }

                    bool b1 = SomeDataDefs.IsSickDay(daycodefact) ||
                        SomeDataDefs.IsDayVacation(daycodefact) ||
                        daycodefact == EDayFactId.V;

                    bool b2 = SomeDataDefs.IsSickDay(daycodefact2) ||
                        SomeDataDefs.IsDayVacation(daycodefact2) ||
                        daycodefact2 == EDayFactId.V;

                    if (b1 != b2)
                    {
                        var errs = string.Format("{0} nesakrīt darba laika dati dažādiem amatiem dienai: {1}", errstr, i);
                        error_list.AddPersonError(idp, errs);
                    }
                }
            }

            return error_list;
        }

        /// <summary>
        /// Planned time in the range, on days the person is employed: planned days and hours (day and night); planned
        /// work days/hours where the plan is a work day and the fact is a work day or a day off (B); planned work on holidays
        /// (DDSD). Always returns no errors.
        /// </summary>
        public ErrorList CountTotalPlan(IWorkTimeData wt, DateTime dt1, DateTime dt2)
        {
            var error_list = new ErrorList();
            string errstr = string.Format("{0}.{1}", dt1.Year, dt1.Month);
            int i, j;
            float vp, vpn;
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            EDayPlanId daycodeplan = EDayPlanId.None;
            EDayFactId daycodefact = EDayFactId.None;

            for (i = i1; i <= i2; i++)
            {
                bool plandayadded = false;
                bool planworkdayadded = false;

                for (j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    daycodeplan = dlset.Plan.DxPlan[i - 1];
                    daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.None || daycodefact == EDayFactId.X) continue;

                    vp = dlset.Plan.Vx[i - 1];
                    vpn = dlset.PlanNight == null ? 0.0f : dlset.PlanNight.Vx[i - 1];

                    if (vp + vpn == 0.0f) continue;

                    if (!plandayadded)
                        wt._PLAN_DAYS++;
                    wt._PLAN_HOURS += vp;
                    wt._PLAN_HOURS_NIGHT += vpn;

                    if (SomeDataDefs.IsPlanWorkday(daycodeplan) && 
                        (SomeDataDefs.IsDayForWork(daycodefact) || daycodefact == EDayFactId.B))
                    {
                        if (!planworkdayadded)
                            wt._PLAN_WORK_DAYS++;
                        wt._PLAN_WORK_HOURS += vp;
                        wt._PLAN_WORK_HOURS_NIGHT += vpn;
                        planworkdayadded = true;
                    }

                    if (daycodeplan == EDayPlanId.DDSD)
                    {
                        if (!plandayadded)
                            wt._PLAN_HOLIDAYS_DAYS++;
                        wt._PLAN_HOLIDAYS_HOURS += vp;
                        wt._PLAN_HOLIDAYS_HOURS_NIGHT += vpn;
                    }

                    plandayadded = true;

                }
            }

            return error_list;
        }

        /// <summary>
        /// Planned days and hours of the month from the plan alone (employed or not): the month norm used for rates.
        /// </summary>
        public void CountPlanMonth(IWorkTimeData wt, DateTime dt1, DateTime dt2)
        {
            int i, j;
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            float vp;
            EDayPlanId daycodeplan;

            for (i = i1; i <= i2; i++)
            {
                bool plandayadded = false;

                for (j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    daycodeplan = dlset.Plan.DxPlan[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;

                    vp = dlset.Plan.Vx[i - 1];

                    if (vp == 0.0f) continue;

                    if (!plandayadded)
                        wt._MONTH_WORKDAYS++;
                    wt._MONTH_WORKHOURS += vp;

                    plandayadded = true;
                }
            }
        }

        /// <summary>
        /// <para>Actual time in the range:</para>
        /// <list type="bullet">
        /// <item>days paid at average earnings without work (S holiday, V justified absence, AM paid study leave): their
        /// <b>planned</b> hours, as average-pay free days;</item>
        /// <item>work days: actual hours, night and overtime; work on a holiday with bonus (DS, KS) also counted separately.</item>
        /// </list>
        /// <para>The "average pay work day" branch (business trips K) is switched off. Vacation and sick days are not
        /// counted here (other methods). Always returns no errors.</para>
        /// </summary>
        public ErrorList CountTotalFact(IWorkTimeData wt, DateTime dt1, DateTime dt2)
        {
            var error_list = new ErrorList();
            string errstr = string.Format("{0}.{1}", dt1.Year, dt1.Month);
            int i, j;
            float v, vn, vo, vp;
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            EDayPlanId daycodeplan = EDayPlanId.None;
            EDayFactId daycodefact = EDayFactId.None;

            for (i = i1; i <= i2; i++)
            {
                bool factdayadded = false;

                for (j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    daycodeplan = dlset.Plan.DxPlan[i - 1];
                    daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;

                    bool isFactHolidayWithBonus = daycodefact == EDayFactId.DS ||
                        daycodefact == EDayFactId.KS;
                    bool isAvPayFreeDay = daycodefact == EDayFactId.S ||
                        daycodefact == EDayFactId.V || daycodefact == EDayFactId.AM;
                    //bool isAvPayWorkDay = daycodefact == EDayFactId.K;
                    bool isAvPayWorkDay = false;
                    bool IsFactWorkDay = SomeDataDefs.IsDayForWork(daycodefact);


                    v = dlset.Fact.Vx[i - 1];
                    vn = dlset.FactNight == null ? 0.0f : dlset.FactNight.Vx[i - 1];
                    vo = dlset.FactOvertime == null ? 0.0f : dlset.FactOvertime.Vx[i - 1];
                    vp = dlset.Plan.Vx[i - 1];

                    if (v + vp == 0) continue;

                    if (isAvPayFreeDay)
                    {
                        if (vp == 0.0f) continue;
                        if (!factdayadded)
                            wt._FACT_AVPAY_FREE_DAYS++;
                        wt._FACT_AVPAY_FREE_HOURS += vp;
                        wt._FACT_HOURS += vp;

                        if (!factdayadded)
                            wt._FACT_DAYS++;

                        factdayadded = true;
                        continue;
                    }

                    if (!IsFactWorkDay) continue;
                    if (v == 0) continue;

                    wt._FACT_HOURS += v;
                    wt._FACT_HOURS_NIGHT += vn;
                    wt._FACT_HOURS_OVERTIME += vo;

                    if (isAvPayWorkDay)
                    {
                        if (!factdayadded)
                            wt._FACT_AVPAY_WORK_DAYS++;
                        wt._FACT_AVPAY_HOURS += v;
                        wt._FACT_AVPAY_HOURS_OVERTIME += vo;

                        if (isFactHolidayWithBonus)
                        {
                            if (!factdayadded)
                                wt._FACT_AVPAY_WORKINHOLIDAYS++;
                            wt._FACT_AVPAY_HOLIDAYS_HOURS += v;
                            wt._FACT_AVPAY_HOLIDAYS_HOURS_OVERT += vo;
                        }

                        if (!factdayadded)
                            wt._FACT_DAYS++;
                        factdayadded = true;
                        continue;
                    }

                    if (!factdayadded)
                        wt._FACT_WORK_DAYS++;
                    wt._FACT_WORK_HOURS += v;
                    wt._FACT_WORK_HOURS_NIGHT += vn;
                    wt._FACT_WORK_HOURS_OVERTIME += vo;

                    if (isFactHolidayWithBonus)
                    {
                        if (!factdayadded)
                            wt._FACT_HOLIDAYS_DAYS++;
                        wt._FACT_HOLIDAYS_HOURS += v;
                        wt._FACT_HOLIDAYS_HOURS_NIGHT += vn;
                        wt._FACT_HOLIDAYS_HOURS_OVERTIME += vo;
                    }

                    if (!factdayadded)
                        wt._FACT_DAYS++;
                    factdayadded = true;

                }

            }

            return error_list;
        }

        /// <summary>
        /// <para>Counts sick days in [dt1, dt2] for employer-paid sick pay: plan work days (DD, DDSD) with planned hours.
        /// skipdays = work days of the same sick leave already counted before dt1. The n-th counted day decides the tier:
        /// day 1 unpaid (DaysCount0), days 2–3 at 75 %, days 4–10 at 80 %, later days not paid by the employer.
        /// Returns the work-day number reached, for continuing in the next month.</para>
        /// <para>Days are counted as work days from the start of the leave (owner). From calculation version 3 a weekday
        /// holiday (SDDD) that the time sheet marks S doesn't count towards sick pay, also not in the tier day number
        /// (owner): it is paid as a holiday. Before 3, and in time sheets that still have the sick code on it (sheets up to
        /// 2026 are not converted, see DataTasks.CheckDarbaLaiksEvents), it counts as a sick day, so the day is not left
        /// unpaid.</para>
        /// </summary>
        public int CountSickDays(SickDayCalcRow sdi, DateTime dt1, DateTime dt2, int skipdays, int calcver)
        {
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            float vp;
            EDayPlanId daycodeplan = EDayPlanId.None;
            EDayFactId daycodefact = EDayFactId.None;
            bool isPlanWorkDay;


            for (int i = i1; i <= i2; i++)
            {
                bool dayadded = false;

                for (int j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    daycodeplan = dlset.Plan.DxPlan[i - 1];
                    daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;

                    isPlanWorkDay = daycodeplan == EDayPlanId.DD || daycodeplan == EDayPlanId.DDSD ||
                        (daycodeplan == EDayPlanId.SDDD &&
                         (calcver < KlonsData.VersionRef(3) || daycodefact != EDayFactId.S));

                    vp = dlset.Plan.Vx[i - 1];

                    if (!isPlanWorkDay) continue;
                    if (vp == 0.0f) continue;

                    if (!dayadded)
                    {
                        skipdays++;
                        sdi.DaysCount++;
                    }
                    sdi.HoursCount += vp;

                    if (skipdays == 1)
                    {
                        if (!dayadded) sdi.DaysCount0++;
                    }
                    else if (skipdays == 2 || skipdays == 3)
                    {
                        if (!dayadded) sdi.DaysCount75++;
                        sdi.HoursCount75 += vp;
                    }
                    else if (skipdays >= 4 && skipdays <= 10)
                    {
                        if (!dayadded) sdi.DaysCount80++;
                        sdi.HoursCount80 += vp;
                    }
                    dayadded = true;

                }
            }

            return skipdays;
        }

        /// <summary>
        /// Number of sick days by sheet A, B and work accident (SN) on plan work days (DD, DDSD, and SDDD while it has a
        /// sick code). For the timesheet report; counts the same days as CountSickDays.
        /// </summary>
        public void CountSickDays2(DateTime dt1, DateTime dt2, 
            out int sickdaysA, out int sickdaysB, out int sickdaysN)
        {
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            sickdaysA = 0;
            sickdaysB = 0;
            sickdaysN = 0;

            for (int i = i1; i <= i2; i++)
            {
                bool factdayadded = false;

                for (int j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    var daycodeplan = dlset.Plan.DxPlan[i - 1];
                    var daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;

                    // SDDD counts while the sheet has a sick code on it (an S day is not counted below anyway)
                    var isPlanWorkDay = daycodeplan == EDayPlanId.DD || daycodeplan == EDayPlanId.DDSD ||
                        daycodeplan == EDayPlanId.SDDD;

                    var isFactSickDay = SomeDataDefs.IsSickDay(daycodefact);

                    if (!isPlanWorkDay) continue;

                    if (!factdayadded && isFactSickDay)
                    {
                        if (daycodefact == EDayFactId.SA) sickdaysA++;
                        if (daycodefact == EDayFactId.SB) sickdaysB++;
                        if (daycodefact == EDayFactId.SN) sickdaysN++;
                        factdayadded = true;
                    }

                }
            }
        }


        /// <summary>
        /// Paid vacation days on plan work days (DD, DDSD; not SDDD). Not called anywhere.
        /// </summary>
        public int CountVacationDays(DateTime dt1, DateTime dt2)
        {
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            int ret = 0;

            for (int i = i1; i <= i2; i++)
            {
                bool factdayadded = false;

                for (int j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    var daycodeplan = dlset.Plan.DxPlan[i - 1];
                    var daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;

                    var isPlanWorkDay = daycodeplan == EDayPlanId.DD || daycodeplan == EDayPlanId.DDSD;

                    var isFactPaidVacation = SomeDataDefs.IsDayPaidVacation(daycodefact);

                    if (!isPlanWorkDay) continue;

                    if (!factdayadded && isFactPaidVacation)
                    {
                        ret += 1;
                        factdayadded = true;
                    }

                }
            }
            return ret;
        }

        /// <summary>
        /// Counts vacation days and hours for a vacation piece into the row.
        /// </summary>
        public void CountVacationTime(VacationCalcRow vcr)
        {
            int days = 0;
            float hours = 0.0f;
            CountVacationTime(vcr.DateStart, vcr.DateEnd, out days, out hours);
            vcr.Days = days;
            vcr.Hours = hours;
        }

        /// <summary>
        /// Paid vacation days in the range: plan work days (DD, DDSD) and weekday holidays (SDDD), whatever their planned
        /// hours; hours = planned hours. These days are what vacation pay multiplies; holidays inside the vacation are paid as vacation days on purpose (the
        /// used-days balance comes from the event's DAYS, not from here).
        /// </summary>
        public void CountVacationTime(DateTime dt1, DateTime dt2, out int days, out float hours)
        {
            int i1 = dt1.Day;
            int i2 = dt2.Day;
            float vp;
            days = 0;
            hours = 0.0f;

            for (int i = i1; i <= i2; i++)
            {
                bool factdayadded = false;

                for (int j = 0; j < this.Count; j++)
                {
                    var dlset = this[j];

                    var daycodeplan = dlset.Plan.DxPlan[i - 1];
                    var daycodefact = dlset.Fact.DxFact[i - 1];

                    if (daycodeplan == EDayPlanId.None) continue;
                    if (daycodefact == EDayFactId.X || daycodefact == EDayFactId.None) continue;

                    var isPlanWorkDay = daycodeplan == EDayPlanId.DD || daycodeplan == EDayPlanId.DDSD;
                    var isPlanHolyDay = daycodeplan == EDayPlanId.SDDD;
                    var isFactPaidVacation = SomeDataDefs.IsDayPaidVacation(daycodefact);

                    if (!((isPlanWorkDay || isPlanHolyDay) && isFactPaidVacation)) continue;

                    vp = dlset.Plan.Vx[i - 1];

                    hours += vp;

                    if (!factdayadded)
                    {
                        days += 1;
                        factdayadded = true;
                    }

                }
            }

        }

        /// <summary>
        /// Meant to return the first real fact code of the day over the positions, but the loop starts at index 1 and
        /// skips the first position. Not called anywhere.
        /// </summary>
        public EDayFactId GetFactDayCodeForAllAmati(int day)
        {
            EDayFactId ret = EDayFactId.None;
            for (int i = 1; i < this.Count; i++)
            {
                ret = this[i].Fact.DxFact[day - 1];
                if (ret != EDayFactId.X && ret != EDayFactId.None) break;
            }
            return ret;
        }


    }
}
