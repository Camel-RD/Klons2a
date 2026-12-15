using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using KlonsF.Classes;
using KlonsF.Forms;
using KlonsF.DataSets.klonsRepDataSetTableAdapters;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using Microsoft.Reporting.WinForms;

namespace KlonsF.FormsReportParams
{
    /// <summary>VAT journal (PVN žurnāls): documents with their VAT amounts spread into columns by the VAT codes' PZ2 category.</summary>
    public partial class FormRep_PVNZ1 : MyFormBaseF
    {
        public FormRep_PVNZ1()
        {
            InitializeComponent();
            CheckMyFontAndColors();
        }

        private DateTime startDate = DateTime.MinValue;
        private DateTime endDate = DateTime.MinValue;
        private int firstPageNr = 1;
        private int firstPRowNr = 1;

        private void FormRepApgr1_Load(object sender, EventArgs e)
        {
            int yr = DateTime.Today.Year;
            cbYear.ItemStrings = new string[]{(yr-1).ToString(), yr.ToString()};
            LoadParams();
            SetControlsUpDownOrder(new Control[][]
            {
                new Control[] {cbYear, cbMonth},
                new Control[] {tbPageNr, tbPageNr},
                new Control[] {tbRowNr, tbRowNr},
                new Control[] {cmDoIt, cmDoIt}
            });
        }


        /// <summary>
        /// Starts on the month of the report end date (PARAMS RED).
        /// </summary>
        private void LoadParams()
        {
            string s = MyData.Params.RED;
            DateTime d1;
            if (!Utils.StringToDate(s, out d1)) return;
            startDate = new DateTime(d1.Year,d1.Month,1);
            endDate = startDate.AddMonths(1).AddDays(-1);
            cbYear.Text = startDate.Year.ToString();
            cbMonth.SelectedIndex = startDate.Month - 1;
        }

        public override void SaveParams()
        {
            MyData.Params.RED = Utils.DateToString(endDate);
        }

        /// <summary>
        /// Year and month (01-12), and the first page and row number: the journal is a numbered register that continues
        /// from the previous month's print.
        /// </summary>
        private string Check()
        {
            string syear = cbYear.Text;
            string smonth = cbMonth.Text;

            if (syear == "" || smonth == "")
                return "Jāievada gads, mēnesis.";

            int year, month;

            if (!int.TryParse(syear, out year) || !int.TryParse(smonth, out month))
                return "Nekorekts gads vai mēnesis";
            
            if (year < 2000 || year >2100)
                return "Nekorekts gads.";

            if (!int.TryParse(tbPageNr.Text, out firstPageNr) || !int.TryParse(tbRowNr.Text, out firstPRowNr))
                return "Nekorekts lapas vai rindas numurs";

            startDate = new DateTime(year, month, 1);
            endDate = startDate.AddMonths(1).AddDays(-1);

            return "OK";
        }

        /// <summary>
        /// SP_F_REP_PVNZ_01: every document of the month with a posting whose VAT code has a journal column (F_ACPVN.PZ2 ≠ 0),
        /// one line per document; debit-side amounts are subtracted and credit-side added in the supply columns, the other
        /// way round in the purchase columns. A code whose PZ2 has no column puts the document in with zeros (the heading code
        /// 110 has PZ2 0 since upgrade 052).
        /// </summary>
        private void DoIt()
        {
            string rt = Check();
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }

            var ad1 = MyData.GetKlonsFRepAdapter("TREPPVNZ1") as TREPPVNZ1TableAdapter;
            if (ad1 == null) return;

            string speriod = string.Format("{0}. gada {1}", startDate.Year, Utils.MonthNames[startDate.Month - 1]);
            
            SaveParams();

            ReportViewerData rd = new ReportViewerData();

            ad1.FillBy_PVNZ1(MyData.DataSetKlonsFRep.TREPPVNZ1, startDate, endDate);
            rd.FileName = "Report_PVNZ_1";

            MyData.ReportHelperF.PrepareTRepDarz1();

            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.TREPPVNZ1;
            rd.AddReportParameters(
                new string[]
                {
                    "RPERIOD", speriod,
                    "CompanyName", MyData.Params.CompNameX,
                    "PRID0", firstPRowNr.ToString(),
                    "PFirstPageNr", firstPageNr.ToString()
                });

            MyMainForm.ShowReport(rd);
        }

        private void cmDoIt_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoIt();

            });
        }

        private void Control_KeyDown(object sender, KeyEventArgs e)
        {
            OnNaviKey(sender, e);
        }

    }
}
