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
using KlonsLIB.Misc;
using Microsoft.Reporting.WinForms;

namespace KlonsF.FormsReportParams
{
    /// <summary>
    /// VAT sanity check: lists documents whose booked VAT differs from net amount × rate by more than a threshold
    /// (SP_F_REP_PVN_CHECK_01/02), to catch wrong VAT codes or split errors before filing the return.
    /// </summary>
    public partial class FormRep_PVNCheck : MyFormBaseF
    {
        public FormRep_PVNCheck()
        {
            InitializeComponent();
            CheckMyFontAndColors();
        }

        private DateTime startDate = DateTime.MinValue;
        private DateTime endDate = DateTime.MinValue;
        private decimal likme = 21.0M;
        private decimal slieksnis = 0.05M;

        private void FormRepApgr1_Load(object sender, EventArgs e)
        {
            LoadParams();
            SetControlsUpDownOrder(new Control[][]
            {
                new Control[] {tbSD, tbED},
                new Control[] {tbLikme, tbLikme},
                new Control[] {tbSlieksnis, tbSlieksnis},
                new Control[] {cmDoIt, cmDoIt},
                new Control[] {cmDoIt2, cmDoIt2}
            });
        }


        private void LoadParams()
        {
            tbSD.Text = MyData.Params.RSD;
            tbED.Text = MyData.Params.RED;
            tbLikme.Text = MyData.Params.RpvnCHLik;
            tbSlieksnis.Text = MyData.Params.RpvnCHRG1;
            if (tbLikme.Text == "") tbLikme.Text = "21";
            if (tbSlieksnis.Text == "") tbSlieksnis.Text = "0.03";
        }

        public override void SaveParams()
        {
            MyData.Params.RSD = tbSD.Text;
            MyData.Params.RED = tbED.Text;
            MyData.Params.RpvnCHLik = tbLikme.Text;
            MyData.Params.RpvnCHRG1 = tbSlieksnis.Text;
        }

        /// <summary>
        /// Period, rate in percent (converted to a fraction here) and the error threshold in euros. One rate is applied
        /// to every document, so documents at another rate (reduced, 0 %, exempt) are listed too: check one rate at a time.
        /// </summary>
        private string Check()
        {
            if (tbSD.Text == "" || tbED.Text == "")
                return "Jāievada datums.";

            if (!Utils.StringToDate(tbSD.Text, out startDate) ||
                !Utils.StringToDate(tbED.Text, out endDate))
                return "Nekorekts datums.";
            if(tbLikme.Text == "" || !decimal.TryParse(tbLikme.Text, out likme))
                return "Norādīta nekorekta likme.";
            if (tbSlieksnis.Text == "" || !decimal.TryParse(tbSlieksnis.Text, out slieksnis))
                return "Norādīta nekorekta kļūdas robeža.";
            likme /= 100.0M;
            return "OK";
        }

        /// <summary>
        /// 1 = "Pārbaudīt ieņēmumus": sales from the VAT return sales data (SP_F_REP_PVN_CHECK_02 over SP_F_REP_PVN_31);
        /// 2 = "Pārbaudīt izmaksas": purchases (SP_F_REP_PVN_CHECK_01 over SP_F_REP_PVN_21). A document is listed when
        /// | |net × rate| − |VAT| | ≥ threshold. The result opens in the VAT annex list form (Form_PVN_Piel).
        /// </summary>
        private void DoIt(int repid)
        {
            string rt = Check();
            if (rt != "OK")
            {
                MyMainForm.ShowWarning(rt);
                return;
            }
            SaveParams();

            var ad = MyData.GetKlonsFRepAdapter("ROps1a") as ROps1aTableAdapter;

            switch (repid)
            {
                case 1:
                    ad.FillBy_pvn_check_02(MyData.DataSetKlonsFRep.ROps1a, startDate, endDate, slieksnis, likme);
                    break;
                case 2:
                    ad.FillBy_pvn_check_01(MyData.DataSetKlonsFRep.ROps1a, startDate, endDate, slieksnis, likme);
                    break;
                default:
                    return;
            }
            var f = MyMainForm.ShowForm(typeof(Form_PVN_Piel));
            if (f == null) return;
            f.Text = "Dokumenti ar ķļudām";
        }

        private void cmDoIt_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoIt(1);

            });
        }
        private void cmDoIt2_Click(object sender, EventArgs e)
        {
            MyData.ReportHelperF.CheckForErrors(() =>
            {
                DoIt(2);

            });
        }

        private void Control_KeyDown(object sender, KeyEventArgs e)
        {
            OnNaviKey(sender, e);
        }


    }
}
