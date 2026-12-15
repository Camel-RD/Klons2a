using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Data;
using KlonsF.Classes;

namespace KlonsF.Classes
{
    /// <summary>
    /// Finance helpers shared by forms and reports: name look-ups for posting dimensions, VAT code
    /// properties, the unit-in-description convention for product postings, and assignment of real IDs and
    /// posting numbers to new rows just before they are saved.
    /// </summary>
    public static class DataTasksF
    {
        public static KlonsData MyData => KlonsData.St;




        // Name look-ups in the in-memory code lists loaded at login (DataLoader.LoadSomeData); null for an unknown code.
        // Used for grid tool tips and report headers.

        /// <summary>Name of a balance / cash-flow account (chart of accounts F_ACP21; dimensions 1 and 2).</summary>
        public static string GetAcName(string ac)
        {
            var dr = MyData.DataSetKlonsF.AcP21.FindByAC(ac);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Name of an IIN journal code (F_ACP23; dimension 3, e.g. NIE, NIZ, KA).</summary>
        public static string GetAc3Name(string ac)
        {
            var dr = MyData.DataSetKlonsF.Acp23.FindByidx(ac);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Name of a product / sector (F_ACP24; dimension 4).</summary>
        public static string GetAc4Name(string ac)
        {
            var dr = MyData.DataSetKlonsF.AcP24.FindByidx(ac);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Name of a VAT code as shown for dimension 5 (F_ACP25, the pick list; the full VAT catalogue is F_ACPVN).</summary>
        public static string GetAc5Name(string ac)
        {
            var dr = MyData.DataSetKlonsF.Acp25.FindByidx(ac);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Partner name (F_PERSONS) by its CLID.</summary>
        public static string GetClName(string cl)
        {
            var dr = MyData.DataSetKlonsF.Persons.FindByClId(cl);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Document type name (F_DOCTYP).</summary>
        public static string GetDocTypName(string dt)
        {
            var dr = MyData.DataSetKlonsF.DocTyp.FindByid(dt);
            if (dr == null) return null;
            return dr.Name;
        }
        /// <summary>Bank name (F_BANKS) by bank code.</summary>
        public static string GetBankName(string bankid)
        {
            var dr = MyData.DataSetKlonsF.Banks.FindById(bankid);
            if (dr == null) return null;
            return dr.Name;
        }

        /// <summary>Product row (unit, price) for a dimension-4 code; null for an empty or unknown code.</summary>
        public static klonsDataSet.AcP24Row GetAcP24Row(string ac4)
        {
            if (string.IsNullOrEmpty(ac4)) return null;
            return MyData.DataSetKlonsF.AcP24.FindByidx(ac4);
        }

        /// <summary>
        /// Product postings store the unit of measure at the start of the posting text, separated by '~'
        /// ("kg~Potatoes"); waybill printing splits it off again. Returns the text after '~' (null if only a
        /// unit is present) or the whole text when there is no unit.
        /// </summary>
        public static string RemoveUnitFromDescr(string descr)
        {
            if (string.IsNullOrEmpty(descr))
                return descr;
            int k = descr.IndexOf('~');
            if (k == -1) return descr;
            if (k == descr.Length - 1) return null;
            return descr.Substring(k + 1);
        }
        /// <summary>Replaces (or removes, if <paramref name="unit"/> is empty) the "unit~" prefix of a posting text.</summary>
        public static string SetUnitInDescr(string descr, string unit)
        {
            descr = RemoveUnitFromDescr(descr);
            if (string.IsNullOrEmpty(unit)) return descr;
            if (string.IsNullOrEmpty(descr))
            {
                return unit + "~";
            }
            return unit + "~" + descr;
        }

        #region **************  PVN ****************
        // VAT code properties come from the full catalogue F_ACPVN (AcPVN):
        //   t   = rate in percent; 1 is a placeholder for codes whose rate depends on the transaction date
        //   pz1 = VAT return line or annex type the code reports to ('41', '42.1', '481', 'A', 'G', 'R7' …)
        //   pz3 = report group; the VAT reports select by it. Template groups: 1 supplies (net), 2 output VAT,
        //         3 VAT on supplies abroad (K107), 4 input VAT, 5 reverse-charge purchase VAT, 6 input VAT on EU
        //         acquisitions, 8 purchases (net; also the timber supply K046),
        //         9 non-VAT costs and aux 5xx codes, 10 budget payments (Axx), 12 EU acquisitions (net),
        //         13 output VAT on EU acquisitions, 71/72 EU supplies of goods/services, 0 everything else
        //         (0 % and exempt supplies, exports, codes that no report uses)
        //   pz4 = 1: the annexes always list the document individually, whatever its amount (reverse charge …)
        //   pz5 = VAT-amount type: 0/null = not a VAT amount (net amounts, aux codes),
        //         1 = VAT at the code's own rate t, 2/3 = VAT at the standard rate valid on the date
        //         (2 is used for self-assessed VAT – reverse charge, EU acquisitions – and for the output-VAT codes
        //         of reverse-charge supplies B11, B13, D11, D13, M11, G11, K108, K109, and 211 (VAT on services received))


        /// <summary>VAT catalogue row (F_ACPVN) of a code; null for an empty or unknown code.</summary>
        public static klonsDataSet.AcPVNRow GetPVNrow(string ac5)
        {
            if (string.IsNullOrEmpty(ac5)) return null;
            return MyData.DataSetKlonsF.AcPVN.FindByid(ac5);
        }

        /// <summary>Report group (pz3) of a VAT code, or -1 for an unknown code.</summary>
        public static int AcPVNPz3(string id)
        {
            klonsDataSet.AcPVNRow dr = MyData.DataSetKlonsF.AcPVN.FindByid(id);
            if (dr == null) return -1;
            return dr.pz3;
        }

        /// <summary>VAT-amount type (pz5) of a code: -1 unknown code, 0 not a VAT amount, &gt;0 a VAT amount.</summary>
        public static int GetPVNTyp(string ac5)
        {
            klonsDataSet.AcPVNRow dr = GetPVNrow(ac5);
            if (dr == null) return -1;
            if (dr.Ispz5Null()) return 0;
            return dr.pz5;
        }

        /// <summary>Nominal rate t of a VAT code (0 when its type pz5 is not set, -1 for an unknown code). Ignores the date – see GetPVNRateA.</summary>
        public static int GetPVNRate(string ac5)
        {
            klonsDataSet.AcPVNRow dr = GetPVNrow(ac5);
            if (dr == null) return -1;
            if (dr.Ispz5Null()) return 0;
            return (int)dr.t;
        }

        /// <summary>
        /// True if postings with this code are VAT amounts (pz5 &gt; 0): they make up the document VAT total, and
        /// the split patterns in Form_Docs look for exactly one such posting.
        /// </summary>
        public static bool IsPVN(string ac5)
        {
            int k = GetPVNTyp(ac5);
            return k > 0;
        }

        /// <summary>
        /// True for ordinary VAT-amount codes (types 1 and 3). In the Form_Docs split they mean "the typed total
        /// includes VAT": net = total / (1 + rate). Type 2 (self-assessed VAT) takes the other branch, VAT = total × rate,
        /// is not split by the 50 % pattern and is left out of the document total (GetDocSums2).
        /// </summary>
        public static bool IsGoodPVN(string ac5)
        {
            int k = GetPVNTyp(ac5);
            return k == 1 || k == 3;
        }

        /// <summary>
        /// Net-amount kind of a VAT code, catalogue flag F_ACPVN.PZ6 (DB version 052): 1 = sales (income: domestic
        /// supplies at any rate, 0 %, exempt, EU and export supplies: 1xx, K04x, K05x, B01, B03, D01, D03, M01, G01),
        /// 2 = purchases (expenses: 4xx, 13x, 341, B02, B04, D02, D04, M02, G02, K06x, K07x, K08, K09), 0 = neither (VAT
        /// amounts, budget payments …), -1 for an empty or unknown code. Either kind can be on either side of a posting
        /// (a sale return puts the income on the debit side).
        /// </summary>
        public static int GetNetAmountKind(string ac5)
        {
            klonsDataSet.AcPVNRow dr = GetPVNrow(ac5);
            if (dr == null) return -1;
            if (dr.Ispz6Null()) return 0;
            return dr.pz6;
        }

        /// <summary>True for a sales (income) net-amount code (PZ6 = 1): required on income accounts (Form_Docs rule 7).</summary>
        public static bool IsIenemumi(string ac5)
        {
            return GetNetAmountKind(ac5) == 1;
        }

        /// <summary>True for a net-amount code of a sale or purchase (PZ6 1 or 2): refused on the VAT account 5731.</summary>
        public static bool IsNetAmountCode(string ac5)
        {
            int k = GetNetAmountKind(ac5);
            return k == 1 || k == 2;
        }
        /// <summary>
        /// VAT rate (percent) to use for a VAT code on a given date when splitting a document total into net
        /// and VAT. Type-1 codes (and any type above 3) use their own rate. Types 2 and 3 (reverse charge, EU
        /// acquisitions, timber, construction …) use their own rate too when it is a real one (T > 1, e.g. 232 = 5 %);
        /// the rate-agnostic ones (T = 1) get the Latvian standard rate in force on the date: 21% until 2010 (18% before
        /// 2009 is not handled), 22% from 2011 to 30 June 2012, 21% from 1 July 2012.
        /// </summary>
        public static int GetPVNRateA(string ac5, DateTime date)
        {
            klonsDataSet.AcPVNRow dr = GetPVNrow(ac5);
            if (dr == null) return 0;
            int k = dr.Ispz5Null() ? -1 : dr.pz5;
            if (k < 1) return 0;
            if (k > 3 || k == 1) return dr.IstNull() ? 0 : (int)dr.t;
            if (k == 2 || k == 3)
            {
                if (!dr.IstNull() && dr.t > 1) return (int)dr.t;
                if (date < new DateTime(2011, 1, 1))
                {
                    return 21;
                }
                else if (date < new DateTime(2012, 7, 1))
                {
                    return 22;
                }
                else
                {
                    return 21;
                }
            }
            return 0;
        }
        #endregion

        /// <summary>Copies one journal document into the report table TRepOPSd (used to print a single document).</summary>
        public static bool AddDocsRowToTRepOPSd(int docid)
        {
            var row = MyData.DataSetKlonsF.OPSd.FindByid(docid);
            if (row == null) return false;
            var row2 = MyData.DataSetKlonsFRep.TRepOPSd.NewTRepOPSdRow();
            row2.id = row.id;
            row2.ZNR = row.ZNR;
            row2.NrX = row.NrX;
            row2.Dete = row.Dete;
            row2.DocTyp = row.DocTyp;
            row2.DocSt = row.DocSt;
            row2.DocNr = row.DocNr;
            row2.ClId = row.ClId;
            row2.ClId2 = row.ClId2;
            row2.Descr = row.Descr;
            row2.Summ = row.Summ;
            row2.PVN = row.PVN;
            row2["DT2"] = row["DT2"];
            MyData.DataSetKlonsFRep.TRepOPSd.Rows.Add(row2);
            return true;
        }




        /// <summary>
        /// Called just before saving: new rows carry negative temporary IDs (DataSet AutoIncrement −1, −2, …).
        /// Each one is replaced by a real ID from the table's database generator, so child rows that point to it
        /// (DataSet relation OPSd→OPS has UpdateRule = Cascade) are saved with the final key. New documents also
        /// get their yearly posting number here.
        /// </summary>
        public static void SetNewIDs(MyAdapterManager adaptermanager)
        {
            if (adaptermanager.TableNames == null) return;
            SetNewIDs(adaptermanager.TableNames);
            if (adaptermanager.TableNames.Contains("OPSd"))
            {
                SetNewOPSdZNR();
            }
        }

        /// <summary>
        /// Replaces temporary IDs in the named DataTables (names as in SetNewIds_List; unknown names are skipped).
        /// Reached through SetNewIDs(MyAdapterManager) from the forms that save finance tables (journal, payment
        /// batches and accounts, balance-sheet formulas …).
        /// </summary>
        public static void SetNewIDs(params string[] tablenames)
        {
            if (SetNewIds_List == null || SetNewIds_List.Count == 0) Make_SetNewIDs_List();
            foreach (var tablename in tablenames)
            {
                if (tablename == null) continue;
                var list_item = SetNewIds_List.Find(x => x.Name == tablename);
                if (list_item == null) continue;
                SetNewIDs(list_item.func_gettable, list_item.func_getidfunc, list_item.idcolumnname);
            }
        }

        /// <summary>Table name → Queries-adapter method that returns the next generator value for that table.</summary>
        public static void Make_SetNewIDs_List()
        {
            void Add_SetNewIDsItem(
                string name,
                Func<klonsDataSet, DataTable> func_gettable,
                Func<KlonsF.DataSets.klonsDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc,
                string idcolumnname = "ID")
            {
                var new_item = new SetNewIds_ListItemF()
                {
                    Name = name,
                    func_gettable = func_gettable,
                    func_getidfunc = func_getidfunc,
                    idcolumnname = idcolumnname
                };
                SetNewIds_List.Add(new_item);
            }

            Add_SetNewIDsItem("OPSd", x => x.OPSd, x => x.SP_OPSD_ID);
            Add_SetNewIDsItem("OPS", x => x.OPS, x => x.SP_OPS_ID);
            Add_SetNewIDsItem("Bal0", x => x.Bal0, x => x.SP_BAL0_ID);
            Add_SetNewIDsItem("BalA2", x => x.BalA2, x => x.SP_BALA2_ID);
            Add_SetNewIDsItem("BalA3", x => x.BalA3, x => x.SP_BALA3_ID);
            Add_SetNewIDsItem("DOCS0", x => x.DOCS0, x => x.SP_DOCS0_ID);
            Add_SetNewIDsItem("F_PMT_ACCOUNTS", x => x.F_PMT_ACCOUNTS, x => x.SP_F_GEN_PMT_ACCOUNTS_ID);
            Add_SetNewIDsItem("F_PMT_MSG", x => x.F_PMT_MSG, x => x.SP_F_GEN_PMT_MSG_ID);
            Add_SetNewIDsItem("F_PMT_TRFTRX", x => x.F_PMT_TRFTRX, x => x.SP_F_GEN_PMT_TRFTRX_ID);
        }

        // One registered table: DataSet table name, table selector, generator call, key column.
        class SetNewIds_ListItemF
        {
            public string Name;
            public Func<klonsDataSet, DataTable> func_gettable;
            public Func<KlonsF.DataSets.klonsDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc;
            public string idcolumnname = "ID";
        }

        static List<SetNewIds_ListItemF> SetNewIds_List = new List<SetNewIds_ListItemF>();


        /// <summary>
        /// Gives every new row with a negative key a value from the table's generator procedure (one round trip per row).
        /// Rows that already have a real key (e.g. assigned by a form's own MyBeforeRowInsert handler) are left alone.
        /// </summary>
        private static void SetNewIDs(
            Func<klonsDataSet, DataTable> func_gettable,
            Func<KlonsF.DataSets.klonsDataSetTableAdapters.QueriesTableAdapter, Func<object>> func_getidfunc,
            string idcolumnname = "ID")
        {
            var table = func_gettable(MyData.DataSetKlonsF);
            var drs = DataSetHelper.GetNewRows(table);
            var adapter = func_getidfunc(MyData.KlonsFQueriesTableAdapter);
            foreach (var dr in drs)
            {
                if ((int)dr[idcolumnname] >= 0) continue;
                int new_id = (int)adapter();
                dr[idcolumnname] = new_id;
            }
        }

        /// <summary>
        /// Assigns the posting number (ZNR) – a sequence that restarts every calendar year – to new documents,
        /// and a fresh number to existing documents whose date was moved to another year. Numbers come from
        /// SP_F_OPSD_GETNEXTNRFORYEARA → _K, which takes the next value of the year's generator F_YEAR00 … F_YEAR30
        /// (2010 … 2040; the table F_OPSD_YEAR_SEQ is not used). Generators are outside transactions, so numbers are
        /// unique across users and numbers taken by a save that later fails are simply skipped. For a year outside
        /// 2010–2040 the procedure returns -1: the save stops with an error naming the date (NextZNR).
        /// </summary>
        private static int NextZNR(Func<int?, object> adapter_sp, DateTime date)
        {
            int znr = (int)adapter_sp(date.Year);
            if (znr < 0)
                throw new Exception($"Dokumenta datums {date:dd.MM.yyyy}: gads ārpus 2010–2040, dokumentam nevar piešķirt numuru.");
            return znr;
        }

        private static void SetNewOPSdZNR()
        {
            var table = MyData.DataSetKlonsF.OPSd;
            var drs = DataSetHelper.GetNewRows(table);
            var adapter_sp = MyData.KlonsFQueriesTableAdapter.SP_OPSD_GETNEXTNRFORYEARA;
            foreach (var dr in drs)
            {
                var dr_opsd = (klonsDataSet.OPSdRow)dr;
                dr_opsd.ZNR = NextZNR(adapter_sp, dr_opsd.Dete);
            }
            drs = DataSetHelper.GetUpdatedRows(table);
            foreach (var dr in drs)
            {
                var dr_opsd = (klonsDataSet.OPSdRow)dr;
                if (dr_opsd.HasVersion(DataRowVersion.Original))  // a saved document moved to another year gets a number of the new year; its old number is not reused
                {
                    var dt_current = dr_opsd.Dete;
                    var dt_original = (DateTime)dr["Dete", DataRowVersion.Original];
                    if (dt_current.Year != dt_original.Year)
                    {
                        dr_opsd.ZNR = NextZNR(adapter_sp, dr_opsd.Dete);
                    }
                }
            }
        }

    }
}
