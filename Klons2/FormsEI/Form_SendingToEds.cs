using DataObjectsEI;
using KlonsF.Classes;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;
using KlonsM.Classes.EdsEInvoiceAPI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KlonsM.FormsEI
{
    /// <summary>An e-invoice uploaded to EDS: its new EDS id and the last known processing status.</summary>
    public record EdsUploadResult(InvoiceView Invoice, long Id, int Status);

    /// <summary>
    /// Uploads the selected e-invoice XML files to EDS (EdsApiClient, which must be initialized), then polls the
    /// processing status of the uploaded ones for a while; shows the status of each and the errors (like
    /// Form_SendingEmails). Returns the uploaded invoices.
    /// </summary>
    public partial class Form_SendingToEds : MyFormBaseF
    {
        public Form_SendingToEds()
        {
            SetupMenuRenderer();
            InitializeComponent();
            CheckMyFontAndColors();
            dgcStatus.ColorMarkNeeded += DgcStatus_ColorMarkNeeded;
        }

        private void DgcStatus_ColorMarkNeeded(object sender, KlonsLIB.Components.DataGridViewColorMarkColumnEventArgs e)
        {
            e.MarkColor = Color.LightYellow;
            if (e.RowNr == dgvSendingList.NewRowIndex) return;
            var item = bsSendingList[e.RowNr] as EdsSenderItem;
            if (item == null) return;
            if (item.Status.IsNOE()) return;
            if (item.Status == StatusSending || item.Status == StatusProcessing)
                e.MarkColor = Color.LightBlue;
            else if (item.Status == StatusOk)
                e.MarkColor = Color.LightGreen;
            else if (item.Status == StatusError || item.Status.StartsWith(StatusProcError))
                e.MarkColor = Color.Pink;
        }

        const int StatusPollRounds = 10;
        const int StatusPollDelayMs = 3000;

        const string StatusSending = "tiek sūtīts";
        const string StatusProcessing = "apstrādē";
        const string StatusOk = "apstrādāts";
        const string StatusProcError = "apstrādes kļūda";
        const string StatusError = "kļūda";
        const string StatusNotSent = "nav nosūtīts";

        public bool Sending = false;
        public bool CancelRequested = false;
        CancellationTokenSource CTS = null;

        EdsApiClient Client;
        List<InvoiceView> Invoices = new();
        List<EdsSenderItem> Items = new();
        public List<EdsUploadResult> Results = new();

        /// <summary>
        /// Shows the form, uploads the invoices with the client (already initialized), returns the uploaded ones with
        /// their EDS id and last status.
        /// </summary>
        public static List<EdsUploadResult> Upload(List<InvoiceView> invoices, EdsApiClient client, IWin32Window owner)
        {
            using var frm = new Form_SendingToEds();
            frm.Client = client;
            frm.Invoices = invoices;
            frm.Items = invoices.Select(x => new EdsSenderItem()
            {
                CustomerName = x.CustomerName,
                InvoiceID = x.ID,
                Status = "?"
            }).ToList();
            frm.bsSendingList.DataSource = frm.Items;
            frm.ShowDialog(owner);
            return frm.Results;
        }

        void SetStatus(int i, string status, long? edsid = null)
        {
            Items[i].Status = status;
            if (edsid != null) Items[i].EdsId = edsid;
            dgvSendingList.InvalidateRow(i);
        }

        void AddError(InvoiceView invoice, string error)
        {
            var err = $"{invoice.FileName}, {invoice.CustomerName}, {invoice.ID}\r\n";
            err += error + "\r\n\r\n";
            tbSendingErrors.AppendText(err);
        }

        /// <summary>Validation messages of an EDS status, one per line.</summary>
        static string MessagesText(MetadataStatusWithMessagesResponse st)
        {
            if (st?.Messages == null || st.Messages.Count == 0) return "";
            return string.Join("\r\n", st.Messages.Select(m =>
                m.LineNumber > 0 ? $"{m.Severity}: {m.Message} (rinda {m.LineNumber}, poz. {m.LinePosition})" :
                    $"{m.Severity}: {m.Message}"));
        }

        bool Cancelled => CancelRequested || (CTS?.IsCancellationRequested ?? false);

        /// <summary>
        /// Uploads the files one by one (stops on cancel or when a 401 drops the client), then polls the status of the
        /// uploaded ones still in processing, StatusPollRounds times every StatusPollDelayMs.
        /// </summary>
        async Task SendAll()
        {
            Sending = true;
            tsbSendingClose.Visible = false;
            tsbSendingCancel.Visible = true;
            CTS = new CancellationTokenSource();
            var ids = new long?[Invoices.Count];
            var statuses = new int[Invoices.Count];
            int ct_failed = 0;
            try
            {
                for (int i = 0; i < Invoices.Count; i++)
                {
                    var invoice = Invoices[i];
                    if (Cancelled || !Client.IsReady)
                    {
                        SetStatus(i, StatusNotSent);
                        continue;
                    }
                    SetStatus(i, StatusSending);
                    try
                    {
                        var st = await Client.UploadXml(invoice.FullFileName);
                        ids[i] = st.Id;
                        statuses[i] = (int)st.Status;
                        Results.Add(new EdsUploadResult(invoice, st.Id, statuses[i]));
                        SetStatus(i, StatusText(statuses[i]), st.Id);
                    }
                    catch (Exception ex)
                    {
                        ct_failed++;
                        SetStatus(i, StatusError);
                        AddError(invoice, ex.Message);
                        if (!Client.IsReady)
                            MyMainForm.ShowWarning("EDS nepieņēma autorizāciju, sūtīšana pārtraukta.", owner: this);
                    }
                }

                // EDS processes uploads asynchronously: wait a while for the results
                for (int round = 0; round < StatusPollRounds; round++)
                {
                    if (Cancelled || !Client.IsReady) break;
                    if (!Enumerable.Range(0, Invoices.Count).Any(i =>
                        ids[i] != null && statuses[i] == EdsApiClient.StatusProcessing)) break;
                    try
                    {
                        await Task.Delay(StatusPollDelayMs, CTS.Token);
                    }
                    catch (TaskCanceledException) { break; }
                    for (int i = 0; i < Invoices.Count; i++)
                    {
                        if (ids[i] == null || statuses[i] != EdsApiClient.StatusProcessing) continue;
                        try
                        {
                            var st = await Client.GetStatus(ids[i].Value);
                            if (st == null) continue;
                            statuses[i] = (int)st.Status;
                            SetStatus(i, StatusText(statuses[i]));
                            var msgs = MessagesText(st);
                            if (statuses[i] == EdsApiClient.StatusOk && !msgs.IsNOE())
                                AddError(Invoices[i], $"EDS id {ids[i]}: apstrādāts ar paziņojumiem.\r\n{msgs}");
                            else if (statuses[i] != EdsApiClient.StatusOk && statuses[i] != EdsApiClient.StatusProcessing)
                                AddError(Invoices[i], $"EDS id {ids[i]}: apstrādes kļūda, statuss {statuses[i]}.\r\n{msgs}");
                        }
                        catch (Exception) { } // keep it as processing
                    }
                }
            }
            finally
            {
                Sending = false;
                tsbSendingClose.Visible = true;
                tsbSendingCancel.Visible = false;
            }

            Results = Results.Select(r =>
            {
                var i = Invoices.IndexOf(r.Invoice);
                return r with { Status = statuses[i] };
            }).ToList();
            int ct_ok = Results.Count(x => x.Status == EdsApiClient.StatusOk);
            int ct_processing = Results.Count(x => x.Status == EdsApiClient.StatusProcessing);
            int ct_procerror = Results.Count - ct_ok - ct_processing;
            int ct_notsent = Invoices.Count - Results.Count - ct_failed;

            if (tbSendingErrors.TextLength > 0)
                tcSending.SelectedTab = tpSendingErrors;
            var msg = $"{Results.Count} no {Invoices.Count} rēķini tika nosūtīti.\n" +
                $"Apstrādāti: {ct_ok}\nVēl apstrādē: {ct_processing}\nApstrādes kļūdas: {ct_procerror}\n" +
                $"Neizdevās nosūtīt: {ct_failed}" + (ct_notsent > 0 ? $"\nNav nosūtīti: {ct_notsent}" : "");
            if (ct_ok == Invoices.Count)
                MyMainForm.ShowInfo(msg, owner: this);
            else
                MyMainForm.ShowWarning(msg, owner: this);
        }

        static string StatusText(int status) =>
            status == EdsApiClient.StatusOk ? StatusOk :
            status == EdsApiClient.StatusProcessing ? StatusProcessing :
            $"{StatusProcError} ({status})";

        private async void Form_SendingToEds_Shown(object sender, EventArgs e)
        {
            await SendAll();
        }

        private void Form_SendingToEds_Load(object sender, EventArgs e)
        {
        }

        private void tsbSendingCancel_Click(object sender, EventArgs e)
        {
            if (CTS == null) return;
            try
            {
                CancelRequested = true;
                CTS.Cancel();
                tsbSendingCancel.Visible = false;
            }
            catch { }
        }

        private void tsbSendingClose_Click(object sender, EventArgs e)
        {
            Close();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (Sending)
            {
                // finish the file in progress first; the form can be closed after Atcelt
                tsbSendingCancel_Click(this, EventArgs.Empty);
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }
}
