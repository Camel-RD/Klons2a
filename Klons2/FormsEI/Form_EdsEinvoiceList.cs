using KlonsF.Classes;
using KlonsLIB;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;
using KlonsM.Classes.EdsEInvoiceAPI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KlonsM.FormsEI
{
    /// <summary>
    /// EDS e-invoice list: downloads the documents with issue date or submission (receivedAt) date in the given range
    /// (drop-down button "Lejuplādēt"), filters them by party type and suitability, marks the current document suitable / unsuitable. API calls go through EdsApiClient.
    /// </summary>
    public partial class Form_EdsEinvoiceList : MyFormBaseF
    {
        public Form_EdsEinvoiceList()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            dgvRows.AutoGenerateColumns = false;
            dgvRows.DataSource = bsRows;
        }

        private void Form_EdsEinvoiceList_Load(object sender, EventArgs e)
        {
            var today = DateTime.Today;
            tbDt1.Text = Utils.DateToString(new DateTime(today.Year, today.Month, 1));
            tbDt2.Text = Utils.DateToString(today);
            cbPartyType.SelectedIndex = 0;
            cbSuitable.SelectedIndex = 0;
        }

        DateTime Dt1, Dt2;
        BindingList<InvoiceItemResponse> RowsAll;
        BindingList<InvoiceItemResponse> RowsFiltered;
        EdsApiClient Client = new();  // keeps the key password while the form is open

        /// <summary>
        /// Called after uploading e-invoices (Form_EInvoiceManager): takes over the uploader's client (so the password is
        /// not asked again), sets the date range, downloads the list of the documents submitted to EDS (receivedAt) in
        /// that range and moves to the first of the uploaded documents.
        /// </summary>
        public async Task ShowUploaded(EdsApiClient client, DateTime dt1, DateTime dt2, IEnumerable<long> metadataIds)
        {
            if (client != null) Client = client;
            tbDt1.Text = Utils.DateToString(dt1);
            tbDt2.Text = Utils.DateToString(dt2);
            cbPartyType.SelectedIndex = 0;
            cbSuitable.SelectedIndex = 0;
            await DoGetList(byReceivedAt: true);
            var ids = metadataIds?.ToHashSet() ?? new HashSet<long>();
            if (RowsFiltered == null || ids.Count == 0) return;
            var first = RowsFiltered.FirstOrDefault(x => ids.Contains(x.MetadataId));
            if (first != null) bsRows.Position = RowsFiltered.IndexOf(first);
        }

        /// <summary>Reads the date range from tbDt1, tbDt2 into Dt1, Dt2; false with a warning if it is not valid.</summary>
        bool CheckParams()
        {
            if (!Utils.StringToDate(tbDt1.Text, out Dt1))
            {
                MyMainForm.ShowWarning("Nekorekts sākuma datums.");
                tbDt1.Focus();
                return false;
            }
            if (!Utils.StringToDate(tbDt2.Text, out Dt2))
            {
                MyMainForm.ShowWarning("Nekorekts beigu datums.");
                tbDt2.Focus();
                return false;
            }
            Dt1 = Dt1.Date;
            Dt2 = Dt2.Date;
            if (Dt1 > Dt2)
            {
                MyMainForm.ShowWarning("Sākuma datums ir vēlāks par beigu datumu.");
                tbDt1.Focus();
                return false;
            }
            return true;
        }

        /// <summary>
        /// Downloads the list of e-invoices with issue date (or, with byReceivedAt, the date of submission to EDS) in the
        /// range Dt1 - Dt2, all pages, into RowsAll and shows it filtered (DoFilter). The list shown is replaced only
        /// when the whole download succeeds.
        /// </summary>
        async Task DoGetList(bool byReceivedAt = false)
        {
            if (!CheckParams()) return;
            if (!Client.Init(this)) return;
            List<InvoiceItemResponse> rows;
            bool truncated;
            tsbGetList.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                (rows, truncated) = await Client.GetInvoiceList(Dt1, Dt2, byReceivedAt);
            }
            catch (Exception ex)
            {
                MyMainForm.ShowWarning(ex is EdsApiException ? ex.Message :
                    "Neizdevās saņemt e-rēķinu sarakstu.\n" + ex.Message);
                return;
            }
            finally
            {
                Cursor = Cursors.Default;
                tsbGetList.Enabled = true;
            }
            if (truncated)
                MyMainForm.ShowWarning($"Saraksts ir pārāk garš, saņemti tikai pirmie {rows.Count} ieraksti.");
            RowsAll = new BindingList<InvoiceItemResponse>(rows);
            RowsFiltered = RowsAll;
            bsRows.DataSource = RowsFiltered;
            if (RowsAll.Count == 0)
                MyMainForm.ShowWarning("No EDS saņemts tukšs dokumentu saraksts.");
            DoFilter();
        }

        /// <summary>True if the document has been marked unsuitable (MarkUnsuitableAt or MarkUnsuitableComment set).</summary>
        static bool IsUnsuitable(InvoiceItemResponse row) =>
            row.MarkUnsuitableAt != null || !row.MarkUnsuitableComment.IsNOE();

        /// <summary>
        /// Shows the rows of RowsAll that match cbPartyType and cbSuitable. cbPartyType: 0 all, 1 Pircēji = Party Supplier,
        /// 2 Piegādātāji = Party Customer (in practice the API's Party works reversed to its name); a row with Party Both
        /// matches either. cbSuitable: 0 all, 1 not marked unsuitable, 2 marked unsuitable.
        /// </summary>
        void DoFilter()
        {
            if (RowsAll == null) return;
            var party = cbPartyType.SelectedIndex;
            var suitable = cbSuitable.SelectedIndex;
            IEnumerable<InvoiceItemResponse> rows = RowsAll;
            if (party == 1)
                rows = rows.Where(x => x.Party == PartyType.Supplier || x.Party == PartyType.Both);
            else if (party == 2)
                rows = rows.Where(x => x.Party == PartyType.Customer || x.Party == PartyType.Both);
            if (suitable == 1)
                rows = rows.Where(x => !IsUnsuitable(x));
            else if (suitable == 2)
                rows = rows.Where(x => IsUnsuitable(x));
            RowsFiltered = new BindingList<InvoiceItemResponse>(rows.ToList());
            bsRows.DataSource = RowsFiltered;
        }

        private void cbPartyType_SelectedIndexChanged(object sender, EventArgs e)
        {
            DoFilter();
        }

        private void cbSuitable_SelectedIndexChanged(object sender, EventArgs e)
        {
            DoFilter();
        }


        private async void tsmiGetByIssueDate_Click(object sender, EventArgs e)
        {
            await DoGetList(byReceivedAt: false);
        }

        private async void tsmiGetByReceivedAt_Click(object sender, EventArgs e)
        {
            await DoGetList(byReceivedAt: true);
        }

        /// <summary>Name of the other party of the document (see DoFilter on the reversed Party).</summary>
        static string OtherPartyName(InvoiceItemResponse row) =>
            row.Party == PartyType.Supplier ? row.SupplierCompanyName : row.CustomerCompanyName;

        /// <summary>Short description of a document for messages: number, date, the other party.</summary>
        static string DocText(InvoiceItemResponse row) =>
            $"{row.Id} {row.IssueDate:dd.MM.yyyy} {OtherPartyName(row)}";

        string LastXmlFolder = null;  // folder of the last saved XML, proposed for the next one

        /// <summary>Proposed XML file name: other party's name + document number, without characters not allowed in file names.</summary>
        static string ProposedXmlFileName(InvoiceItemResponse row)
        {
            var name = $"{OtherPartyName(row)} {row.Id}".Trim();
            if (name == "") name = row.MetadataId.ToString();
            var invalid = Path.GetInvalidFileNameChars();
            name = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray());
            name = string.Join(" ", name.Split(' ', StringSplitOptions.RemoveEmptyEntries)).Trim('.', ' ');
            return name + ".xml";
        }

        /// <summary>Downloads the XML of the current document to a file the user chooses.</summary>
        async Task DoDownloadXml()
        {
            if (bsRows.Current is not InvoiceItemResponse row) return;
            using var sfd = new SaveFileDialog()
            {
                Title = "Saglabāt e-rēķina XML",
                Filter = "XML faili (*.xml)|*.xml|Visi faili (*.*)|*.*",
                DefaultExt = "xml",
                AddExtension = true,
                OverwritePrompt = true,
                FileName = ProposedXmlFileName(row),
            };
            if (!LastXmlFolder.IsNOE() && Directory.Exists(LastXmlFolder))
                sfd.InitialDirectory = LastXmlFolder;
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            if (!Client.Init(this)) return;

            tsbDownloadXml.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                await Client.DownloadXml(row.MetadataId, sfd.FileName);
                LastXmlFolder = Path.GetDirectoryName(sfd.FileName);
                MyMainForm.ShowInfo("e-Rēķina XML lejuplāde pabeigta.");
            }
            catch (Exception ex)
            {
                MyMainForm.ShowWarning(ex is EdsApiException ? ex.Message :
                    "Neizdevās lejuplādēt e-rēķina XML.\n" + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
                tsbDownloadXml.Enabled = true;
            }
        }

        private async void tsbDownloadXml_Click(object sender, EventArgs e)
        {
            await DoDownloadXml();
        }

        /// <summary>
        /// Reads one document again from the API and puts it in place of the old row in RowsAll, then refilters keeping
        /// the current row if it is still shown. Failure is ignored: the old row stays.
        /// </summary>
        async Task RefreshRow(InvoiceItemResponse row)
        {
            InvoiceItemResponse newrow = null;
            try
            {
                newrow = await Client.GetInvoiceItem(row.MetadataId);
            }
            catch (Exception) { }
            if (newrow == null) return;
            var i = RowsAll.IndexOf(row);
            if (i < 0) return;
            RowsAll[i] = newrow;
            DoFilter();
            var pos = RowsFiltered.IndexOf(newrow);
            if (pos >= 0) bsRows.Position = pos;
        }

        /// <summary>
        /// Marks the current document suitable (unsuitable = false) or unsuitable with a comment, then reloads that row.
        /// </summary>
        async Task DoMark(bool unsuitable)
        {
            if (bsRows.Current is not InvoiceItemResponse row) return;
            string comment = null;
            if (unsuitable)
            {
                var fm = new Form_InputBox("Marķēt kā neatbilstošu", $"Dokuments: {DocText(row)}\nIemesls:", "");
                if (fm.ShowDialog(this) != DialogResult.OK) return;
                comment = fm.SelectedValue?.Trim();
            }
            else
            {
                if (!MyMainForm.AskSomething($"Marķēt dokumentu kā atbilstošu?\n{DocText(row)}", this)) return;
            }
            if (!Client.Init(this)) return;

            tsbMarkSuitable.Enabled = false;
            tsbMarkUnsuitable.Enabled = false;
            Cursor = Cursors.WaitCursor;
            try
            {
                if (unsuitable)
                    await Client.MarkUnsuitable(row.MetadataId, comment);
                else
                    await Client.MarkSuitable(row.MetadataId);
                await RefreshRow(row);
            }
            catch (Exception ex)
            {
                MyMainForm.ShowWarning(ex is EdsApiException ? ex.Message :
                    "Neizdevās marķēt dokumentu.\n" + ex.Message);
            }
            finally
            {
                Cursor = Cursors.Default;
                tsbMarkSuitable.Enabled = true;
                tsbMarkUnsuitable.Enabled = true;
            }
        }

        private async void tsbMarkSuitable_Click(object sender, EventArgs e)
        {
            await DoMark(false);
        }

        private async void tsbMarkUnsuitable_Click(object sender, EventArgs e)
        {
            await DoMark(true);
        }

        private void tsbSetKey_Click(object sender, EventArgs e)
        {
            using var frm = new Form_EdsKey();
            if (frm.ShowDialog(this) != DialogResult.OK) return;
            Client.Reset(); // the key changed
        }
    }
}
