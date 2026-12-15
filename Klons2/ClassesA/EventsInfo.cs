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
    /// A person's events (A_EVENTS) turned into periods: employment (hire–dismissal), each position held
    /// (assigned–released), vacations (event codes 100–199) and sick leave (200–299), with consistency checks.
    /// </summary>
    public class EventsInfo0
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// Employment periods; Item1 = hire event, Item2 = dismissal event (open-ended while employed).
        /// </summary>
        public PeriodInfo HireFire = null;
        /// <summary>
        /// Periods per position ID during which the person held it.
        /// </summary>
        public Dictionary<int, PeriodInfo> Positions = null;
        /// <summary>
        /// Vacation periods (event codes 100–199), EEventId = the vacation kind.
        /// </summary>
        public PeriodInfo Vacations = null;
        /// <summary>
        /// Sick-leave periods (event codes 200–299), EEventId = sheet A or B etc.
        /// </summary>
        public PeriodInfo SickDays = null;

        /// <summary>
        /// The last analysis (and marking) succeeded.
        /// </summary>
        public bool IsOK { get; protected set; } = false;

        /// <summary>
        /// <para>Builds the periods and checks them; returns "OK" or the first problem as a message:</para>
        /// <list type="bullet">
        /// <item>hire/dismissal events alternate and dates don't go back (events are ordered by date only, so a dismissal
        /// and a re-hire on the same day depend on row order);</item>
        /// <item>per position: assigned/released alternate, and fall within employment;</item>
        /// <item>vacations and sick leave each don't overlap among themselves and lie wholly within employment; vacation
        /// and sick leave may overlap each other (that check is commented out);</item>
        /// <item>an employed person has a position; a dismissed one has no position left open and one released on the
        /// dismissal date.</item>
        /// </list>
        /// <para>No hire events: "OK" with empty periods. Unknown person: throws.</para>
        /// </summary>
        public virtual string AnalizeDLEvents(int idp)
        {
            IsOK = false;

            var table_persons = KlonsData.St.DataSetKlonsA.PERSONS;
            var dr_person = table_persons.FindByID(idp);
            if (dr_person == null)
                throw new ArgumentException("No person.");

            HireFire = new PeriodInfo();
            Positions = new Dictionary<int, PeriodInfo>();
            Vacations = new PeriodInfo();
            SickDays = new PeriodInfo();

            var drs_events = dr_person.GetEVENTSRows();

            //
            // atlaists / pieņemts
            //
            var drsn_hirefire = drs_events.Where(d =>
            {
                return
                    Utils.IN(d.IDN, (int)EEventId.Pieņemts, (int)EEventId.Atlaists);
            }).OrderBy(d => d.DATE1).ToArray();

            if (drsn_hirefire.Length == 0)
            {
                return "OK";
            }

            var pi_hirefire = new PeriodInfo();

            var rt1 = pi_hirefire.ReadStartEndList(drsn_hirefire,
                isStartItem: it => it.IDN == (int)EEventId.Pieņemts,
                getItemDate: it => it.DATE1);

            switch (rt1)
            {
                case PeriodInfo.ERetReadStartEndList.BadDates:
                    return "Pieņemts/atlaists notikumiem ir nekorekti datumi.";
                case PeriodInfo.ERetReadStartEndList.BadStart:
                case PeriodInfo.ERetReadStartEndList.BadEnd:
                    return "Pieņemts/atlaists notikumiem ir nekorekta secība.";
            }

            //
            // amati
            //
            var drsn_position = drs_events.Where(d =>
            {
                return
                    d.IDP == idp &&
                    Utils.IN(d.IDN, (int)EEventId.Piešķirts_amats, (int)EEventId.Atbrīvots_no_amata);
            }).OrderBy(d => d.DATE1).ToArray();

            var dic_pos = Utils.BreakListInGroups(drsn_position, d => d.IDA);
            var dic_pos_pi = new Dictionary<int, PeriodInfo>();
            foreach (var kv in dic_pos)
            {
                var pi = new PeriodInfo();
                dic_pos_pi[kv.Key] = pi;
                rt1 = pi.ReadStartEndList(kv.Value.ToArray(),
                    isStartItem: it => it.IDN == (int)EEventId.Piešķirts_amats,
                    getItemDate: it => it.DATE1);

                switch (rt1)
                {
                    case PeriodInfo.ERetReadStartEndList.BadDates:
                        return "Piešķirts/atņemts amats notikumiem ir nekorekti datumi.";
                    case PeriodInfo.ERetReadStartEndList.BadStart:
                    case PeriodInfo.ERetReadStartEndList.BadEnd:
                        return "Piešķirts/atņemts amats notikumiem ir nekorekta secība.";
                }

                if (!pi_hirefire.ListContainsList(pi))
                    return "Piešķirts/atņemts amats notikums atlaistam darbiniekam.";

            }

            //
            //  atvaļinājumi  
            //
            var drsn_vac = drs_events.Where(d =>
            {
                return d.IDP == idp &&
                    d.IDN >= 100 &&
                    d.IDN < 200;
            }).OrderBy(d => d.DATE1).ToArray();

            var pi_vac = new PeriodInfo();

            var rt2 = pi_vac.ReadPeriodList(drsn_vac,
                getItemDate1: it => it.DATE1,
                getItemDate2: it => it.DATE2);

            switch (rt2)
            {
                case PeriodInfo.ERetReadPeriodList.BadDates:
                    return "Atvaļinājuma notikumam beigu datums \nir mazāks par sākuma datumu.";
                case PeriodInfo.ERetReadPeriodList.PeriodsOverlap:
                    return "Atvaļinājuma notikumai pārklājas";
            }

            foreach (var pi in pi_vac.LinkedPeriods)
            {
                pi.PeriodId = EPeriodId.Atvaļinājums;
                var dr_notikumi_r = pi.Item1 as KlonsADataSet.EVENTSRow;
                pi.EEventId = (EEventId)dr_notikumi_r.IDN;
            }

            //
            //  slimo
            //
            var pi_sick = new PeriodInfo();

            var drsn_sick = drs_events.Where(d =>
            {
                return d.IDP == idp &&
                    d.IDN >= 200 &&
                    d.IDN < 300;
            }).OrderBy(d => d.DATE1).ToArray();

            rt2 = pi_sick.ReadPeriodList(drsn_sick,
                getItemDate1: it => it.DATE1,
                getItemDate2: it => it.DATE2);

            switch (rt2)
            {
                case PeriodInfo.ERetReadPeriodList.BadDates:
                    return "Slimības notikumam beigu datums \nir mazāks par sākuma datumu.";
                case PeriodInfo.ERetReadPeriodList.PeriodsOverlap:
                    return "Slimības notikumai pārklājas";
            }

            foreach (var pi in pi_sick.LinkedPeriods)
            {
                pi.PeriodId = EPeriodId.Slimo;
                var dr_notikumi_r = pi.Item1 as KlonsADataSet.EVENTSRow;
                pi.EEventId = (EEventId)dr_notikumi_r.IDN;
            }
            
            //
            //  check
            //

            if (!pi_hirefire.ListContainsListFully(pi_vac))
                return "Atvaļinājuma notikums atlaistam darbiniekam.";

            if (!pi_hirefire.ListContainsListFully(pi_sick))
                return "Slimības notikums atlaistam darbiniekam.";

            // Sick leave inside a vacation is allowed on purpose (owner): it overrides the vacation days.
            //if (pi_vac.ListContainsList(pi_sick))
            //    return "Slimības notikums pārklājas ar atvaļinājumu.";

            if (pi_hirefire.LinkedPeriods.Count > 0 &&
                dic_pos_pi.Count == 0)
                return "Darbiniekam nav piešķirts amats";

            if (pi_hirefire.LinkedPeriods.Count > 0)
            {
                int ct = pi_hirefire.LinkedPeriods.Count;
                var dt2 = pi_hirefire.LinkedPeriods[ct - 1].DateLast;
                bool posok = false;
                if (dt2 == DateTime.MaxValue)
                {
                    foreach (var pi in dic_pos_pi.Values)
                    {
                        int ct1 = pi.LinkedPeriods.Count;
                        if (ct1 == 0) continue;
                        if(pi.LinkedPeriods[ct1-1].DateLast == DateTime.MaxValue)
                        {
                            posok = true;
                            break;
                        }
                    }
                    if (!posok)
                        return "Darbiniekam nav amata.";
                }
                else
                {
                    foreach (var pi in dic_pos_pi.Values)
                    {
                        int ct1 = pi.LinkedPeriods.Count;
                        if (ct1 == 0) continue;
                        var dt3 = pi.LinkedPeriods[ct1 - 1].DateLast;
                        if (dt3 == DateTime.MaxValue)
                            return "Darbinieks nav atbrīvots no amata.";
                        if (dt3 == dt2)
                        {
                            posok = true;
                            break;
                        }
                    }
                    if (!posok)
                        return "Darbiniekam nav amata.";
                }
            }

            HireFire = pi_hirefire;
            Positions = dic_pos_pi;
            Vacations = pi_vac;
            SickDays = pi_sick;

            IsOK = true;
            return "OK";

        }
    }


    /// <summary>
    /// Adds day marks for a month: what each day is for the person and for each position (not employed, employed,
    /// vacation, sick) and which event caused it. Used to set timesheet day codes (DataTasks.CheckDarbaLaiksEvents).
    /// </summary>
    public class EventsInfo : EventsInfo0
    {
        /// <summary>
        /// Per day of the range (index 0 = dt1): not employed / employed / vacation / sick, for the person.
        /// </summary>
        public EPeriodId[] DayIds = new EPeriodId[31];
        /// <summary>
        /// Per day: the event behind the mark (hire, the vacation kind, the sick-leave kind).
        /// </summary>
        public EEventId[] DayIdsA = new EEventId[31];

        /// <summary>
        /// The same marks per position ID.
        /// </summary>
        public Dictionary<int, EPeriodId[]> PositionDayIds = new Dictionary<int, EPeriodId[]>();
        /// <summary>
        /// The same event marks per position ID.
        /// </summary>
        public Dictionary<int, EEventId[]> PositionDayIdsA = new Dictionary<int, EEventId[]>();


        /// <summary>
        /// Analyses the person's events and marks the days dt1..dt2 (at most 31).
        /// </summary>
        public string ProcessData(int idp, DateTime dt1, DateTime dt2)
        {
            IsOK = false;
            var ret = AnalizeDLEvents(idp);
            if (ret != "OK") return ret;
            ret = MarkDays(dt1, dt2);
            IsOK = ret == "OK";
            return ret;
        }

        /// <summary>
        /// Sets every day to "not employed".
        /// </summary>
        private void ClearA(EPeriodId[] ids)
        {
            for (int i = 0; i < DayIds.Length; i++)
            {
                ids[i] = EPeriodId.Nav_pieņets;
            }
        }

        /// <summary>
        /// Sets every day to "no event".
        /// </summary>
        private void ClearB(EEventId[] ids)
        {
            for (int i = 0; i < DayIds.Length; i++)
            {
                ids[i] = EEventId.None;
            }
        }

        /// <summary>
        /// Resets the person's marks and drops the per-position ones.
        /// </summary>
        public void ClearDays()
        {
            ClearA(DayIds);
            ClearB(DayIdsA);
            PositionDayIds = new Dictionary<int, EPeriodId[]>();
            PositionDayIdsA = new Dictionary<int, EEventId[]>();
        }

        /// <summary>
        /// <para>Marks the days dt1..dt2: first "employed" on the days of each position held (the person's marks are the
        /// union), then vacation, then sick leave on top, so sick leave wins where they overlap. Intended (owner): sick leave
        /// overrides the vacation; the vacation days used are reduced by the sick days by hand.</para>
        /// <para>On a position's arrays vacation and sick days are marked only on the days that position was held.</para>
        /// </summary>
        public string MarkDays(DateTime dt1, DateTime dt2)
        {
            ClearDays();

            if (HireFire == null)
                return "Darbieneiks nav pieņemts darbā.";

            foreach (var pv in Positions)
            {
                var dids = new EPeriodId[31];
                var didsa = new EEventId[31];
                ClearA(dids);
                ClearB(didsa);
                PositionDayIds[pv.Key] = dids;
                PositionDayIdsA[pv.Key] = didsa;
            }

            foreach (var pv in Positions)
            {
                pv.Value.MarkDates(DayIds, dt1, dt2, EPeriodId.Ir_pieņemts);
                var posdayids = PositionDayIds[pv.Key];
                pv.Value.MarkDates(posdayids, dt1, dt2, EPeriodId.Ir_pieņemts);
            }

            Vacations.MarkDates(DayIds, dt1, dt2, EPeriodId.Atvaļinājums);
            SickDays.MarkDates(DayIds, dt1, dt2, EPeriodId.Slimo);

            // the days each position was held, before vacation/sick leave are marked on it
            var posheld = new Dictionary<int, EPeriodId[]>();
            foreach (var pv in Positions)
                posheld[pv.Key] = (EPeriodId[])PositionDayIds[pv.Key].Clone();

            foreach (var pv in Positions)
            {
                var posdayids = PositionDayIds[pv.Key];
                Vacations.MarkDates(posdayids, dt1, dt2, EPeriodId.Atvaļinājums);
                SickDays.MarkDates(posdayids, dt1, dt2, EPeriodId.Slimo);
                var held = posheld[pv.Key];
                for (int d = 0; d < posdayids.Length; d++)
                    if (held[d] != EPeriodId.Ir_pieņemts) posdayids[d] = held[d];
            }

            foreach (var pi in Vacations.LinkedPeriods)
                pi.EEventId = (pi.Item1 as KlonsADataSet.EVENTSRow).EventCode;
            foreach (var pi in SickDays.LinkedPeriods)
                pi.EEventId = (pi.Item1 as KlonsADataSet.EVENTSRow).EventCode;

            foreach (var pv in Positions)
            {
                pv.Value.MarkDates(DayIdsA, dt1, dt2, EEventId.Pieņemts);
                var posdayidsa = PositionDayIdsA[pv.Key];
                pv.Value.MarkDates(posdayidsa, dt1, dt2, EEventId.Pieņemts);
            }

            Vacations.MarkDatesA(DayIdsA, dt1, dt2, d => d.EEventId);
            SickDays.MarkDatesA(DayIdsA, dt1, dt2, d => d.EEventId);

            foreach (var pv in Positions)
            {
                var posdayidsa = PositionDayIdsA[pv.Key];
                var heldA = (EEventId[])posdayidsa.Clone();
                Vacations.MarkDatesA(posdayidsa, dt1, dt2, d => d.EEventId);
                SickDays.MarkDatesA(posdayidsa, dt1, dt2, d => d.EEventId);
                var held = posheld[pv.Key];
                for (int d = 0; d < posdayidsa.Length; d++)
                    if (held[d] != EPeriodId.Ir_pieņemts) posdayidsa[d] = heldA[d];
            }

            return "OK";
        }

        /// <summary>
        /// Clears the day marks, then analyses.
        /// </summary>
        public override string AnalizeDLEvents(int idp)
        {
            ClearDays();
            return base.AnalizeDLEvents(idp);
        }
    }

}
