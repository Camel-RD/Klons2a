using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Schema;
using KlonsF.DataSets;
using KlonsF.Classes;
using KlonsF.Forms;
using KlonsF.DataSets.klonsRepDataSetTableAdapters;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using Microsoft.Reporting.WinForms;

namespace KlonsF.FormsReportParams
{
    /// <summary>
    /// VAT return (PVN deklarācija) for a month, quarter, half-year or year, with its annexes and the EDS XML file.
    /// <para>
    /// Pipeline: SP_F_REP_PVN_10 sums postings per VAT code for the period – debit side (AC15) and credit side
    /// (AC25) separately – into ROps2a. <see cref="DoCalc2018"/> then maps VAT codes to return lines (ax[40..80]
    /// = lines 40..70 plus sub-lines 411, 421, 451, 481/482, 511, 531, 561 stored at indexes 71..78; ax[80] = tax
    /// payable). Only the VAT code decides where an amount goes; the balance account is irrelevant.
    /// </para>
    /// <para>
    /// Annexes list documents per partner: PVN1-I domestic purchases (SP_F_REP_PVN_22), PVN1-II EU acquisitions
    /// (_52), PVN1-III supplies (_32), PVN2 EU supplies (_42, by documents _41); documents below the threshold <c>xsumma</c> (normally
    /// 150 EUR) are aggregated instead of listed individually. Periods before 2018 use the old form
    /// (<see cref="DoCalc"/>, Report_PVN_dekl_1); from Oct 2022 the XML root is DokPVNv7.
    /// </para>
    /// Rates 21/12/5% are hard-coded in DoCalc2018 – a statutory rate change needs a code change.
    /// </summary>
    public partial class FormRep_PVNDekl : MyFormBaseF
    {
        public FormRep_PVNDekl()
        {
            InitializeComponent();
            toolStrip1.Renderer = new MyToolStripRenderer(MyData.Settings.ColorTheme);
            CheckMyFontAndColors();
        }

        // Period and form fields set by Check(): imenesis / iceturksnis / ipusgads = month 1–12 / quarter 1–4 /
        // half-year 1–2 (-1 = not that kind; a whole year has all three -1). xsumma = itemisation threshold for
        // the annexes (PARAMS RpvnRG1, normally 150 EUR).
        private DateTime startDate = DateTime.MinValue;
        private DateTime endDate = DateTime.MinValue;
        private DateTime datenow = DateTime.MinValue;
        private int imenesis = -1;
        private int iceturksnis = -1;
        private int ipusgads = -1;
        private string sgads = "";
        private string smenesis = "";
        private string speriods = "";
        private decimal xsumma = 0.00M;

        // Return lines by number: ax[40..70] = lines 40–70, ax[80] = line 80; sub-lines in free slots: 71 = 481,
        // 72 = 482, 73 = 411, 74 = 421, 75 = 451, 76 = 511, 77 = 531, 78 = 561. ax[58] and ax[68] are never set (codes
        // 251/351 are not reported).
        private decimal[] ax = new decimal[100];

        XmlDocument xdoc = null;

        // Restores the last parameters and sets today as the signing date.
        private void FormRepApgr1_Load(object sender, EventArgs e)
        {
            LoadParams();
            tbDateNow.Text = Utils.DateToString(DateTime.Today);

            SetControlsUpDownOrder(new Control[][]
            {
                new Control[] {tbSD, tbED},
                new Control[] {tbDateNow, null},
                new Control[] {tbAmats, null},
                new Control[] {tbVards, null},
                new Control[] {tbUzvards, null},
                new Control[] {tbXSumma, null}
            });
        }


        // Period, signatory and threshold are kept in PARAMS (R* keys), shared with other report forms for RSD/RED.
        private void LoadParams()
        {
            tbSD.Text = MyData.Params.RSD;
            tbED.Text = MyData.Params.RED;
            tbAmats.Text = MyData.Params.RpvAmats;
            tbVards.Text = MyData.Params.RpvVards;
            tbUzvards.Text = MyData.Params.RpvUzvards;
            tbXSumma.Text = MyData.Params.RpvnRG1;
        }

        public override void SaveParams()
        {
            MyData.Params.RSD = tbSD.Text;
            MyData.Params.RED = tbED.Text;
            MyData.Params.RpvAmats = tbAmats.Text;
            MyData.Params.RpvVards = tbVards.Text;
            MyData.Params.RpvUzvards = tbUzvards.Text;
            MyData.Params.RpvnRG1 = tbXSumma.Text;
        }

        /// <summary>
        /// Validates the period (whole months within one year) and works out the period kind required by the form:
        /// one month → ParskMen; Jan–Jun / Jul–Dec → half-year; a calendar quarter → ParskCeturksnis; Jan–Dec → year.
        /// speriods is the fixed-width 'X' marker for the printed form's period boxes.
        /// </summary>
        private string Check()
        {
            if (tbSD.Text == "" || tbED.Text == "")
                return "Jāievada datums.";

            if (!Utils.StringToDate(tbSD.Text, out startDate) ||
                !Utils.StringToDate(tbED.Text, out endDate) ||
                startDate > endDate ||
                startDate.Year != endDate.Year ||
                startDate.Year < 2000 || startDate.Year > 3000 ||
                startDate.Day != 1 ||  // whole months only
                endDate.AddDays(1).Day != 1)
            {
                return "Nekorekts datums.";
            }
            if (!Utils.StringToDate(tbDateNow.Text, out datenow) ||
                datenow.Year < 2000 || datenow.Year > 3000)
            {
                return "Nekorekts izrakstīšanas datums.";
            }
            
            if (!decimal.TryParse(tbXSumma.Text, out xsumma))
                return "Nekorekta summas lauka vērtība.";

            imenesis = -1;
            iceturksnis = -1;
            ipusgads = -1;
            sgads = startDate.Year.ToString();
            smenesis = "  ";
            speriods = "       ";
            int k = -1;
            if (startDate.Month == endDate.Month)
            {
                imenesis = startDate.Month;
                if (startDate.Month < 10)
                    smenesis = "0" + startDate.Month;
                else
                    smenesis = startDate.Month.ToString();
            }
            else
            {
                if (startDate.Month == 1 && endDate.Month == 6)
                {
                    ipusgads = 1;
                    k = 4;
                }
                else if (startDate.Month == 7 && endDate.Month == 12)
                {
                    ipusgads = 2;
                    k = 5;
                }
                else if (startDate.Month % 3 == 1 && endDate.Month == startDate.Month + 2)
                {
                    k = (startDate.Month - 1) / 3;
                    iceturksnis = k + 1;
                }
                else if (startDate.Month == 1 && endDate.Month == 12)
                {
                    k = -1;
                }
                else
                {
                    // Any other multi-month range is reported as the end month (the error return below is disabled), although
                    // the amounts cover the whole range – see ISSUES.md #F-19.
                    imenesis = endDate.Month;
                    if (endDate.Month < 10)
                        smenesis = "0" + endDate.Month;
                    else
                        smenesis = endDate.Month.ToString();
                    //return "Nekorekts datums.";
                }
            }
            if (k > -1)
            {
                if(k > 0)
                    speriods = "        ".Substring(0, k);
                speriods += "X";
                speriods += "        ".Substring(0, 6 - k);
            }
            return "OK";
        }

        private Dictionary<string, decimal> sdeb = new Dictionary<string, decimal>();
        private Dictionary<string, decimal> skred = new Dictionary<string, decimal>();
        private string[] rdata = null;
        // Turnover per VAT code in the period: sd = debit-side total (input VAT / purchases), sc = credit-side total
        // (output VAT / supplies). Missing codes count as zero.
        private decimal sd(string id)
        {
            decimal d;
            if (!sdeb.TryGetValue(id, out d)) return 0.00M;
            return d;
        }

        private decimal sc(string id)
        {
            decimal d;
            if (!skred.TryGetValue(id, out d)) return 0.00M;
            return d;
        }

        // Resets all lines; rdata (the printed form's array) is rebuilt by DoCalc / DoCalc2018.
        private void ClearA()
        {
            for (int i = 0; i < ax.Length; i++)
            {
                ax[i] = 0.00M;
            }
        }

        // Rounds half away from zero, as on invoices and tax forms.
        private decimal MRound(decimal value)
        {
            return KlonsData.RoundA(value, 2);
        }

        /// <summary>
        /// Return lines for periods before 2018 (old PVN declaration layout), same principle as DoCalc2018. Main
        /// differences: no sub-lines 421, 451, 511, 531, 561 (5 % codes are in lines 42/51/56); line 66 is debit side
        /// only, stored negative and added in line 69; line 40
        /// also includes 50 and 51. The code lists are older too: no B03, D03, G01 (411), B14, D14, G12 (52/57/62), 119
        /// (482), 138 (51), 1121 (451).
        /// </summary>
        private void DoCalc()
        {
            sdeb.Clear();
            skred.Clear();
            ClearA();

            foreach (var dr in MyData.DataSetKlonsFRep.ROps2a)
            {
                sdeb[dr.Ac] = dr.TDb;
                skred[dr.Ac] = dr.TCr;
            }

            ax[41] = sc("101") + sc("104") + sc("107") +
                sc("K042") + sc("K043") + sc("K052");

            ax[42] = sc("102") + sc("105") + sc("108");
            //rinda 411
            ax[73] = sc("K041") + sc("K051") + sc("B01") + sc("D01") + sc("M01");
            ax[44] = sc("111");
            ax[45] = sc("112") + sc("K044") + sc("K053");
            ax[46] = sc("117");  // 117 = customs warehouses and free zones outside the EU (owner)
            ax[47] = sc("114");
            ax[48] = sc("115");
            //rinda 481 482
            ax[71] = sc("116") + sc("K046") + sc("K055");  // 116 = exports (owner)
            ax[72] = sc("113") + sc("118");  // 113 = goods installed in another EU state (owner)
            ax[43] = ax[44] + ax[45] + ax[46] + ax[47] + ax[48] + ax[71];

            ax[49] = sc("121");
            ax[50] = sc("131") + sc("133") + sc("135") + sc("136") + sc("137");
            ax[51] = sc("132") + sc("134");
            
            ax[40] = ax[41] + ax[42] + ax[73] + ax[43] +
                     ax[49] + ax[50] + ax[51] + ax[72];

            ax[52] = MRound(ax[41]*0.21M);
            ax[53] = MRound(ax[42]*0.12M);

            decimal axt1, axt2;

            axt1 = sc("201") + sc("202") + sc("204") +
                   sc("205") + sc("206") + sc("207") +
                   sc("K102") + sc("K103") + sc("K106");

            axt2 = Math.Abs(axt1 - ax[52] - ax[53]);
            if (axt2 > 0)
            {
                string ms = string.Format(
                    "No ieņēmumiem aprēķinātais PVN ir: {0:N2}\n" +
                    "No ieņēmumiem iegrāmatotais PVN ir: {1:N2}\n\n" +
                    "Starpība ir: {2:N2}\n\n" +
                    "Ja vēlaties izmantot aprēķināto PVN spiežiet 'Jā'!\n" +
                    "Ja vēlaties izmantot iegrāmatoto PVN spiežiet 'Nē'!",
                    ax[52] + ax[53],
                    axt1, axt2);
                if (MyMessageBox.Show(ms, "", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.No)
                {
                    ax[52] = sc("201") + sc("204") + sc("206") + sc("K102") + sc("K103") + sc("K106");
                    ax[53] = sc("202") + sc("205") + sc("207");
                }
            }
            ax[52] = ax[52] + sd("K101") + sd("K105") + sd("B12") + sd("D12") + sd("M12");
            ax[53] = ax[53];

            ax[54] = sc("211");
            ax[55] = sc("231") + sc("233") + sc("235") + sc("236") + sc("238");
            ax[56] = sc("232") + sc("234") + sc("237");

            //korekcijas
            ax[57] = sc("301") + sc("302") + sc("303") +
                     sc("304") + sc("305") + sc("306") + sc("307") + sc("308") +
                     sc("361");
            
            ax[57] = ax[57] + sc("K101") + sc("K105") + sc("B12") + sc("D12") + sc("M12");

            //ax[58] = sc("251")

            ax[61] = sd("311");
            
            ax[62] = sd("301") + sd("302") + sd("303") +
                     sd("305") + sd("306") + sd("307") + sd("308") +
                     sd("361");

            ax[62] = ax[62] + sd("K101") + sd("K105") + sd("B12") + sd("D12") + sd("M12");
            ax[63] = sd("321");
            ax[64] = sd("331") + sd("332");
            ax[65] = sd("304");
            ax[66] = -sd("341");
            ax[67] = sd("201") + sd("202") + sd("203") +
                     sd("204") + sd("205") + sd("206") + sd("207") + sd("211");

            //ax[68] = sd("351")
            ax[60] = ax[61] + ax[62] + ax[63] + ax[64] + ax[65];

            ax[59] = ax[52] + ax[53] + ax[54] + ax[55] + 
                ax[56] + ax[57] + ax[58];

            ax[69] = ax[60] + ax[66] + ax[67] + ax[68];

            if (ax[59] > ax[69])
                ax[80] = ax[59] - ax[69];
            else
                ax[70] = ax[69] - ax[59];

            rdata = new string[41];

            for (int i = 0; i < rdata.Length; i++)
                rdata[i] = ax[i + 40].ToString();
        }

        /// <summary>
        /// Maps VAT-code totals to the lines of the VAT return valid from 2018 and computes the tax.
        /// <list type="bullet">
        /// <item>Supplies (credit side): 41 standard rate, 42 12%, 421 5%, 411 reverse-charge supplies (timber,
        /// construction, electronics, metal, grain), 43 = 0% supplies (44–48, 451, 481), 49 exempt, 50/51/511 EU
        /// acquisitions, 482 supplies taxed elsewhere; 40 = total.</item>
        /// <item>Output VAT 52/53/531 is <i>computed</i> from the bases (21/12/5%). If it differs from the VAT actually
        /// booked with 2xx codes the user chooses which one to report.</item>
        /// <item>54 VAT on received services, 55/56/561 VAT on EU acquisitions, 57 corrections (3xx on the credit
        /// side); 59 = total output VAT.</item>
        /// <item>Input VAT (debit side): 61 imports, 62 domestic, 63 art.92(1)4, 64 EU acquisitions, 65 farmer
        /// compensation; 66 non-deductible; 67 corrections (2xx on the debit side); 60 = total, 69 = deductible.</item>
        /// <item>80 = payable (59 &gt; 69), 70 = refundable.</item>
        /// </list>
        /// Reverse-charge purchase VAT (K101, K105, B12, D12, B14, D14, M12, G12) is booked D 5731 code M12 … /
        /// K 5731 code "0" (owner): the debit amount is added both to output VAT (52) and to input VAT (62), so it nets
        /// to zero. The same codes on the credit side would go only into line 57, with no input counterpart
        /// (ISSUES.md #F-27).
        /// </summary>
        private void DoCalc2018()
        {
            sdeb.Clear();
            skred.Clear();
            ClearA();

            foreach (var dr in MyData.DataSetKlonsFRep.ROps2a)
            {
                sdeb[dr.Ac] = dr.TDb;
                skred[dr.Ac] = dr.TCr;
            }

            // Section I – values of transactions (credit side = supplies). The return is built from these code lists by
            // design; F_ACPVN.PZ1 maps only the annexes (owner). Line 46 (customs warehouses and free zones outside the EU)
            // gets 117; line 481 the export code 116; line 482 (transactions in other countries) also 113, goods installed
            // in another EU state (ISSUES.md #F-22).
            ax[41] = sc("101") + sc("104") + sc("107") +
                // Legacy 18%/22% codes 101/107 are also taxed at 21% in line 52 (only matters for 2009–2012 periods).
                sc("K042") + sc("K043") + sc("K052");

            ax[42] = sc("105") + sc("108");
            //rinda 421
            ax[74] = sc("102");
            //rinda 411
            ax[73] = sc("K041") + sc("K051") + sc("B01") + sc("D01") + sc("B03") + 
                sc("D03") + sc("M01") + sc("G01");
            ax[44] = sc("111");
            ax[45] = sc("112") + sc("K044") + sc("K053");
            //rinda 451
            ax[75] = sc("1121");
            ax[46] = sc("117");  // 117 = customs warehouses and free zones outside the EU (owner)
            ax[47] = sc("114");
            ax[48] = sc("115");
            //rinda 481 482
            ax[71] = sc("116") + sc("K046") + sc("K055");  // 116 = exports (owner)
            ax[72] = sc("113") + sc("118") + sc("119");  // 113 = goods installed in another EU state (owner)
            ax[43] = ax[44] + ax[45] + ax[75] + ax[46] + ax[47] + ax[48] + ax[71];

            ax[49] = sc("121");
            ax[50] = sc("131") + sc("133") + sc("135") + sc("136") + sc("137");
            ax[51] = sc("134") + sc("138");
            //rinda 511
            ax[76] = sc("132");

            ax[40] = ax[41] + ax[42] + ax[73] + ax[74] + ax[43] +
                     ax[49] + ax[72];

            ax[52] = MRound(ax[41] * 0.21M);
            ax[53] = MRound(ax[42] * 0.12M);
            //rinda 531
            ax[77] = MRound(ax[74] * 0.05M);

            decimal axt1, axt2;

            // Booked output VAT for the comparison; if the user keeps the booked figures ("Nē"), the same codes make up
            // lines 52/53/531 (timber and services VAT K102/K103/K106 in line 52).
            axt1 = sc("201") + sc("202") + sc("204") +
                   sc("205") + sc("206") + sc("207") +
                   sc("K102") + sc("K103") + sc("K106");

            axt2 = Math.Abs(axt1 - ax[52] - ax[53] - ax[77]);
            if (axt2 > 0)
            {
                string ms = string.Format(
                    "No ieņēmumiem aprēķinātais PVN ir: {0:N2}\n" +
                    "No ieņēmumiem iegrāmatotais PVN ir: {1:N2}\n\n" +
                    "Starpība ir: {2:N2}\n\n" +
                    "Ja vēlaties izmantot aprēķināto PVN spiežiet 'Jā'!\n" +
                    "Ja vēlaties izmantot iegrāmatoto PVN spiežiet 'Nē'!",
                    ax[52] + ax[53] + ax[77],
                    axt1, axt2);
                if (MyMessageBox.Show(ms, "", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) == DialogResult.No)
                {
                    ax[52] = sc("201") + sc("204") + sc("206") + sc("K102") + sc("K103") + sc("K106");
                    ax[53] = sc("205") + sc("207");
                    ax[77] = sc("202");
                }
            }
            // Reverse-charge purchases: the VAT comes only from the VAT codes (K101 … G12) on the debit side; the net base
            // codes (B02, M02 …) are not used for it, so a purchase needs its VAT line (warehouse postings have it since
            // the M-22 fix).
            ax[52] = ax[52] + sd("K101") + sd("K105") + sd("B12") + sd("D12") + 
                sd("B14") + sd("D14") + sd("M12") + sd("G12");
            ax[53] = ax[53];

            ax[54] = sc("211");
            ax[55] = sc("231") + sc("233") + sc("235") + sc("236") + sc("238");
            ax[56] = sc("234") + sc("237");
            //rinda 561
            ax[78] = sc("232");

            //korekcijas
            ax[57] = sc("301") + sc("302") + sc("303") +
                     sc("304") + sc("305") + sc("306") + sc("307") + sc("308") + 
                     sc("361");

            ax[57] = ax[57] + sc("K101") + sc("K105") + sc("B12") + sc("D12") + 
                sc("B14") + sc("D14") + sc("M12") + sc("G12");  // credit side: only here, no input counterpart – see ISSUES.md #F-27

            //ax[58] = sc("251")

            ax[61] = sd("311");

            ax[62] = sd("301") + sd("302") + sd("303") +
                     sd("305") + sd("306") + sd("307") + sd("308") + 
                     sd("361");

            ax[62] = ax[62] + sd("K101") + sd("K105") + sd("B12") + sd("D12") + 
                sd("B14") + sd("D14") + sd("M12") + sd("G12");
            ax[63] = sd("321");
            ax[64] = sd("331") + sd("332");
            ax[65] = sd("304");
            ax[66] = sd("341") + sc("341");  // non-deductible VAT, whichever side it was booked on; subtracted in line 69
            ax[67] = sd("201") + sd("202") + sd("203") +
                     sd("204") + sd("205") + sd("206") + sd("207") + sd("211");

            //ax[68] = sd("351")
            ax[60] = ax[61] + ax[62] + ax[63] + ax[64] + ax[65];

            ax[59] = ax[52] + ax[53] + ax[77] + ax[54] + ax[55] +
                ax[56] + ax[78] + ax[57] + ax[58];

            ax[69] = ax[60] - ax[66] + ax[67] + ax[68];

            if (ax[59] > ax[69])
                ax[80] = ax[59] - ax[69];
            else
                ax[70] = ax[69] - ax[59];

            rdata = new string[41];

            for (int i = 0; i < rdata.Length; i++)
                rdata[i] = ax[i + 40].ToString();
        }


        /// <summary>Prints the pre-2018 VAT return form (Report_PVN_dekl_1) from DoCalc.</summary>
        private void DoPVNDekl()
        {
            ROps2aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps2a") as ROps2aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_10(MyData.DataSetKlonsFRep.ROps2a, startDate, endDate);

            DoCalc();

            ReportViewerData rd = new ReportViewerData();
            rd.FileName = "Report_PVN_dekl_1";
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps2a;

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RAMATS", tbAmats.Text,
                    "RVARDS", tbVards.Text,
                    "RUZVARDS", tbUzvards.Text,
                    "RTEL", MyData.Params.CompPhone,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            rd.AddReportParameter("RDATA", rdata);
            MyMainForm.ShowReport(rd);
        }

        /// <summary>Prints the 2018+ VAT return form (Report_PVN_dekl_2): line values are passed as the RDATA array.</summary>
        private void DoPVNDekl2018()
        {
            ROps2aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps2a") as ROps2aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_10(MyData.DataSetKlonsFRep.ROps2a, startDate, endDate);

            DoCalc2018();

            ReportViewerData rd = new ReportViewerData();
            rd.FileName = "Report_PVN_dekl_2";
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps2a;

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RAMATS", tbAmats.Text,
                    "RVARDS", tbVards.Text,
                    "RUZVARDS", tbUzvards.Text,
                    "RTEL", MyData.Params.CompPhone,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            rd.AddReportParameter("RDATA", rdata);
            MyMainForm.ShowReport(rd);
        }

        // Annex PVN1-I (input VAT on domestic purchases) shown as a grid; documents ≥ xsumma listed individually.
        private void DoPVNPiel11T()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_22(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);

            MyMainForm.ShowForm(typeof (Form_PVN_Piel));
        }

        /// <summary>
        /// Prints annex PVN1-I (input VAT on domestic purchases), old layout. SP_F_REP_PVN_22: purchase documents of
        /// the period (by document date; the VAT date DT2 is shown when set) with input-VAT codes (groups 4/5) and their
        /// net codes (group 8). Documents under xsumma are summed: per partner ("V") if that partner's small
        /// documents reach xsumma together, otherwise into one total row ("T", also documents without a partner);
        /// codes with pz4 = 1 are always itemised, except documents without a partner, which always go to "T". The
        /// threshold applies to summdoc: all journal documents with the same date, partner, type and number together.
        /// SP_F_REP_PVN_21 also counts untagged postings of documents with an input-VAT code, credit-side reversals
        /// and returned supplies (type 'A', from supply codes of lines 41/42 on the debit side).
        /// </summary>
        private void DoPVNPiel11()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_22(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel1_1";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        /// <summary>Annex PVN1-I, 2018 layout (Report_PVN_piel1_2); same data as DoPVNPiel11.</summary>
        private void DoPVNPiel11_2018()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_22(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel1_2";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        // Annex PVN1-II (EU acquisitions, SP_F_REP_PVN_52) shown as a grid.
        private void DoPVNPiel12T()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_52(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);

            MyMainForm.ShowForm(typeof(Form_PVN_Piel));
        }

        /// <summary>Prints annex PVN1-II (goods and services received from the EU), old layout.</summary>
        private void DoPVNPiel12()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_52(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel2_1";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        /// <summary>Annex PVN1-II, 2018 layout.</summary>
        private void DoPVNPiel12_2018()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_52(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel2_2";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        // Annex PVN1-III (output VAT on supplies, SP_F_REP_PVN_32) shown as a grid.
        private void DoPVNPiel13T()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_32(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);

            MyMainForm.ShowForm(typeof (Form_PVN_Piel));
        }

        /// <summary>Prints annex PVN1-III (supplies and output VAT), old layout.</summary>
        private void DoPVNPiel13()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_32(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel3_1";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        /// <summary>Annex PVN1-III, 2018 layout.</summary>
        private void DoPVNPiel13_2018()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = MyData.DataSetKlonsFRep.ROps1a;

            ad.FillBy_pvn_32(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);
            rd.FileName = "Report_PVN_piel3_2";

            string regnr = MyData.Params.CompRegNrPVNx;
            if (regnr.Length < 11)
                regnr += "           ".Substring(regnr.Length);

            rd.AddReportParameters(
                new string[]
                {
                    "RREGNR", regnr,
                    "RGADS", "" + startDate.Year,
                    "RMENESIS", smenesis,
                    "RPERIODSX", speriods,
                    "RDATENOW", Utils.DateToString(datenow),
                    "CompanyName", MyData.Params.CompName
                });
            MyMainForm.ShowReport(rd);
        }

        // Report PVN2 (supplies to EU VAT payers, SP_F_REP_PVN_42, per partner and kind) shown as a grid.
        private void DoPVNPiel2T()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_42(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);

            MyMainForm.ShowForm(typeof (Form_PVN_Piel));
        }

        // PVN2 by documents (SP_F_REP_PVN_41), to check the PVN2 totals.
        private void DoPVNPiel2Ta()
        {
            ROps1aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_41(MyData.DataSetKlonsFRep.ROps1a,
                startDate, endDate, xsumma, xsumma);

            MyMainForm.ShowForm(typeof(Form_PVN_Piel));
        }


        // PVN deklarācijas tabula
        /// <summary>
        /// Row layout of the on-screen VAT return table ("Tabula"): Nr is the ax index, TextNr the printed line number.
        /// </summary>
        private List<PVNRepRow> MakeTableRows()
        {
            var rows = new List<PVNRepRow>();
            Action<int, bool, bool, string, string> AddRow = (nr, leftpadded, bold, textnr, text) =>
            {
                var row = new PVNRepRow()
                {
                    Nr = nr,
                    LeftPadded = leftpadded,
                    Bold = bold,
                    TextNr = textnr,
                    Text = text
                };
                rows.Add(row);
            };

            AddRow(40, false, true, "40", "KOPĒJĀ DARĪJUMU VĒRTĪBA (euro), no tās:");
            AddRow(41, false, false, "41", "Ar PVN standartlikmi apliekamie darījumi");
            AddRow(73, false, false, "411", "Iekšzemē veiktie darījumi, par kuriem nodokli maksā preču vai pakalpojumu saņēmējs");
            AddRow(42, false, false, "42", "Ar PVN samazināto likmi apliekamie darījumi");
            AddRow(74, false, false, "421", "Ar PVN samazināto likmi 5 procentu apmērā apliekamie darījumi");
            AddRow(43, false, false, "43", "Ar PVN 0 % likmi apliekamie darījumi, tai skaitā:");
            AddRow(44, true, false, "44", "darījumi, kas veikti brīvostās un SEZ");
            AddRow(45, true, false, "45", "uz ES dalībvalstīm piegādātās preces");
            AddRow(75, true, false, "451", "uz ES dalībvalstīm piegādātās preces, kas minētas likuma 42. panta sešpadsmitajā daļā");
            AddRow(46, true, false, "46", "ārpuskopienas preču piegādes muitas noliktavās un brīvajās zonās");
            AddRow(47, true, false, "47", "uz ES dalībvalstīm piegādātie jaunie transportlīdzekļi");
            AddRow(48, true, false, "48", "par sniegtajiem pakalpojumiem");
            AddRow(71, true, false, "481", "eksportētās preces");
            AddRow(72, false, false, "482", "Citās valstīs veiktie darījumi");
            AddRow(49, false, false, "49", "Ar PVN neapliekamie darījumi");
            AddRow(50, false, false, "50", "No ES dalībvalstīm saņemtās preces  un pakalpojumi (standartlikme)");
            AddRow(51, false, false, "51", "No ES dalībvalstīm saņemtās preces (samazinātā likme)");
            AddRow(76, false, false, "511", "No ES dalībvalstīm saņemtās preces (PVN samazinātā likme 5 procentu apmērā)");
            AddRow(0, false, true, "", "APRĒĶINĀTAIS PVN (euro):");
            AddRow(52, false, false, "52", "Ar PVN standartlikmi apliekamiem darījumiem");
            AddRow(53, false, false, "53", "Ar PVN samazināto likmi apliekamiem darījumiem");
            AddRow(77, false, false, "531", "Ar PVN samazināto likmi 5 procentu apmērā apliekamiem darījumiem");
            AddRow(54, false, false, "54", "Par saņemtajiem pakalpojumiem ");
            AddRow(55, false, false, "55", "Ar PVN standartlikmi apliekamām precēm un pakalpojumiem, kas saņemti no ES dalībvalstīm");
            AddRow(56, false, false, "56", "Ar PVN samazināto likmi apliekamām precēm, kas saņemtas no ES dalībvalstīm");
            AddRow(78, false, false, "561", "Ar PVN samazināto likmi 5 procentu apmērā apliekamām precēm, kas saņemtas no ES dalībvalstīm");
            AddRow(60, false, true, "60", "PVN SUMMA PAR SAŅEMTAJĀM PRECĒM UN PAKALPOJUMIEM ");
            AddRow(0, false, true, "", "(euro), no tās:");
            AddRow(61, false, false, "61", "Par importētajām precēm");
            AddRow(62, false, false, "62", "Par precēm un pakalpojumiem iekšzemē");
            AddRow(63, false, false, "63", "Aprēķinātā PVN summa saskaņā ar likuma 92.panta pirmās daļas 4.punktu (izņemot 64.rindu)");
            AddRow(64, false, false, "64", "Aprēķinātā PVN summa par precēm un pakalpojumiem, kas saņemti no ES dalībvalstīm");
            AddRow(65, false, false, "65", "Lauksaimniekiem izmaksātā kompensācija");
            AddRow(66, false, false, "66", "PVN summa, kas nav atskaitāma kā priekšnodoklis");
            AddRow(0, false, false, "", "Korekcijas");
            AddRow(67, true, false, "67", "iepriekšējos taksācijas periodos samaksai valsts budžetā aprēķinātā nodokļa samazinājums ");
            AddRow(57, true, false, "57", "iepriekšējos taksācijas periodos atskaitītā priekšnodokļa samazinājums");
            AddRow(0, false, true, "", "KOPSUMMA");
            AddRow(69, true, false, "(P)", "priekšnodoklis");
            AddRow(59, true, false, "(S)", "aprēķinātais nodoklis");
            AddRow(70, false, false, "70", "No valsts budžeta atmaksājamā nodokļa summa vai uz nākamo taksācijas periodu attiecināmā nodokļa summa, ja P > S");
            AddRow(80, false, false, "80", "Valsts budžetā maksājamā nodokļa summa, ja P < S");

            return rows;
        }

        /// <summary>Runs SP_F_REP_PVN_10 and DoCalc2018 and puts the non-zero lines into the first row with that Nr.</summary>
        private void FillTableRows(List<PVNRepRow> rows)
        {
            ROps2aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps2a") as ROps2aTableAdapter;
            if (ad == null) return;

            ad.FillBy_pvn_10(MyData.DataSetKlonsFRep.ROps2a, startDate, endDate);

            DoCalc2018();

            for(int i = 40; i < 100; i++)
            {
                decimal val = ax[i];
                if (val == 0.0M) continue;
                var row = rows.Where(x => x.Nr == i).FirstOrDefault();
                if (row == null) continue;
                row.Value = val;
            }
        }

        /// <summary>Shows the 2018 VAT return as a table (Form_PVN_Dekl).</summary>
        private void DoPVNdeklT()
        {
            var rows = MakeTableRows();
            FillTableRows(rows);
            var form = MyMainForm.ShowForm(typeof(Form_PVN_Dekl)) as Form_PVN_Dekl;
            form.SetData(rows);
        }

        #region ========== XE functions ==========

        // XML helpers: XE always writes the element (decimals as 0.00, dates as yyyy-MM-dd), XEB only when the
        // condition holds, XER only for a non-empty text or a non-zero value (empty return lines are left out).
        private XmlElement XE(string name, string text)
        {
            XmlElement el = xdoc.CreateElement(name);
            XmlText tx = xdoc.CreateTextNode(text);
            el.AppendChild(tx);
            return el;
        }
        private XmlElement XE(string name, decimal value)
        {
            string text = value.ToString("0.00");
            return XE(name, text);
        }
        private XmlElement XE(string name, int value)
        {
            return XE(name, value.ToString());
        }
        private XmlElement XE(string name, DateTime value)
        {
            return XE(name, value.ToString("yyyy-MM-dd"));
        }

        private XmlElement XE(XmlNode parent, string name, string text)
        {
            XmlElement el = XE(name, text);
            parent.AppendChild(el);
            return el;
        }
        private XmlElement XE(XmlNode parent, string name, decimal value)
        {
            XmlElement el = XE(name, value);
            parent.AppendChild(el);
            return el;
        }
        private XmlElement XE(XmlNode parent, string name, int value)
        {
            return XE(parent, name, value.ToString());
        }
        private XmlElement XE(XmlNode parent, string name, DateTime value)
        {
            XmlElement el = XE(name, value);
            parent.AppendChild(el);
            return el;
        }

        private XmlElement XEB(bool condition, XmlNode parent, string name, string text)
        {
            if (!condition) return null;
            return XE(parent, name, text);
        }
        private XmlElement XEB(bool condition, XmlNode parent, string name, decimal value)
        {
            if (!condition) return null;
            return XE(parent, name, value);
        }
        private XmlElement XEB(bool condition, XmlNode parent, string name, int value)
        {
            if (!condition) return null;
            return XE(parent, name, value);
        }
        private XmlElement XEB(bool condition, XmlNode parent, string name, DateTime value)
        {
            if (!condition) return null;
            return XE(parent, name, value);
        }

        private XmlElement XER(XmlNode parent, string name, string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            return XE(parent, name, text);
        }
        private XmlElement XER(XmlNode parent, string name, decimal value)
        {
            if (value == 0.00M) return null;
            return XE(parent, name, value);
        }
        private XmlElement XER(XmlNode parent, string name, int value)
        {
            if (value == 0) return null;
            return XE(parent, name, value);
        }
        #endregion

        /// <summary>
        /// EDS XML (DokPVNv4) for periods before 2018: return lines from DoCalc, then annexes PVN1-I, PVN1-II, PVN1-III
        /// and, if <paramref name="pvn2"/>, PVN2. Partner VAT numbers are split into a 2-letter country prefix and the
        /// rest. Lines 40, 59, 60, 69, 70 and 80 are not written.
        /// </summary>
        private bool DoXML(bool pvn2 = true)
        {
            string s,s1;

            ROps2aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps2a") as ROps2aTableAdapter;
            if (ad == null) return false;

            ad.FillBy_pvn_10(MyData.DataSetKlonsFRep.ROps2a, startDate, endDate);

            DoCalc();

            ROps1aTableAdapter ad2 = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad2 == null) return false;

            var table_piel11 = ad2.GetDataBy_pvn_22(startDate, endDate, xsumma, xsumma);
            var table_piel12 = ad2.GetDataBy_pvn_52(startDate, endDate, xsumma, xsumma);
            var table_piel13 = ad2.GetDataBy_pvn_32(startDate, endDate, xsumma, xsumma);
            var table_piel2 = ad2.GetDataBy_pvn_42(startDate, endDate, xsumma, xsumma);


            xdoc = new XmlDocument();
            
            XmlDeclaration xmldecl = xdoc.CreateXmlDeclaration("1.0", null, null);
            xdoc.AppendChild(xmldecl);
            
            XmlElement DokPVNv4 = xdoc.CreateElement("DokPVNv4");
            DokPVNv4.SetAttribute("xmlns:xsd", "http://www.w3.org/2001/XMLSchema"); ;
            DokPVNv4.SetAttribute("xmlns:xsi", "http://www.w3.org/2001/XMLSchema-instance");
            xdoc.AppendChild(DokPVNv4);

            XE(DokPVNv4, "ParskGads", startDate.Year);

            XEB(imenesis > 0, DokPVNv4, "ParskMen", imenesis);
            XEB(iceturksnis > 0, DokPVNv4, "ParskCeturksnis", iceturksnis);
            XEB(ipusgads > 0, DokPVNv4, "TaksPusgads", ipusgads);

            s = MyData.Params.CompRegNrPVNx;
            if (s.Length != 11)
            {
                MyMainForm.ShowError("Nekorekts PVN reģ.nr.");
                return false;
            }
            XE(DokPVNv4, "NmrKods", s);
            

            /*
            XE(DokPVNv4, "SummaParm", s);
            XE(DokPVNv4, "ParmaksUzKontu", s);
            XE(DokPVNv4, "ParmaksUzKontuSumma", s);
            XE(DokPVNv4, "IbanNumurs", s);
            */
            s = MyData.Params.CompPhone;
            XEB(!string.IsNullOrEmpty(s), DokPVNv4, "Talrunis", s);

            //DokPVNv4.AppendChild(XEL("Epasts", s));



            XmlElement PVN = xdoc.CreateElement("PVN");
            DokPVNv4.AppendChild(PVN);

            XER(PVN, "R41", ax[41]);
            XER(PVN, "R411", ax[73]);
            XER(PVN, "R42", ax[42]);
            XER(PVN, "R43", ax[43]);
            XER(PVN, "R44", ax[44]);
            XER(PVN, "R45", ax[45]);
            XER(PVN, "R46", ax[46]);
            XER(PVN, "R47", ax[47]);
            XER(PVN, "R48", ax[48]);
            XER(PVN, "R481", ax[71]);
            XER(PVN, "R482", ax[72]);
            XER(PVN, "R49", ax[49]);
            XER(PVN, "R50", ax[50]);
            XER(PVN, "R51", ax[51]);
            XER(PVN, "R52", ax[52]);
            XER(PVN, "R53", ax[53]);
            XER(PVN, "R54", ax[54]);
            XER(PVN, "R55", ax[55]);
            XER(PVN, "R56", ax[56]);

            XER(PVN, "R61", ax[61]);
            XER(PVN, "R62", ax[62]);
            XER(PVN, "R63", ax[63]);
            XER(PVN, "R64", ax[64]);
            XER(PVN, "R65", ax[65]);
            XER(PVN, "R66", ax[66]);
            XER(PVN, "R67", ax[67]);

            XER(PVN, "R57", ax[57]);


            XmlElement R = null;

            if (table_piel11.Count > 0)
            {
                XmlElement PVN1I = xdoc.CreateElement("PVN1I");
                DokPVNv4.AppendChild(PVN1I);


                foreach (var row in table_piel11)
                {
                    R = xdoc.CreateElement("R");
                    PVN1I.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XER(R, "DpNosaukums", row.Name);
                    XE(R, "DarVeids", row.DocTyp2);
                    XE(R, "VertibaBezPvn", row.Summ);
                    XE(R, "PvnVertiba", row.PVN);
                    XER(R, "DokVeids", row.DocTyp1);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (table_piel12.Count > 0)
            {
                XmlElement PVN1II = xdoc.CreateElement("PVN1II");
                DokPVNv4.AppendChild(PVN1II);

                foreach (var row in table_piel12)
                {
                    R = xdoc.CreateElement("R");
                    PVN1II.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XE(R, "DpNosaukums", row.Name);
                    XE(R, "DarVeids", row.DocTyp2);
                    XE(R, "VertibaBezPvn", row.Summ);
                    XE(R, "PvnVertiba", row.PVN);
                    XER(R, "ValVertiba", row.SummC);
                    XER(R, "ValKods", row.Cur);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (table_piel13.Count > 0)
            {
                XmlElement PVN1III = xdoc.CreateElement("PVN1III");
                DokPVNv4.AppendChild(PVN1III);

                foreach (var row in table_piel13)
                {
                    R = xdoc.CreateElement("R");
                    PVN1III.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XER(R, "DpNosaukums", row.Name);

                    s = row.DocTyp2;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s == "411") s = "41.1";
                        if (s == "482") s = "48.2";
                    }
                    
                    if (row.DocTyp1 != "T")  // PVN1-III total row "T" (small documents summed) has no transaction kind
                        XE(R, "DarVeids", s);

                    XE(R, "VertibaBezPvn", row.Summ);

                    if (row.DocTyp2 == null || (row.DocTyp2 != "411" && row.DocTyp2 != "41.1"))  // reverse-charge supplies (41.1): the seller states no VAT
                        XE(R, "PvnVertiba", row.PVN);

                    XER(R, "DokVeids", row.DocTyp1);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (pvn2 && table_piel2.Count > 0)
            {
                XmlElement PVN2 = xdoc.CreateElement("PVN2");
                DokPVNv4.AppendChild(PVN2);

                foreach (var row in table_piel2)
                {
                    R = xdoc.CreateElement("R");
                    PVN2.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "Valsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "PVNNumurs", s1);
                        }
                    }

                    XE(R, "Summa", row.Summ);
                    XE(R, "Pazime", row.DocTyp2);
                }
            }
            return true;
        }

        /// <summary>
        /// Builds the EDS XML of the VAT return with its annexes (and optionally PVN2). Root element DokPVNv6, or
        /// DokPVNv7 for periods from 1 Oct 2022; returns false (after a message) if validation fails, e.g. a VAT
        /// number that is not 11 characters without its 'LV' prefix.
        /// </summary>
        private bool DoXML_2018(bool pvn2 = true)
        {
            string s, s1;

            ROps2aTableAdapter ad = MyData.GetKlonsFRepAdapter("ROps2a") as ROps2aTableAdapter;
            if (ad == null) return false;

            ad.FillBy_pvn_10(MyData.DataSetKlonsFRep.ROps2a, startDate, endDate);

            DoCalc2018();

            ROps1aTableAdapter ad2 = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;
            if (ad2 == null) return false;

            var table_piel11 = ad2.GetDataBy_pvn_22(startDate, endDate, xsumma, xsumma);
            var table_piel12 = ad2.GetDataBy_pvn_52(startDate, endDate, xsumma, xsumma);
            var table_piel13 = ad2.GetDataBy_pvn_32(startDate, endDate, xsumma, xsumma);
            var table_piel2 = ad2.GetDataBy_pvn_42(startDate, endDate, xsumma, xsumma);


            xdoc = new XmlDocument();

            XmlDeclaration xmldecl = xdoc.CreateXmlDeclaration("1.0", null, null);
            xdoc.AppendChild(xmldecl);

            var vertag = startDate >= new DateTime(2022, 10, 1) ? "DokPVNv7" : "DokPVNv6";
            XmlElement DokPVNv4 = xdoc.CreateElement(vertag);
            DokPVNv4.SetAttribute("xmlns:xsd", "http://www.w3.org/2001/XMLSchema"); ;
            DokPVNv4.SetAttribute("xmlns:xsi", "http://www.w3.org/2001/XMLSchema-instance");
            xdoc.AppendChild(DokPVNv4);

            XE(DokPVNv4, "ParskGads", startDate.Year);

            XEB(imenesis > 0, DokPVNv4, "ParskMen", imenesis);
            XEB(iceturksnis > 0, DokPVNv4, "ParskCeturksnis", iceturksnis);
            XEB(ipusgads > 0, DokPVNv4, "TaksPusgads", ipusgads);

            s = MyData.Params.CompRegNrPVNx;
            if (s.Length != 11)
            {
                MyMainForm.ShowError("Nekorekts PVN reģ.nr.");
                return false;
            }
            XE(DokPVNv4, "NmrKods", s);


            /*
            XE(DokPVNv4, "SummaParm", s);
            XE(DokPVNv4, "ParmaksUzKontu", s);
            XE(DokPVNv4, "ParmaksUzKontuSumma", s);
            XE(DokPVNv4, "IbanNumurs", s);
            */
            s = MyData.Params.CompPhone;
            XEB(!string.IsNullOrEmpty(s), DokPVNv4, "Talrunis", s);

            //DokPVNv4.AppendChild(XEL("Epasts", s));



            XmlElement PVN = xdoc.CreateElement("PVN");
            DokPVNv4.AppendChild(PVN);

            XER(PVN, "R41", ax[41]);
            XER(PVN, "R411", ax[73]);
            XER(PVN, "R42", ax[42]);
            XER(PVN, "R421", ax[74]);
            XER(PVN, "R43", ax[43]);
            XER(PVN, "R44", ax[44]);
            XER(PVN, "R45", ax[45]);
            XER(PVN, "R451", ax[75]);
            XER(PVN, "R46", ax[46]);
            XER(PVN, "R47", ax[47]);
            XER(PVN, "R48", ax[48]);
            XER(PVN, "R481", ax[71]);
            XER(PVN, "R482", ax[72]);
            XER(PVN, "R49", ax[49]);
            XER(PVN, "R50", ax[50]);
            XER(PVN, "R51", ax[51]);
            XER(PVN, "R511", ax[76]);
            XER(PVN, "R52", ax[52]);
            XER(PVN, "R53", ax[53]);
            XER(PVN, "R531", ax[77]);
            XER(PVN, "R54", ax[54]);
            XER(PVN, "R55", ax[55]);
            XER(PVN, "R56", ax[56]);
            XER(PVN, "R561", ax[78]);

            XER(PVN, "R61", ax[61]);
            XER(PVN, "R62", ax[62]);
            XER(PVN, "R63", ax[63]);
            XER(PVN, "R64", ax[64]);
            XER(PVN, "R65", ax[65]);
            XER(PVN, "R66", ax[66]);
            XER(PVN, "R67", ax[67]);

            XER(PVN, "R57", ax[57]);


            XmlElement R = null;

            if (table_piel11.Count > 0)
            {
                XmlElement PVN1I = xdoc.CreateElement("PVN1I");
                DokPVNv4.AppendChild(PVN1I);


                foreach (var row in table_piel11)
                {
                    R = xdoc.CreateElement("R");
                    PVN1I.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XER(R, "DpNosaukums", row.Name);
                    XE(R, "DarVeids", row.DocTyp2);
                    XE(R, "VertibaBezPvn", row.Summ);
                    XE(R, "PvnVertiba", row.PVN);
                    XER(R, "DokVeids", row.DocTyp1);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (table_piel12.Count > 0)
            {
                XmlElement PVN1II = xdoc.CreateElement("PVN1II");
                DokPVNv4.AppendChild(PVN1II);

                foreach (var row in table_piel12)
                {
                    R = xdoc.CreateElement("R");
                    PVN1II.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XE(R, "DpNosaukums", row.Name);
                    XE(R, "DarVeids", row.DocTyp2);
                    XE(R, "VertibaBezPvn", row.Summ);
                    XE(R, "PvnVertiba", row.PVN);
                    XER(R, "ValVertiba", row.SummC);
                    XER(R, "ValKods", row.Cur);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (table_piel13.Count > 0)
            {
                XmlElement PVN1III = xdoc.CreateElement("PVN1III");
                DokPVNv4.AppendChild(PVN1III);

                foreach (var row in table_piel13)
                {
                    R = xdoc.CreateElement("R");
                    PVN1III.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "DpValsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "DpNumurs", s1);
                        }
                    }

                    XER(R, "DpNosaukums", row.Name);

                    s = row.DocTyp2;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s == "411") s = "41.1";
                        if (s == "482") s = "48.2";
                    }

                    if (row.DocTyp1 != "T")  // PVN1-III total row "T" (small documents summed) has no transaction kind
                        XE(R, "DarVeids", s);

                    XE(R, "VertibaBezPvn", row.Summ);

                    if (row.DocTyp2 == null || (row.DocTyp2 != "411" && row.DocTyp2 != "41.1"))  // reverse-charge supplies (41.1): the seller states no VAT
                        XE(R, "PvnVertiba", row.PVN);

                    XER(R, "DokVeids", row.DocTyp1);
                    s = row.DocSt.Nz() + " " + row.DocNr.Nz();
                    s = s.Trim();
                    XER(R, "DokNumurs", s);
                    if (!row.IsDeteNull())
                        XE(R, "DokDatums", row.Dete);
                }
            }

            if (pvn2 && table_piel2.Count > 0)
            {
                XmlElement PVN2 = xdoc.CreateElement("PVN2");
                DokPVNv4.AppendChild(PVN2);

                foreach (var row in table_piel2)
                {
                    R = xdoc.CreateElement("R");
                    PVN2.AppendChild(R);

                    s = row.RegNr;
                    if (!string.IsNullOrEmpty(s))
                    {
                        if (s.Length > 1)
                        {
                            s1 = s.Substring(0, 2);
                            XE(R, "Valsts", s1);
                            s1 = s.Substring(2);
                            XE(R, "PVNNumurs", s1);
                        }
                    }

                    XE(R, "Summa", row.Summ);
                    XE(R, "Pazime", row.DocTyp2);
                }
            }
            return true;
        }


        // Runs a report; procedure errors are shown by ReportHelperF.CheckForErrors.
        private void DoIt(int selectedreport)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoIta(selectedreport);
            });
        }

        /// <summary>Dispatches to the old (before 2018) or current form/annex builders by the period's year.</summary>
        private void DoIta(int selectedreport)
        {
            string rt = Check();
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            
            SaveParams();

            if(startDate.Year < 2018)
            {
                switch (selectedreport)
                {
                    case 0:
                        DoPVNDekl();
                        break;
                    case 1:
                        DoPVNPiel11();
                        break;
                    case 2:
                        DoPVNPiel12();
                        break;
                    case 3:
                        DoPVNPiel13();
                        break;
                    case 4:
                        DoPVNPiel11T();
                        break;
                    case 5:
                        DoPVNPiel12T();
                        break;
                    case 6:
                        DoPVNPiel13T();
                        break;
                    case 7:
                        DoPVNPiel2T();
                        break;
                    case 8:
                        DoPVNPiel2Ta();
                        break;
                }
            }
            else
            {
                switch (selectedreport)
                {
                    case 0:
                        DoPVNDekl2018();
                        break;
                    case 1:
                        DoPVNPiel11_2018();
                        break;
                    case 2:
                        DoPVNPiel12_2018();
                        break;
                    case 3:
                        DoPVNPiel13_2018();
                        break;
                    case 4:
                        DoPVNPiel11T();
                        break;
                    case 5:
                        DoPVNPiel12T();
                        break;
                    case 6:
                        DoPVNPiel13T();
                        break;
                    case 7:
                        DoPVNPiel2T();
                        break;
                    case 8:
                        DoPVNPiel2Ta();
                        break;
                    case 9:
                        DoPVNdeklT();
                        break;
                }
            }


        }

        /// <summary>
        /// Validates the period, builds the XML (old or 2018 layout by the year) and asks where to save it. The
        /// return and annexes are computed again here, so the VAT mismatch question (DoCalc2018) may come up again.
        /// </summary>
        private void DoItXML(bool pvn2 = true)
        {
            string rt = Check();
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }

            // 150 EUR is the statutory threshold above which documents must be itemised in the annexes.
            if (xsumma != 150.0M)
                MyMainForm.ShowWarning("Vai summu robežas lauka vērtībai nevajadzētu būt 150.00 eiro?");

            SaveParams();

            if (startDate.Year < 2018)
            {
                if (!DoXML(pvn2)) return;

            }
            else
            {
                if (!DoXML_2018(pvn2)) return;
            }

            FileDialog fd = new SaveFileDialog();
            fd.InitialDirectory = MyData.FolderForXMLReports;
            fd.DefaultExt = "xml";
            fd.Filter = "XML faili (*.xml)|*.xml";
            if (fd.ShowDialog(MyMainForm) != DialogResult.OK) return;
            try
            {
                xdoc.Save(fd.FileName);
            }
            catch (Exception e)
            {
                MyException e1 = new MyException("Neizdevās saglabāt atskaiti.", e);
                Form_Error.ShowException(MyMainForm, e1);
            }
        }

        private void Control_KeyDown(object sender, KeyEventArgs e)
        {
            OnNaviKey(sender, e);
        }

        private void FormRep_PVNDekl_FormClosing(object sender, FormClosingEventArgs e)
        {
            SaveParams();
        }

        private void pVNDeklarācijaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(0);
        }
        private void piel1NodokļaSummasParIekšzemēIegādātajāmPrecēmUnSaņemtajiemPakalpojumiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(1);
        }
        private void piel12NodokļaSummasParPrecēmUnPakalpojumiemKasSaņemtiNoEiropasSavienībasDalībvalstīmToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(2);
        }
        private void piel3AprēķinātaisNodoklisParPiegādātajāmPrecēmUnSniegtajiemPakalpojumiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(3);
        }
        private void piel1NodokļaSummasParIekšzemēIegādātajāmPrecēmUnSaņemtajiemPakalpojumiemToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            DoIt(4);
        }
        private void piel12NodokļaSummasParPrecēmUnPakalpojumiemKasSaņemtiNoEiropasSavienībasDalībvalstīmToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            DoIt(5);
        }
        private void piel3AprēķinātaisNodoklisParPiegādātajāmPrecēmUnSniegtajiemPakalpojumiemToolStripMenuItem1_Click(object sender, EventArgs e)
        {
            DoIt(6);
        }
        private void pVN2PārskatsParPrečuPiegādēmUnSniegtajiemPakalpojumiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(7);
        }
        private void piel2PārskatsParPrečuPiegādēmUnSniegtajiemPakalpojumiemPaDokumentiemToolStripMenuItem_Click(object sender, EventArgs e)
        {
            DoIt(8);
        }

        private void miTabulePVNdeklarācija_Click(object sender, EventArgs e)
        {
            DoIt(9);
        }

        private void xMLAtskaiteBezPVN2PielikumaToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoItXML(false);

            });
        }

        private void xMLAtskaiteToolStripMenuItem_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoItXML();

            });
        }

    }

    /// <summary>One line of the on-screen VAT return table (Form_PVN_Dekl).</summary>
    public class PVNRepRow
    {
        public int Nr { get; set; } = 0;
        public string TextNr { get; set; } = "";
        public string Text { get; set; } = "";
        public bool LeftPadded { get; set; } = false;
        public bool Bold { get; set; } = false;
        public decimal Value { get; set; } = 0.0M;
    }

}
