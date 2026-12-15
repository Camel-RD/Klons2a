using KlonsF.Classes;
using KlonsF.DataSets.klonsRepDataSetTableAdapters;
using KlonsF.Forms;
using KlonsLIB;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using NPOI.SS.Formula.Functions;
using Org.BouncyCastle.Crypto.Macs;
using SourceGrid;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace KlonsF.FormsReportParams
{
    /// <summary>
    /// Balance-confirmation letters (salīdzināšanas akts) to partners, prepared from FormRep_Persons data: open
    /// documents and balance per partner, printed or exported for the selected partners, with the signatory,
    /// contact data and reply deadline from PARAMS (SalAkts*).
    /// </summary>
    public partial class FormRep_SalAkts : MyFormBaseF
    {
        public FormRep_SalAkts()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            dgvRows.AutoGenerateColumns = false;
        }

        private DateTime endDate = DateTime.MinValue;
        private string ac = "";
        private string clid = "";
        private string endDateStr = "";

        RepRowSalAkts1 MainData;
        List<RepRowSalAkts2> RepRows;
        List<RepRowSalAkts3> RepRowsDocs;

        public string Title
        {
            get => lbTitle.Text;
            set => lbTitle.Text = value;
        }

        private void FormRep_SalAkts_Load(object sender, EventArgs e)
        {
            tbDate1.Text = Utils.DateToString(DateTime.Today);
            LoadParams();
        }

        public void SetData(RepRowSalAkts1 maindata, List<RepRowSalAkts2> rows,
            List<RepRowSalAkts3> rowsdocs)
        {
            MainData = maindata;
            RepRows = rows;
            RepRowsDocs = rowsdocs;
            bsRows.DataSource = RepRows;
        }

        private void LoadParams()
        {
            tbDaysWait.Text = MyData.Params.SalAktsWaitDays.ToString();
            cbSignature.Text = MyData.Params.SalAktsSignature;
            tbPhone.Text = MyData.Params.SalAktsPhone;
            tbEmail.Text = MyData.Params.SalAktsEmail;
        }

        public override void SaveParams()
        {
            if (!tbDaysWait.Text.IsNOE() && int.TryParse(tbDaysWait.Text, out int d))
                MyData.Params.SalAktsWaitDays = d;
            MyData.Params.SalAktsSignature = cbSignature.Text;
            MyData.Params.SalAktsPhone = tbPhone.Text;
            MyData.Params.SalAktsEmail = tbEmail.Text;
        }

        bool CheckParams()
        {
            if (!Validate()) return false;
            if (RepRows.Count == 0)
            {
                MyMainForm.ShowWarning("Nav atlasīti dati atskaitei.");
                return false;
            }
            if (tbDate1.Text.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts izrakstīšanas datums.");
                return false;
            }
            if (tbPhone.Text.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts tālruņa numurs.");
                return false;
            }
            if (tbEmail.Text.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts e-pasts.");
                return false;
            }
            if (cbSignature.Text.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts parakstītājs.");
                return false;
            }
            if (tbDaysWait.Text.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts dienu skaits.");
                return false;
            }
            MainData.DateSent = tbDate1.Text;
            MainData.Phone = tbPhone.Text;
            MainData.Email = tbEmail.Text;
            MainData.WaitDays = tbDaysWait.Text;
            MainData.Signature = cbSignature.Text;
            return true;
        }

        string GetPdfFolder()
        {
            var fd = new FolderBrowserDialog();
            fd.ClientGuid = Guid.Parse("A955C83C-AB8E-45BA-8BF9-D3B3F4C665C2");
            fd.Description = "Norādi mapi priekš PDF failiem";
            var ret = FolderBrowserLauncher.ShowFolderBrowser(fd, this);
            if (ret != DialogResult.OK) return null;
            return fd.SelectedPath;
        }

        string MakeValidFileName(string origFileName)
        {
            var invalids = System.IO.Path.GetInvalidFileNameChars();
            var newName = String.Join("_", origFileName.Split(invalids, StringSplitOptions.RemoveEmptyEntries)).TrimEnd('.');
            return newName;
        }
        
        void SaveReportToPdf(List<RepRowSalAkts2> reprows, string foldername)
        {
            foreach(var reprow in reprows)
            {
                SaveReportToPdf(reprow, foldername);
            }
            MyMainForm.ShowInfo("Saldīdzināšanas aktu eksports uz .pdf pabeigts.");
        }

        bool SaveReportToPdf(RepRowSalAkts2 reprow, string foldername)
        {
            var fnm = $"Salīdz.akts {MainData.CompName} un {reprow.Name}.pdf";
            fnm = MakeValidFileName(fnm);
            fnm = Path.Combine(foldername, fnm);
            var reprows = RepRowsDocs.Where(x => x.Name == reprow.Name).ToList();
            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = new List<RepRowSalAkts1>() { MainData };
            rd.Sources["DataSet2"] = reprows;
            rd.FileName = "Report_SalAkts_1";
            bool ret1 = false;
            ret1 = ReportHelper.RenderToPdf(rd, fnm);
            return ret1;
        }

        void ShowReport(List<RepRowSalAkts3> rows)
        {
            ReportViewerData rd = new ReportViewerData();
            rd.Sources["DataSet1"] = new List<RepRowSalAkts1>() { MainData };
            rd.Sources["DataSet2"] = rows;
            rd.FileName = "Report_SalAkts_1";
            MyMainForm.ShowReport(rd);
        }

        private void tsiSelectAll_Click(object sender, EventArgs e)
        {
            foreach (var reprow in RepRows)
                reprow.Selected = true;
            dgvRows.Refresh();
        }

        private void tsiSelectNone_Click(object sender, EventArgs e)
        {
            foreach (var reprow in RepRows)
                reprow.Selected = false;
            dgvRows.Refresh();
        }

        private void tsiPrintCurrent_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Current == null) return;
            var reprow = bsRows.Current as RepRowSalAkts2;
            var reprows = RepRowsDocs.Where(x => x.Name == reprow.Name).ToList();
            ShowReport(reprows);
        }

        private void tsiPrintSelected_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Count == 0 || RepRows.Count(x => x.Selected) == 0) return;
            var reprows = RepRows.Where(x => x.Selected).ToList();
            var reprowsdocs = RepRowsDocs.Where(x => reprows.Any(y => y.Name == x.Name)).ToList();
            ShowReport(reprowsdocs);
        }

        private void tsiPrintAll_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Count == 0) return;
            ShowReport(RepRowsDocs);
        }

        private void tsiExportCurrent_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Current == null) return;
            var reprow = bsRows.Current as RepRowSalAkts2;
            var foldername = GetPdfFolder();
            if (foldername == null) return;
            SaveReportToPdf([reprow], foldername);
        }

        private void tsiExportSelected_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Count == 0 || RepRows.Count(x => x.Selected) == 0) return;
            var reprows = RepRows.Where(x => x.Selected).ToList();
            var foldername = GetPdfFolder();
            if (foldername == null) return;
            SaveReportToPdf(reprows, foldername);
        }

        private void tsiExportAll_Click(object sender, EventArgs e)
        {
            if (!CheckParams() || bsRows.Count == 0) return;
            var foldername = GetPdfFolder();
            if (foldername == null) return;
            SaveReportToPdf(RepRows, foldername);
        }
    }

    public class RepRowSalAkts1
    {
        public string CompName { get; set; }
        public string CompRegNr { get; set; }
        public string CompAddress { get; set; }
        public string DateStart { get; set; }
        public string DateEnd { get; set; }
        public string DateSent { get; set; }
        public string Signature { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string WaitDays { get; set; }
    }

    public class RepRowSalAkts2
    {
        public bool Selected { get; set; }
        public string Ac { get; set; }
        public string AcName { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string RegNr { get; set; }
        public string Address { get; set; }
        public decimal Deb0 { get; set; } = 0.0M;
        public decimal Cred0 { get; set; } = 0.0M;
        public decimal DebCh { get; set; } = 0.0M;
        public decimal CredCh { get; set; } = 0.0M;
        public decimal Deb1 { get; set; } = 0.0M;
        public decimal Cred1 { get; set; } = 0.0M;
        public List<RepRowPersonsDocs> Docs;

        public static RepRowSalAkts2 MakeFrom(DataSets.klonsRepDataSet.ROps2aRow dr)
        {
            var ret = new RepRowSalAkts2()
            {
                Ac = dr.Ac,
                AcName = dr.Name,
                Code = dr.ClId,
                Name = dr.Name1,
                Deb0 = dr.ADb,
                Cred0 = dr.ACr,
                DebCh = dr.TDb,
                CredCh = dr.TCr,
                Deb1 = dr.BDb,
                Cred1 = dr.BCr
            };
            var dr_person = KlonsData.St.DataSetKlonsF.Persons.FindByClId(dr.ClId);
            ret.RegNr = dr_person.RegNr;
            ret.Address = dr_person.Addr;
            return ret;
        }

        public void CopyTo(RepRowSalAkts3 row)
        {
            row.Ac = Ac;
            row.AcName = Name;
            row.Code = Code;
            row.Name = Name;
            row.RegNr = RegNr;
            row.Address = Address;
            row.Deb0 = Deb0;
            row.Cred0 = Cred0;
            row.DebCh = DebCh;
            row.CredCh = CredCh;
            row.Deb1 = Deb1;
            row.Cred1 = Cred1;
        }

        public List<RepRowSalAkts3> MakeFrom(List<RepRowPersonsDocs> docs)
        {
            var ret = new List<RepRowSalAkts3>();
            if (docs == null || docs.Count == 0)
            {
                var row = new RepRowSalAkts3();
                CopyTo(row);
                ret.Add(row);
                return ret;
            }
            foreach(var doc in docs)
            {
                var row = new RepRowSalAkts3()
                {
                    DocDt = Utils.DateToString(doc.Dt),
                    DocType = doc.DocType,
                    DocSr = doc.DocSr,
                    DocNr = doc.DocNr,
                    DocDeb = doc.Deb,
                    DocCred = doc.Cred,
                };
                CopyTo(row);
                ret.Add(row);
            }
            return ret;
        }

    }

    public class RepRowSalAkts3 : RepRowSalAkts2
    {
        public string DocDt { get; set; }
        public string DocType { get; set; }
        public string DocSr { get; set; }
        public string DocNr { get; set; }
        public string DocNr2 => $"{DocSr} {DocNr}".Trim();
        public decimal DocDeb { get; set; } = 0.0M;
        public decimal DocCred { get; set; } = 0.0M;
        public decimal DocDiff => DocDeb - DocCred;
        public decimal DocDiffDeb => DocDiff > 0.0M ? DocDeb : 0.0M;
        public decimal DocDiffCred => DocDiff < 0.0M ? DocCred : 0.00M;
    }
}
