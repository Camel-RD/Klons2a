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
    /// Date-interval algebra for employment periods (hire–dismissal), vacations, sick leave and rate validity:
    /// building period lists from events, intersecting and subtracting them, and finding the period for a date.
    /// </summary>
        /// <remarks>
        /// A PeriodInfo is used two ways: as one period (DateFirst..DateLast, both inclusive, with the data row it came
        /// from in Item1/Item2), and as a list of periods (LinkedPeriods) with an outer range. Most methods return a
        /// new list; the source is not changed. Lists are expected to be sorted and not overlapping.
        /// </remarks>
    public class PeriodInfo
    {
        /// <summary>
        /// The data row of the period: a data version (PERSONS_R, POSITIONS_R, ...), an event, or for an employment
        /// period the hire event.
        /// </summary>
        public object Item1 = null;
        /// <summary>
        /// For an employment period: the dismissal event (null while still employed).
        /// </summary>
        public object Item2 = null;
        /// <summary>
        /// First day (inclusive).
        /// </summary>
        public DateTime DateFirst = DateTime.MinValue;
        /// <summary>
        /// Last day (inclusive); MaxValue = open-ended.
        /// </summary>
        public DateTime DateLast = DateTime.MaxValue;
        /// <summary>
        /// Kind of period (employed, ...), where used.
        /// </summary>
        public EPeriodId PeriodId = EPeriodId.None;
        /// <summary>
        /// The event type the period came from (vacation kind, sick-leave sheet A/B, ...).
        /// </summary>
        public EEventId EEventId = EEventId.None;

        /// <summary>
        /// The periods of the list.
        /// </summary>
        public List<PeriodInfo> LinkedPeriods = new List<PeriodInfo>();

        /// <summary>
        /// Empty, open-ended period or list.
        /// </summary>
        public PeriodInfo()
        {
        }

        /// <summary>
        /// Copies the period's dates, items and kinds, but not its LinkedPeriods.
        /// </summary>
        public PeriodInfo(PeriodInfo pi)
        {
            Item1 = pi.Item1;
            Item2 = pi.Item2;
            DateFirst = pi.DateFirst;
            DateLast = pi.DateLast;
            PeriodId = pi.PeriodId;
            EEventId = pi.EEventId;
        }

        /// <summary>
        /// Item1 of the period containing the date, or null.
        /// </summary>
        public object GetItemByDate(DateTime date)
        {
            foreach (var pi in LinkedPeriods)
            {
                if (pi.DateFirst <= date && pi.DateLast >= date)
                    return pi.Item1;
            }
            return null;
        }

        /// <summary>
        /// The periods for which the predicate is true (copies).
        /// </summary>
        public PeriodInfo Filter(Func<PeriodInfo, bool> func_filter)
        {
            var retpi = new PeriodInfo();
            retpi.DateFirst = DateFirst;
            retpi.DateLast = DateLast;

            foreach (var pi in LinkedPeriods)
            {
                if (!func_filter(pi)) continue;
                var npi = new PeriodInfo(pi);
                retpi.LinkedPeriods.Add(npi);
            }

            return retpi;
        }

        /// <summary>
        /// The periods overlapping [dt1, dt2], clipped to it; the result's outer range becomes [dt1, dt2].
        /// </summary>
        public PeriodInfo FilterListWithDates(DateTime dt1, DateTime dt2)
        {
            var retpi = new PeriodInfo(this);
            retpi.DateFirst = dt1;
            retpi.DateLast = dt2;

            foreach (var pi in LinkedPeriods)
            {
                if (pi.DateFirst > dt2 || pi.DateLast < dt1) continue;
                var npi = new PeriodInfo(pi);
                if (npi.DateFirst < dt1) npi.DateFirst = dt1;
                if (npi.DateLast > dt2) npi.DateLast = dt2;
                retpi.LinkedPeriods.Add(npi);
            }

            return retpi;
        }

        /// <summary>
        /// This single period cut into the parts that overlap each period of pif.
        /// </summary>
        public PeriodInfo FilterThisWithList(PeriodInfo pif)
        {
            var retpi = new PeriodInfo(this);

            foreach (var pf in pif.LinkedPeriods)
            {
                if (DateFirst > pf.DateLast || DateLast < pf.DateFirst) continue;
                var npi = new PeriodInfo(this);
                if (npi.DateFirst < pf.DateFirst) npi.DateFirst = pf.DateFirst;
                if (npi.DateLast > pf.DateLast) npi.DateLast = pf.DateLast;
                retpi.LinkedPeriods.Add(npi);
            }

            return retpi;
        }

        /// <summary>
        /// Intersection: each period clipped to each overlapping period of pif (keeps this list's items).
        /// </summary>
        public PeriodInfo FilterWithList(PeriodInfo pif)
        {
            return FilterWithList(pif.LinkedPeriods);
        }

        /// <summary>
        /// Intersection with a sequence of periods; null pif returns an empty list with this outer range.
        /// </summary>
        public PeriodInfo FilterWithList(IEnumerable<PeriodInfo> pif)
        {
            var retpi = new PeriodInfo(this);
            if (pif == null) return retpi;
            foreach (var pi in LinkedPeriods)
            {
                foreach (var pf in pif)
                {
                    if (pi.DateFirst > pf.DateLast || pi.DateLast < pf.DateFirst) continue;
                    var npi = new PeriodInfo(pi);
                    if (npi.DateFirst < pf.DateFirst) npi.DateFirst = pf.DateFirst;
                    if (npi.DateLast > pf.DateLast) npi.DateLast = pf.DateLast;
                    retpi.LinkedPeriods.Add(npi);
                }
            }

            return retpi;
        }

        /// <summary>
        /// Intersection with plain date ranges.
        /// </summary>
        public PeriodInfo FilterWithDateList(IEnumerable<DatesFromTo> el)
        {
            var retpi = new PeriodInfo(this);
            if (el == null) return retpi;
            foreach (var pi in LinkedPeriods)
            {
                foreach (var d in el)
                {
                    if (pi.DateFirst > d.DateTo || pi.DateLast < d.DateFrom) continue;
                    var npi = new PeriodInfo(pi);
                    if (npi.DateFirst < d.DateFrom) npi.DateFirst = d.DateFrom;
                    if (npi.DateLast > d.DateTo) npi.DateLast = d.DateTo;
                    retpi.LinkedPeriods.Add(npi);
                }
            }

            return retpi;
        }

        private static object _skipValue = new object();
        /// <summary>
        /// Marker returned by the comparison function of FilterValueListWithDates for "same value, merge".
        /// </summary>
        public static object SkipValue => _skipValue;

        /// <summary>
        /// Merges neighbouring periods whose value (as judged by f) doesn't change: f(first of the run, next) returns
        /// SkipValue to extend the run, anything else to start a new period. Not called anywhere.
        /// </summary>
        //for sequancing some value form Item1
        //func f must return value A if PI1.A != PI2.A, or SkipValue if PI1.A == PI2.A
        public PeriodInfo FilterValueListWithDates(Func<PeriodInfo, PeriodInfo, object> f)
        {
            var retpi = new PeriodInfo(this);
            retpi.DateFirst = DateFirst;
            retpi.DateLast = DateLast;
            if (LinkedPeriods.Count == 0) return retpi;

            var pi1 = LinkedPeriods[0];
            var npi = new PeriodInfo(pi1);
            retpi.LinkedPeriods.Add(npi);

            if (LinkedPeriods.Count == 1) return retpi;

            for(int i = 1; i < LinkedPeriods.Count; i++)
            {
                var pi2 = LinkedPeriods[i];
                var val = f(pi1, pi2);
                if(object.ReferenceEquals(val, SkipValue))
                {
                    npi.DateLast = pi2.DateLast;
                    continue;
                }
                pi1 = pi2;
                npi = new PeriodInfo(pi1);
                retpi.LinkedPeriods.Add(npi);
            }

            return retpi;
        }

        /// <summary>
        /// The days of this list not covered by pif (e.g. employment minus sick-leave days), as periods with this list's
        /// items. Uses DateList, which assumes sorted, non-overlapping lists.
        /// </summary>
        public PeriodInfo SubtractList(IEnumerable<PeriodInfo> pif)
        {
            var dl = new DateList(LinkedPeriods);
            var dlf = new DateList(pif);
            dlf = dl.SubtractList_ForGoodLists(dlf);
            return FilterWithDateList(dlf.List);
        }

        /// <summary>
        /// Number of days of the list inside [dt1, dt2].
        /// </summary>
        public int CountDates(DateTime dt1, DateTime dt2)
        {
            DateTime d1, d2;
            int ret = 0;
            foreach (var pi in LinkedPeriods)
            {
                if (pi.DateFirst > dt2 || pi.DateLast < dt1) continue;
                var npi = new PeriodInfo(pi);
                d1 = npi.DateFirst;
                d2 = npi.DateLast;
                if (d1 < dt1) d1 = dt1;
                if (d2 > dt2) d2 = dt2;
                ret += (d2 - d1).Days + 1;
            }

            return ret;
        }

        /// <summary>
        /// Meant to cut two lists on each other's boundaries into aligned pairs. Not called anywhere, and it cannot
        /// work as written: pi1 is a copy without LinkedPeriods, so pi1.LinkedPeriods[0] throws at once; kpi2 is taken from
        /// pi1 instead of pic; and k1/k2 start at −1, so the next period read is the first again.
        /// </summary>
        public void CrossWith(PeriodInfo pic, out PeriodInfo pi1, out PeriodInfo pi2)
        {
            if (LinkedPeriods.Count == 0 || pic.LinkedPeriods.Count == 0 ||
                LinkedPeriods[0].DateFirst != pic.LinkedPeriods[0].DateFirst ||
                LinkedPeriods[LinkedPeriods.Count-1].DateLast != pic.LinkedPeriods[pic.LinkedPeriods.Count-1].DateLast)
                throw new ArgumentException("Bad lists.");

            pi1 = new PeriodInfo(this);
            pi2 = new PeriodInfo(pic);
            int k1 = -1, k2 = -1;
            PeriodInfo kpi1 = null;
            PeriodInfo kpi2 = null;

            kpi1 = pi1.LinkedPeriods[0];
            kpi2 = pi1.LinkedPeriods[0];
            var kdt11 = kpi1.DateFirst;
            var kdt21 = kpi2.DateFirst;

            DateTime kdt12, kdt22;
            PeriodInfo npi1, npi2;

            bool eo1 = false, eo2 = false;

            if(kdt11 < kdt21)
            {
                while (true)
                {
                    kdt12 = kpi1.DateLast;
                    if (kdt12 < kdt21)
                    {
                        npi1 = new PeriodInfo(kpi1);
                        pi1.LinkedPeriods.Add(npi1);
                        pi2.LinkedPeriods.Add(null);
                        k1++;
                        eo1 = k1 == LinkedPeriods.Count;
                        if (eo1) break;
                        kpi1 = LinkedPeriods[k1];
                    }
                    else
                    {
                        npi1 = new PeriodInfo(kpi1);
                        npi1.DateLast = kdt21.AddDays(-1);
                        pi1.LinkedPeriods.Add(npi1);
                        pi2.LinkedPeriods.Add(null);
                        kdt12 = kdt21;
                        break;
                    }
                }
            }
            else if (kdt21 < kdt11)
            {
                while (true)
                {
                    kdt22 = kpi2.DateLast;
                    if (kdt22 < kdt11)
                    {
                        npi2 = new PeriodInfo(kpi2);
                        pi1.LinkedPeriods.Add(null);
                        pi2.LinkedPeriods.Add(npi2);
                        k2++;
                        eo2 = k2 == pic.LinkedPeriods.Count;
                        if (eo2) break;
                        kpi2 = pic.LinkedPeriods[k2];
                    }
                    else
                    {
                        npi2 = new PeriodInfo(kpi2);
                        npi2.DateLast = kdt11.AddDays(-1);
                        pi1.LinkedPeriods.Add(null);
                        pi2.LinkedPeriods.Add(npi2);
                        kdt22 = kdt11;
                        break;
                    }
                }
            }

            while (true)
            {
                kdt12 = kpi1.DateLast;
                kdt22 = kpi2.DateLast;

                if (kdt12 < kdt22)
                {
                    npi1 = new PeriodInfo(kpi1)
                    {
                        DateFirst = kdt11,
                        DateLast = kdt12
                    };
                    npi2 = new PeriodInfo(kpi2)
                    {
                        DateFirst = kdt21,
                        DateLast = kdt12
                    };
                    pi1.LinkedPeriods.Add(npi1);
                    pi2.LinkedPeriods.Add(npi2);
                    kdt21 = kdt12.AddDays(1);
                    k1++;
                    eo1 = k1 == LinkedPeriods.Count;
                    if (eo1) break;
                    kpi1 = LinkedPeriods[k1];
                    kdt11 = kpi1.DateFirst;
                    continue;
                }

                if (kdt12 > kdt22)
                {
                    npi1 = new PeriodInfo(kpi1)
                    {
                        DateFirst = kdt11,
                        DateLast = kdt22
                    };
                    npi2 = new PeriodInfo(kpi2)
                    {
                        DateFirst = kdt21,
                        DateLast = kdt22
                    };
                    pi1.LinkedPeriods.Add(npi1);
                    pi2.LinkedPeriods.Add(npi2);
                    kdt11 = kdt22.AddDays(1);
                    k2++;
                    eo2 = k2 == pic.LinkedPeriods.Count;
                    if (eo2) break;
                    kpi2 = pic.LinkedPeriods[k2];
                    kdt21 = kpi2.DateFirst;
                    continue;
                }

                if (kdt12 == kdt22)
                {
                    npi1 = new PeriodInfo(kpi1)
                    {
                        DateFirst = kdt11,
                        DateLast = kdt12
                    };
                    npi2 = new PeriodInfo(kpi2)
                    {
                        DateFirst = kdt21,
                        DateLast = kdt22
                    };
                    pi1.LinkedPeriods.Add(npi1);
                    pi2.LinkedPeriods.Add(npi2);
                    kdt11 = kdt22.AddDays(1);
                    kdt21 = kdt11;
                    k1++;
                    k2++;
                    eo1 = k1 == LinkedPeriods.Count;
                    eo2 = k2 == pic.LinkedPeriods.Count;
                    if (eo1 || eo2) break;
                    kpi1 = LinkedPeriods[k1];
                    kpi2 = pic.LinkedPeriods[k2];
                    kdt11 = kpi1.DateFirst;
                    kdt21 = kpi2.DateFirst;
                    continue;
                }

            }

            if (eo1 && eo2) return;

            if (eo1)
            {
                while (true)
                {
                    npi2 = new PeriodInfo(kpi2)
                    {
                        DateFirst = kdt21
                    };
                    pi1.LinkedPeriods.Add(null);
                    pi2.LinkedPeriods.Add(npi2);
                    k2++;
                    eo2 = k2 == pic.LinkedPeriods.Count;
                    if (eo2) return;

                    kpi2 = pic.LinkedPeriods[k2];
                    kdt21 = kpi2.DateFirst;
                }
            }

            if (eo2)
            {
                while (true)
                {
                    npi1 = new PeriodInfo(kpi1)
                    {
                        DateFirst = kdt11
                    };
                    pi1.LinkedPeriods.Add(npi1);
                    pi2.LinkedPeriods.Add(null);
                    k1++;
                    eo1 = k1 == LinkedPeriods.Count;
                    if (eo1) return;
                    kpi1 = LinkedPeriods[k1];
                    kdt11 = kpi1.DateFirst;
                }
            }
        }


        /// <summary>
        /// Writes mark into days[] (index 0 = dt1) for every day of the list inside [dt1, dt2].
        /// </summary>
        public void MarkDates<T>(T[] days, DateTime dt1, DateTime dt2, T mark)
        {
            if (dt1 > dt2)
                throw new ArgumentException("Bad dates.");
            var days_count = dt2.Subtract(dt1).Days + 1;
            if (days == null || days.Length < days_count)
                throw new ArgumentException("Bad target.");
            if (LinkedPeriods.Count == 0) return;
            DateTime dtx1, dtx2;
            foreach (var pxi in LinkedPeriods)
            {
                dtx1 = pxi.DateFirst;
                dtx2 = pxi.DateLast;
                if (dtx1 > dt2 || dtx2 < dt1) continue;
                if (dtx1 < dt1) dtx1 = dt1;
                if (dtx2 > dt2) dtx2 = dt2;
                int k1 = dtx1.Subtract(dt1).Days;
                int k2 = dtx2.Subtract(dt1).Days;
                for (int i = k1; i <= k2; i++)
                {
                    days[i] = mark;
                }
            }
        }

        /// <summary>
        /// Like MarkDates, with the mark taken from each period (e.g. its event type).
        /// </summary>
        public void MarkDatesA<T>(T[] days, DateTime dt1, DateTime dt2, Func<PeriodInfo, T> getmarkfunc)
        {
            if (dt1 > dt2)
                throw new ArgumentException("Bad dates.");
            var days_count = dt2.Subtract(dt1).Days + 1;
            if (days == null || days.Length < days_count)
                throw new ArgumentException("Bad target.");
            if (LinkedPeriods.Count == 0) return;
            DateTime dtx1, dtx2;
            foreach (var pxi in LinkedPeriods)
            {
                dtx1 = pxi.DateFirst;
                dtx2 = pxi.DateLast;
                if (dtx1 > dt2 || dtx2 < dt1) continue;
                if (dtx1 < dt1) dtx1 = dt1;
                if (dtx2 > dt2) dtx2 = dt2;
                int k1 = dtx1.Subtract(dt1).Days;
                int k2 = dtx2.Subtract(dt1).Days;
                for (int i = k1; i <= k2; i++)
                {
                    days[i] = getmarkfunc(pxi);
                }
            }
        }

        /// <summary>
        /// The single period contains the date.
        /// </summary>
        public bool ContainsDate(DateTime dt)
        {
            return DateFirst <= dt && DateLast >= dt;
        }

        /// <summary>
        /// The single period overlaps pi (despite the name, overlap is enough).
        /// </summary>
        public bool ContainsThis(PeriodInfo pi)
        {
            return !(DateFirst > pi.DateLast || DateLast < pi.DateFirst);
        }

        /// <summary>
        /// This single period overlaps every period of pi. Not called anywhere.
        /// </summary>
        public bool ContainsList(PeriodInfo pi)
        {
            if (pi.LinkedPeriods.Count == 0) return true;
            foreach (var p in pi.LinkedPeriods)
                if (!ContainsThis(p)) return false;
            return true;
        }
        /// <summary>
        /// Some period of the list overlaps pi.
        /// </summary>
        public bool ListContainsThis(PeriodInfo pi)
        {
            if (LinkedPeriods.Count == 0) return false;
            foreach (var p in LinkedPeriods)
                if (p.ContainsThis(pi)) return true;
            return false;
        }

        /// <summary>
        /// Every period of pi overlaps some period of the list (overlapping is enough; used for position events, see
        /// ListContainsListFully for vacation and sick leave).
        /// </summary>
        public bool ListContainsList(PeriodInfo pi)
        {
            if (pi.LinkedPeriods.Count == 0) return true;
            if (LinkedPeriods.Count == 0) return false;
            foreach (var p in pi.LinkedPeriods)
                if (!ListContainsThis(p)) return false;
            return true;
        }

        /// <summary>
        /// Every period of pi lies wholly inside one period of the list (vacation and sick leave within employment).
        /// </summary>
        public bool ListContainsListFully(PeriodInfo pi)
        {
            if (pi.LinkedPeriods.Count == 0) return true;
            if (LinkedPeriods.Count == 0) return false;
            foreach (var e in pi.LinkedPeriods)
            {
                if (!LinkedPeriods.Any(p => p.DateFirst <= e.DateFirst && e.DateLast <= p.DateLast))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Result of reading a list from data rows.
        /// </summary>
        public enum ERetReadStartEndList
        {
            OK, BadStart, BadEnd, BadDates, EmptyList
        }

        /// <summary>
        /// The last item dated on or before the date (the version in force), or default. Items must be sorted by date;
        /// throws otherwise.
        /// </summary>
        public static TItem FindNearestBefore<TItem>(TItem[] items,
            DateTime date, Func<TItem, DateTime> getItemDate)
        {
            if (items.Length == 0) return default(TItem);
            TItem it1;
            DateTime dt1, dt2;
            dt1 = DateTime.MaxValue;
            for (int i = items.Length - 1; i >= 0; i--)
            {
                it1 = items[i];
                dt2 = getItemDate(it1);
                if (dt2 > dt1)
                {
                    throw new ArgumentException("List not sorted");
                    //return default(TItem);
                }
                dt1 = dt2;
                if (dt2 <= date)
                {
                    return it1;
                }
            }
            return default(TItem);
        }

        /// <summary>
        /// Builds the versions in force within [DateFirst, DateLast] from rows with a "valid from" date (sorted, distinct):
        /// the version in force on DateFirst (if any) from DateFirst, then each later version from its date; each period
        /// ends the day before the next one, the last at DateLast. If no version exists before DateFirst, the list starts
        /// at the first version's date (the days before are not covered). BadDates if dates repeat or are unsorted, or
        /// nothing is in force.
        /// </summary>
        // filtered with DateFirst, DateLast
        public ERetReadStartEndList ReadDateListFilter<TItem>(TItem[] items,
            Func<TItem, DateTime> getItemDate)
        {
            LinkedPeriods.Clear();

            if (items.Length == 0) return ERetReadStartEndList.EmptyList;
            DateTime dt1, dt2;
            dt1 = DateTime.MinValue;
            TItem itd = default(TItem);
            TItem it0 = itd;
            PeriodInfo new_per;

            for (int i = 0; i < items.Length; i++)
            {
                TItem it1 = items[i];

                dt2 = getItemDate(it1);
                if (dt1 >= dt2)
                {
                    return ERetReadStartEndList.BadDates;
                }

                if (dt2 <= this.DateFirst)
                {
                    it0 = it1;
                    dt1 = dt2;
                    continue;
                }

                if (dt2 > this.DateFirst && dt1 <= this.DateFirst &&
                    !object.ReferenceEquals(it0, itd))
                {
                    new_per = new PeriodInfo()
                    {
                        Item1 = it0,
                        DateFirst = this.DateFirst
                    };
                    LinkedPeriods.Add(new_per);
                }

                if (dt2 > this.DateLast)
                {
                    break;
                }

                new_per = new PeriodInfo()
                {
                    Item1 = it1,
                    DateFirst = dt2
                };
                LinkedPeriods.Add(new_per);

                dt1 = dt2;
            }


            if (LinkedPeriods.Count == 0)
            {
                if (!object.ReferenceEquals(it0, itd))
                {
                    new_per = new PeriodInfo()
                    {
                        Item1 = it0,
                        DateFirst = this.DateFirst,
                        DateLast = this.DateLast
                    };
                    LinkedPeriods.Add(new_per);
                }
                else
                    return ERetReadStartEndList.BadDates;
            }

            for (int i = 0; i < LinkedPeriods.Count - 1; i++)
            {
                LinkedPeriods[i].DateLast = LinkedPeriods[i + 1].DateFirst.AddDays(-1);
            }

            LinkedPeriods[LinkedPeriods.Count - 1].DateLast = this.DateLast;

            return ERetReadStartEndList.OK;
        }


        /// <summary>
        /// All versions from rows with a "valid from" date, without filtering: each until the day before the next, the
        /// last open-ended.
        /// </summary>
        public ERetReadStartEndList ReadDateListAll<TItem>(TItem[] items,
            Func<TItem, DateTime> getItemDate)
        {
            LinkedPeriods.Clear();

            if (items.Length == 0) return ERetReadStartEndList.EmptyList;
            DateTime dt1, dt2;
            PeriodInfo new_per;

            dt1 = DateTime.MinValue;

            for (int i = 0; i < items.Length; i++)
            {
                TItem it1 = items[i];

                dt2 = getItemDate(it1);
                if (dt1 >= dt2)
                {
                    return ERetReadStartEndList.BadDates;
                }

                new_per = new PeriodInfo()
                {
                    Item1 = it1,
                    DateFirst = dt2
                };
                LinkedPeriods.Add(new_per);

                dt1 = dt2;
            }

            if (LinkedPeriods.Count == 0)
            {
                return ERetReadStartEndList.BadDates;
            }

            for (int i = 0; i < LinkedPeriods.Count - 1; i++)
            {
                LinkedPeriods[i].DateLast = LinkedPeriods[i + 1].DateFirst.AddDays(-1);
            }

            return ERetReadStartEndList.OK;
        }


        /// <summary>
        /// Builds employment periods from alternating start/end rows (hire, dismissal), sorted by date: each period
        /// is [start, end] with Item1 = start row, Item2 = end row; a final start without end is open-ended. BadStart/
        /// BadEnd if the order breaks, BadDates if dates go back. Doesn't clear LinkedPeriods first.
        /// </summary>
        //not filtered
        public ERetReadStartEndList ReadStartEndList<TItem>(TItem[] items,
            Func<TItem, bool> isStartItem, Func<TItem, DateTime> getItemDate)
        {
            if (items.Length == 0) return ERetReadStartEndList.OK;
            int k = 0;
            DateTime dt1, dt2;
            dt1 = DateTime.MinValue;
            while (k < items.Length)
            {
                TItem it1 = items[k];
                TItem it2 = default(TItem);
                PeriodInfo new_per;

                if (!isStartItem(it1))
                {
                    return ERetReadStartEndList.BadStart;
                }
                dt2 = getItemDate(it1);
                if (dt1 > dt2)
                {
                    return ERetReadStartEndList.BadDates;
                }
                dt1 = dt2;
                if (k == items.Length - 1)
                {
                    new_per = new PeriodInfo()
                    {
                        Item1 = it1,
                        DateFirst = dt1
                    };
                    LinkedPeriods.Add(new_per);
                    return ERetReadStartEndList.OK;
                }

                it2 = items[k + 1];
                if (isStartItem(it2))
                {
                    return ERetReadStartEndList.BadEnd;
                }
                dt2 = getItemDate(it2);
                if (dt1 > dt2)
                {
                    return ERetReadStartEndList.BadDates;
                }

                new_per = new PeriodInfo()
                {
                    Item1 = it1,
                    Item2 = it2,
                    DateFirst = dt1,
                    DateLast = dt2
                };
                dt1 = dt2;
                LinkedPeriods.Add(new_per);

                k += 2;
            }
            return ERetReadStartEndList.OK;
        }
        /// <summary>
        /// Result of ReadPeriodList.
        /// </summary>
        public enum ERetReadPeriodList
        {
            OK, BadDates, PeriodsOverlap
        }
        /// <summary>
        /// Periods from rows with from/to dates (sorted); BadDates if from &gt; to, PeriodsOverlap if a period starts on or
        /// before the previous end.
        /// </summary>
        public ERetReadPeriodList ReadPeriodList<TItem>(TItem[] items,
            Func<TItem, DateTime> getItemDate1, Func<TItem, DateTime> getItemDate2)
        {
            if (items.Length == 0) return ERetReadPeriodList.OK;
            DateTime dt1, dt2;
            PeriodInfo pi = null;
            foreach (var it in items)
            {
                dt1 = getItemDate1(it);
                dt2 = getItemDate2(it);

                if (dt1 > dt2)
                    return ERetReadPeriodList.BadDates;

                if (pi != null && dt1 <= pi.DateLast)
                    return ERetReadPeriodList.PeriodsOverlap;

                pi = new PeriodInfo()
                {
                    Item1 = it,
                    DateFirst = dt1,
                    DateLast = dt2
                };
                LinkedPeriods.Add(pi);
            }
            return ERetReadPeriodList.OK;
        }
    }

}
