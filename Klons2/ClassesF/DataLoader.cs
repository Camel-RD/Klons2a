using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsF.DataSets.klonsDataSetTableAdapters;
using KlonsF.Classes;

namespace KlonsF.ClassesF
{
    /// <summary>
    /// Loads finance code lists into <c>KlonsData.DataSetKlonsF</c> after login and on "reload data".
    /// Only master data is loaded here (chart of accounts, posting dimensions, VAT codes, document types,
    /// partners, opening balances, balance-sheet formulas, payment accounts). The journal itself (OPSd/OPS)
    /// is never loaded in full: Form_Docs and Form_OpsFilter fill it on demand by filter.
    /// </summary>
    public static class DataLoader
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// Empties all finance tables, including the journal and change logs. Constraints are switched off so
        /// parent and child tables can be cleared in any order.
        /// </summary>
        public static void ClearAll()
        {
            var ds = MyData.DataSetKlonsF;
            var dsr = MyData.DataSetKlonsFRep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;
            try
            {
                dsr.Clear();

                var tables = new DataTable[]
                {
                    ds.AcP21,
                    ds.Acp23,
                    ds.AcP24,
                    ds.Acp25,
                    ds.AcP25a,
                    ds.AcPVN,
                    ds.Bal0,
                    ds.BalA1,
                    ds.BalA2,
                    ds.BalA21,
                    ds.BalA3,
                    ds.Banks,
                    ds.Currency,
                    ds.DOCS0,
                    ds.DocTyp,
                    ds.DocTypA,
                    ds.DocTypB,
                    ds.LogX,
                    ds.LOPS,
                    ds.LOPSD,
                    ds.LXOP,
                    ds.OPS,
                    ds.OPSd,
                    ds.Persons,
                    ds.PersonTyp,
                    ds.F_PMT_TRFTRX,
                    ds.F_PMT_MSG,
                    ds.F_PMT_ACCOUNTS
                };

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
        /// Fills all finance master-data tables. Constraints are off during the fill because the tables reference
        /// each other (e.g. Bal0 → AcP21/Persons) and fill order would otherwise matter; re-enabling them at the end
        /// validates everything at once (also after a failed fill, so the DataSet never stays unchecked).
        /// </summary>
        public static bool FillAll()
        {
            var ds = MyData.DataSetKlonsF;
            var dsr = MyData.DataSetKlonsFRep;
            ds.EnforceConstraints = false;
            dsr.EnforceConstraints = false;
            try
            {
                // The 20 tables loaded at database open. Everything a finance form needs for look-ups, combo boxes
                // and posting validation must be here: chart of accounts and posting dimensions (AcP21, Acp23, AcP24,
                // Acp25, AcP25a), VAT catalogue, opening balances, balance-sheet layout, banks, currency rates,
                // unpaid invoices at start, document types/groups, partners and the company's payment accounts.
                // Journal (OPSd/OPS), change logs and payment batches are deliberately absent – they are loaded by filter.
                var tables = new DataTable[]
                {
                    ds.AcP21,
                    ds.Acp23,
                    ds.AcP24,
                    ds.Acp25,
                    ds.AcP25a,
                    ds.AcPVN,
                    ds.Bal0,
                    ds.BalA1,
                    ds.BalA2,
                    ds.BalA21,
                    ds.BalA3,
                    ds.Banks,
                    ds.Currency,
                    ds.DOCS0,
                    ds.DocTyp,
                    ds.DocTypA,
                    ds.DocTypB,
                    ds.Persons,
                    ds.PersonTyp,
                    ds.F_PMT_ACCOUNTS
                };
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
        /// Runs automatically on every database open (Form_StartUp.DoConnect → KlonsData.FillBaseTables) and from
        /// System → Reload data (Form_Main). Clears the whole finance DataSet, including any journal rows a form had
        /// loaded, then fills the master data listed in <see cref="FillAll"/>. Errors are shown, not thrown.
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
                var de = new DetailedConstraintException2(e.Message, MyData.DataSetKlonsF);
                Form_Error.ShowException(de);
                return false;
            }
        }

        /// <summary>Loads master data only if it is not loaded yet (see <see cref="HasData"/>).</summary>
        public static bool CheckData()
        {
            if (HasData()) return true;
            ClearAll();
            return FillAll();
        }

        /// <summary>The VAT code catalogue is never empty in a valid database, so it serves as the "loaded" marker.</summary>
        public static bool HasData()
        {
            var ds = MyData.DataSetKlonsF;
            return ds.AcPVN.Count > 0;
        }

        private static bool DoLoadCheckErrors(Action act)
        {
            try
            {
                    act();
                    return true;
            }
            catch (ConstraintException ex)
            {
                var de = new DetailedConstraintException2(ex.Message, MyData.DataSetKlonsF);
                Form_Error.ShowException(de, "Neizdevās ielādēt datus no datu bāzes.");
                return false;
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex, "Neizdevās ielādēt datus no datu bāzes.");
                return false;
            }
        }

        /// <summary>Loads the list of payment-order batches; their transfers are loaded per batch on selection.</summary>
        public static bool LoadPmtMsgs()
        {
            var ds = MyData.DataSetKlonsF;
            ds.F_PMT_TRFTRX.Clear();
            ds.F_PMT_MSG.Clear();
            MyData.FillTable(ds.F_PMT_MSG);
            return true;
        }

        public static bool LoadPmtTrxByMsgId(int idmsg, bool clearbefore)
        {
            return DoLoadCheckErrors(() =>
            {
                LoadPmtTrxByMsgIdA(idmsg, clearbefore);
            });
        }

        public static void LoadPmtTrxByMsgIdA(int idmsg, bool clearbefore)
        {
            var ad = MyData.KlonsFTableAdapterManager.F_PMT_TRFTRXTableAdapter;
            var table = MyData.DataSetKlonsF.F_PMT_TRFTRX;
            ad.ClearBeforeFill = clearbefore;
            ad.FillBy_SP_F_PMT_TRFTRX_SEL(table, idmsg);
        }

    }
}
