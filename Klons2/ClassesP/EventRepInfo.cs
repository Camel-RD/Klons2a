using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsF.Classes;

namespace KlonsP.Classes
{
    /// <summary>
    /// An event or calculation point as a report row: adds the asset's number and name, the codes of its categories,
    /// department and place (S* fields), and the same codes rearranged in the report's grouping order (R* fields,
    /// RCat1 = first grouping level). Report_Movement sums these rows into groups and totals (Add); the sort order
    /// (CompareTo) is by the R* fields, then by asset number. Also the row type of the per-asset statements, asset cards
    /// and tax card (ItemInfo.MakeReport_YR, _YR2, MakeReportYrMerged, GetEventRepList) and, through the movement
    /// report, of FormP_TaxDeprecYR.
    /// </summary>
    public class EventRepInfo : EventInfo, IComparable<EventRepInfo>, IComparable
    {
        // Field index: 0 = category (CAT1), 1 = depreciation category (CATD), 2 = tax category (CATT), 3 = department,
        // 4 = place. FieldSortOrder[field] = its grouping level (0 = first), or -1 if the report doesn't group by it.
        private static int[] defaultFieldSortOrder = new[] { 0, 1, 2, 3, 4 };

        public string RegNr { get; set; } = null;  // asset number (P_ITEMS.REG_NR); "KOPĀ" in the total row
        public string Name { get; set; } = null;  // asset name, the description of a group's code, or "Kopsumma" in the total row

        public string SCat1 { get; set; } = null;  // codes of category, depreciation category, tax category, department, place
        public string SCatD { get; set; } = null;
        public string SCatT { get; set; } = null;
        public string SDepartment { get; set; } = null;
        public string SPlace { get; set; } = null;

        public string RCat1 { get; set; } = null;  // the codes by grouping level (filled by SetRFields)
        public string RCat2 { get; set; } = null;
        public string RCat3 { get; set; } = null;
        public string RCat4 { get; set; } = null;
        public string RCat5 { get; set; } = null;

        public int CountAtEnd = 0;  // assets still on the books at the period end (State OK or NotUsed: in use, suspended, or acquired but not yet in use); set only by MakeGroupReport

        public int[] FieldSortOrder = defaultFieldSortOrder;

        public bool IsTotal { get; set; } = false;  // total / subtotal row

        /// <summary>EventInfo0.Add plus the asset count.</summary>
        public override void Add(EventInfo0 ev)
        {
            base.Add(ev);
            var evr = ev as EventRepInfo;
            if (evr == null) return;
            CountAtEnd += evr.CountAtEnd;
        }

        /// <summary>Code at grouping level <paramref name="k"/>.</summary>
        public string GetRField(int k)
        {
            switch (k)
            {
                case 0: return RCat1;
                case 1: return RCat2;
                case 2: return RCat3;
                case 3: return RCat4;
                case 4: return RCat5;
            }
            throw new ArgumentOutOfRangeException();
        }

        /// <summary>Code of field <paramref name="k"/> (0 category ... 4 place).</summary>
        public string GetSField(int k)
        {
            switch (k)
            {
                case 0: return SCat1;
                case 1: return SCatD;
                case 2: return SCatT;
                case 3: return SDepartment;
                case 4: return SPlace;
            }
            throw new ArgumentOutOfRangeException();
        }

        /// <summary>Sets the ID of field <paramref name="k"/>.</summary>
        public void SetFieldId(int k, int val)
        {
            switch (k)
            {
                case 0: Cat1 = val; return;
                case 1: CatD = val; return;
                case 2: CatT = val; return;
                case 3: Department = val; return;
                case 4: Place = val; return;
            }
            throw new ArgumentOutOfRangeException();
        }

        /// <summary>Sets the code of field <paramref name="k"/>.</summary>
        public void SetSField(int k, string val)
        {
            switch (k)
            {
                case 0: SCat1 = val; return;
                case 1: SCatD = val; return;
                case 2: SCatT = val; return;
                case 3: SDepartment = val; return;
                case 4: SPlace = val; return;
            }
            throw new ArgumentOutOfRangeException();
        }

        /// <summary>Sets the code at grouping level <paramref name="k"/>.</summary>
        public void SetRField(int k, string val)
        {
            switch (k)
            {
                case 0: RCat1 = val; return;
                case 1: RCat2 = val; return;
                case 2: RCat3 = val; return;
                case 3: RCat4 = val; return;
                case 4: RCat5 = val; return;
            }
            throw new ArgumentOutOfRangeException();
        }


        /// <summary>Looks up the codes of the row's category, depreciation category, tax category, department and place.</summary>
        public void SetSFields()
        {
            SCat1 = MyData.DataSetKlonsP.CAT1.FindByID(Cat1).CODE;
            SCatD = MyData.DataSetKlonsP.CATD.FindByID(CatD).CODE;
            SCatT = MyData.DataSetKlonsP.CATT.FindByID(CatT).CODE;
            SDepartment = MyData.DataSetKlonsP.DEPARTMENTS.FindByID(Department).CODE;
            SPlace = MyData.DataSetKlonsP.PLACES.FindByID(Place).CODE;
        }

        /// <summary>Clears the codes of fields the report doesn't group by, so they don't split the groups.</summary>
        public void SetSFieldsIgnore()
        {
            if (FieldSortOrder[0] == -1) SCat1 = null;
            if (FieldSortOrder[1] == -1) SCatD = null;
            if (FieldSortOrder[2] == -1) SCatT = null;
            if (FieldSortOrder[3] == -1) SDepartment = null;
            if (FieldSortOrder[4] == -1) SPlace = null;
        }

        /// <summary>Puts each grouped field's code at its grouping level (R* fields).</summary>
        public void SetRFields()
        {

            for (int i = 0; i < 5; i++)
                SetRField(i, null);

            for (int i = 0; i < 5; i++)
            {
                int k = FieldSortOrder[i];
                if (k < 0) continue;
                var sval = GetSField(i);
                SetRField(k, sval);
            }
        }

        /// <summary>Clears the fields except CountAtEnd, IsTotal and FieldSortOrder; not called by the module.</summary>
        public override void Reset()
        {
            base.Reset();
            RegNr = null;
            Name = null;

            SCat1 = null;
            SCatD = null;
            SCatT = null;
            SDepartment = null;
            SPlace = null;

            RCat1 = null;
            RCat2 = null;
            RCat3 = null;
            RCat4 = null;
            RCat5 = null;
            TaxValLeft0 = 0.0M;
        }

        /// <summary>Description (DESCR) of field <paramref name="k"/>'s code.</summary>
        public string GetDescr(int k)
        {
            switch (k)
            {
                case 0: return MyData.DataSetKlonsP.CAT1.FindByID(Cat1).DESCR;
                case 1: return MyData.DataSetKlonsP.CATD.FindByID(CatD).DESCR;
                case 2: return MyData.DataSetKlonsP.CATT.FindByID(CatT).DESCR;
                case 3: return MyData.DataSetKlonsP.DEPARTMENTS.FindByID(Department).DESCR;
                case 4: return MyData.DataSetKlonsP.PLACES.FindByID(Place).DESCR;
            }
            return null;
        }

        /// <summary>Uses the description of field <paramref name="k"/> as the row name (group rows).</summary>
        public void SetName1(int k)
        {
            Name = GetDescr(k);
        }

        /// <summary>Order of the ungrouped report sorted by groups: grouping-level codes, then asset number.</summary>
        int IComparable<EventRepInfo>.CompareTo(EventRepInfo other)
        {
            if (other == null)
                throw new ArgumentNullException();

            for (int i = 0; i < 5; i++)
            {
                var sval1 = GetRField(i);
                var sval2 = other.GetRField(i);
                var k = string.Compare(sval1, sval2);
                if (k != 0) return k;
            }
            return string.Compare(RegNr, other.RegNr);
        }

        /// <summary>Non-generic form of the comparison above (List.Sort).</summary>
        int IComparable.CompareTo(object obj)
        {
            var cp = this as IComparable<EventRepInfo>;
            return cp.CompareTo(obj as EventRepInfo);
        }


    }


}
