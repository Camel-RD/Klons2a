using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsP.Classes;

namespace KlonsP.Classes
{
    /// <summary>
    /// An asset with display texts ("code: description") for the asset card and list reports (FormP_Items print menus).
    /// </summary>
    public class ItemRepInfo : ItemInfo
    {
        public string SCat1 { get; set; } = null;
        public string SCatD { get; set; } = null;
        public string SCatT { get; set; } = null;
        public string SDepartment { get; set; } = null;
        public string SPlace { get; set; } = null;

        /// <summary>
        /// Disposal date as text; empty while the asset is not disposed (DateLiq = DateTime.MaxValue).
        /// </summary>
        public string SDateLiq
        {
            get
            {
                if (DateLiq == DateTime.MaxValue) return "";
                return Utils.DateToString(DateLiq);
            }
        }

        /// <summary>
        /// Fills the display texts of category, depreciation and tax categories, department and place from their IDs.
        /// </summary>
        public void SetSFields()
        {
            var drcat1 = MyData.DataSetKlonsP.CAT1.FindByID(Cat1);
            SCat1 = drcat1.CODE + ": " + drcat1.DESCR.Nz();

            var drcatd = MyData.DataSetKlonsP.CATD.FindByID(CatD);
            SCatD = drcatd.CODE + ": " + drcatd.DESCR.Nz();

            var drcatt = MyData.DataSetKlonsP.CATT.FindByID(CatT);
            SCatT = drcatt.CODE + ": " + drcatt.DESCR.Nz();

            var drdep = MyData.DataSetKlonsP.DEPARTMENTS.FindByID(Department);
            SDepartment = drdep.CODE + ": " + drdep.DESCR.Nz();

            var drplace = MyData.DataSetKlonsP.PLACES.FindByID(Place);
            SPlace = drplace.CODE + ": " + drplace.DESCR.Nz();
        }

        public void FormatDescr()
        {
            foreach(var ev in Events2)
            {
                ev.Descr = ev.Descr.Nz();
            }
        }
    }
}
