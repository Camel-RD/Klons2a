using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsF.DataSets.KlonsPDataSetTableAdapters;
using KlonsF.Classes;

namespace KlonsP.Classes
{
    /// <summary>Loads all fixed-asset data (code lists, assets, events, tax depreciation years) on first use of the module.</summary>
    public static class DataLoader
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// Empties all fixed-asset tables.
        /// </summary>
        public static void ClearAll()
        {
            var ds = MyData.DataSetKlonsP;
            var dsr = MyData.DataSetKlonsPRep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;

            var tables = new DataTable[] 
            {
                ds.CAT1,
                ds.CATD,
                ds.CATT,
                ds.DEPARTMENTS,
                ds.PLACES,
                ds.EVENTS,
                ds.ITEMS,
                ds.ITEMS_EVENTS,
                ds.TAXDEPRECYEAR
            };

            try
            {
                foreach (var t in tables)
                    t.Clear();
            }
            finally
            {
                ds.EnforceConstraints = true;
                dsr.EnforceConstraints = true;
            }
        }

        /// <summary>
        /// Loads every fixed-asset table in full, with constraints off during the load (switched back on in finally).
        /// </summary>
        public static bool FillAll()
        {
            var ds = MyData.DataSetKlonsP;
            var dsr = MyData.DataSetKlonsPRep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;

            var tables = new DataTable[]
            {
                ds.CAT1,
                ds.CATD,
                ds.CATT,
                ds.DEPARTMENTS,
                ds.PLACES,
                ds.EVENTS,
                ds.ITEMS,
                ds.ITEMS_EVENTS,
                ds.TAXDEPRECYEAR
            };

            try
            {
                foreach (var t in tables)
                    MyData.FillTable(t);
            }
            finally
            {
                ds.EnforceConstraints = true;
                dsr.EnforceConstraints = true;
            }

            return true;
        }

        /// <summary>
        /// Reload with the error shown as a constraint report. Not called anywhere: the main form uses CheckData.
        /// </summary>
        public static bool LoadSomeData()
        {
            try
            {
                ClearAll();
                return FillAll();
            }
            catch (Exception e)
            {
                var de = new DetailedConstraintException2(e.Message, MyData.DataSetKlonsP);
                Form_Error.ShowException(de);
                return false;
            }
        }

        /// <summary>
        /// First use of a fixed-asset menu (Form_Main.CheckDataP): loads everything unless the categories are already
        /// loaded. A load error is not caught here.
        /// </summary>
        public static bool CheckData()
        {
            if (HasData()) return true;
            ClearAll();
            return FillAll();
        }

        public static bool HasData()
        {
            var ds = MyData.DataSetKlonsP;
            return ds.CAT1.Count > 0;
        }

    }
}