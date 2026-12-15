using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Forms.VisualStyles;
using KlonsF.Classes;
using KlonsF.FormsReportParams;
using KlonsF.DataSets;
using KlonsF.DataSets.klonsDataSetTableAdapters;
using KlonsF.DataSets.klonsRepDataSetTableAdapters;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsLIB.Components;
using OPSdTableAdapter = KlonsF.DataSets.klonsDataSetTableAdapters.OPSdTableAdapter;
using NPOI.OpenXmlFormats.Dml;
using KlonsM.Classes;
using KlonsM.FormsM;

namespace KlonsF.Forms
{
    /// <summary>
    /// Document journal (Reģistri → Dokumenti): the main data-entry window of the finance module.
    /// <para>
    /// Upper grid = documents (OPSd / F_OPSD), lower grid = postings of the current document (OPS / F_OPS),
    /// bound through the OPSd→OPS DataRelation child view. Only a filtered subset of the journal is in memory:
    /// it is loaded with the posting-filter values stored in PARAMS (O* keys), which Form_OpsFilter also uses
    /// (its "Atlasīt dokumentus" refills the same shared OPSd/OPS tables while this form's rules are suspended).
    /// </para>
    /// <para>
    /// Design choice: business rules are implemented in DataTable events (ColumnChanged/RowChanged), not in grid
    /// or control events. Grid events are not a reliable basis for data rules: their order and timing depend on
    /// how the user leaves a cell or row (e.g. CellEndEdit arrives after the BindingSource position has already
    /// moved to the next row), they fire while the edited value is not yet committed to the row, and they do not
    /// fire at all for changes made by code (copy, paste, linked-document fill, pickers). DataTable events fire
    /// when a value is actually written to the row, whatever its source, so the rules cannot be bypassed. Handlers guard
    /// against re-entrancy (OPSd_Enable_SetDocSums) and can be suspended for bulk loads (detail_update_enabled).
    /// <list type="bullet">
    /// <item><see cref="OPS_ColumnChenged"/> – automatic posting correction (cash-flow account, IIN code, VAT
    /// code) according to the user's rules in Form_OpsRules (PARAMS UPR*), currency conversion and product
    /// quantity × price. Rows added in bulk with LoadDataRow (document copy) raise no ColumnChanged, so copied
    /// postings keep their dimensions as they were.</item>
    /// <item><see cref="OPSd_ColumnChenged"/> – typing a document total (Summ) or VAT splits it over the
    /// postings (net / VAT, 50% non-deductible VAT, two equal halves); document totals are otherwise always
    /// recomputed from the postings (<see cref="GetDocSums2"/>).</item>
    /// <item><see cref="dgvOps_RowValidating"/> – hard errors and soft warnings for a finished posting.</item>
    /// </list>
    /// </para>
    /// Saving (<see cref="SaveData"/>) assigns real IDs and yearly posting numbers, then writes documents and
    /// postings through the stored-procedure based adapters (optimistic concurrency + audit log).
    /// </summary>
    public partial class Form_Docs : MyFormBaseF, IMyDgvTextboxEditingControlEvents2
    {
        public Form_Docs()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            LoadColumnWidthsFromSettings();
            FormInitOnLoad();
            toolStrip1.Visible = true;
            dgvOps.DisableAllColumnSorting();
        }

        // Soft warnings collected in dgvOps_RowValidating; shown after the row is committed (RowValidated)
        // so that a warning does not block leaving the row – only real errors cancel validation.
        private string warnAfterValidation = null;

        /// <summary>
        /// Column widths come from the local Settings.xml: the versioned string format (…2 keys) wins over the old int
        /// arrays, which SaveColumnWidthsToSettings then clears (Form_Docs0 also reads ColumnWidths_Docs, see there).
        /// </summary>
        private void LoadColumnWidthsFromSettings()
        {
            int[] cw = MyData.Settings.ColumnWidths_Docs;
            string scw2 = MyData.Settings.ColumnWidths_Docs2;
            (int ver, int[] cw2) = dgvDocs.ParseColumnWidths(scw2);
            if (ver == 1 && cw2 != null && cw2.Length > 0) cw = cw2;
            if (cw.Length > 0)
            {
                dgvDocs.SetColumnWidths(cw);
            }
            cw = MyData.Settings.ColumnWidths_Ops;
            scw2 = MyData.Settings.ColumnWidths_Ops2;
            (ver, cw2) = dgvOps.ParseColumnWidths(scw2);
            if (ver == 1 && cw2 != null && cw2.Length > 0) cw = cw2;
            if (cw.Length > 0)
            {
                dgvOps.SetColumnWidths(cw);
            }
        }

        /// <summary>Stores column widths and the postings-pane height (unscaled) in the local settings.</summary>
        private void SaveColumnWidthsToSettings()
        {
            MyData.Settings.ColumnWidths_Docs = new int[0];
            MyData.Settings.ColumnWidths_Ops = new int[0];
            MyData.Settings.ColumnWidths_Docs2 = dgvDocs.GetColumnWidths2(10f, 1);
            MyData.Settings.ColumnWidths_Ops2 = dgvOps.GetColumnWidths2(10f, 1);

            int oh = splitContainer1.Height - splitContainer1.SplitterDistance;
            oh = (int)Math.Round(oh / ScaleFactor.Height, 0);
            MyData.Settings.OpsTableHeight = oh;
        }

        // Remembers which database the journal was last filled for. The journal is auto-filled on form open only
        // when the in-memory journal is empty AND the database changed since the last fill; otherwise the form
        // shows whatever the user selected last (e.g. via Form_OpsFilter). Static: survives closing the form.
        private static string LastConnectionString = null;

        private klonsDataSet MyDataSet
        {
            get { return MyData.DataSetKlonsF; }
        }

        // Opens maximised; the save button turns red when unsaved changes are already in the shared tables.
        private void FormDocs_Load(object sender, EventArgs e)
        {
            WindowState = FormWindowState.Maximized;
            CheckSave();
        }

        private void Form_Docs_Shown(object sender, EventArgs e)
        {
            CheckSplitDistance();
        }

        /// <summary>Restores the height of the postings pane saved by SaveColumnWidthsToSettings.</summary>
        private void CheckSplitDistance()
        {
            int oh = MyData.Settings.OpsTableHeight;
            if (oh > 0)
            {
                int sd = splitContainer1.Height - (int)Math.Round(oh * ScaleFactor.Height, 0);
                if (sd >= splitContainer1.Panel1MinSize)
                    splitContainer1.SplitterDistance = sd;
            }
        }

        // The DataTables are shared application-wide (KlonsData), so the event handlers attached in
        // FormInitOnLoad must be detached here, or a closed form would keep reacting to journal edits.
        private void FormDocs_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsF.OPS.ColumnChanged -= OPS_ColumnChenged;
            MyData.DataSetKlonsF.OPS.OPSRowDeleted -= OPS_RowDeleted;
            MyData.DataSetKlonsF.OPS.OPSRowChanged -= OPS_RowChanged;
            MyData.DataSetKlonsF.OPS.OPSRowDeleting -= Ops_RowDeleting;
            MyData.DataSetKlonsF.OPSd.ColumnChanged -= OPSd_ColumnChenged;
            MyData.DataSetKlonsF.OPSd.OPSdRowChanged -= OPSd_RowChanged;
        }

        /// <summary>
        /// Fills the journal on the first open for this database (see LastConnectionString), binds the postings grid
        /// to the current document, shows only the dimensions in use and attaches the DataTable rule handlers.
        /// </summary>
        private void FormInitOnLoad()
        {
            try
            {
                if (MyDataSet.OPSd.Count == 0)
                {
                    string cs = MyData.GetDataSetHelper(MyData.DataSetKlonsF).ConnectionString;
                    if (LastConnectionString == null ||
                        LastConnectionString != cs)
                    {
                        FillDocsByParams();
                        LastConnectionString = cs;

                    }
                }
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(this, ex);
            }

            this.bsOPSd.CurrentChanged += bsOPSd_CurrentChanged;
            CheckOpsGrid();

            CheckColumns();

            MyData.DataSetKlonsF.OPS.ColumnChanged += OPS_ColumnChenged;
            MyData.DataSetKlonsF.OPS.OPSRowDeleted += OPS_RowDeleted;
            MyData.DataSetKlonsF.OPS.OPSRowDeleting += Ops_RowDeleting;
            MyData.DataSetKlonsF.OPS.OPSRowChanged += OPS_RowChanged;
            MyData.DataSetKlonsF.OPSd.ColumnChanged += OPSd_ColumnChenged;
            MyData.DataSetKlonsF.OPSd.OPSdRowChanged += OPSd_RowChanged;
        }

        /// <summary>Filter value for the SQL procedures: empty → null (no condition), '*' wildcard → SQL '%'.</summary>
        private string ZN(string value)
        {
            string s = string.IsNullOrEmpty(value) ? null : value;
            if (s != null)
                s = s.Replace('*', '%');
            return s;
        }

        /// <summary>
        /// Reloads the in-memory journal with the filter last used in Form_OpsFilter (PARAMS O* keys): period,
        /// partner, any of the ten posting dimensions and a document group. Documents and their postings are
        /// filled separately by twin procedures (SP_F_OPSD_FILTER_* / SP_F_OPS_FILTER_*) that apply the same
        /// conditions, so every loaded posting has its document loaded too.
        /// </summary>
        private void FillDocsByParams()
        {
            DateTime? dt1, dt2;
            dt1 = Utils.StringToDate(MyData.Params.OSD);
            dt2 = Utils.StringToDate(MyData.Params.OED);
            string sac11, sac12, sac13, sac14, sac15;
            string sac21, sac22, sac23, sac24, sac25;
            string sdocgr;

            string sclid = ZN(MyData.Params.OCL);
            sac11 = ZN(MyData.Params.OAC11);
            sac12 = ZN(MyData.Params.OAC12);
            sac13 = ZN(MyData.Params.OAC13);
            sac14 = ZN(MyData.Params.OAC14);
            sac15 = ZN(MyData.Params.OAC15);
            sac21 = ZN(MyData.Params.OAC21);
            sac22 = ZN(MyData.Params.OAC22);
            sac23 = ZN(MyData.Params.OAC23);
            sac24 = ZN(MyData.Params.OAC24);
            sac25 = ZN(MyData.Params.OAC25);
            sdocgr = ZN(MyData.Params.ODOCGR);

            bool aand = !MyData.Params.OOR;

            string stext = null;

            OPSdTableAdapter addoc = MyData.GetKlonsFAdapter("OPSd") as OPSdTableAdapter;
            OPSTableAdapter adops = MyData.GetKlonsFAdapter("OPS") as OPSTableAdapter;


            // The OR mode means "debit conditions OR credit conditions". If one side has no conditions at all, an OR
            // would match every posting (the empty side is always true), so AND is used instead.
            bool b1 = (sac11 == null && sac12 == null && sac13 == null && sac14 == null && sac15 == null)
                      || (sac21 == null && sac22 == null && sac23 == null && sac24 == null && sac25 == null);

            MyData.DataSetKlonsF.OPS.Clear();
            MyData.DataSetKlonsF.OPSd.Clear();

            try
            {
                if (aand || b1)
                {

                    addoc.FillByAndFilter(MyData.DataSetKlonsF.OPSd,
                        dt1, dt2, stext, sclid,
                        sac11, sac12, sac13, sac14, sac15,
                        sac21, sac22, sac23, sac24, sac25, sdocgr);
                }
                else
                {
                    addoc.FillByOrFilter(MyData.DataSetKlonsF.OPSd,
                        dt1, dt2, stext, sclid,
                        sac11, sac12, sac13, sac14, sac15,
                        sac21, sac22, sac23, sac24, sac25, sdocgr);
                }
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(MyMainForm, ex, dgvDocs);  // documents failed: the postings are still filled below
            }
            try
            {
                if (aand || b1)
                {
                    adops.FillByAndFilter(MyData.DataSetKlonsF.OPS,
                        dt1, dt2, stext, sclid,
                        sac11, sac12, sac13, sac14, sac15,
                        sac21, sac22, sac23, sac24, sac25, sdocgr);
                }
                else
                {
                    adops.FillByOrFilter(MyData.DataSetKlonsF.OPS,
                        dt1, dt2, stext, sclid,
                        sac11, sac12, sac13, sac14, sac15,
                        sac21, sac22, sac23, sac24, sac25, sdocgr);
                }
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(MyMainForm, ex, dgvOps);
            }
        }


        /// <summary>
        /// Commits grid edits, validates, replaces temporary negative IDs and assigns posting numbers
        /// (DataTasksF.SetNewIDs), then saves documents and postings in one adapter-manager update. Bound to
        /// Ctrl+S and called before every action that needs saved data (printing, linked documents, filter).
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvDocs.EndEditX()) return false;
            if (!dgvOps.EndEditX()) return false;

            if (!this.Validate()) return false;
            try
            {
                DataTasksF.SetNewIDs(myAdapterManager1);
                bool rt = myAdapterManager1.UpdateAll();
                CheckSave();
                return rt;
            }
            catch (Exception e)
            {
                CheckSave();
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        /// <summary>
        /// Shows only the posting dimensions the company uses ("Kā strādāsim?": PARAMS CHCOL = four 0/1 flags for
        /// cash flow, IIN, product, VAT) and the currency columns if foreign currencies are enabled.
        /// </summary>
        private void CheckColumns()
        {
            string CHCOL = MyData.Params.CHCOL;
            bool b1 = CHCOL[0] == '1';
            bool b2 = CHCOL[1] == '1';
            bool b3 = CHCOL[2] == '1';
            bool b4 = CHCOL[3] == '1';
            dgcOpsAC12.Visible = b1;
            dgcOpsAC22.Visible = b1;
            dgcOpsAC13.Visible = b2;
            dgcOpsAC23.Visible = b2;
            dgcOpsAC14.Visible = b3;
            dgcOpsAC24.Visible = b3;
            dgcOpsAC15.Visible = b4;
            dgcOpsAC25.Visible = b4;
            b1 = MyData.Params.CHCOLCURR;
            dgcOpsCur.Visible = b1;
            dgcOpsSumm.Visible = b1;
        }

        /// <summary>
        /// Maps an OPS column to a short code used by the correction rules: 11–15 debit dimensions, 21–25 credit
        /// dimensions (same numbering as the AC columns), 3 quantity, 4 currency amount, 5 currency, 6 EUR amount,
        /// 99 change timestamp (ignored), -1 anything else.
        /// </summary>
        private int Get_OPS_Col_Nr(DataColumn col)
        {
            if (col == MyData.DataSetKlonsF.OPS.AC11Column) return 11;
            if (col == MyData.DataSetKlonsF.OPS.AC12Column) return 12;
            if (col == MyData.DataSetKlonsF.OPS.AC13Column) return 13;
            if (col == MyData.DataSetKlonsF.OPS.AC14Column) return 14;
            if (col == MyData.DataSetKlonsF.OPS.AC15Column) return 15;

            if (col == MyData.DataSetKlonsF.OPS.AC21Column) return 21;
            if (col == MyData.DataSetKlonsF.OPS.AC22Column) return 22;
            if (col == MyData.DataSetKlonsF.OPS.AC23Column) return 23;
            if (col == MyData.DataSetKlonsF.OPS.AC24Column) return 24;
            if (col == MyData.DataSetKlonsF.OPS.AC25Column) return 25;

            if (col == MyData.DataSetKlonsF.OPS.QVColumn) return 3;
            if (col == MyData.DataSetKlonsF.OPS.SummCColumn) return 4;
            if (col == MyData.DataSetKlonsF.OPS.CurColumn) return 5;
            if (col == MyData.DataSetKlonsF.OPS.SummColumn) return 6;

            if (col == MyData.DataSetKlonsF.OPS.ZDtColumn) return 99;
            return -1;
        }


        /// <summary>
        /// After a posting is added or changed: recompute the document totals, and stamp the document as changed
        /// so the header row is saved too (its ZDT drives the one-hour audit-log grace period on the server).
        /// </summary>
        private void OPS_RowChanged(object sender, klonsDataSet.OPSRowChangeEvent e)
        {
            //Debug.Print("OPS_RowChanged {0} {1}", e.Action, e.Row.RowState);

            if (!detail_update_enabled) return;

            if (e.Action == DataRowAction.Add)
            {
                if (e.Row.OPSdRow != null)
                {
                    OPSd_CheckDocSums(e.Row.OPSdRow);
                }
            }
            if (e.Action == DataRowAction.Change)
            {
                OPSd_CheckDocSums(e.Row.OPSdRow);

                if (e.Row.OPSdRow != null && e.Row.RowState != DataRowState.Detached)
                {
                    e.Row.OPSdRow.ZDt = DateTime.Now;
                    e.Row.OPSdRow.ZU = MyData.CurrentUserName;
                }
            }

        }
        private klonsDataSet.OPSdRow last_Ops_RowDeleting_parent = null;
        // A newly added (never saved) posting has no Original version after deletion, so its parent document
        // cannot be found from DocId in OPS_RowDeleted; remember it here, before the row is gone.
        private void Ops_RowDeleting(object sender, klonsDataSet.OPSRowChangeEvent e)
        {
            last_Ops_RowDeleting_parent = e.Row.OPSdRow;
        }

        /// <summary>
        /// After a posting is deleted: recompute the totals of its document and stamp the document as changed, so
        /// that the header (with its new totals) is saved too.
        /// </summary>
        private void OPS_RowDeleted(object sender, klonsDataSet.OPSRowChangeEvent e)
        {
            //Debug.Print("OPS_RowDeleted");
            if (!detail_update_enabled) return;
            klonsDataSet.OPSdRow dr = null;

            if (e.Row.HasVersion(DataRowVersion.Original))
            {
                int docid = (int)e.Row["DocId", DataRowVersion.Original];
                dr = MyData.DataSetKlonsF.OPSd.FindByid(docid);
            }
            else
            {
                dr = last_Ops_RowDeleting_parent;
            }
            if (dr == null) return;
            OPSd_CheckDocSums(dr);

            dr.ZDt = DateTime.Now;
            dr.ZU = MyData.CurrentUserName;
        }

        /// <summary>
        /// Automatic posting correction ("Grāmatojumu korekcijas"), run on every change of a posting column.
        /// <para>
        /// Currency or currency amount changed → recompute the EUR amount. Product or quantity changed → amount =
        /// quantity × product price and "unit~name" description. Otherwise, once both balance accounts are set,
        /// the enabled UPR* rules fill the dependent dimensions of each side:
        /// </para>
        /// <list type="number">
        /// <item>Cash flow (UPRNP): only postings that move money (either balance account marked KA/BA/CN in the
        /// chart) get cash-flow accounts; all others have them cleared.</item>
        /// <item>IIN code (UPRIIN): money side → its KA/BA/CN code; other side → the account's own code from the
        /// chart, or a default derived from the account class (6 income, 7 expense).</item>
        /// <item>VAT code (UPRPVN): defaults for income accounts, expense accounts, the VAT account 5731 and for
        /// payments whose cash-flow account is 5731.</item>
        /// </list>
        /// Editing the IIN code (cnr 13/23) does not let the rule replace it, except on a money side; editing the
        /// VAT code (cnr 15/25) runs no rule at all, so a typed code stays – until the next change of a balance or
        /// cash-flow account on either side, which re-derives both VAT codes and replaces typed ones (with null
        /// where no default applies). Intended (owner): a code chosen for the old account may not fit the new one.
        /// </summary>
        private void OPS_ColumnChenged(object sender, DataColumnChangeEventArgs e)
        {
            if (!detail_update_enabled) return;

            var dr = e.Row as klonsDataSet.OPSRow;
            if (dr == null) return;

            int cnr = Get_OPS_Col_Nr(e.Column);

            if (cnr == 99) return;  // our own ZDt stamp below

            // Every user edit stamps the row; ZDT is compared with the server time by the audit procedures.

            dr.ZDt = DateTime.Now;

            if (cnr == 4 || cnr == 5)
            {
                CheckCurrencyA(dr);
                return;
            }

            if (cnr == 14 || cnr == 24 || cnr == 3)
            {
                CheckProduct(dr);
                return;
            }

            // The rules below depend on both balance accounts; wait until the posting has both.
            if (dr["AC11"] == DBNull.Value || dr["AC21"] == DBNull.Value) return;

            string sdeb = null, skred = null, sdnew, sknew;
            bool bdeb = false, bkred = false;
            char c1, c2;

            if (MyData.Params.UPRNP || MyData.Params.UPRIIN)
            {
                // Attribute 1 of the balance account in the chart: KA/BA/CN marks a money account (cash, bank, other
                // money). A posting "moves money" if either side is a money account.
                sdeb = AcPlanPz3(dr.AC11);
                skred = AcPlanPz3(dr.AC21);
                bdeb = IsKaBaCn(sdeb);
                bkred = IsKaBaCn(skred);
            }


            if (cnr == 11 || cnr == 21 || cnr == 12 || cnr == 22)
            {
                if (MyData.Params.UPRNP)
                {
                    if (bdeb || bkred)
                    {
                        c1 = dr.AC11[0];
                        c2 = dr.AC21[0];

                        // Rule 1 – cash-flow account. On a money posting the cash-flow account of each side normally equals
                        // its balance account. Exception: settlement accounts (2xxx debtors, 5xxx creditors, except VAT
                        // 5731) may carry a different cash-flow account – that is how a supplier payment D 5310 / K 2620 is
                        // reported as an expense (cash flow 7xxx). Such a manual choice is kept unless the side itself is the
                        // money account or the user just changed its balance account (cnr 11/21).
                        // Note: a user who types a different cash-flow account on a non-settlement side (cnr 12) is overruled at once.
                        if (dr.AC12 == null ||
                            (dr.AC11 != dr.AC12 &&
                             (
                                 bdeb
                                 || cnr == 11
                                 || c1 != '2' && c1 != '5'
                                 || dr.AC11 == "5731")
                                )
                            )
                        {
                            dr.AC12 = dr.AC11;
                        }

                        if (dr.AC22 == null ||
                            (dr.AC21 != dr.AC22 &&
                             (
                                 bkred
                                 || cnr == 21
                                 || c2 != '2' && c2 != '5'
                                 || dr.AC21 == "5731")
                                )
                            )
                        {
                            dr.AC22 = dr.AC21;
                        }
                    }
                    else
                    {
                        // No money moved (accruals, depreciation, invoices on credit): cash-flow dimension must stay empty.
                        if (!dr.IsAC12Null())
                            dr.AC12 = null;
                        if (!dr.IsAC22Null())
                            dr.AC22 = null;
                    }
                }
            }

            if (cnr == 11 || cnr == 21 || cnr == 12 || cnr == 22 || cnr == 13 || cnr == 23)
            {
                if (MyData.Params.UPRIIN)
                {
                    if (bdeb || bkred)
                    {
                        // Rule 2 – IIN journal code (income/expense journal of natural-person taxpayers). Decided per side
                        // from the balance account (c1) and the cash-flow account (c2, '!' = none):
                        //   money account          → its own code from the chart (KA/BA/CN)
                        //   account with own code  → that code
                        //   class 6 (income), or cash flow 8 on credit → default income code (UPRIINIENV) or NIE
                        //   class 7 (expense), or cash flow 8 on debit → default expense code (UPRIINIZDV) or NIZ
                        // (c1/c2 '6' and '7' test the balance account and the cash-flow account of that side.)
                        //   anything else          → CIZ (debit) / CIE (credit): "not reported" (e.g. VAT, transfers)
                        bool bien = MyData.Params.UPRIINIEN;
                        string sien = MyData.Params.UPRIINIENV;

                        bool bizd = MyData.Params.UPRIINIZD;
                        string sizd = MyData.Params.UPRIINIZDV;

                        c1 = dr.AC11[0];
                        c2 = dr.AC12 == null ? '!' : dr.AC12[0];

                        if (bdeb)
                        {
                            sdnew = sdeb;
                        }
                        else if (!string.IsNullOrEmpty(sdeb))
                        {
                            sdnew = sdeb;
                        }
                        else if (c1 == '6' || c2 == '6')
                        {
                            if (bien && !string.IsNullOrEmpty(sien))
                            {
                                sdnew = sien;
                            }
                            else
                            {
                                sdnew = "NIE";
                            }
                        }
                        else if (c1 == '7' || c2 == '7' || c2 == '8')
                        {
                            if (bizd && !string.IsNullOrEmpty(sizd))
                            {
                                sdnew = sizd;
                            }
                            else
                            {
                                sdnew = "NIZ";
                            }
                        }
                        else
                        {
                            sdnew = "CIZ";
                        }


                        c1 = dr.AC21[0];
                        c2 = dr.AC22 == null ? '!' : dr.AC22[0];

                        if (bkred)
                        {
                            sknew = skred;
                        }
                        else if (!string.IsNullOrEmpty(skred))
                        {
                            sknew = skred;
                        }
                        else if (c1 == '6' || c2 == '6' || c2 == '8')
                        {
                            if (bien && !string.IsNullOrEmpty(sien))
                            {
                                sknew = sien;
                            }
                            else
                            {
                                sknew = "NIE";
                            }
                        }
                        else if (c1 == '7' || c2 == '7')
                        {
                            if (bizd && !string.IsNullOrEmpty(sizd))
                            {
                                sknew = sizd;
                            }
                            else
                            {
                                sknew = "NIZ";
                            }
                        }
                        else
                        {
                            sknew = "CIE";
                        }


                        // Apply: a money side is always forced to its KA/BA/CN code; other sides are only filled when empty or
                        // when the change came from an account column, never right after the user edited the IIN code itself.
                        if (sdnew != dr.AC13)
                        {
                            if (bdeb || dr.AC13 == null ||
                                (cnr != 13 && cnr != 23))

                                dr.AC13 = sdnew;
                        }
                        if (sknew != dr.AC23)
                        {
                            if (bkred || dr.AC23 == null ||
                                (cnr != 13 && cnr != 23))

                                dr.AC23 = sknew;
                        }
                    }
                    else
                    {
                        if (!dr.IsAC13Null())
                            dr.AC13 = null;

                        if (!dr.IsAC23Null())
                            dr.AC23 = null;
                    }

                }
            }

            if (cnr == 11 || cnr == 21 || cnr == 12 || cnr == 22)
            {
                if (MyData.Params.UPRPVN)
                {
                    bool bpvnien = MyData.Params.UPRPVNIEN;
                    string spvnien = MyData.Params.UPRPVNIENV;

                    bool bpvnizd = MyData.Params.UPRPVNIZD;
                    string spvnizd = MyData.Params.UPRPVNIZDV;

                    bool bpvndeb = MyData.Params.UPRPVNDEB;
                    string spvndeb = MyData.Params.UPRPVNDEBV;

                    bool bpvnkred = MyData.Params.UPRPVNKRED;
                    string spvnkred = MyData.Params.UPRPVNKREDV;

                    bool bpvn5 = MyData.Params.UPRPVN5;
                    string spvn5 = MyData.Params.UPRPVN5V;

                    // Rule 3 – VAT code defaults. Later rules win when several apply to one side:
                    //   income account (6*)            → income VAT code, e.g. 104
                    //   expense account (7*)           → expense/net code, e.g. 401
                    //   debit 5731 (input VAT)         → e.g. 305;  credit 5731 (output VAT) → e.g. 204
                    //   cash flow 5731 on a non-VAT balance account (payment split into net + VAT part) → aux 5xx code,
                    //   which fills the document's VAT total without entering the VAT return.
                    c1 = dr.AC11[0];
                    c2 = dr.AC21[0];

                    sdnew = null;
                    sknew = null;

                    if (bpvnien && !string.IsNullOrEmpty(spvnien))
                    {
                        if (c1 == '6') sdnew = spvnien;
                        if (c2 == '6') sknew = spvnien;
                    }

                    if (bpvnizd && !string.IsNullOrEmpty(spvnizd))
                    {
                        if (c1 == '7') sdnew = spvnizd;
                        if (c2 == '7') sknew = spvnizd;
                    }

                    if (bpvndeb && !string.IsNullOrEmpty(spvndeb))
                    {
                        if (dr.AC11 == "5731") sdnew = spvndeb;
                    }

                    if (bpvnkred && !string.IsNullOrEmpty(spvnkred))
                    {
                        if (dr.AC21 == "5731") sknew = spvnkred;
                    }

                    if (bpvn5 && !string.IsNullOrEmpty(spvn5))
                    {
                        if (dr.AC11 != "5731" && dr.AC12 == "5731") sdnew = spvn5;
                        if (dr.AC21 != "5731" && dr.AC22 == "5731") sknew = spvn5;
                    }

                    // cnr is 11/12/21/22 here, so the condition below is always true: both VAT codes are replaced, also by null
                    // when no default applies (see ISSUES.md #F-25).
                    if (sdnew != dr.AC15)
                    {
                        if (dr.AC15 == null || (cnr != 15 && cnr != 25))
                            dr.AC15 = sdnew;
                    }

                    if (sknew != dr.AC25)
                    {
                        if (dr.AC25 == null || (cnr != 15 && cnr != 25))
                            dr.AC25 = sknew;
                    }
                }
            }
        }

        /// <summary>
        /// Product postings: when a product (4th dimension, debit or credit) and a quantity are set and the product
        /// has a price, amount = round(quantity × price, 2); the text gets the product's "unit~" prefix (an empty text
        /// (null) becomes "unit~product name", an empty string just "unit~"), cut to 50 chars.
        /// Returns true if something was changed.
        /// </summary>
        private bool CheckProduct(klonsDataSet.OPSRow dr)
        {
            if (dr == null) return false;
            string descr, ac14, ac24;
            decimal summ;
            decimal qv;
            bool ret = false;
            try
            {
                ac14 = dr.AC14;
                ac24 = dr.AC24;
                descr = dr.Descr;
                qv = (decimal)dr.QV;  // QV is float (single precision) in the DataSet; a DBNull quantity throws and lands in the catch
                summ = dr.SummC;
            }
            catch (Exception)
            {
                MyMainForm.ShowWarning("Ievadīta nekorekta vērtība");
                return false;
            }

            if (string.IsNullOrEmpty(ac14)) ac14 = ac24;  // the debit product wins when both sides have one
            if (string.IsNullOrEmpty(ac14)) return false;
            if (qv == 0.00M) return false;

            var dr4 = DataTasksF.GetAcP24Row(ac14);
            if (dr4 == null) return false;

            if (!dr4.IsPRICENull() && dr4.PRICE != 0.00M)
            {
                summ = KlonsData.RoundA(qv * dr4.PRICE, 2);  // the result is in the posting currency (SummC)
                if (dr.SummC != summ)
                {
                    dr.SummC = summ;
                    ret = true;
                }
            }

            if (descr == null)  // an existing text is kept; only its "unit~" prefix is replaced
            {
                descr = dr4.Name;
            }

            descr = DataTasksF.SetUnitInDescr(descr, dr4.UNIT);
            descr = descr.LeftMax(50);
            if (dr.Descr != descr)
            {
                dr.Descr = descr;
                ret = true;
            }

            return ret;
        }


        // Re-entrancy guard: splitting a total changes postings, which recompute the document total, which
        // would split again. While false, total changes only update the header and do not split.
        private bool OPSd_Enable_SetDocSums = true;
        /// <summary>
        /// Document header changed.
        /// <list type="bullet">
        /// <item>Date → postings in foreign currency are re-converted with the rate for the new date.</item>
        /// <item>Total (Summ) typed → distributed over the postings by whichever split pattern matches
        /// (<see cref="SetDocSums1"/> net+VAT, <see cref="SetDocSums3"/> 50% non-deductible VAT,
        /// <see cref="SetDocSums4"/> two halves), then the header totals are recomputed from the postings.</item>
        /// <item>VAT typed → the VAT posting takes that amount and the net posting the remainder
        /// (<see cref="SetDocSums2"/>), for receipts where VAT differs by a cent from the computed one.</item>
        /// </list>
        /// The split methods write through SetPostingEur; the EUR amount follows via OPS_ColumnChenged.
        /// If no pattern matches (more than three postings, two postings without exactly one VAT-amount code …) the
        /// typed total is not kept: the header is recomputed from the postings at once.
        /// The header total is in EUR: the parts are EUR amounts, converted back to the currency of a foreign-currency
        /// posting by SetPostingEur.
        /// Any change other than the date first fills an empty date (<see cref="OPSd_CheckDate"/>); a change of the
        /// id (temporary ID replaced on save) re-binds the postings grid to the document's new child view.
        /// </summary>
        private void OPSd_ColumnChenged(object sender, DataColumnChangeEventArgs e)
        {
            if (!detail_update_enabled) return;

            decimal sum, pvn;
            var dr = e.Row as klonsDataSet.OPSdRow;

            if (e.Column == MyData.DataSetKlonsF.OPSd.ZUColumn ||
                e.Column == MyData.DataSetKlonsF.OPSd.ZDtColumn)
            {
                return;
            }

            dr.ZDt = DateTime.Now;
            dr.ZU = MyData.CurrentUserName;

            if (e.Column == MyData.DataSetKlonsF.OPSd.idColumn)
            {
                var drv = bsOPSd.Current as DataRowView;
                if (drv == null) return;
                if (drv.Row == dr)
                    CheckOpsGrid();
                return;
            }

            if (e.Column != MyData.DataSetKlonsF.OPSd.DeteColumn)
            {
                OPSd_CheckDate(dr);
            }

            if (e.Column == MyData.DataSetKlonsF.OPSd.DeteColumn)
            {
                bool b11 = OPSd_Enable_SetDocSums;
                OPSd_Enable_SetDocSums = false;
                CheckCurrencyB(dr);
                OPSd_CheckDocSums(dr);
                OPSd_Enable_SetDocSums = b11;
            }

            if (e.Column == MyData.DataSetKlonsF.OPSd.SummColumn)
            {
                // Reading the typed property throws while the value is DBNull (cell being cleared); nothing to split.
                try { var sm = dr.Summ; }
                catch (Exception) { return; }
                if (OPSd_Enable_SetDocSums)
                {
                    OPSd_Enable_SetDocSums = false;
                    SetDocSums1(dr, dr.Summ, dr.Dete);
                    SetDocSums3(dr, dr.Summ, dr.Dete);
                    SetDocSums4(dr, dr.Summ, dr.Dete);
                    GetDocSums2(dr, out sum, out pvn);
                    if (dr.Summ != sum) dr.Summ = sum;
                    if (dr.PVN != pvn) dr.PVN = pvn;
                    OPSd_Enable_SetDocSums = true;
                }
            }
            else if (e.Column == MyData.DataSetKlonsF.OPSd.PVNColumn)
            {
                try { var sm = dr.PVN; }
                catch (Exception) { return; }
                if (OPSd_Enable_SetDocSums)
                {
                    OPSd_Enable_SetDocSums = false;
                    SetDocSums2(dr, dr.Summ, dr.PVN);
                    GetDocSums2(dr, out sum, out pvn);
                    if (dr.Summ != sum) dr.Summ = sum;
                    if (dr.PVN != pvn) dr.PVN = pvn;
                    OPSd_Enable_SetDocSums = true;
                }
            }
        }

        /// <summary>A committed change of a document header: re-sync its totals with the postings (no split).</summary>
        private void OPSd_RowChanged(object sender, klonsDataSet.OPSdRowChangeEvent e)
        {
            //Debug.Print("OPSd_RowChanged {0}", e.Action);

            if (!detail_update_enabled) return;

            if (e.Action == DataRowAction.Change)
            {
                OPSd_CheckDocSums(e.Row);
            }
        }

        /// <summary>Recomputes the header totals from the postings without triggering a split.</summary>
        private void OPSd_CheckDocSums(klonsDataSet.OPSdRow docrow)
        {
            if (docrow == null) return;
            decimal sum, pvn;
            GetDocSums2(docrow, out sum, out pvn);
            bool b = OPSd_Enable_SetDocSums;
            OPSd_Enable_SetDocSums = false;
            if (docrow.Summ != sum) docrow.Summ = sum;
            if (docrow.PVN != pvn) docrow.PVN = pvn;
            OPSd_Enable_SetDocSums = b;
        }

        /// <summary>A document must have a date; if it is still empty use the last date entered in this session.</summary>
        private void OPSd_CheckDate(klonsDataSet.OPSdRow docrow)
        {
            object o = docrow["Dete"];
            if (o == null || o == DBNull.Value)
            {
                if (lastDate == DateTime.MinValue)
                    lastDate = DateTime.Today;
                docrow.Dete = lastDate;
            }
        }

        /// <summary>Document date changed: re-convert every posting of the document with the rate for the new date.</summary>
        private void CheckCurrencyB(klonsDataSet.OPSdRow dr)
        {
            if (dr == null) return;
            var drs = dr.GetOPSRows();
            if (drs == null || drs.Length == 0) return;
            foreach (var dr1 in drs)
            {
                CheckCurrencyA(dr1);
            }
        }

        /// <summary>
        /// Sets the EUR amount of a posting from its currency amount: Summ = round(SummC × rate, 2), where the rate
        /// is stored as EUR per one unit of currency (note: the inverse of ECB quotes "1 EUR = x USD").
        /// Empty currency means EUR. If no rate exists for the document date the user is asked for one; if the
        /// user cancels (or there is no date yet), the posting keeps its currency and its EUR amount is left as it is,
        /// to be recomputed at the next change of the amount, currency or date.
        /// </summary>
        private bool CheckCurrencyA(klonsDataSet.OPSRow dr)
        {
            if (dr == null) return false;

            decimal rate;

            if (string.IsNullOrEmpty(dr["Cur"].AsString()))
            {
                dr.Cur = "EUR";
                dr.Summ = dr.SummC;
                dr.ZDt = DateTime.Now;
                return true;
            }

            if (dr.OPSdRow == null || dr.OPSdRow["Dete"] == DBNull.Value)
            {
                rate = -1.0M;  // no document date yet: cannot pick a rate
            }
            else
            {
                rate = GetCurrencyRate(dr.Cur, dr.OPSdRow.Dete);
            }

            if (rate == -1.0M)
                return false;

            dr.Summ = KlonsData.RoundA(dr.SummC * rate, 2);
            dr.ZDt = DateTime.Now;
            return true;
        }


        /// <summary>
        /// Writes an EUR amount from a split into a posting. A EUR posting takes it as its amount; a foreign-currency
        /// posting gets SummC = round(eur / rate, 2) with the rate (EUR per unit) of the document date, and its Summ follows
        /// (CheckCurrencyA), so it can differ from eur by a cent. Without a rate (no date, prompt cancelled) the posting
        /// is left unchanged.
        /// </summary>
        private void SetPostingEur(klonsDataSet.OPSRow dr, decimal eur)
        {
            string cur = dr["Cur"].AsString();
            if (string.IsNullOrEmpty(cur) || string.Compare(cur, "EUR", true) == 0)
            {
                dr.SummC = eur;
                return;
            }
            if (dr.OPSdRow == null || dr.OPSdRow["Dete"] == DBNull.Value) return;
            decimal rate = GetCurrencyRate(cur, dr.OPSdRow.Dete);
            if (rate <= 0M) return;
            dr.SummC = KlonsData.RoundA(eur / rate, 2);
        }

        /// <summary>
        /// Split pattern 1 – a document with one or two postings, exactly one of which carries a VAT-amount code.
        /// <list type="bullet">
        /// <item>One posting: it simply takes the total.</item>
        /// <item>Ordinary VAT (types 1/3, e.g. 305, 204, 505): the typed total includes VAT →
        /// net = round(total / (1 + rate), 2), VAT = total − net (121.00 at 21% → 100.00 + 21.00).</item>
        /// <item>Self-assessed VAT (type 2: reverse charge, EU acquisitions): the supplier invoice has no VAT, so
        /// the typed total is the net amount and VAT is added on top: VAT = round(total × rate, 2).</item>
        /// </list>
        /// Rate from GetPVNRateAX. Rounding half away from zero (KlonsData.RoundA).
        /// </summary>
        private void SetDocSums1(klonsDataSet.OPSdRow docrow
            , decimal sum, DateTime date)
        {
            if (docrow == null) return;
            klonsDataSet.OPSRow dr;

            var opsrows = docrow.GetOPSRows();
            if (opsrows == null || opsrows.Length == 0 || opsrows.Length > 2) return;

            // A single posting simply takes the typed total (any VAT code is ignored).
            if (opsrows.Length == 1)
            {
                dr = opsrows[0];
                SetPostingEur(dr, sum);
                return;
            }

            int k1 = -1;
            int k2 = -1;

            for (int i = 0; i < 2; i++)
            {
                dr = opsrows[i];

                if (IsPVNx(dr.AC15, dr.AC25))
                {
                    if (k1 > -1) return;  // two VAT-amount postings: ambiguous, no split
                    k1 = i;
                }
            }
            if (k1 == -1) return;

            k2 = k1 == 0 ? 1 : 0;

            decimal dpvn = 0.0M;
            decimal dsum = 0.0M;

            dr = opsrows[k1];

            decimal t = GetPVNRateAX(dr.AC15, dr.AC25, date);
            if (t == 0) return;  // no usable rate for the code (pz5 0, rate 0): leave the postings

            if (IsGoodPVNx(dr.AC15, dr.AC25))
            {
                dsum = KlonsData.RoundA(sum / (1.0M + t / 100.0M), 2);
                dpvn = sum - dsum;
            }
            else
            {
                dpvn = KlonsData.RoundA(sum * (t / 100.0M), 2);
                dsum = sum;
            }

            SetPostingEur(dr, dpvn);

            dr = opsrows[k2];

            SetPostingEur(dr, dsum);
        }

        /// <summary>
        /// User typed the VAT amount: the VAT posting gets it, the other posting gets total − VAT for ordinary VAT
        /// (total includes VAT) or the whole total for self-assessed VAT (total is the net amount).
        /// </summary>
        private void SetDocSums2(klonsDataSet.OPSdRow docrow
            , decimal sum, decimal pvn)
        {
            if (docrow == null) return;

            klonsDataSet.OPSRow dr;

            DateTime date = docrow.Dete;
            var opsrows = docrow.GetOPSRows();
            if (opsrows.Length == 0 || opsrows.Length > 2) return;

            if (opsrows.Length == 1)
            {
                dr = opsrows[0];
                SetPostingEur(dr, sum);
                return;
            }

            int k1 = -1;
            int k2 = -1;

            for (int i = 0; i < 2; i++)
            {
                dr = opsrows[i];

                if (IsPVNx(dr.AC15, dr.AC25))
                {
                    if (k1 > -1) return;
                    k1 = i;
                }
            }
            if (k1 == -1) return;

            k2 = k1 == 0 ? 1 : 0;

            dr = opsrows[k1];

            SetPostingEur(dr, pvn);

            if (IsGoodPVNx(dr.AC15, dr.AC25))  // ordinary VAT: total includes VAT
                sum -= pvn;

            dr = opsrows[k2];

            SetPostingEur(dr, sum);
        }

        /// <summary>
        /// Split pattern 2 – "50% of VAT not deductible" (e.g. passenger-car costs): exactly three postings,
        /// one with a VAT-amount code, one marked with VAT code 0 (the non-deductible part) and the net posting.
        /// Half of the gross total goes to the code-0 posting, the other half is split into net and VAT.
        /// Example: 121.00 at 21% → 60.50 (code 0) + 50.00 net + 10.50 VAT.
        /// </summary>
        private void SetDocSums3(klonsDataSet.OPSdRow docrow
            , decimal sum, DateTime date)
        {
            if (docrow == null) return;
            klonsDataSet.OPSRow dr;

            var opsrows = docrow.GetOPSRows();
            if (opsrows == null || opsrows.Length != 3) return;

            int kpvn = -1;
            int ksum = -1;
            int ksum0 = -1;

            for (int i = 0; i < 3; i++)
            {
                dr = opsrows[i];

                if (IsPVNx(dr.AC15, dr.AC25))
                {
                    if (kpvn > -1) return;
                    kpvn = i;
                }
            }
            if (kpvn == -1) return;

            for (int i = 0; i < 3; i++)
            {
                dr = opsrows[i];

                if (dr.AC15 == "0" && dr.AC25.IsNOE() ||
                    dr.AC15.IsNOE() && dr.AC25 == "0")
                {
                    if (ksum0 > -1) return;
                    ksum0 = i;
                }
            }
            if (ksum0 == -1) return;

            for (int i = 0; i < 3; i++)
            {
                if (i != kpvn && i != ksum0)
                {
                    ksum = i;
                    break;
                }
            }

            decimal dpvn = 0.0M;
            decimal dsum = 0.0M;
            decimal dsum0 = 0.0M;

            dr = opsrows[kpvn];

            decimal t = GetPVNRateAX(dr.AC15, dr.AC25, date);
            if (t == 0) return;

            if (IsGoodPVNx(dr.AC15, dr.AC25))
            {
                dsum0 = KlonsData.RoundA(sum * 0.5M, 2);  // non-deductible half (code 0 posting)
                dsum = sum - dsum0;
                dsum = KlonsData.RoundA(dsum / (1.0M + t / 100.0M), 2);
                dpvn = sum - dsum0 - dsum;  // VAT takes the rounding remainder so the three parts add up to the total
            }
            else
            {
                return;
            }

            SetPostingEur(dr, dpvn);

            dr = opsrows[ksum];
            SetPostingEur(dr, dsum);

            dr = opsrows[ksum0];
            SetPostingEur(dr, dsum0);
        }

        /// <summary>
        /// Split pattern 3 – exactly two postings on the same debit expense account (7*), each with a debit IIN code
        /// and each with VAT codes on both sides or on neither: the total is split into two equal halves (the first
        /// posting gets the rounded half), e.g. one cost shared between two IIN journal categories. The IIN codes are
        /// not compared. Runs after pattern 1, so on a two-posting document that also matches pattern 1 this split wins.
        /// </summary>
        private void SetDocSums4(klonsDataSet.OPSdRow docrow
            , decimal sum, DateTime date)
        {
            if (docrow == null) return;

            var opsrows = docrow.GetOPSRows();
            if (opsrows == null || opsrows.Length != 2) return;

            var dr1 = opsrows[0];
            var dr2 = opsrows[1];

            if (dr1.AC11 != dr2.AC11) return;
            if (!dr1.AC11.StartsWith("7")) return;
            if (dr1.AC13.IsNOE() || dr2.AC13.IsNOE()) return;
            if (!dr1.AC15.IsNOE() != !dr1.AC25.IsNOE()) return;
            if (!dr2.AC15.IsNOE() != !dr2.AC25.IsNOE()) return;

            decimal dsum1 = KlonsData.RoundA(sum * 0.5M, 2);
            decimal dsum2 = sum - dsum1;
            SetPostingEur(dr1, dsum1);
            SetPostingEur(dr2, dsum2);
        }

        /// <summary>
        /// F12 on the document VAT cell: VAT posting = round(sum of the other postings × rate, 2), ignoring
        /// postings marked with VAT code 0. The reverse of the split: computes VAT from the entered net amounts.
        /// </summary>
        private void SetCalcDocPVN(klonsDataSet.OPSdRow docrow)
        {
            if (docrow == null) return;
            klonsDataSet.OPSRow dr;

            var opsrows = docrow.GetOPSRows();
            if (opsrows == null || opsrows.Length < 2) return;

            int kpvn = -1;

            for (int i = 0; i < opsrows.Length; i++)
            {
                dr = opsrows[i];
                if (IsPVNx(dr.AC15, dr.AC25))
                {
                    if (kpvn > -1) return;
                    kpvn = i;
                }
            }
            if (kpvn == -1) return;

            decimal dpvn, dsum = 0.0M;
            for (int i = 0; i < opsrows.Length; i++)
            {
                if (i == kpvn) continue;
                dr = opsrows[i];
                if (dr.AC15 == "0" && dr.AC25.IsNOE() ||
                    dr.AC15.IsNOE() && dr.AC25 == "0")
                {
                    continue;
                }
                dsum += dr.Summ;  // EUR, the postings may be in different currencies
            }
            if (dsum == 0M) return;

            dr = opsrows[kpvn];
            decimal t = GetPVNRateAX(dr.AC15, dr.AC25, docrow.Dete);
            if (t == 0) return;
            dpvn = KlonsData.RoundA(dsum * t / 100M, 2);
            SetPostingEur(dr, dpvn);
        }

        // Shows the soft warnings collected by dgvOps_RowValidating once the row has been left (both grids share it).
        private void dgvDocs_RowValidated(object sender, DataGridViewCellEventArgs e)
        {
            if (!IsFormClosing && warnAfterValidation != null)
            {
                MyMainForm.ShowWarning(warnAfterValidation);
                warnAfterValidation = null;
            }
        }

        // Same for the postings grid.
        private void dgvOps_RowValidated(object sender, DataGridViewCellEventArgs e)
        {
            if (!IsFormClosing && warnAfterValidation != null)
            {
                MyMainForm.ShowWarning(warnAfterValidation);
                warnAfterValidation = null;
            }
        }

        /// <summary>New document row in the grid: last entered date, current user, now.</summary>
        private void dgvDocs_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            if (lastDate == DateTime.MinValue)
                lastDate = DateTime.Today;

            e.Row.Cells[dgcDocsDate.Index].Value = lastDate;
            e.Row.Cells[dgcDocsZU.Index].Value = MyData.CurrentUserName;
            e.Row.Cells[dgcDocsZDt.Index].Value = DateTime.Now;
        }

        /// <summary>
        /// F5 / double click on a document cell: opens the picker for partner or settlement person (Form_Persons) or
        /// document type. The picked value is typed into the cell editor, so it goes through the normal parsing and
        /// DataTable events like a typed value.
        /// </summary>
        private void dgvDocsGetCellValue(object sender, int colind)
        {
            Action<string> act =
                value =>
                {
                    try
                    {
                        if (value != null && dgvDocs.CurrentCell != null)
                        {
                            /*
                            dgvDocs.EndEdit();
                            var dr = dgvDocs.GetCurrentDataRow() as klonsDataSet.OPSdRow;
                            if (dr != null)
                            {
                                if (dgvDocs.CurrentCell.ColumnIndex == dgcDocsClid.Index)
                                {
                                    dr.ClId = value;
                                }
                                else if (dgvDocs.CurrentCell.ColumnIndex == dgcDocsClid2.Index)
                                {
                                    dr.ClId2 = value;
                                }
                                else if (dgvDocs.CurrentCell.ColumnIndex == dgcDocsDocTyp.Index)
                                {
                                    dr.DocTyp = value;
                                }
                            }
                            dgvDocs.RefreshCurrent();
                             */

                            dgvDocs.BeginEdit(false);
                            dgvDocs.EditingControl.Text = value;
                            dgvDocs.EndEdit();

                        }
                        dgvDocs.Select();
                        if (dgvDocs.EditingControl != null)
                            ActiveControl = dgvDocs.EditingControl;
                    }
                    finally
                    {
                        dgvDocs.GoingToDialog = false;
                    }
                };
            if (colind == dgcDocsClid.Index
                || colind == dgcDocsClid2.Index)
            {
                dgvDocs.GoingToDialog = true;
                MyMainForm.ShowFormPersonsDialog(act);
                return;
            }

            if (colind == dgcDocsDocTyp.Index)
            {
                dgvDocs.GoingToDialog = true;
                MyMainForm.ShowFormDocTypDialog(act);
            }
        }

        private void dgvDocs_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            dgvDocsGetCellValue(sender, e.ColumnIndex);
        }

        /// <summary>
        /// F5 / double click on a posting cell: picker for the dimension of that column (chart of accounts for
        /// balance and cash-flow accounts, IIN codes, products, VAT codes); the value is typed into the cell editor.
        /// </summary>
        private void dgvOpsGetCellValue(object sender, int colind)
        {
            Action<string> act =
                value =>
                {
                    try
                    {
                        if (value != null && dgvOps.CurrentCell != null)
                        {
                            dgvOps.BeginEdit(false);
                            dgvOps.EditingControl.Text = value;
                            dgvOps.EndEdit();
                        }

                        dgvOps.Select();
                        if (dgvOps.EditingControl != null)
                            ActiveControl = dgvOps.EditingControl;
                    }
                    finally
                    {
                        dgvOps.GoingToDialog = false;
                        //this.AutoValidate = AutoValidate.EnablePreventFocusChange;
                    }
                };
            if (colind == dgcOpsAC11.Index
                || colind == dgcOpsAC12.Index
                || colind == dgcOpsAC21.Index
                || colind == dgcOpsAC22.Index)
            {
                dgvOps.GoingToDialog = true;
                //this.AutoValidate = AutoValidate.Disable;
                MyMainForm.ShowFormAcplanDialog(act);
                return;
            }

            if (colind == dgcOpsAC13.Index
                || colind == dgcOpsAC23.Index)
            {
                dgvOps.GoingToDialog = true;
                MyMainForm.ShowFormAcp3Dialog(act);
                return;
            }

            if (colind == dgcOpsAC14.Index
                || colind == dgcOpsAC24.Index)
            {
                dgvOps.GoingToDialog = true;
                MyMainForm.ShowFormAcp4Dialog(act);
                return;
            }

            if (colind == dgcOpsAC15.Index
                || colind == dgcOpsAC25.Index)
            {
                dgvOps.GoingToDialog = true;
                MyMainForm.ShowFormAcp5Dialog(act);
                return;
            }
        }

        private void dgvOps_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            dgvOpsGetCellValue(sender, e.ColumnIndex);
        }

        /// <summary>
        /// Attribute 1 (id1) of a balance account in the chart: KA/BA/CN for money accounts (cash, bank, other money),
        /// otherwise the IIN code the account always uses, or empty. Null for an unknown account.
        /// </summary>
        private string AcPlanPz3(string ac)
        {
            klonsDataSet.AcP21Row dr = MyData.DataSetKlonsF.AcP21.FindByAC(ac);
            if (dr == null) return null;
            return dr.id1;
        }

        /// <summary>Same as DataTasksF.AcPVNPz3: report group of a VAT code, -1 for an unknown code.</summary>
        private int AcPVNPz3(string id)
        {
            klonsDataSet.AcPVNRow dr = MyData.DataSetKlonsF.AcPVN.FindByid(id);
            if (dr == null) return -1;
            return dr.pz3;
        }

        /// <summary>True for the money-account markers KA (cash), BA (bank), CN (other money).</summary>
        private bool IsKaBaCn(string acp3)
        {
            if (string.IsNullOrEmpty(acp3)) return false;
            return acp3 == "KA" || acp3 == "BA" || acp3 == "CN";
        }

        /// <summary>
        /// Exchange rate (EUR per unit) for the exact date from the in-memory F_CURRENCY; there is no fallback to an
        /// earlier date. A missing rate is asked for and saved to the database at once (its own adapter, outside the
        /// journal save). Returns -1 if the user cancels, types something that does not parse (current culture) or
        /// the rate cannot be saved; CheckCurrencyA then leaves the posting's amounts unchanged.
        /// </summary>
        private decimal GetCurrencyRate(string curr, DateTime date)
        {
            if (string.Compare(curr, "EUR", true) == 0)
            {
                return 1.0M;
            }

            var dr = MyData.DataSetKlonsF.Currency.FindByidDete(curr, date);
            if (dr != null)
            {
                return dr.rate;
            }
            decimal rate = 1.0M;
            string s = string.Format(
                "Jāievada valūtas [{0}] kurs datumam [{1}]",
                curr, Utils.DateToString(date));
            Form_InputBox f = new Form_InputBox("", s, "1.0000");
            if (f.ShowDialog(MyMainForm) == DialogResult.OK)
            {
                if (decimal.TryParse(f.SelectedValue, out rate))
                {
                    MyData.DataSetKlonsF.Currency.AddCurrencyRow(curr, date, rate);
                    var ad = MyData.GetSqlDataAdapter(MyData.DataSetKlonsF.Currency);
                    try
                    {
                        ad.Update(MyData.DataSetKlonsF.Currency);
                        return rate;
                    }
                    catch (Exception e)
                    {
                        MyException e1 = new MyException("Neizdevās saglabāt valūtas kursu", e);
                        Form_Error.ShowException(MyMainForm, e1);
                    }
                }
            }
            return -1.0M;
        }

        // Not called.
        private DateTime GetOpsGridRowDate(DataGridViewRow dgvr)
        {
            var dr = GetDataGridRowObject(dgvr) as klonsDataSet.OPSRow;
            if (dr == null) throw new Exception("Bad DataGridViewRow");
            return dr.OPSdRow.Dete;
        }

        private void dgvOps_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {

        }

        // Repaints the whole posting row: a rule may have changed other cells of it.
        private void dgvOps_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            int ci = e.ColumnIndex;
            int ri = e.RowIndex;
            if (ri == -1 || ci == -1) return;

            dgvOps.InvalidateRow(ri);

            //Debug.Print("dgvOps_CellEndEdit: {1}-{0}", dgvOps.Columns[ci].Name, ri);
        }

        /// <summary>
        /// Checks a finished posting row against the enabled correction rules. Hard errors cancel leaving the
        /// row: missing balance accounts, missing cash-flow / IIN code on a money posting, KA/BA/CN used on a
        /// non-money side, VAT code of the wrong kind on 5731 or on an income account. Plausibility problems
        /// (IIN code that does not match the account class, missing aux 5xx code on a payment split) only
        /// produce a warning shown after the row is committed.
        /// </summary>
        private void dgvOps_RowValidating(object sender, DataGridViewCellCancelEventArgs e)
        {
            warnAfterValidation = null;

            int ri = e.RowIndex;
            if (ri < 0 || ri == dgvOps.NewRowIndex) return;
            if (ri != dgvOps.CurrentRow.Index || !dgvOps.IsCurrentRowDirty) return;

            var dr = dgvOps.GetDataRow(ri) as klonsDataSet.OPSRow;
            if (dr == null) return;

            //Debug.Print("dgvOps_RowValidating");

            if (dr["AC11"] == DBNull.Value || dr["AC21"] == DBNull.Value)
            {
                MyMainForm.ShowError("Jānorāda Kontējuma debets un kredīts.");
                e.Cancel = true;
                return;
            }

            string sdeb = null, skred = null;
            bool bdeb = false, bkred = false;
            char c1, c2;

            StringBuilder sb = new StringBuilder();

            if (MyData.Params.UPRNP || MyData.Params.UPRIIN)
            {
                sdeb = AcPlanPz3(dr.AC11);
                skred = AcPlanPz3(dr.AC21);
                bdeb = IsKaBaCn(sdeb);
                bkred = IsKaBaCn(skred);
            }

            if (MyData.Params.UPRNP)
            {
                if (bdeb || bkred)
                {
                    if (dr.AC12 == null || dr.AC22 == null)
                    {
                        MyMainForm.ShowError("Kontējuma 2. pazīmei jābūt aizpildītai.");
                        e.Cancel = true;
                        return;
                    }
                }
            }


            if (MyData.Params.UPRIIN)
            {
                if (bdeb || bkred)
                {

                    c1 = dr.AC11[0];
                    c2 = dr.AC12 == null ? '!' : dr.AC12[0];

                    if (dr.AC13 == null || dr.AC23 == null)
                    {
                        MyMainForm.ShowError("Kontējuma 3. pazīmei jābūt aizpildītai.");
                        e.Cancel = true;
                        return;
                    }

                    if ((!bdeb && IsKaBaCn(dr.AC13))
                        || (!bkred && IsKaBaCn(dr.AC23)))
                    {
                        MyMainForm.ShowError("Kontējuma 3. pazīme nevar būt KA,BA,CA.");  // the message says CA; the check is for CN
                        e.Cancel = true;
                        return;
                    }

                    if (!string.IsNullOrEmpty(sdeb) && sdeb != dr.AC13)
                    {
                        sb.AppendLine("Vai debete 3. pazīmei nevajadzētu būt [" + sdeb + "]");
                        sb.AppendLine();
                    }

                    // IIN plausibility, as warnings: income side → LIE/NIE/SUB, expense side → LIZ/LIZ1/NIZ/NIZ1/PIZ/DIZ/MIZ.
                    // IndexOf on the joined list also accepts fragments (e.g. "IE"), so this catches only clearly wrong codes.
                    if (c1 == '6' || c2 == '6')
                    {
                        if ("LIENIESUB".IndexOf(dr.AC13) == -1)
                        {
                            sb.AppendLine("Vai debete 3. pazīmei nevajadzētu būt LIE, NIE");
                            sb.AppendLine();
                        }
                    }
                    else if (c1 == '7' || c2 == '7' || c1 == '8' || c2 == '8')
                    {
                        if ("LIZ1NIZ1PIZDIZMIZ".IndexOf(dr.AC13) == -1)
                        {
                            sb.AppendLine("Vai debete 3. pazīmei nevajadzētu būt LIZ, LIZ1, NIZ, NIZ1, PIZ");
                            sb.AppendLine();
                        }
                    }


                    c1 = dr.AC21[0];
                    c2 = dr.AC22 == null ? '!' : dr.AC22[0];

                    if (!string.IsNullOrEmpty(skred) && skred != dr.AC23)
                    {
                        sb.AppendLine("Vai kredīta 3. pazīmei nevajadzētu būt [" + skred + "]");
                        sb.AppendLine();
                    }

                    if (c1 == '6' || c1 == '8' || c2 == '6' || c2 == '8')
                    {
                        if ("LIENIESUB".IndexOf(dr.AC23) == -1)
                        {
                            sb.AppendLine("Vai kredīta 3. pazīmei nevajadzētu būt LIE, NIE");
                            sb.AppendLine();
                        }
                    }
                    else if (c1 == '7' || c2 == '7')
                    {
                        if ("LIZ1NIZ1PIZDIZMIZ".IndexOf(dr.AC23) == -1)
                        {
                            sb.AppendLine("Vai kredīta 3. pazīmei nevajadzētu būt LIZ, LIZ1, NIZ, NIZ1, PIZ");
                            sb.AppendLine();
                        }

                    }

                }

            }


            if (MyData.Params.UPRPVN)
            {
                bool bpvnreqpvn = MyData.Params.UPRPVNREQPVN;
                bool bpvnreqien = MyData.Params.UPRPVNREQIEN;

                bool bpvn5 = MyData.Params.UPRPVN5;
                string spvn5 = MyData.Params.UPRPVN5V;

                int dp3 = dr.AC15 != null ? AcPVNPz3(dr.AC15) : -1;
                int kp3 = dr.AC25 != null ? AcPVNPz3(dr.AC25) : -1;

                c1 = dr.AC11[0];
                c2 = dr.AC21[0];

                // Hard VAT checks. dp3/kp3 is -1 also when the side has no VAT code, so "no code" fails these checks too;
                // only the explicit code "0" opts out. Net-amount codes are flagged in the catalogue (F_ACPVN.PZ6: 1 sales, 2 purchases):
                //   rule 6 (UPRPVNREQPVN): the VAT account 5731 needs a code that is not a net amount of a sale or purchase;
                //   rule 7 (UPRPVNREQIEN): an income account (6*) needs an income code, on either side (sale returns
                //   are on the debit side);
                //   rule 5xx (UPRPVN5): a payment's VAT part (cash flow 5731) needs a code that is not a net amount either.
                if (bpvnreqpvn && dr.AC11 == "5731" && dr.AC15 != "0"
                    && (dp3 == -1 || DataTasksF.IsNetAmountCode(dr.AC15)))
                {
                    MyMainForm.ShowError("Debeta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                if (bpvnreqpvn && dr.AC21 == "5731" && dr.AC25 != "0"
                    && (kp3 == -1 || DataTasksF.IsNetAmountCode(dr.AC25)))
                {
                    MyMainForm.ShowError("Kredīta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                if (bpvnreqien && c1 == '6' && dr.AC15 != "0"
                    && !DataTasksF.IsIenemumi(dr.AC15))
                {
                    MyMainForm.ShowError("Debeta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                // Rule 7 (UPRPVNREQIEN), credit side.
                if (bpvnreqien && c2 == '6' && dr.AC25 != "0"
                    && !DataTasksF.IsIenemumi(dr.AC25))
                {
                    MyMainForm.ShowError("Kredīta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                if (bpvn5 && dr.AC12 == "5731" && dr.AC15 != "0"
                    && (dp3 == -1 || DataTasksF.IsNetAmountCode(dr.AC15)))
                {
                    MyMainForm.ShowError("Debeta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                if (bpvn5 && dr.AC22 == "5731" && dr.AC25 != "0"
                    && (kp3 == -1 || DataTasksF.IsNetAmountCode(dr.AC25)))
                {
                    MyMainForm.ShowError("Kredīta PVN pazīme nepareiza.");
                    e.Cancel = true;
                    return;
                }

                // Payment split into net and VAT parts: the VAT part (cash flow 5731) should carry an auxiliary code
                // (report group 9 or 10: 5xx "again VAT", 400, Axx budget payments) so it stays out of the VAT return.
                // Of these only the 5xx codes are VAT amounts (pz5 1) and count in the document VAT total.
                if (bpvn5 && dr.AC11 != "5731" && dr.AC12 == "5731" &&
                    dr.AC15 != "0" && !(dp3 == 9 || dp3 == 10))
                {
                    sb.AppendLine("Vai debeta PVN pazīmei nevajadzētu būt 5xx, Axx");
                    sb.AppendLine();
                }

                if (bpvn5 && dr.AC21 != "5731" && dr.AC22 == "5731" &&
                    dr.AC25 != "0" && !(kp3 == 9 || kp3 == 10))
                {
                    sb.AppendLine("Vai kredīta PVN pazīmei nevajadzētu būt 5xx, Axx");
                    sb.AppendLine();
                }
            }

            // Reverse-charge purchase VAT (report group 5: M12, B12, K101 …) is booked 5731 to 5731 with the code on one
            // side and "0" on the other (debit for a purchase, credit for returned goods). A code on both sides is
            // counted twice in the VAT return. EU acquisitions (D 5731 331 / K 5731 233) are not group 5 and stay valid.
            if (dr.AC11 == "5731" && dr.AC21 == "5731")
            {
                bool rev15 = dr.AC15 != null && AcPVNPz3(dr.AC15) == 5;
                bool rev25 = dr.AC25 != null && AcPVNPz3(dr.AC25) == 5;
                if ((rev15 && dr.AC25 != "0") || (rev25 && dr.AC15 != "0"))
                {
                    sb.AppendLine("Apgrieztā PVN grāmatojumā 5731 - 5731 vienas puses PVN pazīmei jābūt \"0\"");
                    sb.AppendLine();
                }
            }

            if (sb.Length != 0)
            {
                warnAfterValidation = sb.ToString();
                //MyMainForm.ShowWarning(sb.ToString());
            }

        }

        // "Info": how many documents and postings are added / changed / deleted and not yet saved.
        private void toolStripButtonInfo_Click(object sender, EventArgs e)
        {
            if (!dgvDocs.EndEdit()) return;
            if (!dgvOps.EndEdit()) return;
            string s1 = bsOPSd.GetStats();
            string s2 = bsOPS.GetStats();
            if (s1 == null || s2 == null) return;
            MyMainForm.ShowWarning("Nesaglabātie ieraksti\n  dokumenti: "
                + s1 + "\n  kontējumi: " + s2);
        }

        /// <summary>Delete confirmation, unless switched off in the settings (AskBeforeDelete).</summary>
        private bool AskCanDeleteDoc()
        {
            if (!MyData.Params.AskBeforeDelete) return true;
            DialogResult response = MyMessageBox.Show("Vai dzēst dokumentu?",
                "",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2,
                MyMainForm);

            return response == DialogResult.Yes;
        }

        /// <summary>Delete confirmation for a posting (AskBeforeDelete).</summary>
        private bool AskCanDeleteOp()
        {
            if (!MyData.Params.AskBeforeDelete) return true;
            DialogResult response = MyMessageBox.Show("Vai dzēst ierakstu?",
                "",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2,
                MyMainForm);

            return response == DialogResult.Yes;
        }

        // Del key in a grid: ask before deleting a saved row (the new-row placeholder needs no question).
        private void dgvDocs_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (!e.Row.IsNewRow)
            {
                if (!AskCanDeleteDoc()) e.Cancel = true;
            }
        }

        private void dgvOps_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (!e.Row.IsNewRow)
            {
                if (!AskCanDeleteOp()) e.Cancel = true;
            }
        }

        // The navigator serves both grids; it is switched to the grid that has the focus (dgvDocs_Enter / dgvOps_Enter).
        private void bnavNav_ItemDeleting(object sender, CancelEventArgs e)
        {
            if (bnavNav.BindingSource == bsOPSd)
            {
                if (!AskCanDeleteDoc()) e.Cancel = true;
                return;
            }
            if (bnavNav.BindingSource == bsOPS)
            {
                if (!AskCanDeleteOp()) e.Cancel = true;
                return;
            }
        }

        private void dgvDocs_Enter(object sender, EventArgs e)
        {
            bnavNav.BindingSource = bsOPSd;
            bnavNav.DataGrid = dgvDocs;
            toolStripLabel1.Text = "Dokumenti:";
        }

        private void dgvOps_Enter(object sender, EventArgs e)
        {
            bnavNav.BindingSource = bsOPS;
            bnavNav.DataGrid = dgvOps;
            toolStripLabel1.Text = "Ieraksti:";
        }

        /// <summary>Ctrl+Ins in the postings grid: appends a copy of the current posting (rules run as for typed values).</summary>
        private void CopyOpsRow()
        {
            if (dgvOps.CurrentCell == null || dgvOps.CurrentRow == null) return;
            if (dgvOps.CurrentRow.IsNewRow || dgvOps.IsCurrentCellDirty) return;
            if (!dgvOps.EndEditX()) return;

            if (dgvOps.CurrentRow == null || dgvOps.CurrentRow.IsNewRow) return;

            bsOPS.CopyCurrent();

        }

        /// <summary>
        /// Ctrl+Ins in the documents grid: copies the current document with all its postings (CopyCurrent over
        /// relation 0, OPSd→OPS) and gives it the last entered date. Everything else is copied as is, including the
        /// VAT date DT2, the series/number and the partner; ZNR and IDs are assigned on save. The copied postings are
        /// loaded with LoadDataRow, so the correction rules do not run on them; the date change re-converts currencies.
        /// </summary>
        private void CopyDocsRow()
        {
            if (dgvDocs.CurrentCell == null) return;
            if (dgvDocs.CurrentRow == null) return;
            if (dgvDocs.CurrentRow.IsNewRow) return;
            if (dgvDocs.IsCurrentCellDirty) return;
            if (!dgvDocs.EndEdit()) return;
            if (!dgvDocs.EndEditX()) return;

            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;

            var dr = bsOPSd.CopyCurrent(0) as klonsDataSet.OPSdRow;
            if (dr == null) return;

            dgvDocs.CurrentCell = dgvDocs.CurrentRow.Cells[dgcDocsDate.Index];
            if (lastDate != DateTime.MinValue)
            {
                //dgvDocs.BeginEdit(false);
                //dgvDocs.CurrentRow.Cells[dgcDocsDate.Index].Value = lastDate;
                //dgvDocs.EndEdit();
                dr.Dete = lastDate;
                dgvDocs.InvalidateCell(dgcDocsDate.Index, dgvDocs.CurrentRow.Index);
                //dgvDocs.RefreshCurrent();
            }
            //dgvDocs.InvalidateCell(dgcDocsNrx.Index, dgvDocs.CurrentRow.Index);
            CheckOpsGrid();
        }

        // "Kopēt": copies a document or a posting, whichever grid the navigator is on.
        private void ToolStripButtonCopy_Click(object sender, EventArgs e)
        {
            if (bnavNav.BindingSource == bsOPSd)
                CopyDocsRow();
            if (bnavNav.BindingSource == bsOPS)
                CopyOpsRow();
        }

        // Postings grid keys: F5 picker, Ctrl+Del delete (and save), Shift+Ins new row, Ctrl+Ins copy, Ctrl+Tab to documents.
        private void dgvOps_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvOps.CurrentCell == null) return;
            if (e.KeyCode == Keys.F5)
            {
                dgvOpsGetCellValue(sender, dgvOps.CurrentCell.ColumnIndex);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                if (!dgvOps.EndEdit()) return;
                if (dgvOps.CurrentRow != null && !dgvOps.CurrentRow.IsNewRow)
                {
                    DeleteCurrent();
                    e.Handled = true;
                }
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvOps.EndEdit()) return;
                dgvOps.MoveToNewRow();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Control)
            {
                CopyOpsRow();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.Tab)
            {
                dgvDocs.Select();
                e.Handled = true;
                return;
            }

        }

        // Documents grid keys: F3 / Shift+F3 find next / previous, F4 on the partner cell opens the partner list at the typed code,
        // F5 picker, Ctrl+Del delete (and save), Shift+Ins new row, Ctrl+Ins copy, Ctrl+Tab to postings.
        private void dgvDocs_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvDocs.CurrentCell == null) return;
            if (e.KeyCode == Keys.F3)
            {
                if (tsbSearch.Text == "")
                {
                    tsbSearch.Focus();
                    e.Handled = true;
                    return;
                }
                if (e.Shift)
                {
                    SearchText(false, false);
                }
                else
                {
                    SearchText(false, true);
                }
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.F4)
            {
                if (dgvDocs.CurrentCell.ColumnIndex == dgcDocsClid.Index)
                {
                    GetClId();
                }
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.F5)
            {
                dgvDocsGetCellValue(sender, dgvDocs.CurrentCell.ColumnIndex);
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                if (!dgvDocs.EndEdit()) return;
                if (dgvDocs.CurrentRow != null && !dgvDocs.CurrentRow.IsNewRow)
                {
                    DeleteCurrent();
                    e.Handled = true;
                }
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvDocs.EndEdit()) return;
                dgvDocs.MoveToNewRow();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Control)
            {
                CopyDocsRow();
                e.Handled = true;
                return;
            }
            if (e.Control && e.KeyCode == Keys.Tab)
            {
                dgvOps.Select();
                e.Handled = true;
                return;
            }

        }

        // Helpers that look at both sides of a posting: a VAT code may be on the debit (input VAT) or on the
        // credit side (output VAT).
        private bool IsPVNx(string dac5, string kac5)
        {
            return DataTasksF.IsPVN(dac5) || DataTasksF.IsPVN(kac5);
        }

        private bool IsGoodPVNx(string dac5, string kac5)
        {
            return DataTasksF.IsGoodPVN(dac5) || DataTasksF.IsGoodPVN(kac5);
        }

        /// <summary>Split rate of a posting: the debit VAT code's rate if it has one, else the credit code's (GetPVNRateA).</summary>
        private int GetPVNRateAX(string dac5, string kac5, DateTime date)
        {
            int k = DataTasksF.GetPVNRateA(dac5, date);
            if (k > 0) return k;
            return DataTasksF.GetPVNRateA(kac5, date);
        }

        /// <summary>
        /// Document totals in EUR from its postings: VAT = sum of postings with a VAT-amount code; total = sum of
        /// all postings except self-assessed VAT (type 2), which is booked on both sides and does not increase the
        /// amount payable.
        /// </summary>
        private bool GetDocSums2(klonsDataSet.OPSdRow docrow
            , out decimal sum, out decimal pvn)
        {
            sum = 0.0M;
            pvn = 0.0M;

            if (docrow == null) return false;
            var opsrows = docrow.GetOPSRows();
            if (opsrows == null || opsrows.Length == 0) return false;

            klonsDataSet.OPSRow dr;

            for (int i = 0; i < opsrows.Length; i++)
            {
                dr = opsrows[i];
                if (IsPVNx(dr.AC15, dr.AC25))
                {
                    pvn += dr.Summ;  // all VAT-amount types, including self-assessed (type 2)
                    if (IsGoodPVNx(dr.AC15, dr.AC25))
                    {
                        sum += dr.Summ;
                    }
                }
                else
                {
                    sum += dr.Summ;
                }
            }
            return true;
        }

        /// <summary>The DataRow behind a grid row; null for the new-row placeholder.</summary>
        public DataRow GetDataGridRowObject(DataGridViewRow dgr)
        {
            if (dgr == null || dgr.IsNewRow) return null;
            try
            {
                object o = dgr.DataBoundItem;
                if (o == null) return null;
                var drv = o as DataRowView;
                if (drv == null) return null;
                return drv.Row;
            }
            catch (Exception)
            {

            }
            return null;
        }

        // Any exception from committing the edit is swallowed without a message.
        private void dgvDocs_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            try
            {
                dgvDocs_CellEndEdit_A(e);
            }
            catch (Exception) { }
        }

        // After typing a total or VAT, commit the row edit at once, so the split (OPSd_ColumnChenged) shows immediately.
        private void dgvDocs_CellEndEdit_A(DataGridViewCellEventArgs e)
        {
            string collname = e.ColumnIndex == -1 ? "" : dgvDocs.Columns[e.ColumnIndex].Name;
            //Debug.Print("dgvDocs_CellEndEdit {0} {1}", e.RowIndex, collname);
            //bsOPSd.ResetBindings(false);
            if (e.ColumnIndex == dgcDocsSumm.Index ||
                e.ColumnIndex == dgcDocsPVN.Index)
            {
                dgvDocs.EndEditX();
            }
        }

        // Last date typed or parsed in this form (today until then): default date of new and copied documents,
        // the base month/year for day-only date entry, and the fallback for an empty document date.
        private DateTime lastDate = DateTime.MinValue;


        /// <summary>
        /// Fast date entry: a full date is accepted as usual; "28" means day 28 of the month/year of the last
        /// date entered, "28.3" day 28 of March of that year. The last date also becomes the default date of the
        /// next new or copied document. The VAT date column (DT2) accepts full dates only.
        /// </summary>
        private void dgvDocs_CellParsing(object sender, DataGridViewCellParsingEventArgs e)
        {
            if (e.ColumnIndex == dgcDocsDate.Index)
            {
                if (e.Value == null || e.Value == DBNull.Value) return;
                if (!(e.Value is string)) return;
                string s = (string)e.Value;
                if (string.IsNullOrEmpty(s)) return;
                if (lastDate == DateTime.MinValue)
                    lastDate = DateTime.Today;
                DateTime dt;
                if (Utils.StringToDate(s, out dt))
                {
                    e.Value = dt;
                    lastDate = dt;
                    e.ParsingApplied = true;
                    return;
                }

                if (lastDate == DateTime.MinValue) return;

                string[] ss = s.Split('.');
                if (ss.Length > 2) return;

                int dd, mm = -1;

                if (!int.TryParse(ss[0], out dd)) return;
                if (ss.Length == 1)
                {
                    try
                    {
                        dt = new DateTime(lastDate.Year, lastDate.Month, dd);
                    }
                    catch (Exception)
                    {
                        return;
                    }
                    e.Value = dt;
                    lastDate = dt;
                    e.ParsingApplied = true;
                    return;
                }

                if (!int.TryParse(ss[1], out mm)) return;
                try
                {
                    dt = new DateTime(lastDate.Year, mm, dd);
                }
                catch (Exception)
                {
                    return;
                }
                e.Value = dt;
                lastDate = dt;
                e.ParsingApplied = true;
                return;
            }
            if (e.ColumnIndex == dgcDocsDT2.Index)
            {
                if (e.Value == null || e.Value == DBNull.Value) return;
                if (!(e.Value is string)) return;
                string s = (string)e.Value;
                if (string.IsNullOrEmpty(s)) return;
                DateTime dt;
                if (Utils.StringToDate(s, out dt))
                {
                    e.Value = dt;
                    e.ParsingApplied = true;
                    return;
                }

            }
        }

        // "Ierakstu žurnāls": saves first, then opens the posting filter (which refills the shared journal tables, F-15).
        private void tsbIeraksti_Click(object sender, EventArgs e)
        {
            if (!dgvDocs.EndEditX() || !dgvOps.EndEditX()) return;
            if (!SaveData()) return;
            MyMainForm.ShowFormOPSFilter();
        }

        // "Pārlasīt": saves, then reloads the journal with the saved filter; the rules are suspended during the fill.
        private void tbsRefresh_Click(object sender, EventArgs e)
        {
            if (!dgvDocs.EndEditX() || !dgvOps.EndEditX()) return;
            if (!SaveData()) return;
            try
            {
                EnableDetailUpdate(false);
                FillDocsByParams();
            }
            finally
            {
                EnableDetailUpdate(true);
            }
        }

        // Tool tips show the names behind codes (partners here; accounts and dimensions in the postings grid).
        private void dgvDocs_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex == -1 || e.RowIndex == dgvDocs.NewRowIndex || e.ColumnIndex == -1) return;
            var o = dgvDocs[e.ColumnIndex, e.RowIndex].Value;
            if (o == null || o == DBNull.Value) return;
            if (e.ColumnIndex == dgcDocsClid.Index ||
                e.ColumnIndex == dgcDocsClid2.Index)
            {
                string s = o.ToString();
                if (string.IsNullOrEmpty(s)) return;
                e.ToolTipText = DataTasksF.GetClName(s);
                return;
            }
        }

        private void dgvOps_CellToolTipTextNeeded(object sender, DataGridViewCellToolTipTextNeededEventArgs e)
        {
            if (e.RowIndex == -1 || e.RowIndex == dgvOps.NewRowIndex || e.ColumnIndex == -1) return;
            var o = dgvOps[e.ColumnIndex, e.RowIndex].Value;
            if (o == null || o == DBNull.Value) return;
            string s = o.ToString();
            if (string.IsNullOrEmpty(s)) return;
            if (e.ColumnIndex == dgcOpsAC11.Index ||
                e.ColumnIndex == dgcOpsAC12.Index ||
                e.ColumnIndex == dgcOpsAC21.Index ||
                e.ColumnIndex == dgcOpsAC22.Index)
            {
                e.ToolTipText = DataTasksF.GetAcName(s);
                return;
            }
            if (e.ColumnIndex == dgcOpsAC13.Index ||
                e.ColumnIndex == dgcOpsAC23.Index)
            {
                e.ToolTipText = DataTasksF.GetAc3Name(s);
                return;
            }
            if (e.ColumnIndex == dgcOpsAC14.Index ||
                e.ColumnIndex == dgcOpsAC24.Index)
            {
                e.ToolTipText = DataTasksF.GetAc4Name(s);
                return;
            }
            if (e.ColumnIndex == dgcOpsAC15.Index ||
                e.ColumnIndex == dgcOpsAC25.Index)
            {
                e.ToolTipText = DataTasksF.GetAc5Name(s);
                return;
            }

        }

        /// <summary>
        /// Saves on close. If the save fails the form still closes: the unsaved rows stay in the shared in-memory
        /// tables (they are saved by the next successful save, or lost when the journal is refilled or the program
        /// closes), and the DataTable rules are detached with the form.
        /// </summary>
        private void FormDocs_FormClosing(object sender, FormClosingEventArgs e)
        {
            SaveColumnWidthsToSettings();
            if (!SaveData())
            {
                MyMainForm.ShowWarning("Logs tiks aizvērt, bet\ndatos bija kļūda.");
                //e.Cancel = true;
                return;
            }
        }

        // A value the grid could not parse: drop pending warnings, the grid shows its own error.
        private void dgvDocs_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            warnAfterValidation = null;
        }

        private void dgvOps_DataError(object sender, DataGridViewDataErrorEventArgs e)
        {
            warnAfterValidation = null;
        }

        /// <summary>
        /// Prints a cash receipt order (KIeO) or cash payment order (KIzO), or their receipt-slip variants, for the
        /// current document. Data comes from SP_F_REP_KIEO_1 via ROps1a, one row per posting, with both the partner
        /// (CLID) and the settlement person (CLID2 – who actually paid or received the cash).
        /// </summary>
        private void DoKasesOrderis(int reportid)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!SaveData()) return;
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;

            int did = (int)dgvDocs.CurrentRow.Cells[dgcDocsId.Index].Value;
            ROps1aTableAdapter ad1 = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            ReportViewerData rd = new ReportViewerData();

            if (!MyData.ReportHelperF.CheckForErrors(() =>
            {
                ad1.FillBy_kieo_1(MyData.DataSetKlonsFRep.ROps1a, did);
            })) return;

            MyData.ReportHelperF.PrepareRops1aForKO();

            switch (reportid)
            {
                case 0:
                    rd.FileName = "Report_KIEO_1";
                    break;
                case 1:
                    rd.FileName = "Report_KIZO_1";
                    break;
                case 2:
                    rd.FileName = "Report_KIEOkv_1";
                    break;
                case 3:
                    rd.FileName = "Report_KIZOkv_1";
                    break;
            }
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;
            rd.AddReportParameters(
                new string[]
                {
                    "RCOMPNAME", MyData.Params.CompName,
                    "RREGNR", MyData.Params.CompRegNr,
                    "RPVNREGNR", MyData.Params.CompRegNrPVN
                });

            MyMainForm.ShowReport(rd);
        }

        private void kasesIeņēmumuOrderisToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            DoKasesOrderis(0);
        }

        private void kasesIzdevumuOrderisToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoKasesOrderis(1);
        }

        private void kasesIeņēmumuOrderaKvītsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoKasesOrderis(2);
        }

        private void kasesIzdevumuOrderaKvītsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoKasesOrderis(3);
        }

        /// <summary>
        /// "Saistītie dokumenti" (Alt+A): when booking a payment, find the earlier invoice(s) of the same partner
        /// (optionally with the same document number) and take over their total, VAT, text and number. If the
        /// first posting is a creditor payment (D 531x with expense cash flow 7*) or a debtor receipt (K 231x with
        /// income cash flow 6*), its cash-flow account is set to the invoice's expense/income account, so the
        /// payment lands on the right line of the cash-flow and income/expense reports.
        /// </summary>
        private void DoLinkedDocs()
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (dgvDocs.IsCurrentCellDirty)
            {
                if (!dgvDocs.EndEdit()) return;
            }
            if (dgvDocs.CurrentRow == null) return;
            if (bsOPS.Count == 0)
            {
                MyMainForm.ShowInfo("Dokumentam nav kontējumu.");
                return;
            }
            string clid = dgvDocs.CurrentRow.Cells[dgcDocsClid.Index].Value.AsString();
            string docsr = dgvDocs.CurrentRow.Cells[dgcDocsDocSt.Index].Value.AsString().Zn();
            string docnr = dgvDocs.CurrentRow.Cells[dgcDocsDocNr.Index].Value.AsString().Zn();
            if (clid == null)
            {
                MyMainForm.ShowInfo("Jāievada dokumenta numurs un persona.");  // only the partner is required; the number narrows the search
                return;
            }

            Form_LinkedDocs f = new Form_LinkedDocs(clid, docnr);
            if (f.ShowDialog(MyMainForm) != DialogResult.OK) return;

            decimal summ = f.Summ;
            decimal pvn = f.PVN;
            string descr = f.Descr;
            string ac1 = f.AC1;
            string docnr2 = f.Docnr_out;
            string docsr2 = f.Docsr_out;

            var dr = dgvDocs.GetCurrentDataRow() as klonsDataSet.OPSdRow;
            if (dr == null) return;

            if (!string.IsNullOrEmpty(descr) && dr.Descr != descr)
            {
                dr.Descr = descr;
            }
            if (string.IsNullOrEmpty(docsr) && !string.IsNullOrEmpty(docsr2) && dr.DocSt != docsr2)
            {
                dr.DocSt = docsr2;
            }
            if (string.IsNullOrEmpty(docnr) && !string.IsNullOrEmpty(docnr2) && dr.DocNr != docnr2)
            {
                dr.DocNr = docnr2;
            }

            // Setting the total runs the split (net + VAT at the code's rate); setting the VAT next puts the invoice's exact
            // VAT on the VAT posting (SetDocSums2), so a payment split into net and aux-5xx VAT parts matches the invoice.
            dr.Summ = summ;
            dr.PVN = pvn;

            if (ac1 != null)
            {
                var ops = dr.GetOPSRows();
                if (ac1 != null && ops != null && ops.Length > 0)
                {
                    if (ops[0].AC11.LeftMax(3) == "531" &&
                        ops[0].AC12.LeftMax(1) == "7" &&
                        ops[0].AC12 != ac1)
                    {
                        ops[0].AC12 = ac1;
                    }
                    else if (ops[0].AC21.LeftMax(3) == "231" &&
                             ops[0].AC22.LeftMax(1) == "6" &&
                             ops[0].AC22 != ac1)
                    {
                        ops[0].AC22 = ac1;
                    }
                }
            }

            dgvDocs.RefreshCurrent();
        }

        private void toolStripButton1_Click(object sender, EventArgs e)
        {
            DoLinkedDocs();
        }

        private void vienkārssRēķinsToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!SaveData()) return;
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            int id = (int)(dgvDocs.CurrentRow.Cells[dgcDocsId.Index].Value);
            if (id < 0) return;
            MyMainForm.ShowFormDialog(typeof(FormRep_Rekins1), id);
        }
        private void rēkins2ToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!SaveData()) return;
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            int id = (int)(dgvDocs.CurrentRow.Cells[dgcDocsId.Index].Value);
            if (id < 0) return;
            MyMainForm.ShowFormDialog(typeof(FormRep_Rekins2), id, 2);
        }
        private void rēķinsArDaudzumiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!SaveData()) return;
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            int id = (int)(dgvDocs.CurrentRow.Cells[dgcDocsId.Index].Value);
            if (id < 0) return;
            MyMainForm.ShowFormDialog(typeof(FormRep_Rekins2), id, 1);
        }
        private void pavadzīmeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!SaveData()) return;
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            int id = (int)(dgvDocs.CurrentRow.Cells[dgcDocsId.Index].Value);
            if (id < 0) return;
            MyMainForm.ShowFormDialog(typeof(FormRep_RekinsPZ1), id, 1);
        }

        private void dgvDocs_Leave(object sender, EventArgs e)
        {
        }

        // Defaults for documents added through the binding source (navigator "Jauns", copy): last date, user, now.
        private void bsOPSd_AddingNew(object sender, AddingNewEventArgs e)
        {
            var rv = e.NewObject as DataRowView;
            if (rv == null) return;
            var dr = rv.Row as klonsDataSet.OPSdRow;

            //Debug.Print("bsOPSd_AddingNew ");

            if (lastDate == DateTime.MinValue)
                lastDate = DateTime.Today;

            dr.Dete = lastDate;
            dr.ZU = KlonsData.St.CurrentUserName;
            dr.ZDt = DateTime.Now;
        }

        // Postings can be entered only for an existing document row (not on the new-row placeholder).
        private void dgvDocs_CurrentCellChanged(object sender, EventArgs e)
        {
            bool dgvOps_enabled = !(dgvDocs.CurrentRow == null || dgvDocs.RowCount == 1 ||
                               dgvDocs.CurrentRow.IsNewRow);
            SetControlEnabled(dgvOps, dgvOps_enabled);
        }

        // Selecting cells in two or more document rows shows the sum of their totals (e.g. to match one bank
        // payment that covers several invoices).
        private void dgvDocs_SelectionChanged(object sender, EventArgs e)
        {
            if (dgvDocs.SelectedCells.Count == 0) return;
            if (IsLoading || IsFormClosing || dgvDocs.RowCount == 1 || dgvDocs.SelectedCells.Count == 1)
            {
                tsbSum.Visible = false;
                return;
            }
            var rowids = new List<int>();
            for (int i = 0; i < dgvDocs.SelectedCells.Count; i++)
            {
                var datacell = dgvDocs.SelectedCells[i];
                if (datacell.RowIndex == dgvDocs.NewRowIndex) continue;
                if (!rowids.Contains(datacell.RowIndex))
                    rowids.Add(datacell.RowIndex);
            }
            if (rowids.Count < 2)
            {
                tsbSum.Visible = false;
                return;
            }
            var sum = rowids
                .Select(x => (decimal)(dgvDocs.Rows[x].Cells[dgcDocsSumm.Index].Value))
                .Sum();
            tsbSum.Text = sum.ToString("N2");
            tsbSum.Visible = true;
        }

        /// <summary>Moves to the document with this ID, if loaded (Form_OpsFilter "Atrast dokumentos").</summary>
        public void SearchId(int id)
        {
            if (bsOPSd.Count == 0) return;
            if (!dgvDocs.EndEditX()) return;

            for (int i = 0; i < bsOPSd.Count; i++)
            {
                var rv1 = bsOPSd[i] as DataRowView;
                var dr = rv1.Row as klonsDataSet.OPSdRow;
                if (dr.id == id)
                {
                    bsOPSd.Position = i;
                }
            }
        }

        /// <summary>
        /// Case-insensitive substring search in the current column, from <paramref name="startindex"/> forward or
        /// backward. Returns the binding-source index or -1.
        /// </summary>
        private int SearchText(string text, int colindex,
            int startindex = 0, bool forward = true)
        {
            string propname = dgvDocs.Columns[colindex].DataPropertyName;
            if (bsOPSd.Count == 0) return -1;
            if (startindex < 0 || startindex >= bsOPSd.Count) return -1;
            if (string.IsNullOrEmpty(text)) return -1;
            var rv = bsOPSd[startindex] as DataRowView;
            if (rv == null) return -1;
            int colnr = rv.Row.Table.Columns.IndexOf(propname);
            if (colnr == -1) return -1;
            int di = forward ? 1 : -1;
            object o;
            string val;
            text = text.ToLower();
            for (int i = startindex; i >= 0 && i < bsOPSd.Count; i += di)
            {
                var rv1 = bsOPSd[i] as DataRowView;
                o = rv1.Row[colnr];
                if (o == null || o == DBNull.Value) continue;
                val = o.ToString();
                if (val.ToLower().Contains(text))
                {
                    return i;
                }
            }
            return -1;
        }

        /// <summary>Search box: from the first row (Enter) or next / previous from the current row (F3, Shift+F3, arrows).</summary>
        private void SearchText(bool fromfirst = true, bool forward = true)
        {
            if (dgvDocs.CurrentRow == null || dgvDocs.CurrentRow.IsNewRow) return;
            if (!dgvDocs.EndEditX()) return;

            int startindex = dgvDocs.CurrentRow.Index;
            startindex = fromfirst ? 0 : (forward ? startindex + 1 : startindex - 1);
            string text = tsbSearch.Text;
            if (text == "") return;
            int newindex = SearchText(text, dgvDocs.CurrentCell.ColumnIndex, startindex, forward);
            if (newindex == -1)
            {
                MyMainForm.ShowInfo("Tekts [" + text + "] netika atrasts.");
                return;
            }
            dgvDocs.CurrentCell = dgvDocs[dgvDocs.CurrentCell.ColumnIndex, newindex];
        }

        private void tsbSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                SearchText();
                dgvDocs.Focus();
                e.Handled = true;
                return;
            }
            if (e.KeyChar == (char)Keys.Escape)
            {
                dgvDocs.Focus();
                e.Handled = true;
                return;
            }
        }

        private void tsbSearchPrev_Click(object sender, EventArgs e)
        {
            SearchText(false, false);
            dgvDocs.Focus();
        }

        private void tsbSearchNext_Click(object sender, EventArgs e)
        {
            SearchText(false, true);
            dgvDocs.Focus();
        }

        // Ctrl+F: to the search box. F12 on the document VAT cell: compute VAT from the net postings (SetCalcDocPVN).
        private void dgvDocs_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyData == (Keys.F | Keys.Control))
            {
                tsbSearch.Focus();
            }
            if (e.KeyData == Keys.F12 && !dgvDocs.IsCurrentCellInEditMode &&
                dgvDocs.CurrentCell != null && dgvDocs.CurrentCell.ColumnIndex == dgcDocsPVN.Index)
            {
                var dr = bsOPSd.CurrentDataRow as klonsDataSet.OPSdRow;
                if (dr != null)
                {
                    SetCalcDocPVN(dr);
                }
            }
        }

        private void tsbSearch_Enter(object sender, EventArgs e)
        {
            tsbSearch.Text = "";
        }

        private void oPSdBindingNavigatorSaveItem_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        // A posting added or removed: repaint the document row (its totals) and update the save button.
        private void bsOPS_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (!detail_update_enabled) return;
            if (e.ListChangedType == ListChangedType.ItemDeleted ||
                //e.ListChangedType == ListChangedType.ItemChanged ||
                e.ListChangedType == ListChangedType.ItemAdded)
            {
                dgvDocs.RefreshCurrent();
            }
            SetSaveButton(HasChanges());
        }

        private void bsOPSd_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            if (!detail_update_enabled) return;
            SetSaveButton(HasChanges());
        }

        private void SetSaveButton(bool red)
        {
            bnavNav.SetSaveButton(oPSdBindingNavigatorSaveItem, red);
        }
        /// <summary>True if the shared journal tables hold unsaved changes (drives the red save button).</summary>
        private bool HasChanges()
        {
            return bsOPS.HasChanges() || bsOPSd.HasChanges();
        }

        private void CheckSave()
        {
            SetSaveButton(HasChanges());
        }

        // you get CellEndEdit after Binding source PositionChanged
        // when you end cell edit with move to next datagrid row

        private void dgvDocs_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        private void dgvOps_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        // When false (set by EnableDetailUpdate during bulk operations from other forms) the postings grid is
        // detached and the DataTable event rules are skipped.
        private bool detail_update_enabled = true;
        /// <summary>Binds the postings grid to the child rows of the current document, or detaches it.</summary>
        public void CheckOpsGrid(bool setnull = false)
        {
            DataRowView dv = bsOPSd.Current as DataRowView;
            if (dv == null
                || setnull
                || dv.Row.RowState == DataRowState.Deleted
                //|| dv.Row.RowState == DataRowState.Detached
                )
            {
                SetControlEnabled(dgvOps, false);
                var ac = this.ActiveControl;
                bsOPS.DataSource = null;
            }
            else
            {
                if (!detail_update_enabled) return;

                DataView dv1 = dv.CreateChildView(dv.Row.Table.ChildRelations[0]);
                dgvOps.Enabled = true;
                bsOPS.DataSource = dv1;
            }
        }

        private void bsOPSd_CurrentChanged(object sender, EventArgs e)
        {
            CheckOpsGrid();
        }

        /// <summary>
        /// Suspends (false) or resumes the rule handlers and detaches / re-binds the postings grid. Used around bulk
        /// refills of the shared tables (Form_OpsFilter, Pārlasīt).
        /// </summary>
        public void EnableDetailUpdate(bool b)
        {
            detail_update_enabled = b;
            CheckOpsGrid(!b);
        }

        /// <summary>Deletes the current document or posting and saves immediately (deleting is not deferred).</summary>
        public void DeleteCurrent()
        {
            bnavNav.DeleteCurrent();
            SaveData();
        }

        private void bindingNavigatorDeleteItem_Click(object sender, EventArgs e)
        {
            DeleteCurrent();
        }

        /// <summary>True when a document row is current.</summary>
        private bool CanEditDocsCurrentCell()
        {
            if (bsOPSd.Count == 0 || bsOPSd.Current == null) return false;
            return true;
        }

        /// <summary>Puts a picked value into the editor of the current document cell (combo or pick-row text box).</summary>
        private void SetCurrentDocEditorValue(string value)
        {
            if (ActiveControl == null) return;
            try
            {
                dgvDocs.BeginEdit(false);
                if (dgvDocs.EditingControl is MyMcComboBox cb1)
                {
                    cb1.SelectedValue = value;
                }
                else if (dgvDocs.EditingControl is MyPickRowTextBox2 cb2)
                {
                    cb2.SelectedValue = value;
                }
                dgvDocs.EndEdit();
            }
            catch (Exception) { }
        }

        /// <summary>Opens the partner list positioned at the typed code (Form_Persons.GetClId); null if cancelled.</summary>
        public string GetClId(string clid)
        {
            return Form_Persons.GetClId(clid);
        }

        /// <summary>F4 / editor button on the partner cell: pick the partner from the list and put it into the cell.</summary>
        public void GetClId()
        {
            if (!CanEditDocsCurrentCell()) return;
            var clid = dgvDocs.IsCurrentCellInEditMode ? 
                dgvDocs.EditingControl.Text :
                dgvDocs.CurrentCell.FormattedValue as string;
            var rt = GetClId(clid);
            if (rt == null) return;
            SetCurrentDocEditorValue(rt);
        }

        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsClid)
            {
                GetClId();
                return;
            }
        }
    }

}
