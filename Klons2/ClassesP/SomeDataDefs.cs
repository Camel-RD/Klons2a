using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KlonsP.Classes
{
    // The enums below are an old copy; the live definitions are in Klons2.DataSets/Classes/SomeDataDefsP.cs.
    /*
    /// <summary>
    /// Asset event kinds (codes in P_EVENTS): pienuzsk = taken into the register, iegeks/ieg/izv/eks = acquired and
    /// put into use / acquired / built / put into use, vieta = moved, parvert = revalued, rekat = re-categorised,
    /// kapit = capital expenditure, nelieto/lieto = use suspended/resumed, likvid = disposed, noliet =
    /// depreciation entry, apr = calculation point (virtual, not stored).
    /// </summary>
    public enum EEvent
    {
        error = -1,
        nenoteikts = 0,
        pienuzsk = 1,
        iegeks = 2,
        ieg = 3,
        izv = 4,
        eks = 5,
        vieta = 10,
        parvert = 20,
        rekat = 21,
        kapit = 22,
        nelieto = 30,
        lieto = 31,
        likvid = 40,
        noliet = 50,
        apr = 100
    }

    public enum EState
    {
        OK = 0,
        Liquidated = 1,
        NotUsed = 2,
        OldDate = 3,
        Error = 4
    }

    public enum EChColInd
    {
        none = 0,
        cat1 = 1,
        catd = 2,
        catt = 1 << 2,
        place = 1 << 3,
        department = 1 << 4,
        value0 = 1 << 5,
        deprec0 = 1 << 6,
        valuec = 1 << 7,
        deprecc = 1 << 8,
        sellvalue = 1 << 9,
        taxvalue = 1 << 10,
        taxvaluec = 1 << 11,
        taxvalueleft = 1 << 12,
        mttotal = 1 << 13,
        mtused = 1 << 14
    }
    */

    /// <summary>State filter of the asset list (FormP_Items filter panel): all, active (TSTATE 0 or 2), errors (TSTATE 4).</summary>
    public enum EFilterState
    {
        all = 0,
        active = 1,
        error = 2
    }

    /// <summary>Key/text pair for combo box data sources (Int16 key).</summary>
    public class MyListItemInt16
    {
        public Int16 Key { get; set; } = 0;
        public string Val { get; set; } = null;

        public MyListItemInt16(Int16 key, string val)
        {
            Key = key;
            Val = val;
        }
    }

    /// <summary>Key/text pair for combo box data sources (int key).</summary>
    public class MyListItemInt
    {
        public int Key { get; set; } = 0;
        public string Val { get; set; } = null;

        public MyListItemInt(int key, string val)
        {
            Key = key;
            Val = val;
        }
    }

    /// <summary>Key/text pair for combo box data sources (nullable int key).</summary>
    public class MyListItemIntN
    {
        public int? Key { get; set; } = 0;
        public string Val { get; set; } = null;

        public MyListItemIntN(int? key, string val)
        {
            Key = key;
            Val = val;
        }
    }
    /// <summary>Display texts and editing rules for the fixed-asset event kinds and states.</summary>
    public static class SomeDataDefs
    {
        /// <summary>All 15 column flags set. Not used.</summary>
        public const EChColInd ChColIndAll = (EChColInd)((1 << 15) - 1);

        /// <summary>Items of the state filter column (EFilterState values).</summary>
        public static List<MyListItemInt> FilterList = MakeListB("0", "Visi", "1", "Aktīvie", "2", "Kļūdas");

        /// <summary>Short code of the event kind (as in P_EVENTS.CODE); used in CheckItem error texts.</summary>
        public static string ToMyString(this EEvent ev)
        {
            switch (ev)
            {
                case EEvent.error: return "kļūda";
                case EEvent.nenoteikts: return "nenoteikts";
                case EEvent.pienuzsk: return "pieņ.uzsk";
                case EEvent.iegeks: return "iegeks";
                case EEvent.ieg: return "ieg";
                case EEvent.izv: return "izv";
                case EEvent.eks: return "eks";
                case EEvent.vieta: return "vieta";
                case EEvent.parvert: return "parvert";
                case EEvent.rekat: return "rekat";
                case EEvent.kapit: return "kapit";
                case EEvent.nelieto: return "nelieto";
                case EEvent.lieto: return "lieto";
                case EEvent.likvid: return "likvid";
                case EEvent.noliet: return "noliet";
                case EEvent.apr: return "apr";
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        /// <summary>Event kind in words; the default description of a new event row and of report rows.</summary>
        public static string ToMyStringFull(this EEvent ev)
        {
            switch (ev)
            {
                case EEvent.error: return "kļūda";
                case EEvent.nenoteikts: return "?";
                case EEvent.pienuzsk: return "pieņemts uzskaitē";
                case EEvent.iegeks: return "iegāde";
                case EEvent.ieg: return "iegāde";
                case EEvent.izv: return "izveide";
                case EEvent.eks: return "nodots ekspluatācijā";
                case EEvent.vieta: return "pārvietots";
                case EEvent.parvert: return "pārvērtēšana";
                case EEvent.rekat: return "kategorijas maiņa";
                case EEvent.kapit: return "kapitālremonts";
                case EEvent.nelieto: return "pārtrauc lietošanu";
                case EEvent.lieto: return "atsāk lietošanau";  // sic ("lietošanu")
                case EEvent.likvid: return "likvidēts";
                case EEvent.noliet: return "nolietojums";
                case EEvent.apr: return "aprēķins";
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        /// <summary>State text shown in the asset list's state column.</summary>
        public static string ToMyString(this EState est)
        {
            switch (est)
            {
                case EState.Error: return "Kļūda";
                case EState.OK: return "OK";
                case EState.OldDate: return "Pirms dat.";
                case EState.Liquidated: return "Izslēgts";
                case EState.NotUsed: return "Nelieto";
            }
            throw new Exception("Bad case.");
        }

        /// <summary>True if <paramref name="ev"/> is one of <paramref name="evs"/>.</summary>
        public static bool IsIn(this EEvent ev, params EEvent[] evs)
        {
            if (evs == null)
                throw new ArgumentNullException();
            return evs.Contains(ev);
        }

        /// <summary>
        /// The value columns the user may edit for an event kind. The asset form refuses edits of other columns
        /// (FormP_Items.dgvEvents_CellBeginEdit, sgrEvents_EditStarting), and FullCalc overwrites the columns an event
        /// doesn't own with the asset's current values (categories, place, department, sale value, MT_TOTAL), so an
        /// event changes only what its kind is about. VALUE_0 / DEPREC_0 / TAX_VAL / TAX_VAL_LEFT are entered only for
        /// pienuzsk (opening values of an existing asset); all other kinds work with the changes VALUE_C / DEPREC_C.
        /// </summary>
        public static EChColInd GetEditableFields(EEvent ev)
        {
            switch (ev)
            {
                case EEvent.error: return EChColInd.none;
                case EEvent.nenoteikts: return EChColInd.none;

                case EEvent.pienuzsk:
                    return
                        EChColInd.cat1 |
                        EChColInd.catd |
                        EChColInd.catt |
                        EChColInd.place |
                        EChColInd.department |
                        EChColInd.value0 |
                        EChColInd.deprec0 |
                        EChColInd.sellvalue |
                        EChColInd.taxvalue | 
                        EChColInd.taxvalueleft;  // MT_USED is not entered: RecalcA derives it from DEPREC_0 and the monthly amount

                // acquired and put into use: the value (and accumulated depreciation, if bought used) is entered as a change
                case EEvent.iegeks:
                    return
                        EChColInd.cat1 |
                        EChColInd.catd |
                        EChColInd.catt |
                        EChColInd.place |
                        EChColInd.department |
                        EChColInd.valuec |
                        EChColInd.deprecc |
                        EChColInd.sellvalue;

                case EEvent.ieg:
                case EEvent.izv:
                    return
                        EChColInd.cat1 |
                        EChColInd.catd |
                        EChColInd.catt |
                        EChColInd.valuec;

                case EEvent.eks:
                    return
                        EChColInd.cat1 |
                        EChColInd.catd |
                        EChColInd.catt |
                        EChColInd.place |
                        EChColInd.department;

                case EEvent.vieta:
                    return
                        EChColInd.place |
                        EChColInd.department;

                case EEvent.parvert:
                case EEvent.kapit:
                    return
                        EChColInd.valuec |
                        EChColInd.deprecc |
                        EChColInd.sellvalue;

                case EEvent.rekat:
                    return
                        EChColInd.cat1 |
                        EChColInd.catd |
                        EChColInd.catt;

                case EEvent.nelieto:
                case EEvent.lieto:
                case EEvent.noliet:
                case EEvent.apr:
                    return EChColInd.none;

                // disposal: the user enters the removal as negative VALUE_C / DEPREC_C (nothing fills them in)
                case EEvent.likvid:
                    return
                        EChColInd.valuec |
                        EChColInd.deprecc |
                        EChColInd.sellvalue;

                default:
                    throw new ArgumentOutOfRangeException();
            }

        }


        /// <summary>Builds key/text pairs from alternating "key", "text" strings (Int16 keys).</summary>
        public static List<MyListItemInt16> MakeListA(params string[] data)
        {
            return MakeListA1(data);
        }

        /// <summary>As MakeListA; an odd or empty array gives an empty list.</summary>
        public static List<MyListItemInt16> MakeListA1(string[] data)
        {
            var list = new List<MyListItemInt16>();
            if (data == null || data.Length == 0 || data.Length % 2 == 1) return list;
            for (int i = 0; i < data.Length; i += 2)
            {
                Int16 k = Int16.Parse(data[i]);
                list.Add(new MyListItemInt16(k, data[i + 1]));
            }
            return list;
        }

        /// <summary>Builds key/text pairs from alternating "key", "text" strings (int keys).</summary>
        public static List<MyListItemInt> MakeListB(params string[] data)
        {
            return MakeListB1(data);
        }

        /// <summary>As MakeListB; an odd or empty array gives an empty list.</summary>
        public static List<MyListItemInt> MakeListB1(string[] data)
        {
            var list = new List<MyListItemInt>();
            if (data == null || data.Length == 0 || data.Length % 2 == 1) return list;
            for (int i = 0; i < data.Length; i += 2)
            {
                int k = int.Parse(data[i]);
                list.Add(new MyListItemInt(k, data[i + 1]));
            }
            return list;
        }

    }


}
