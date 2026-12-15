using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsF.Classes;

namespace KlonsP.Classes
{
    /// <summary>
    /// One fixed asset during recalculation. The asset is event-sourced: its state at any date is rebuilt by
    /// replaying its stored events (Events, from P_ITEMS_EVENTS) together with calculation points (Events2, e.g. the
    /// list date, month or year ends) in FullCalc. The inherited EventInfo0 fields hold the running state of the
    /// replay. Used by the asset list (UpdateItemToDate: T* columns of P_ITEMS), the per-asset statements
    /// (MakeReport_MT / _YR / YrMerged: FormP_RepMT and the asset cards), and Report_Movement.
    /// </summary>
    public class ItemInfo : EventInfo0
    {
        protected KlonsPDataSet.ITEMSRow DR = null;  // the P_ITEMS row

        public List<EventInfo> Events = null;  // stored events in replay order (date, then event kind)
        public List<EventInfo> Events2 = null;  // calculation points ("apr"/"noliet"; Report_Movement adds "nenoteikts" split markers), sorted by date; FullCalc fills them

        public string ItemRegNr { get; set; } = null;
        public string ItemName { get; set; } = null;

        public DateTime DateStart = DateTime.MinValue;  // first day of the first event's month (month 0 of the replay)
        public DateTime DateEnd = DateTime.MaxValue;  // last day of the disposal month, or MaxValue

        public DateTime DateReg { get; set; } = DateTime.MinValue;  // date of the first event (into the register)
        public DateTime DateLiq { get; set; } = DateTime.MaxValue;  // disposal date, or MaxValue

        public decimal StartingValue { get; set; } = 0.0M;  // net value of acquisitions (sum of ValueC − DeprecC); not used
        public decimal EndingValue { get; set; } = 0.0M;  // net value at disposal; not used


        public bool InUse = false;  // depreciation runs (after pienuzsk, iegeks, eks, lieto; not after ieg, izv, nelieto, likvid)

        public int FirstYear = 0;  // year / month of the first event; not used
        public int FirstMonth = 0;

        public string ErrorMsg = null;  // CheckItem's message, written to ITEMS.TERROR

        /// <summary>
        /// Loads the asset and its events. Events are ordered by date, then by event kind ID (pienuzsk, iegeks, ieg ...,
        /// likvid), and renumbered 1.. (SNR).
        /// </summary>
        public void SetFromRow(KlonsPDataSet.ITEMSRow dr, bool forrep = false)
        {
            DR = dr;

            Events = new List<EventInfo>();
            var drs_ev = dr.GetITEMS_EVENTSRows()
                .OrderBy(d => d.DT)
                .ThenBy(d => d.EVENTSRow.ID < 0 ? int.MaxValue / 2 - d.EVENTSRow.ID : d.EVENTSRow.ID);  // unsaved catalogue rows (negative IDs) last

            IdIt = dr.ID;
            Id = IdIt;
            ItemRegNr = dr.REG_NR;
            ItemName = dr.NAME;

            int i = 1;
            foreach (var dr_ev in drs_ev)
            {
                EventInfo ev = null;
                if (forrep)  // inverted: the default (false) creates EventRepInfo, which the report methods need; nothing passes true
                    ev = new EventInfo();
                else
                    ev = new EventRepInfo();
                ev.SetFromRow(dr_ev);
                ev.SNR = i;
                Events.Add(ev);
                i++;
            }
        }

        /// <summary>Clears the fields; not called by the module.</summary>
        public override void Reset()
        {
            base.Reset();
            ItemRegNr = null;
            ItemName = null;
            DateStart = DateTime.MinValue;
            DateEnd = DateTime.MinValue;
            DateReg = DateTime.MinValue;
            DateLiq = DateTime.MinValue;
            ErrorMsg = null;
        }

        /// <summary>Zeroes the asset's dates, values and categories (asset in error); of these only the dates reach the T* columns, the rest comes from the point passed to UpdateRowT.</summary>
        public void ResetT()
        {
            DateStart = DateTime.MinValue;
            DateEnd = DateTime.MinValue;
            DateReg = DateTime.MinValue;
            DateLiq = DateTime.MinValue;
            Value0 = 0.0M;
            Deprec0 = 0.0M;
            Value1 = 0.0M;
            Deprec1 = 0.0M;
            ValueLeft0 = 0.0M;
            ValueLeft1 = 0.0M;
            Cat1 = 0;
            CatD = 0;
            CatT = 0;
            Department = 0;
            Place = 0;
        }

        /// <summary>Writes the short snapshot into every event row. Not used.</summary>
        public void UpdateRowEvents()
        {
            foreach (var ev in Events)
            {
                ev.UpdateRow();
            }
        }

        /// <summary>Writes every recalculated event back into its row (EventInfo.UpdateRowFull).</summary>
        public void UpdateRowEventsA()
        {
            foreach (var ev in Events)
            {
                ev.UpdateRowFull();
            }
        }

        /// <summary>Writes the categories, dates and state into the P_ITEMS row's own columns. Not used.</summary>
        public void UpdateRow0()
        {
            if (DR == null)
                throw new Exception("DR is null.");
            DR.BeginEdit();
            //DR.TVALUE0 = Value0;
            //DR.TDEPREC0 = Deprec0;
            DR.CAT1 = Cat1;
            DR.CATD = CatD;
            DR.CATT = CatT;
            DR.DEPARTMENT = Department;
            DR.PLACE = Place;

            if (DateReg == DateTime.MinValue)
                DR.SetDATE1Null();
            else
                DR.DATE1 = DateReg;

            if (DateLiq == DateTime.MaxValue)
                DR.SetDATE2Null();
            else
                DR.DATE2 = DateLiq;

            DR.XState = State;
            DR.EndEditX();
        }

        /// <summary>
        /// Writes the state at a calculation point into the P_ITEMS T* columns that the asset list shows and filters on:
        /// acquisition value, accumulated depreciation and net value (the point's *0 fields, which for an "apr" point are
        /// the state after the depreciation due at that date), categories, place, department, registration and disposal
        /// dates, state and error text.
        /// </summary>
        public void UpdateRowT(EventInfo ev)
        {
            if (DR == null)
                throw new Exception("DR is null.");
            DR.BeginEdit();
            DR.TVALUE0 = ev.Value0;  // at an "apr" point Value0 = Value1 (it changes nothing)
            DR.TDEPREC0 = ev.Deprec0;
            DR.TVALUE_LEFT = ev.ValueLeft0;
            DR.TCAT1 = ev.Cat1;
            DR.TCATD = ev.CatD;
            DR.TCATT = ev.CatT;
            DR.TDEPARTMENT = ev.Department;
            DR.TPLACE = ev.Place;

            if (DateReg == DateTime.MinValue || DateReg == DateTime.MaxValue)
                DR.SetTDATE1Null();
            else
                DR.TDATE1 = DateReg;

            if (DateLiq == DateTime.MaxValue || DateLiq == DateTime.MinValue)
                DR.SetTDATE2Null();
            else
                DR.TDATE2 = DateLiq;

            DR.XTState = ev.State;
            DR.TERROR = ErrorMsg;
            //DR.EndEditX(MyData.KlonsTableAdapterManager.ITEMSTableAdapter.Adapter);
            DR.EndEditX();
        }

        /// <summary>An event date must lie between the asset's first event and its disposal (if any).</summary>
        public bool IsGoodEventDate(DateTime dt)
        {
            if (Events.Count == 0) return true;
            var dateStart = Events[0].Dt;
            var dateEnd = DateTime.MaxValue;
            if (Events.Count > 1 && Events[Events.Count - 1].XEvent == EEvent.likvid)
                dateEnd = Events[Events.Count - 1].Dt;
            return dt >= dateStart && dt <= dateEnd;
        }

        /// <summary>
        /// Recalculates the asset as of <paramref name="dt"/> (the date of the asset list) through one "apr" point
        /// placed after that day's events. On success every event row gets its recalculated snapshot
        /// (UpdateRowEventsA) and the item row's T* columns the state at the date (UpdateRowT); a date before the first
        /// event's month gives state OldDate and zero values. If CheckItem fails, the event rows are left unchanged and
        /// the T* columns get zeros, state Error and the message. Returns "OK" or the message.
        /// </summary>
        public string UpdateItemToDate(DateTime dt)
        {
            Events2 = new List<EventInfo>();
            var ev = new EventInfo();
            Events2.Add(ev);
            ev.Dt = dt;
            ev.XEvent = EEvent.apr;
            ev.LastInDay = true;
            ErrorMsg = null;

            var rt = CheckItem();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                ev.State = EState.Error;
                UpdateRowT(ev);
                return rt;
            }

            rt = FullCalc();

            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                ev.State = EState.Error;
                UpdateRowT(ev);
                return rt;
            }

            UpdateRowEventsA();
            UpdateRowT(ev);

            return rt;
        }

        /// <summary>
        /// Monthly statement ("aprēķina izklāsts pa mēnešiem", FormP_RepMT): one "apr" point at the end of every month from
        /// the first event's month (or dt1) to dt2 (or the disposal month), each turned into that month's movement by
        /// MakeDataRelative. Events2 holds plain EventInfo objects here.
        /// </summary>
        public string MakeReport_MT(DateTime dt1, DateTime dt2)
        {
            if (dt1 > dt2)
                throw new ArgumentException();

            Events2 = new List<EventInfo>();

            ErrorMsg = null;
            var rt = CheckItem();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            var dateStart = Events[0].Dt.LastDayOfMonth();
            var dateEnd = DateTime.MaxValue;
            if (Events.Count > 1 && Events[Events.Count - 1].XEvent == EEvent.likvid)
                dateEnd = Events[Events.Count - 1].Dt.LastDayOfMonth();

            if (dt1 < dateStart) dt1 = dateStart;
            if (dt2 > dateEnd) dt2 = dateEnd;

            dt2 = dt2.LastDayOfMonth();  // up to and including dt2's month

            var dtx = dt1.FirstDayOfMonth();
            while (dtx <= dt2)
            {
                var ev = new EventInfo();
                Events2.Add(ev);
                ev.Dt = dtx.LastDayOfMonth();
                ev.XEvent = EEvent.apr;
                ev.LastInDay = true;
                dtx = dtx.AddMonths(1);
            }

            rt = FullCalc();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            MakeDataRelative();
            return rt;
        }

        /// <summary>Events2 as report rows (for the asset cards); entries that are not EventRepInfo come out as null.</summary>
        public List<EventRepInfo> GetEventRepList()
        {
            var list = new List<EventRepInfo>();
            foreach (var ev in Events2)
                list.Add(ev as EventRepInfo);
            return list;
        }

        /// <summary>
        /// Yearly statement (FormP_RepMT "pa gadiem", tax-depreciation card ReportP_NodNolPL_1): one "apr" point on 31
        /// December of every year from the first event's year to dt2's year (dt2's own year only when dt2 is in
        /// December), or to the disposal year; MakeDataRelative turns them into yearly movements.
        /// </summary>
        public string MakeReport_YR(DateTime dt1, DateTime dt2)
        {
            if (dt1 > dt2)
                throw new ArgumentException();

            Events2 = new List<EventInfo>();

            ErrorMsg = null;
            var rt = CheckItem();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            var dateStart = new DateTime(Events[0].Dt.Year, 12, 31);
            var dateEnd = DateTime.MaxValue;
            if (Events.Count > 1 && Events[Events.Count - 1].XEvent == EEvent.likvid)
                dateEnd = new DateTime(Events[Events.Count - 1].Dt.Year, 12, 31);

            if (dt1 < dateStart) dt1 = dateStart;
            if (dt2 > dateEnd) dt2 = dateEnd;

            dt2 = new DateTime(dt2.Year, 12, 31);  // up to 31 December of dt2's year, as the report headers say

            var dtx = dt1; 
            while (dtx <= dt2)
            {
                var ev = new EventRepInfo();
                Events2.Add(ev);
                ev.Dt = dtx;
                ev.XEvent = EEvent.apr;
                ev.LastInDay = true;
                dtx = dtx.AddYears(1);
            }

            rt = FullCalc();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            MakeDataRelative();
            return rt;
        }

        /// <summary>
        /// Yearly rows for the asset card: for every 31 December a "noliet" point (that year's depreciation) and an
        /// "apr" point ("kopā par gadu", the year total), both after that day's events. MakeDataRelative2 makes the
        /// "apr" points relative to the previous year; the "noliet" row is dropped when it equals the year's whole
        /// depreciation (no event in between). Used by MakeReportYrMerged.
        /// </summary>
        public string MakeReport_YR2(DateTime dt1, DateTime dt2)
        {
            if (dt1 > dt2)
                throw new ArgumentException();

            Events2 = new List<EventInfo>();

            ErrorMsg = null;
            var rt = CheckItem();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            var dateStart = new DateTime(Events[0].Dt.Year, 12, 31);
            var dateEnd = DateTime.MaxValue;
            if (Events.Count > 1 && Events[Events.Count - 1].XEvent == EEvent.likvid)
                dateEnd = new DateTime(Events[Events.Count - 1].Dt.Year, 12, 31);

            if (dt1 < dateStart) dt1 = dateStart;
            if (dt2 > dateEnd) dt2 = dateEnd;

            dt2 = new DateTime(dt2.Year, 12, 31);  // up to 31 December of dt2's year, as the report headers say

            int idx = Events.Max(d => d.Id) + 1;  // not used

            var dtx = dt1;
            while (dtx <= dt2)
            {
                var ev = new EventRepInfo();
                ev.Dt = dtx;
                ev.Descr = "nolietojums";
                ev.XEvent = EEvent.noliet;
                ev.LastInDay = true;
                Events2.Add(ev);

                ev = new EventRepInfo();
                ev.Dt = dtx;
                ev.Descr = $"kopā par {ev.Dt.Year}. gadu";
                ev.XEvent = EEvent.apr;
                ev.LastInDay = true;
                Events2.Add(ev);
                dtx = dtx.AddYears(1);
            }

            rt = FullCalc();
            if (rt != "OK")
            {
                ResetT();
                State = EState.Error;
                ErrorMsg = rt;
                return rt;
            }

            MakeDataRelative2();

            var new_list = new List<EventInfo>();

            for (int i = 0; i < Events2.Count; i += 2)
            {
                // pairs: [i] = "noliet" point, [i + 1] = "apr" point of the same 31 December
                var ev_nol = Events2[i];
                var ev_apr = Events2[i + 1];
                ev_apr.DeprecCalcThisMt = ev_apr.DeprecCalc;  // the year total row shows the whole year's depreciation
                if (ev_nol.DeprecCalcThisMt != ev_apr.DeprecCalc)
                    new_list.Add(ev_nol);
                new_list.Add(ev_apr);
            }

            Events2 = new_list;
            return rt;
        }

        /// <summary>
        /// Asset card (FormPRep_ItemMovement, ReportP_Kartina_*): the stored events merged with the yearly rows of
        /// MakeReport_YR2, by date; on the same date the events come first (by SNR), then "noliet", then "apr". Rows are
        /// renumbered and get category codes and a default description.
        /// </summary>
        public string MakeReportYrMerged(DateTime dt1, DateTime dt2)
        {
            var er = MakeReport_YR2(dt1, dt2);
            if (er != "OK") return er;
            var dtend = new DateTime(dt2.Year, 12, 31);
            Events2.AddRange(Events.Where(d => d.Dt <= dtend));  // no events after the period shown
            var ord = Events2.OrderBy(d => d.Dt)
                .ThenBy(d =>
                    d.XEvent == EEvent.noliet ? 1001 :
                    d.XEvent == EEvent.apr ? 1002 : d.SNR)
                .ThenBy(d =>
                    (d.XEvent == EEvent.apr || 
                    d.XEvent == EEvent.noliet) ? int.MaxValue : d.Id);
            Events2 = new List<EventInfo>(ord);
            int snr = 1;
            foreach (var ev in Events2)
            {
                var evr = ev as EventRepInfo;  // Events are EventRepInfo by default (SetFromRow), Events2 by construction
                evr.SetSFields();
                evr.SNR = snr++;
                if (string.IsNullOrEmpty(evr.Descr))
                {
                    evr.Descr = evr.XEvent.ToMyStringFull();
                }
            }
            return "OK";
        }

        /// <summary>
        /// Turns the cumulative "apr" points of Events2 into per-period rows (each against the previous point, the first
        /// against zero): the period's movement and the opening values. (Goes from the end; the order doesn't matter,
        /// as only ev1.TaxVal is read, which isn't changed.)
        /// </summary>
        public void MakeDataRelative()
        {
            if (Events2 == null || Events2.Count == 0) return;
            for (int i = Events2.Count - 1; i > 0; i--)
            {
                var ev1 = Events2[i - 1];
                var ev2 = Events2[i];
                MakeDataRelative(ev1, ev2);
            }
            var ev0 = Events2[0];
            MakeDataRelative(EventInfo.Zero, ev0);
        }

        /// <summary>As MakeDataRelative for the noliet/apr pairs of MakeReport_YR2: only the "apr" rows, each against the previous year's.</summary>
        public void MakeDataRelative2()
        {
            if (Events2 == null || Events2.Count == 0) return;
            for (int i = Events2.Count - 1; i > 1; i -= 2)
            {
                var ev1 = Events2[i - 2];
                var ev2 = Events2[i];
                MakeDataRelative(ev1, ev2);
            }
            var ev0 = Events2[1];
            MakeDataRelative(EventInfo.Zero, ev0);
        }

        /// <summary>
        /// Makes <paramref name="ev2"/> a period row: ValueC / DeprecC = the movements since the previous point (new,
        /// capital expenditure, revaluation, disposal; not depreciation), opening Value0 = closing − ValueC, opening
        /// Deprec0 = closing − DeprecC − period depreciation. Tax: TaxValC = change of TaxVal against <paramref name="ev1"/>.
        /// </summary>
        public void MakeDataRelative(EventInfo ev1, EventInfo ev2)
        {
            //ev2.ValueC = ev2.Value1 - ev1.Value0;
            //ev2.DeprecC = ev2.Deprec1 - ev1.Deprec0 - ev2.DeprecCalc;
            ev2.ValueC = ev2.ValueNew + ev2.ValueAdd + ev2.ValueRevalue + ev2.ValueExclude;
            ev2.DeprecC = ev2.DeprecNew + ev2.DeprecAdd + ev2.DeprecRevalue + ev2.DeprecExclude;
            ev2.Value0 = ev2.Value1 - ev2.ValueC;
            ev2.Deprec0 = ev2.Deprec1 - ev2.DeprecC - ev2.DeprecCalc;
            ev2.ValueLeft0 = ev2.Value0 - ev2.Deprec0;

            ev2.TaxValC = ev2.TaxVal - ev1.TaxVal;
            ev2.TaxValLeft0 = ev2.TaxValLeft1 - ev2.TaxValC + ev2.TaxDeprecCalc;  // opening remaining tax value, as Report_Movement
        }


        /// <summary>Marks the given (new) event so FullCalc fills all its fields from the asset's state (EventInfo.InitFields).</summary>
        public void SetEventToInit(KlonsPDataSet.ITEMS_EVENTSRow drtoinit)
        {
            if (drtoinit == null) return;
            var ev = Events.Where(d => d.DR == drtoinit);
            ev.ForEach(d => d.InitFields = true);
        }

        /// <summary>
        /// Validates the event sequence before recalculation: the order of event kinds (see the transitions below; the
        /// first event must be pienuzsk, iegeks, ieg or izv, nothing may follow likvid) and that the entered value doesn't
        /// become negative (the depreciation is checked in FullCalc). Returns "OK" or a
        /// message naming the state in which the wrong event came.
        /// </summary>
        public string CheckItem()
        {
            if (Events.Count == 0) return "OK";

            decimal value = 0.0M;
            decimal TaxVal = 0.0M;

            DateTime dateStart = Events[0].Dt.FirstDayOfMonth();
            DateTime dateEnd = Events[Events.Count - 1].Dt.LastDayOfMonth();

            EEvent curState = EEvent.nenoteikts;
            EEvent nextState = EEvent.nenoteikts;
            EEvent curEvent = EEvent.nenoteikts;

            for(int i = 0; i < Events.Count; i++)
            {
                var curEventInfo = Events[i];
                curEvent = curEventInfo.XEvent;
                nextState = curEvent;

                // a taken-over asset (pienuzsk) starts from its entered opening value
                if (curEvent == EEvent.pienuzsk)
                    value += curEventInfo.Value0;
                value += curEventInfo.ValueC;
                TaxVal += curEventInfo.TaxVal;

                var evstr = curState.ToMyString();
                var badeverrstr = "Nekorekts notikums [" + evstr + "]";

                if (curEvent == EEvent.noliet || curEvent == EEvent.apr)  // calculation points: only not before the first event
                {
                    if(curState == EEvent.nenoteikts)
                        return badeverrstr;
                    continue;
                }

                // Allowed transitions. curState: nenoteikts = nothing yet; ieg/izv = acquired or being built, not in use; eks =
                // in use (iegeks and pienuzsk lead here: pienuzsk takes over an asset already in use, at its remaining value,
                // manual 6.5); nelieto = suspended; likvid = disposed.
                switch (curState)
                {
                    case EEvent.nenoteikts:
                        if (curEvent.IsIn(EEvent.iegeks, EEvent.pienuzsk))
                            nextState = EEvent.eks;
                        else if (!curEvent.IsIn(EEvent.ieg, EEvent.izv))
                            return badeverrstr;
                        break;

                    case EEvent.ieg:
                        if (!curEvent.IsIn(EEvent.eks, EEvent.izv))
                            return badeverrstr;
                        break;

                    case EEvent.izv:
                        if (!curEvent.IsIn(EEvent.eks, EEvent.izv))
                            return badeverrstr;
                        break;

                    case EEvent.eks:
                        if (curEvent.IsIn(EEvent.kapit, EEvent.rekat, EEvent.parvert, EEvent.vieta))  // changes while in use
                            nextState = EEvent.eks;
                        else if (!curEvent.IsIn(EEvent.nelieto, EEvent.likvid))
                            return badeverrstr;
                        break;

                    case EEvent.nelieto:
                        if (curEvent == EEvent.lieto)
                            nextState = EEvent.eks; 
                        else if (curEvent.IsIn(EEvent.kapit, EEvent.rekat, EEvent.parvert, EEvent.vieta))  // changes while suspended keep it suspended
                            nextState = EEvent.nelieto;
                        else if (!curEvent.IsIn(EEvent.likvid))
                            return badeverrstr;
                        break;

                    case EEvent.likvid:
                        return "Nekorekts notikums pēc pamatlīdzekļa likvidācijas.";

                }

                curState = nextState;

                // the running sum of the entered values (pienuzsk's VALUE_0, then VALUE_C) must not become negative. The
                // depreciation is checked in FullCalc, against the replayed state that includes the accrued depreciation.
                // A disposal is checked in FullCalc.
                switch (curState)
                {
                    case EEvent.pienuzsk:
                    case EEvent.ieg:
                    case EEvent.izv:
                    case EEvent.nelieto:
                    case EEvent.eks:
                        if (value < 0.0M)
                            return "Pamatlīdzeklim ir negatīva vērtība.";
                        break;
                }


            }

            return "OK";
        }

        /// <summary>Number of month boundaries between the two dates (same month = 0, days ignored).</summary>
        public int DateDiffInMonths(DateTime smaller, DateTime bigger)
        {
            int yrs = smaller.Year;
            int yrb = bigger.Year;
            int mts = smaller.Month;
            int mtb = bigger.Month;
            return yrb * 12 + mtb - 1 - (yrs * 12 + mts - 1);
        }

            
        // nolietojums konkrētam mēnesiem tiek rēķināts pirmajam mēneša notikumam
        // -- pirms šajā mēnesī tiek mainīta PL vērtība
        // => nolietojumu rēķina sākot ar nākamā mēneša pirmo datumu
        // (Latvian above: depreciation for a month is charged at the month's first event, before the asset's value
        // changes in that month, so depreciation is effectively computed from the first day of the next month.)
        /// <summary>
        /// Event-sourced recalculation of one asset: its state is never edited directly but rebuilt by replaying its
        /// events (Events) merged by date with the calculation points (Events2). For each step it accrues accounting
        /// depreciation for the months since the previous step (straight line, monthly amount from EventInfo.RecalcA,
        /// only while the asset is in use), per-asset tax depreciation for each completed year (declining balance),
        /// then either applies the event (its value changes, categories, use state, new depreciation plan) and writes
        /// the resulting snapshot into it, or, at a calculation point, records the state and the period movements.
        /// Expects CheckItem to have passed. Returns "OK", or an error when an event (other than a disposal) leaves the
        /// accumulated depreciation negative or above the value. The event rows are not written here
        /// (UpdateItemToDate does it).
        /// </summary>
        public string FullCalc()
        {
            if (Events.Count == 0) return "OK";

            // lastMt/curMt: month index (0 = month of the first event) up to which depreciation has been accrued / of the
            // current step. lastTaxDeprecYr/curTaxDeprecYr: the year whose tax depreciation is due next / reached.
            int lastMt = 0, curMt = 0;
            int lastTaxDeprecYr = 0, curTaxDeprecYr = 0;
            decimal deprecMt, deprecPeriod;

            EEvent curState = EEvent.nenoteikts;
            EEvent nextState = EEvent.nenoteikts;
            EEvent curEvent = EEvent.nenoteikts;

            EventInfo curEventInfo = Events[0];
            EventInfo curEventInfo2 = null;
            DateReg = curEventInfo.Dt;
            DateStart = curEventInfo.Dt.FirstDayOfMonth();
            DateEnd = DateTime.MaxValue;

            if (Events.Count > 1 && Events[Events.Count - 1].XEvent == EEvent.likvid)
            {
                DateLiq = Events[Events.Count - 1].Dt;
                DateEnd = DateLiq.LastDayOfMonth();
            }

            FirstYear = DateStart.Year;
            FirstMonth = DateStart.Month;

            int i1 = 0, i2 = 0;

            // calculation points in months before the first event can't be calculated
            for(i2 = 0; i2 < Events2.Count; i2++)
            {
                if (Events2[i2].Dt >= curEventInfo.Dt) break;
                Events2[i2].State = EState.OldDate;
            }

            InUse = false;
            State = EState.OK;

            // Merge the events and the calculation points by date. A point with LastInDay comes after the events of its
            // day, one without before them. Each step first accrues depreciation up to the step's month, then applies it.
            while (i1 < Events.Count || i2 < Events2.Count)
            {
                if (i1 < Events.Count)
                {
                    if (i2 >= Events2.Count)
                    {
                        curEventInfo = Events[i1];
                        i1++;
                    }
                    else
                    {
                        curEventInfo = Events[i1];
                        curEventInfo2 = Events2[i2];
                        if (curEventInfo2.LastInDay)
                        {
                            if (curEventInfo2.Dt < curEventInfo.Dt)
                            {
                                curEventInfo = curEventInfo2;
                                i2++;
                            }
                            else
                            {
                                i1++;
                            }
                        }
                        else
                        {
                            if (curEventInfo2.Dt <= curEventInfo.Dt)
                            {
                                curEventInfo = curEventInfo2;
                                i2++;
                            }
                            else
                            {
                                i1++;
                            }
                        }
                    }

                }
                else
                {
                    curEventInfo = Events2[i2];
                    i2++;
                }



                curEvent = curEventInfo.XEvent;
                nextState = curEvent;
                curMt = DateDiffInMonths(DateStart, curEventInfo.Dt);
                curTaxDeprecYr = curEventInfo.Dt.Year;

                // The first year's tax depreciation is due at its end; an asset taken over (pienuzsk) on 31 December starts
                // with the next year (its entered tax value is already after that year's depreciation).
                if (lastTaxDeprecYr == 0)
                {
                    lastTaxDeprecYr = curTaxDeprecYr;
                    if (curEventInfo.XEvent == EEvent.pienuzsk && curEventInfo.Dt.IsLastOfYear())
                        lastTaxDeprecYr++;
                }

                // a year-end point (31 December, after that day's events) closes the year: its tax depreciation is due now
                if ((curEventInfo.XEvent == EEvent.apr || curEventInfo.XEvent == EEvent.noliet) &&
                    curEventInfo.LastInDay && 
                    curEventInfo.Dt.IsLastOfYear())
                {
                    curTaxDeprecYr++;
                }

                // the previous step's result is this step's "before"
                Value0 = Value1;
                Deprec0 = Deprec1;
                ValueLeft0 = ValueLeft1;
                TaxValLeft0 = TaxValLeft1;

                // finanšu nolietojums
                // Accounting depreciation (straight line, whole months). Entering a new month accrues the months since the last
                // step at the monthly amount in force, if the asset was in use; the amount is charged before any change made in
                // the new month (see the Latvian note above). Hence: no depreciation for the month of acquisition / putting into
                // use, a full month for the month of suspension or disposal (the user must include it in the disposal's
                // DEPREC_C), none for the month use resumes. Capped at the net value (Value0 − Deprec0), which ignores the sale
                // value (ISSUES.md #P-3).
                if (curMt > lastMt)
                {
                    if (InUse)
                        deprecMt = RateDMt;
                    else
                        deprecMt = 0.0M;

                    deprecPeriod = (curMt - lastMt) * deprecMt;
                    if (deprecPeriod > (Value0 - Deprec0))
                        deprecPeriod = Value0 - Deprec0;

                    // months used: only months with depreciation (the last one may be partial)
                    if (deprecPeriod > 0.0M)
                        MtUsed += (int)Math.Ceiling(deprecPeriod / deprecMt);

                    DeprecCalcThisMt = deprecPeriod;

                    Deprec1 += deprecPeriod;
                    ValueLeft1 -= deprecPeriod;
                    DeprecCalc += deprecPeriod;

                    Deprec0 = Deprec1;
                    ValueLeft0 = ValueLeft1;

                    lastMt = curMt;
                }
                else
                {
                    DeprecCalcThisMt = 0;
                }


                // nolietojums nodokļiem
                // Tax depreciation per asset (declining balance, yearly): for each year completed since the last one, the
                // remaining tax value is reduced by the rate: deprec = left × (1 − (1 − rate)^years), rounded to cents. A year
                // is "completed" at its year-end point or when a later year's event or point is reached; the acquisition year
                // gets a full year. With TAX_EACH = 1 a remainder of 71.14 EUR or less is written off at once (71.14 EUR = 50 LVL,
                // most likely the write-off threshold of the former corporate income tax law). The category pool calculation
                // (FormP_TaxDeprecYR) uses these per-asset values only for categories with KIND = 1.
                if (curTaxDeprecYr > lastTaxDeprecYr && TaxRate != 0.0f)
                {
                    // (1 − rate)^years in decimal: the float rate (CATT.RATE / 100) converts to the entered value
                    // (ISSUES.md #DB-4)
                    var q = 1.0M - (decimal)TaxRate;
                    var r = 1.0M;
                    for (int y = lastTaxDeprecYr; y < curTaxDeprecYr; y++)
                        r *= q;
                    var taxDeprec = TaxValLeft1 * (1.0M - r);
                    taxDeprec = Math.Round(taxDeprec, 2);
                    TaxDeprecCalc += taxDeprec;
                    TaxDeprec += taxDeprec;
                    TaxValLeft1 -= taxDeprec;
                    lastTaxDeprecYr = curTaxDeprecYr;

                    if (TaxEach == 1 && TaxValLeft1 <= 71.14M)
                    {
                        TaxDeprecCalc += TaxValLeft1;
                        TaxDeprec += TaxValLeft1;
                        TaxValLeft1 = 0.0M;
                    }
                }


                // Calculation point: store the asset's state at this date (a point changes nothing, so *0 = *1 = after this
                // step's depreciation), and on an "apr" point also the movements since the previous "apr" point, which are
                // then reset. A "noliet" point gets the state but the period sums continue to the "apr" point after it.
                if (curEventInfo.XEvent == EEvent.noliet || 
                    curEventInfo.XEvent == EEvent.apr)
                {
                    curEventInfo.State = State;
                    curEventInfo.Cat1 = Cat1;
                    curEventInfo.CatD = CatD;
                    curEventInfo.CatT = CatT;
                    curEventInfo.Place = Place;
                    curEventInfo.Department = Department;

                    curEventInfo.Value0 = Value0;
                    curEventInfo.Value1 = Value1;
                    curEventInfo.Deprec0 = Deprec0;
                    curEventInfo.Deprec1 = Deprec1;
                    curEventInfo.ValueLeft0 = Value0 - Deprec0;
                    curEventInfo.ValueLeft1 = Value1 - Deprec1;
                    curEventInfo.SellValue = SellValue;
                    curEventInfo.RateD = RateD;
                    curEventInfo.RateDMt = RateDMt;
                    curEventInfo.DeprecCalc = DeprecCalc;
                    curEventInfo.ValueLeft0 = Value0 - Deprec0;
                    curEventInfo.DeprecCalcThisMt = DeprecCalcThisMt;
                    curEventInfo.MtTotal = MtTotal;
                    curEventInfo.MtUsed = MtUsed;

                    curEventInfo.TaxVal = TaxVal;
                    curEventInfo.TaxValLeft0 = TaxValLeft0;
                    curEventInfo.TaxValLeft1 = TaxValLeft1;
                    curEventInfo.TaxDeprec = TaxDeprec;
                    curEventInfo.TaxDeprecCalc = TaxDeprecCalc;
                    curEventInfo.TaxRate = TaxRate;
                    curEventInfo.TaxEach = TaxEach;
                    curEventInfo.TaxValLeftAtEnd = TaxValLeftAtEnd;

                    if (curEventInfo.XEvent == EEvent.apr)
                    {
                        curEventInfo.ValueNew = ValueNew;
                        curEventInfo.DeprecNew = DeprecNew;
                        curEventInfo.ValueAdd = ValueAdd;
                        curEventInfo.DeprecAdd = DeprecAdd;
                        curEventInfo.ValueRevalue = ValueRevalue;
                        curEventInfo.DeprecRevalue = DeprecRevalue;
                        curEventInfo.ValueRecat = ValueRecat;
                        curEventInfo.DeprecRecat = DeprecRecat;
                        curEventInfo.ValueExclude = ValueExclude;
                        curEventInfo.DeprecExclude = DeprecExclude;
                        curEventInfo.TaxValNewCalc = TaxValNewCalc;
                        curEventInfo.TaxValAddCalc = TaxValAddCalc;
                        curEventInfo.TaxValRecatCalc = TaxValRecatCalc;
                        curEventInfo.TaxValExcludeCalc = TaxValExcludeCalc;
                        curEventInfo.TaxValLeftAtEndCalc = TaxValLeftAtEndCalc;

                        ValueNew = 0.0M;
                        ValueAdd = 0.0M;
                        ValueRevalue = 0.0M;
                        ValueRecat = 0.0M;
                        ValueExclude = 0.0M;

                        DeprecNew = 0.0M;
                        DeprecAdd = 0.0M;
                        DeprecRevalue = 0.0M;
                        DeprecRecat = 0.0M;
                        DeprecExclude = 0.0M;

                        DeprecCalc = 0.0M;
                        TaxValNewCalc = 0.0M;
                        TaxValAddCalc = 0.0M;
                        TaxValRecatCalc = 0.0M;
                        TaxValExcludeCalc = 0.0M;
                        TaxDeprecCalc = 0.0M;
                        TaxValLeftAtEndCalc = 0.0M;
                    }

                }
                else
                {
                    // Real event (also a Report_Movement split marker, kind "nenoteikts"). ("izmētājam" = distribute ValueC/DeprecC:)
                    // izmētājam ValueC, DeprecC
                    if (curEventInfo.XEvent.IsIn(EEvent.ieg, EEvent.eks, EEvent.izv, EEvent.iegeks,
                        EEvent.kapit))
                    {
                        curEventInfo.TaxValC = curEventInfo.ValueC - curEventInfo.DeprecC;  // the tax value changes by the net accounting value of the acquisition / addition
                    }
                    else if (curEventInfo.XEvent == EEvent.likvid)
                    {
                        curEventInfo.TaxValC = curEventInfo.ValueC - curEventInfo.DeprecC;  // see ISSUES.md #P-6: a disposal removes its net accounting value, not its remaining tax value
                    }
                    // other kinds don't change the tax value; pienuzsk keeps its stored TAX_VAL_C (0: not editable)
                    else if (curEventInfo.XEvent != EEvent.pienuzsk)
                    {
                        curEventInfo.TaxValC = 0.0M;
                    }

                    if (curEventInfo.XEvent.IsIn(EEvent.ieg, EEvent.eks, EEvent.izv, EEvent.iegeks))
                    {
                        curEventInfo.ValueNew = curEventInfo.ValueC;
                        curEventInfo.DeprecNew = curEventInfo.DeprecC;
                        ValueNew += curEventInfo.ValueC;
                        DeprecNew += curEventInfo.DeprecC;
                        StartingValue += curEventInfo.ValueC - curEventInfo.DeprecC;  // not used
                        curEventInfo.TaxValNewCalc = curEventInfo.TaxValC;
                        TaxValNewCalc += curEventInfo.TaxValC;
                    }
                    // a taken-over asset enters the register with its opening values (the remaining tax value for tax)
                    else if (curEventInfo.XEvent == EEvent.pienuzsk)
                    {
                        curEventInfo.ValueNew = curEventInfo.Value0;
                        curEventInfo.DeprecNew = curEventInfo.Deprec0;
                        ValueNew += curEventInfo.Value0;
                        DeprecNew += curEventInfo.Deprec0;
                        curEventInfo.TaxValNewCalc = curEventInfo.TaxValLeft1;
                        TaxValNewCalc += curEventInfo.TaxValLeft1;
                    }
                    else if (curEventInfo.XEvent == EEvent.kapit)
                    {
                        curEventInfo.ValueAdd = curEventInfo.ValueC;
                        curEventInfo.DeprecAdd = curEventInfo.DeprecC;
                        ValueAdd += curEventInfo.ValueC;
                        DeprecAdd += curEventInfo.DeprecC;
                        curEventInfo.TaxValAddCalc = curEventInfo.TaxValC;
                        TaxValAddCalc += curEventInfo.TaxValC;
                    }
                    else if (curEventInfo.XEvent == EEvent.parvert)
                    {
                        curEventInfo.ValueRevalue = curEventInfo.ValueC;
                        curEventInfo.DeprecRevalue = curEventInfo.DeprecC;
                        ValueRevalue += curEventInfo.ValueC;
                        DeprecRevalue += curEventInfo.DeprecC;
                    }
                    // disposal movements: ValueC/DeprecC are negative; the tax exclusion is stored as a positive amount
                    else if (curEventInfo.XEvent == EEvent.likvid)
                    {
                        curEventInfo.ValueExclude = curEventInfo.ValueC;
                        curEventInfo.DeprecExclude = curEventInfo.DeprecC;
                        ValueExclude += curEventInfo.ValueC;
                        DeprecExclude += curEventInfo.DeprecC;
                        curEventInfo.TaxValExcludeCalc = -curEventInfo.TaxValC;
                        TaxValExcludeCalc -= curEventInfo.TaxValC;  // stored as a positive amount
                    }

                    // apply the change. A pienuzsk (always the first event, CheckItem) starts the asset from its entered
                    // opening values (VALUE_0, DEPREC_0, TAX_VAL, TAX_VAL_LEFT); months used are derived from DEPREC_0 in RecalcA.
                    if (curEventInfo.XEvent == EEvent.pienuzsk)
                    {
                        Value1 = curEventInfo.Value0;
                        Deprec1 = curEventInfo.Deprec0;
                        TaxVal = curEventInfo.TaxVal;
                        TaxValLeft1 = curEventInfo.TaxValLeft1;
                        TaxDeprec = TaxVal - TaxValLeft1;
                    }
                    else
                    {
                        Value1 += curEventInfo.ValueC;
                        Deprec1 += curEventInfo.DeprecC;
                        TaxVal += curEventInfo.TaxValC;
                        TaxValLeft1 += curEventInfo.TaxValC;
                    }

                    // nolietojums nodokļiem
                    if (curEventInfo.XEvent == EEvent.likvid)
                    {
                        //TaxValLeft1 ir jau koriģēts ar TaxValC
                        // (TaxValLeft1 already includes TaxValC.) At disposal the remaining tax value of a per-asset
                        // (TAX_EACH = 1) asset is written off as tax depreciation, and no further tax depreciation is due.
                        TaxValLeftAtEnd = TaxValLeft1;
                        TaxValLeftAtEndCalc = TaxValLeft1;
                        if (TaxEach == 1)
                        {
                            TaxDeprecCalc += TaxValLeft1;
                            TaxDeprec += TaxValLeft1;
                            TaxValLeft1 = 0.0M;
                            lastTaxDeprecYr = curTaxDeprecYr + 1;
                        }

                    }

                    // the replayed state, accrued depreciation included, must stay consistent (a revaluation or a
                    // replaced part may write depreciation back, but not more than has accumulated; a disposal may not
                    // remove more than the asset has)
                    if (Value1 < 0.0M)
                        return "Pamatlīdzeklim ir negatīva vērtība.";
                    if (Deprec1 < 0.0M)
                        return "Pamatlīdzekļa uzkrātais nolietojums ir negatīvs.";
                    if (curEventInfo.XEvent != EEvent.likvid && Value1 < Deprec1)
                        return "Pamatlīdzekļa nolietojums ir lielāks par vērtību.";

                    // Write the state into the event (its snapshot, stored by UpdateRowFull). A pienuzsk keeps its own entered
                    // opening values unless it was just added (InitFields).
                    // ItemInfo => EventInfo
                    if (curEventInfo.XEvent != EEvent.pienuzsk || curEventInfo.InitFields)
                    {
                        curEventInfo.Value0 = Value0;
                        curEventInfo.Deprec0 = Deprec0;
                        curEventInfo.Value1 = Value1;
                        curEventInfo.Deprec1 = Deprec1;
                        curEventInfo.TaxVal = TaxVal;
                        curEventInfo.TaxValLeft0 = TaxValLeft0;
                        curEventInfo.TaxValLeft1 = TaxValLeft1;
                    }

                    curEventInfo.DeprecCalc = DeprecCalc;
                    curEventInfo.ValueLeft0 = Value0 - Deprec0;
                    curEventInfo.ValueLeft1 = Value1 - Deprec1;
                    curEventInfo.DeprecCalcThisMt = DeprecCalcThisMt;
                    curEventInfo.MtUsed = MtUsed;
                    curEventInfo.TaxDeprec = TaxVal - TaxValLeft1;
                    curEventInfo.TaxDeprecCalc = TaxDeprecCalc;

                    // Fields the event kind does not own are taken from the asset's current state (all of them for a just-added
                    // event); the first event keeps its own.
                    if (Events.Count > 0 && Events[0] != curEventInfo)
                    {
                        curEventInfo.State = State;

                        if (curEventInfo.InitFields)
                        {
                            curEventInfo.Cat1 = Cat1;
                            curEventInfo.CatD = CatD;
                            curEventInfo.CatT = CatT;
                            curEventInfo.Place = Place;
                            curEventInfo.Department = Department;
                            curEventInfo.SellValue = SellValue;
                            curEventInfo.MtTotal = MtTotal;
                            curEventInfo.TaxEach = TaxEach;
                        }
                        else
                        {
                            var editablefields = SomeDataDefs.GetEditableFields(curEventInfo.XEvent);
                            if (!editablefields.HasFlag(EChColInd.cat1)) curEventInfo.Cat1 = Cat1;
                            if (!editablefields.HasFlag(EChColInd.cat1)) curEventInfo.Cat1 = Cat1;  // repeated line
                            if (!editablefields.HasFlag(EChColInd.catd)) curEventInfo.CatD = CatD;
                            if (!editablefields.HasFlag(EChColInd.catt)) curEventInfo.CatT = CatT;
                            if (!editablefields.HasFlag(EChColInd.place)) curEventInfo.Place = Place;
                            if (!editablefields.HasFlag(EChColInd.department)) curEventInfo.Department = Department;
                            if (!editablefields.HasFlag(EChColInd.sellvalue)) curEventInfo.SellValue = SellValue;
                            if (!editablefields.HasFlag(EChColInd.mttotal)) curEventInfo.MtTotal = MtTotal;
                        }
                    }

                    // new monthly amount and useful life from the event's values, rates from its categories
                    curEventInfo.RecalcA();

                    // the event's categories, sale value and depreciation plan become the asset's
                    // EventInfo => ItemInfo
                    Cat1 = curEventInfo.Cat1;
                    CatD = curEventInfo.CatD;
                    CatT = curEventInfo.CatT;
                    Place = curEventInfo.Place;
                    Department = curEventInfo.Department;

                    ValueLeft0 = Value0 - Deprec0;
                    ValueLeft1 = Value1 - Deprec1;
                    SellValue = curEventInfo.SellValue;

                    MtTotal = curEventInfo.MtTotal;
                    if (curEventInfo.XEvent == EEvent.pienuzsk)
                        MtUsed = curEventInfo.MtUsed;  // derived by RecalcA from the opening depreciation

                    RateD = curEventInfo.RateD;
                    TaxRate = curEventInfo.TaxRate;
                    RateDMt = curEventInfo.RateDMt;

                    TaxEach = curEventInfo.TaxEach;

                    curState = curEventInfo.XEvent;



                    // Use state after the event; it decides whether the next months are depreciated. An asset taken over
                    // (pienuzsk) is in use: depreciated from the next month. vieta and the code "nenoteikts" leave it as is.
                    if (curState.IsIn(EEvent.ieg, EEvent.izv))
                    {
                        InUse = false;
                        State = EState.NotUsed;
                    }
                    else if (curState.IsIn(EEvent.eks, EEvent.iegeks, EEvent.pienuzsk))
                    {
                        InUse = true;
                        State = EState.OK;
                    }
                    else if (curState == EEvent.rekat)
                    {

                    }
                    else if (curState == EEvent.kapit)
                    {

                    }
                    else if (curState == EEvent.parvert)
                    {

                    }
                    else if (curState == EEvent.nelieto)
                    {
                        InUse = false;
                        State = EState.NotUsed;
                    }
                    else if (curState == EEvent.lieto)
                    {
                        InUse = true;
                        State = EState.OK;
                    }
                    else if (curState == EEvent.likvid)
                    {
                        InUse = false;
                        DateLiq = curEventInfo.Dt;
                        State = EState.Liquidated;
                        EndingValue = Value0 - Deprec0;  // not used
                    }

                }

            }
            return "OK";
        }

    }
}
