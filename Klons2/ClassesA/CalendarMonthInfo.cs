using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsF.DataSets.KlonsADataSetTableAdapters;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// Day kind from the holiday calendar: work day, public holiday, or the work day before a holiday.
    /// </summary>
    public enum EHolyDay
    {
        None,
        WorkDay,
        Holiday,
        DayBeforeHoliday
    }

    /// <summary>
    /// Day kind for a plan: work day (before a holiday or not), day off, holiday on a work day or on a day off.
    /// </summary>
    public enum EDayTag
    {
        None,
        WorkDay,
        WorkDayBeforeHoliday,
        FreeDay,
        HolidayInWorkDay,
        HolidayInFreeDay
    }

    /// <summary>
    /// One calendar month for work-time purposes: working days and norm hours (5- or 6-day week), public holidays
    /// and transferred working days from A_HOLIDAYS, shortened pre-holiday days.
    /// </summary>
    public class CalendarMonthInfo
    {
        /// <summary>
        /// The month shown.
        /// </summary>
        public int Year { get; private set; } = 0;
        public int Month { get; private set; } = 0;
        /// <summary>
        /// Day of week per day (1 = Monday … 7 = Sunday), −1 after the month's end.
        /// </summary>
        public int[] WeekDays { get; private set; } = new int[31];
        /// <summary>
        /// Holiday kind per day, from A_HOLIDAYS.
        /// </summary>
        public EHolyDay[] HolyDays { get; private set; } = new EHolyDay[31];
        public int DaysInMonth { get; private set; } = 0;

        /// <summary>
        /// Marker values (day off, holiday, holiday on a day off, none); not used in this class.
        /// </summary>
        public const float IdBrivdiena = 101;
        public const float IdSvetkuDiena = 102;
        public const float IdSvetkuDienaBrivdiena = 103;
        public const float IdNone = 104;

        /// <summary>
        /// Calendar for the month.
        /// </summary>
        public CalendarMonthInfo(int year, int month)
        {
            SetMonth(year, month);
        }

        /// <summary>
        /// Fills weekdays and holidays for the month.
        /// </summary>
        public void SetMonth(int year, int month)
        {
            Year = year;
            Month = month;
            GetDays();
            GetHDays();
        }

        /// <summary>
        /// Day of week for each day of the month.
        /// </summary>
        private void GetDays()
        {
            DateTime dt = new DateTime(Year, Month, 1);
            int i, wd1 = dt.DayOfWeekA(), wd2 = wd1;
            DaysInMonth = dt.AddMonths(1).AddDays(-1).Day;
            for (i = 0; i < 31; i++)
            {
                if (i >= DaysInMonth)
                {
                    WeekDays[i] = -1;
                }
                else
                {
                    WeekDays[i] = wd2;
                }
                wd2++;
                if (wd2 == 8) wd2 = 1;
            }
        }

        /// <summary>
        /// Marks public holidays from A_HOLIDAYS and the work day before each (also the month's last day if the 1st of
        /// the next month is a holiday). Throws if the holiday table is empty. Holidays are read from the loaded dataset,
        /// not from the database.
        /// </summary>
        public void GetHDays()
        {
            DateTime dt1 = new DateTime(Year, Month, 1);
            DateTime dt2 = dt1.AddMonths(1).AddDays(-1);
            DateTime dt3 = dt2.AddDays(1);

            //var ad = KlonsData.St.KlonsATableAdapterManager.HOLIDAYSTableAdapter as HOLIDAYSTableAdapter;
            //var table_hloidays = ad.GetDataBy_SP_HOLIDAYS_01(dt1, dt2);

            var table_holidays = KlonsData.St.DataSetKlonsA.HOLIDAYS;
            if (table_holidays.Rows.Count == 0)
                throw new Exception("Nav svētku dienu datu.");

            var drs_hol = table_holidays
                .WhereX(d =>
                    d.DT >= dt1 &&
                    d.DT <= dt3)
                .OrderBy(d => d.DT)
                .ToArray();

            int i;
            int last = dt2.AddDays(-1).Day;

            for (i = 0; i < DaysInMonth; i++)
                HolyDays[i] = EHolyDay.WorkDay;

            for (i = DaysInMonth; i < 31; i++)
                HolyDays[i] = EHolyDay.None;

            foreach (var dr in drs_hol)
            {
                int day = dr.DT.Day;
                if (dr.DT == dt3)
                {
                    if (HolyDays[DaysInMonth - 1] == EHolyDay.WorkDay)
                        HolyDays[DaysInMonth - 1] = EHolyDay.DayBeforeHoliday;
                }
                else 
                {
                    HolyDays[day - 1] = EHolyDay.Holiday;
                    if (day > 1 && HolyDays[day - 2] == EHolyDay.WorkDay)
                        HolyDays[day - 2] = EHolyDay.DayBeforeHoliday;
                }
            }
        }


        /// <summary>
        /// Planned hours per day for a work-time plan: Sunday (and Saturday in a 5-day week) 0, Saturday in a 6-day week
        /// 5 hours if the daily norm is 7, other days the daily norm. Public holidays keep their hours on purpose: planned
        /// hours are what days without work (holidays, vacation, sick leave) are paid for at average earnings.
        /// Pre-holiday days are deliberately not shortened: they are entered as a full day in the plan and in the fact
        /// (e.g. 8 hours although 7 are worked), so that the hour not worked is still paid. MakeHoursV2 below (holidays 0, pre-holiday day −1 hour) is the older variant and is not meant to be
        /// active (ISSUES.md #A-36).
        /// </summary>
        public float[] MakeHours(KlonsADataSet.TIMEPLAN_LISTRow dr, bool fornight)
        {
            if (dr == null) return null;

            float[] hr = new float[31];
            int i, d1;

            for (i = 0; i < 31; i++)
                hr[i] = 0.0f;

            float dhr = fornight ? dr.HOURS_NIGHT : dr.HOURS;

            for (i = 0; i < 31; i++)
            {
                d1 = WeekDays[i];
                if (d1 == -1)
                {
                    hr[i] = 0.0f;
                    continue;
                }

                if (d1 == 7 || (dr.KIND1 == SomeDataDefs.Id5DienuNedela && d1 == 6))
                {
                    hr[i] = 0.0f;
                }
                else if (d1 == 6 && dr.KIND1 == SomeDataDefs.Id6DienuNedela)
                {
                    if (fornight) hr[i] = dhr;
                    else if (dhr == 7.0f) hr[i] = 5.0f;
                    else hr[i] = dhr;
                }
                else
                {
                    hr[i] = dhr;
                }

            }
            return hr;
        }

        /*
        public float[] MakeHoursV2(KlonsADataSet.TIMEPLAN_LISTRow dr, bool fornight)
        {
            if (dr == null) return null;

            float[] hr = new float[31];
            int i, d1;

            for (i = 0; i < 31; i++)
                hr[i] = 0.0f;

            float dhr = fornight ? dr.HOURS_NIGHT : dr.HOURS;

            for (i = 0; i < 31; i++)
            {
                d1 = WeekDays[i];
                if (d1 == -1)
                {
                    hr[i] = 0.0f;
                    continue;
                }

                if (HolyDays[i] == EHolyDay.Holiday)
                {
                    hr[i] = 0.0f;
                }
                else if (d1 == 7 || (dr.KIND1 == SomeDataDefs.Id5DienuNedela && d1 == 6))
                {
                    hr[i] = 0.0f;
                }
                else if (d1 == 6 && dr.KIND1 == SomeDataDefs.Id6DienuNedela)
                {
                    if (fornight) hr[i] = dhr;
                    else if (dhr == 7.0f) hr[i] = 4.0f;
                    else hr[i] = dhr;
                }
                else
                {
                    hr[i] = dhr;
                }

                if (!fornight && HolyDays[i] == EHolyDay.DayBeforeHoliday && hr[i] == dhr)
                {
                    hr[i] = dhr - 1;
                }
            }
            return hr;
        }
        */

        /// <summary>
        /// Day kinds for a plan from the weekday rule and the holiday calendar (become the plan's day codes).
        /// </summary>
        public EDayTag[] MakeDayTags(KlonsADataSet.TIMEPLAN_LISTRow dr)
        {
            if (dr == null) return null;

            EDayTag[] hr = new EDayTag[31];
            int i, d1;

            for (i = 0; i < DaysInMonth; i++)
            {
                d1 = WeekDays[i];
                if (d1 == -1) break;


                if (d1 == 7 || (dr.KIND1 == SomeDataDefs.Id5DienuNedela && d1 == 6))
                {
                    if (HolyDays[i] == EHolyDay.Holiday)
                    {
                        hr[i] = EDayTag.HolidayInFreeDay;
                    }
                    else
                    {
                        hr[i] = EDayTag.FreeDay;
                    }
                }
                else
                {
                    if (HolyDays[i] == EHolyDay.Holiday)
                    {
                        hr[i] = EDayTag.HolidayInWorkDay;
                    }
                    else if(HolyDays[i] == EHolyDay.DayBeforeHoliday)
                    {
                        hr[i] = EDayTag.WorkDayBeforeHoliday;
                    }
                    else
                    {
                        hr[i] = EDayTag.WorkDay;
                    }
                }
            }

            for (i = DaysInMonth; i < 31; i++)
            {
                hr[i] = EDayTag.None;
            }

            return hr;
        }


        /// <summary>
        /// Counts work days and holidays from day1 to day2. The loop stops before day2 (i &lt; day2 after both are made
        /// 0-based), so the last day is never counted. Not called anywhere.
        /// </summary>
        public void CountDays(bool sixdayweek, out int wdays, out int hdays, int day1 = 1, int day2 = 31)
        {
            int i, d1;
            wdays = 0;
            hdays = 0;
            day1--;
            day2--;
            for (i = day1; i < day2; i++)
            {
                d1 = WeekDays[i];
                if (d1 == -1) return;

                if (HolyDays[i] == EHolyDay.Holiday)
                {
                    hdays++;
                    continue;
                }
                if (d1 == 7 || (!sixdayweek && d1 == 6))
                {
                }
                else
                {
                    wdays++;
                }
            }
        }
    }
}
