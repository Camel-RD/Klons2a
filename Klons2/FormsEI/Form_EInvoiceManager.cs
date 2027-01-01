using DataObjectsEI;
using KlonsF.Classes;
using KlonsLIB;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using UblSharp;

namespace KlonsM.FormsEI
{
    /// <summary>
    /// <para>E-invoice file manager. Works on UBL XML files in the subfolders of the e-invoice folder (Params; the
    /// subfolders "Ienākošie" and "Izejošie" are created): lists and filters them, validates them against the
    /// EN 16931 and Peppol rules, shows their header and lines, moves them between subfolders, and e-mails them with a
    /// template, attaching the same-named "full invoice" file (e.g. the PDF).</para>
    /// <para>It doesn't create e-invoices: a warehouse document is saved as an XML file from the document form
    /// (FormM_Doc.DoMakeEInvoice, EInvoiceTools). SMTP settings are in Params; the SMTP password is stored encrypted
    /// with a short password typed when sending.</para>
    /// </summary>
    public partial class Form_EInvoiceManager : MyFormBaseF
    {
        public static Form_EInvoiceManager Instance { get; private set; }  // never set in this file

        /// <summary>
        /// Builds the invoice detail grid. TabPages[1].Hide() doesn't remove a tab page in WinForms.
        /// </summary>
        public Form_EInvoiceManager()
        {
            InitializeComponent();
            SetupMenuRenderer();
            CheckMyFontAndColors();
            EInvoiceFolderList.SetupCombo(cbInvoiceFolder);
            MakeGrid();
            tcTabs.TabPages[1].Hide();
        }

        string peppol_filename = "PEPPOL-EN16931-UBL.xsl";  // Peppol BIS 3 schematron rules (compiled to XSLT), in the program folder
        string cen_filename = "CEN-EN16931-UBL.xsl";  // EN 16931 core rules (compiled to XSLT)

        List<InvoiceView> InvoiceList_Full = new();  // all files of the folder shown
        BindingList<InvoiceView> InvoiceList_Filtered = new();  // the files matching the text filter; bound to the list

        /// <summary>
        /// Builds the invoice header grid and sizes the splitter to the rows above the note.
        /// </summary>
        private void MakeGrid()
        {
            sgrInvoice.MakeGrid2();
            sgrInvoice.LinkGrid();
            int h = sgrInvoice.Rows.Sum(x => x.Height);
            mySplitContainer1.SplitterDistance = h + SystemInformation.HorizontalScrollBarHeight + 6;
            sgrInvoice.ClipboardMode = SourceGrid.ClipboardMode.Copy;
            //grDocPVNType.DataCell.View.WordWrap = true;
        }


        /// <summary>
        /// Empty.
        /// </summary>
        private void Form1_Load(object sender, System.EventArgs e)
        {

        }
        /// <summary>
        /// Empty.
        /// </summary>
        private void Form1_Shown(object sender, EventArgs e)
        {

        }

        /// <summary>
        /// Saves user settings and parameters on close.
        /// </summary>
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            MyData.SaveSettings();
            MyData.Params.Save();
        }

        string EncryptedEmailPassword = null;  // SMTP password encrypted with the user's short password (PasswordCrypt); kept in Params

        /// <summary>
        /// Shows whether an SMTP password is stored.
        /// </summary>
        void UpdateSenderEmailPasswordStatus()
        {
            lbEmailPasswordStatuss.Text = EncryptedEmailPassword.IsNOE() ?
                "parole nav norādīta" : "parole ir saglabāta";
        }

        /// <summary>
        /// Fills the settings tab from Params: e-invoice folder, sender e-mail, SMTP server and port (587 by default), stored password.
        /// </summary>
        public void LoadSettingsTab()
        {
            tbSettingsFileFolder.Text = MyData.Params.EInvoiceFolder;
            tbSettingsEmail.Text = MyData.Params.EInvoiceSenderEmail;
            tbSettingsEmailServer.Text = MyData.Params.EInvoiceSenderEmailServer;
            if (MyData.Params.EInvoiceSenderEmailServerPort == 0)
                tbSettingsEmailServerPort.Text = "587";
            else
                tbSettingsEmailServerPort.Text = MyData.Params.EInvoiceSenderEmailServerPort.ToString();
            EncryptedEmailPassword = MyData.Params.EInvoiceSenderEmailPassword;
            UpdateSenderEmailPasswordStatus();
        }

        /// <summary>
        /// Whether the settings tab differs from Params (an invalid port is reset to 587).
        /// </summary>
        bool IsSettingsTabChanged()
        {
            if (tbSettingsFileFolder.Text != MyData.Params.EInvoiceFolder) return true;
            if (tbSettingsEmail.Text != MyData.Params.EInvoiceSenderEmail) return true;
            if (!int.TryParse(tbSettingsEmailServerPort.Text, out int port))
            {
                tbSettingsEmailServerPort.Text = "587";
                port = 587;
            }
            if (tbSettingsEmailServer.Text != MyData.Params.EInvoiceSenderEmailServer) return true;
            if (port != MyData.Params.EInvoiceSenderEmailServerPort) return true;
            if (EncryptedEmailPassword != MyData.Params.EInvoiceSenderEmailPassword) return true;
            return false;
        }

        /// <summary>
        /// Writes the settings tab to Params and saves, if anything changed.
        /// </summary>
        public void ApplySettingsTab()
        {
            if (!IsSettingsTabChanged()) return;
            MyData.Params.EInvoiceFolder = tbSettingsFileFolder.Text;
            MyData.Params.EInvoiceSenderEmail = tbSettingsEmail.Text;
            MyData.Params.EInvoiceSenderEmailServer = tbSettingsEmailServer.Text;
            if (!int.TryParse(tbSettingsEmailServerPort.Text, out int port))
                port = 587;
            MyData.Params.EInvoiceSenderEmailServerPort = port;
            MyData.Params.EInvoiceSenderEmail = tbSettingsEmail.Text;
            MyData.Params.EInvoiceSenderEmailPassword = EncryptedEmailPassword;
            MyData.Params.Save();
            MyData.SaveSettings();
        }

        BindingList<EInvoiceManagerConfig_EMailTemplate> EMailTemplates = new();  // wraps LoadedEInvoiceManagerConfig.Templates until the first SaveSenderTab replaces that list with a copy
        EInvoiceManagerConfig LoadedEInvoiceManagerConfig = null;

        /// <summary>
        /// True when the e-mail templates differ from what was last loaded or saved (SavedTemplates, a copy of the texts:
        /// EMailTemplates edits the loaded objects in place, so they can't be compared with themselves).
        /// </summary>
        bool IsSenderChanged()
        {
            if (SavedTemplates == null) return false;
            if (SavedTemplates.Count != EMailTemplates.Count) return true;
            for (int i = 0; i < EMailTemplates.Count; i++)
            {
                var t1 = EMailTemplates[i];
                var t2 = SavedTemplates[i];
                if (t1.Name != t2.Name || t1.Subject != t2.Subject || t1.Body != t2.Body) return true;
            }
            return false;
        }

        List<(string Name, string Subject, string Body)> SavedTemplates = null;

        void TakeTemplatesSnapshot()
        {
            SavedTemplates = EMailTemplates.Select(x => (x.Name, x.Subject, x.Body)).ToList();
        }

        /// <summary>
        /// Loads the e-mail templates (subject, body, name) from the config XML file; creates a "?" template if there is none.
        /// </summary>
        public void LoadSenderTab()
        {
            var selected_nvoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            LoadedEInvoiceManagerConfig = Utils.LoadDataFromXML<EInvoiceManagerConfig>(MyData.EInvoiceManagerConfigFileName);
            if (LoadedEInvoiceManagerConfig == null)
            {
                LoadedEInvoiceManagerConfig = new();
            }
            if (LoadedEInvoiceManagerConfig.Templates == null)
            {
                LoadedEInvoiceManagerConfig.Templates = new();
            }
            if (LoadedEInvoiceManagerConfig.Templates.Count == 0)
            {
                var new_template = new EInvoiceManagerConfig_EMailTemplate()
                {
                    Name = "?",
                    Subject = "?",
                    Body = "?",
                };
                LoadedEInvoiceManagerConfig.Templates.Add(new_template);
            }
            EMailTemplates = new BindingList<EInvoiceManagerConfig_EMailTemplate>(LoadedEInvoiceManagerConfig.Templates);
            bsSenderEmailTemplates.DataSource = EMailTemplates;
            TakeTemplatesSnapshot();
        }

        /// <summary>
        /// Saves the e-mail templates to the config XML file.
        /// </summary>
        public void SaveSenderTab()
        {
            // reload just before saving, so the EDS keys saved meanwhile by Form_EdsKey are not overwritten
            LoadedEInvoiceManagerConfig = EInvoiceManagerConfig.Load(MyData.EInvoiceManagerConfigFileName);
            LoadedEInvoiceManagerConfig.Templates = EMailTemplates.ToList();
            LoadedEInvoiceManagerConfig.Save(MyData.EInvoiceManagerConfigFileName);
            TakeTemplatesSnapshot();
        }

        /// <summary>
        /// Settings tab shown: load it.
        /// </summary>
        private void tpSettings_Enter(object sender, EventArgs e)
        {
            LoadSettingsTab();
        }

        /// <summary>
        /// Settings tab left: apply it.
        /// </summary>
        private void tpSettings_Leave(object sender, EventArgs e)
        {
            ApplySettingsTab();
        }

        /// <summary>
        /// Picks the e-invoice folder (written to Params at once).
        /// </summary>
        private void tbSettingsFileFolder_ButtonClicked(object sender, EventArgs e)
        {
            var fbd = new FolderBrowserDialog()
            {
                Description = "Norādi mapi priekš e-rēķinu failiem.",
                UseDescriptionForTitle = true,
            };
            var rt = fbd.ShowDialog(this);
            if (rt != DialogResult.OK) return;
            tbSettingsFileFolder.Text = fbd.SelectedPath;
            MyData.Params.EInvoiceFolder = fbd.SelectedPath;
        }

        /// <summary>
        /// Checks that the e-invoice folder is set and exists and creates its "Ienākošie" (incoming) and "Izejošie"
        /// (outgoing) subfolders if missing. Returns "Ok" or a message.
        /// </summary>
        string CheckFileFolder()
        {
            var folder = MyData.Params.EInvoiceFolder;
            if (folder.IsNOE())
                return "Nav norādīta mape e-rēķinu failiem.";
            if (!Directory.Exists(folder))
                return $"Nav atrasta mape e-rēķinu failiem:\n{folder}.";
            var folder_inaākošie = Path.Combine(folder, "Ienākošie");
            var folder_izejošie = Path.Combine(folder, "Izejošie");
            if (!Directory.Exists(folder_inaākošie))
            {
                try
                {
                    Directory.CreateDirectory(folder_inaākošie);
                }
                catch (Exception)
                {
                    return $"Neizdevās izveidot mapi.\n{folder_inaākošie}.";
                }
            }
            if (!Directory.Exists(folder_izejošie))
            {
                try
                {
                    Directory.CreateDirectory(folder_izejošie);
                }
                catch (Exception)
                {
                    return $"Neizdevās izveidot mapi.\n{folder_izejošie}.";
                }
            }
            return "Ok";
        }

        bool updatingFolderList = false;  // the folder combo box is being refilled: don't reload the file list

        /// <summary>
        /// Path of the chosen subfolder relative to the e-invoice folder (e.g. "Ienākošie\2026"); null if none is chosen.
        /// </summary>
        string SelectedSubFolder => (cbInvoiceFolder.SelectedItem as EInvoiceFolderItem)?.RelativePath;

        /// <summary>
        /// A file's folder relative to the e-invoice folder; just the folder's name for a file outside of it.
        /// </summary>
        string GetSubFolderName(string filename)
        {
            var dir = Path.GetDirectoryName(filename);
            var basefolder = MyData.Params.EInvoiceFolder;
            if (!basefolder.IsNOE())
            {
                var rel = Path.GetRelativePath(basefolder, dir);
                if (rel != "." && !rel.StartsWith("..") && !Path.IsPathRooted(rel))
                    return rel;
            }
            return Path.GetFileName(dir);
        }

        /// <summary>
        /// Refreshes the subfolder combo box from the e-invoice folder: all subfolders at any depth, with their XML
        /// file counts. The chosen folder stays chosen (its files are not reloaded); if it no longer exists, the
        /// file list is emptied. Silent: no message if the e-invoice folder isn't usable.
        /// </summary>
        void UpdateFolderList(bool silent = false)
        {
            var ret = CheckFileFolder();
            if (ret != "Ok")
            {
                if (!silent) MyMainForm.ShowWarning(ret);
                return;
            }
            var folder = MyData.Params.EInvoiceFolder;
            if (!Directory.Exists(folder))
            {
                if (!silent) MyMainForm.ShowWarning($"Mape {folder} nav atrasta.");
                return;
            }
            var selectedfolder = SelectedSubFolder;
            updatingFolderList = true;
            try
            {
                if (!EInvoiceFolderList.RefreshCombo(cbInvoiceFolder, folder)) return;
            }
            finally
            {
                updatingFolderList = false;
            }
            if (selectedfolder != null && cbInvoiceFolder.SelectedIndex == -1)
            {
                // the folder shown no longer exists
                InvoiceList_Filtered = new BindingList<InvoiceView>();
                InvoiceList_Full = new List<InvoiceView>();
                bsInvoiceList.DataSource = InvoiceList_Filtered;
            }
        }

        /// <summary>
        /// List tab shown: refresh the subfolders.
        /// </summary>
        private void tpInvoiceList_Enter(object sender, EventArgs e)
        {
            UpdateFolderList();
        }

        /// <summary>
        /// The drop-down list is opening: refresh the subfolders and their file counts (no messages).
        /// </summary>
        private void cbInvoiceFolder_DropDown(object sender, EventArgs e)
        {
            UpdateFolderList(silent: true);
        }

        /// <summary>
        /// Shows the files of the chosen subfolder.
        /// </summary>
        private void cbInvoiceFolder_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updatingFolderList) return;
            var subfolder = SelectedSubFolder;
            if (subfolder == null) return;
            var ret = CheckFileFolder();
            if (ret != "Ok")
                return;
            var folder = MyData.Params.EInvoiceFolder;
            folder = Path.Combine(folder, subfolder);
            ShowFolder(folder);
        }

        /// <summary>
        /// Reads and validates every XML file of a folder into the list, with the partner's e-mail looked up.
        /// </summary>
        void ShowFolder(string folder)
        {
            tbErrors.Clear();
            tbFilterInvoices.Text = "";
            if (!Directory.Exists(folder)) return;
            var files = Directory.GetFiles(folder, "*.xml");
            var list = new BindingList<InvoiceView>();
            foreach (var file in files)
            {
                ReadInvoice(file, out var invoice);
                UpdateEmail(invoice);
                list.Add(invoice);
            }
            InvoiceList_Filtered = list;
            InvoiceList_Full = InvoiceList_Filtered.ToList();
            bsInvoiceList.DataSource = list;
        }

        /// <summary>
        /// Kind of UBL document, by the XML root element (not the warehouse EDocType).
        /// </summary>
        public enum EDocType { None, Invoice, CreditNote }

        /// <summary>
        /// Invoice or credit note, by the root element's name.
        /// </summary>
        public static EDocType GetDocType(string text)
        {
            using var reader = XmlReader.Create(text);
            string rootName = null;
            while (reader.Read())
            {
                if (reader.NodeType == XmlNodeType.Element)
                {
                    rootName = reader.LocalName;
                    break;
                }
            }
            rootName = rootName.ToLower();
            if (rootName == "invoice") return EDocType.Invoice;
            if (rootName == "creditnote") return EDocType.CreditNote;
            return EDocType.None;
        }

        /// <summary>
        /// Parses a UBL invoice file; null on error.
        /// </summary>
        InvoiceType LoadInvoice(string filename)
        {
            try
            {
                var xml = File.ReadAllText(filename);
                var ret = UblDocument.Parse<InvoiceType>(xml);
                return ret;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Parses a UBL credit note file; null on error.
        /// </summary>
        CreditNoteType LoadCreditNote(string filename)
        {
            try
            {
                var xml = File.ReadAllText(filename);
                var ret = UblDocument.Parse<CreditNoteType>(xml);
                return ret;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Validates a file against the EN 16931 and Peppol rules (EInvoiceLib); "Ok" or the messages, one per line.
        /// </summary>
        string ValidateInvoice(string filename)
        {
            var data_dir = Utils.GetMyFolder();
            var p_fnm = Path.Combine(data_dir, peppol_filename);
            var c_fnm = Path.Combine(data_dir, cen_filename);
            var errors = EInvoiceLib.EInvoiceValidator.ValidateUbiDocument2(filename, p_fnm, c_fnm);
            if (errors.Count == 0)
            {
                return "Ok";
            }
            var fnm = Path.GetFileName(filename);
            var folder = Path.GetFileName(Path.GetDirectoryName(filename));
            var ret = errors
                .Select(x => x.Message)
                .Aggregate((x1, x2) => x1 + "\r\n" + x2);

            return ret;
        }

        /// <summary>
        /// Reads one file into an InvoiceView: the same-named non-XML file (usually the PDF) is the "full invoice";
        /// validation errors are listed and the content is then not read; otherwise the invoice or credit note is parsed and its
        /// lines adjusted for display.
        /// </summary>
        bool ReadInvoice(string filename, out InvoiceView invoiceview)
        {
            var fnmwitountext = Path.GetFileNameWithoutExtension(filename);
            var folder1 = Path.GetDirectoryName(filename);
            var document_extension = Directory.GetFiles(folder1, $"{fnmwitountext}.*")
                .Select(x => Path.GetExtension(x)?.ToLower())
                .Where(x => x != ".xml")
                .FirstOrDefault();
            invoiceview = new InvoiceView()
            {
                FullFileName = filename,
                SubFolderName = GetSubFolderName(filename),
                InvoiceDocumentExtension = document_extension
            };
            var err = ValidateInvoice(filename);
            if (err != "Ok")
            {

                var fnm = Path.GetFileName(filename);
                var folder = invoiceview.SubFolderName;
                var err2 = $"Fails:{folder}\\{fnm}\r\n{err}";
                invoiceview.ValidationMessage = err;
                AddFileError(fnm, folder, invoiceview.ValidationMessage);
                return false;
            }
            var doctype = GetDocType(filename);
            if (doctype == EDocType.None) return false;
            InvoiceType invoice = null;
            CreditNoteType creditnote = null;

            if (doctype == EDocType.Invoice)
                invoice = LoadInvoice(filename);
            else
                creditnote = LoadCreditNote(filename);

            if (invoice == null && creditnote == null)
            {
                invoiceview.ValidationMessage = "Neizdevās nolasīt rēķina datus no faila.";
                AddFileError(invoiceview.FileName, invoiceview.SubFolderName, invoiceview.ValidationMessage);
                return false;
            }

            try
            {
                if (doctype == EDocType.Invoice)
                    invoiceview.ReadFrom(invoice);
                else
                    invoiceview.ReadFrom(creditnote);
                AdjustLine(invoiceview);
                invoiceview.ValidationMessage = "Ok";
                return true;
            }
            catch (Exception)
            {
                invoiceview.ValidationMessage = "Neizdevās nolasīt rēķina datus no faila.";
                AddFileError(invoiceview.FileName, invoiceview.SubFolderName, invoiceview.ValidationMessage);
                return false;
            }
        }

        /// <summary>
        /// Display adjustments of the lines: unit code (UN/ECE) replaced by our unit code (when found), VAT category
        /// letter by a Latvian word. The item identifiers are left as read; the grid shows the partner's item code and the barcode.
        /// </summary>
        public void AdjustLine(InvoiceView invoice)
        {
            if (invoice == null || invoice.InvoiceLines.Count == 0) return;
            var table_units = MyData.DataSetKlonsM.M_UNITS;
            foreach (var line in invoice.InvoiceLines)
            {
                var code2 = line.Unit;
                if (!code2.IsNOE())
                {
                    var dr_units = table_units.FirstOrDefault(x => x.CODE2 == code2);
                    if (dr_units != null) line.Unit = dr_units.CODE;
                }

                var vattp = line.VatType;
                if (vattp.IsNOE()) continue;
                if (vattp == "S") vattp = "";
                else if (vattp == "AE") vattp = "reversais";
                else if (vattp == "E") vattp = "neapliek";
                else if (vattp == "Z") vattp = "0% likme";
                else if (vattp == "O") vattp = "nepiemēro";
                line.VatType = vattp;
            }
        }

        /// <summary>
        /// Finds the partner's e-mail: whichever of supplier and customer is not our company (by registration number) is
        /// looked up in M_STORES by registration number. How SupplierID/CustomerID are read from the file (InvoiceView in
        /// DataObjectsEI) was not checked here.
        /// </summary>
        public bool UpdateEmail(InvoiceView invoice)
        {
            var myregnr = MyData.Params.CompRegNr;
            var supplierregnr = invoice.SupplierID;
            var customerregnr = invoice.CustomerID;
            if (myregnr.IsNOE() || customerregnr.IsNOE() || supplierregnr.IsNOE())
                return false;
            string partnerregnr = null;
            if (myregnr == supplierregnr) partnerregnr = customerregnr;
            if (myregnr == customerregnr) partnerregnr = supplierregnr;
            if (partnerregnr == null) return false;
            var stores = MyData.DataSetKlonsM.M_STORES.Where(x => x.REGNR == partnerregnr).ToList();
            var email = stores.Select(x => x.EMAIL).Where(x => !x.IsNOE()).FirstOrDefault();
            if (email.IsNOE()) return false;
            invoice.Email = email;
            return true;
        }

        /// <summary>
        /// Appends a file's errors to the errors tab.
        /// </summary>
        void AddFileError(string filename, string foldername, string error)
        {
            var msg = $"Fails: {foldername}\\{filename}\r\n{error}\r\n\r\n";
            tbErrors.AppendText(msg);
        }

        /// <summary>
        /// Appends a message to the errors tab.
        /// </summary>
        void AddError(string error)
        {
            tbErrors.AppendText(error + "\r\n\r\n");
        }


        /// <summary>
        /// Debug helper: writes empty XML elements to the debug output. Not called.
        /// </summary>
        void CheckEmptyElements(XmlNode node)
        {
            if (node.ChildNodes.Count == 0 && string.IsNullOrWhiteSpace(node.InnerText))
                Debug.WriteLine("Empty element: " + node.Name);
            foreach (XmlNode childNode in node.ChildNodes)
                CheckEmptyElements(childNode);
        }

        /// <summary>
        /// Debug helper for a file. Not called.
        /// </summary>
        private void CheckEmptyElements(string filename)
        {
            XmlDocument doc = new XmlDocument();
            doc.Load(filename);
            CheckEmptyElements(doc.DocumentElement);
        }

        /// <summary>
        /// Opens a folder in Explorer.
        /// </summary>
        void OpenFolderInExplorer(string folder)
        {
            try { Process.Start("explorer.exe", folder); } catch (Exception) { }
        }

        /// <summary>
        /// Unticks all listed files.
        /// </summary>
        void SelectInvoicesNone()
        {
            if (InvoiceList_Filtered == null || InvoiceList_Filtered.Count == 0) return;
            foreach (var invoice in InvoiceList_Filtered)
            {
                invoice.Checked = false;
            }
        }

        /// <summary>
        /// Ticks all listed files.
        /// </summary>
        void SelectInvoicesAll()
        {
            if (InvoiceList_Filtered == null || InvoiceList_Filtered.Count == 0) return;
            foreach (var invoice in InvoiceList_Filtered)
            {
                invoice.Checked = true;
            }
        }

        /// <summary>
        /// Re-reads and re-validates the given files; shows the errors tab if any failed. Returns true when all are valid.
        /// </summary>
        bool ValidateInvices(List<InvoiceView> invoices)
        {
            tbErrors.Clear();
            bool haserrors = false;
            foreach (var invoice in invoices)
            {
                var err = ReadInvoice(invoice.FullFileName, out var updated_invoice);
                invoice.ReadFrom(updated_invoice);
                // ReadFrom copies the invoice data only (Invoice); the file's own fields are InvoiceView's
                invoice.ValidationMessage = updated_invoice.ValidationMessage;
                invoice.InvoiceDocumentExtension = updated_invoice.InvoiceDocumentExtension;
                UpdateEmail(invoice);
                if (!err)
                {
                    haserrors = true;
                }
            }
            dgvInvoiceList.Refresh();  // the rows are changed in place
            if (haserrors)
            {
                tcTabs.SelectedTab = tpErrors;
                return false;
            }
            else
            {
                MyMainForm.ShowInfo("Rēķini tika pārbaudīts, kļūdas netika atrastas.");
                return true;
            }
        }

        /// <summary>
        /// Moves the ticked files (and their full-invoice files) to another subfolder; if the full invoice can't be moved,
        /// the XML is moved back. Errors are skipped silently; the count of moved files is shown.
        /// </summary>
        void MoveSelectedToFolder(string base_foldername, string src_foldername,
            string dest_foldername, List<InvoiceView> invoicelist)
        {
            if (invoicelist.Count == 0) return;
            var moved = new List<InvoiceView>();
            var dest_foldername_full = Path.Combine(base_foldername, dest_foldername);
            foreach (var invoice in invoicelist)
            {
                try
                {
                    var dstfnm = Path.Combine(dest_foldername_full, Path.GetFileName(invoice.FullFileName));
                    File.Move(invoice.FullFileName, dstfnm);
                    if (invoice.InvoiceDocumentExtension.IsNOE())
                    {
                        moved.Add(invoice);
                    }
                    else
                    {
                        var srcfnm2 = Path.Combine(
                            Path.GetDirectoryName(invoice.FullFileName),
                            Path.GetFileNameWithoutExtension(invoice.FullFileName) +
                                invoice.InvoiceDocumentExtension);
                        var dstfnm2 = Path.Combine(dest_foldername_full,
                            Path.GetFileNameWithoutExtension(invoice.FullFileName) +
                                invoice.InvoiceDocumentExtension);
                        try
                        {
                            File.Move(srcfnm2, dstfnm2);
                            moved.Add(invoice);
                        }
                        catch
                        {
                            File.Move(dstfnm, invoice.FullFileName);
                        }
                    }
                }
                catch (Exception)
                { }
            }
            foreach (var invoice in moved)
            {
                InvoiceList_Filtered.Remove(invoice);
                InvoiceList_Full.Remove(invoice);
            }
            var msg = $"{moved.Count} no {invoicelist.Count} faili pārvietoti no [{src_foldername}] uz [{dest_foldername}]";
            MyMainForm.ShowInfo(msg, owner: this);
        }

        /// <summary>
        /// Asks for the target subfolder and moves the ticked files there; the folder list is refreshed before (so the
        /// choice is current) and after (for the file counts).
        /// </summary>
        void MoveSelectedInvices()
        {
            dgvInvoiceList.EndEdit();
            if (bsInvoiceList.Count == 0)
            {
                MyMainForm.ShowWarning("Rēķinu saraksts ir tukšs.");
                return;
            }
            if (SelectedSubFolder == null)
            {
                MyMainForm.ShowWarning("Nav failu mape.");
                return;
            }
            var selected_invoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            if (selected_invoices.Count == 0)
            {
                MyMainForm.ShowWarning("Neviens rēķins nav atzīmēts.");
                return;
            }
            UpdateFolderList();
            var currentfolder = SelectedSubFolder;
            if (currentfolder == null) return;
            var folders = EInvoiceFolderList.GetItems(cbInvoiceFolder);
            var dest_foldername = Form_SelectFolder.SelectFolder(currentfolder, folders, selected_invoices.Count);
            if (dest_foldername == null) return;
            var src_foldername = currentfolder;
            var base_foldername = MyData.Params.EInvoiceFolder;
            MoveSelectedToFolder(base_foldername, src_foldername, dest_foldername, selected_invoices);
            UpdateFolderList();  // the file counts have changed
        }

        /// <summary>
        /// Opens the current subfolder in Explorer.
        /// </summary>
        void OpenInExplorerSelectedFolder()
        {
            var subfolder = SelectedSubFolder;
            if (subfolder == null) return;
            var ret = CheckFileFolder();
            if (ret != "Ok")
                return;
            var folder = MyData.Params.EInvoiceFolder;
            folder = Path.Combine(folder, subfolder);
            OpenFolderInExplorer(folder);
        }

        /// <summary>
        /// Validates the ticked files.
        /// </summary>
        bool ValidateSelected()
        {
            dgvInvoiceList.EndEdit();
            tbErrors.Clear();
            if (bsInvoiceList.Count == 0)
            {
                MyMainForm.ShowWarning("Rēķinu saraksts ir tukšs.");
                return false;
            }
            var selected_invoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            if (selected_invoices.Count == 0)
            {
                MyMainForm.ShowWarning("Neviens rēķins nav atzīmēts.");
                return false;
            }
            bool haserrors = ValidateInvices(selected_invoices);
            return haserrors;
        }

        /// <summary>
        /// Validates all listed files.
        /// </summary>
        bool ValidateAll()
        {
            tbErrors.Clear();
            if (bsInvoiceList.Count == 0)
            {
                MyMainForm.ShowWarning("Rēķinu saraksts ir tukšs.");
                return false;
            }
            var all_invoices = InvoiceList_Filtered.ToList();
            bool haserrors = ValidateInvices(all_invoices);
            return haserrors;
        }

        /// <summary>
        /// Validates the current file.
        /// </summary>
        bool ValidateCurrent()
        {
            dgvInvoiceList.EndEdit();
            tbErrors.Clear();
            var invoice = bsInvoiceList.Current as InvoiceView;
            if (invoice == null)
            {
                MyMainForm.ShowWarning("Sarakstā nav rēķinu.");
                return false;
            }
            bool haserrors = ValidateInvices([invoice]);
            return haserrors;
        }

        /// <summary>
        /// Opens the current file's full invoice (the same-named non-XML file) with its default program.
        /// </summary>
        void ShowRealInvoice()
        {
            dgvInvoiceList.EndEdit();
            tbErrors.Clear();
            var invoice = bsInvoiceList.Current as InvoiceView;
            if (invoice == null)
            {
                MyMainForm.ShowWarning("Sarakstā nav rēķinu.");
                return;
            }
            if (invoice.InvoiceDocumentExtension.IsNOE())
            {
                MyMainForm.ShowWarning("e-Rēķinam nav pievienots pilnais rēķins, vai tas nav atrasts.");
                return;
            }

            var fnm = Path.GetFileNameWithoutExtension(invoice.FullFileName) + invoice.InvoiceDocumentExtension;
            var fnm2 = Path.Combine(Path.GetDirectoryName(invoice.FullFileName), fnm);
            if (!File.Exists(fnm2))
            {
                MyMainForm.ShowWarning($"e-Rēķina pilnā rēķina fails [{fnm}] netika atrasts.");
                return;
            }
            try
            {
                Process.Start(new ProcessStartInfo(fnm2) { UseShellExecute = true });
            }
            catch { }
        }

        /// <summary>
        /// Filters the list by text in the date, names, IDs or number; empty text shows all.
        /// </summary>
        public void FilterInvoiceList(string filter)
        {
            if (filter.IsNOE())
            {
                InvoiceList_Filtered = new(InvoiceList_Full);
                bsInvoiceList.DataSource = InvoiceList_Filtered;
                return;
            }
            BindingList<InvoiceView> new_list = new();
            foreach (var invoice in InvoiceList_Full)
            {
                if (invoice.IssueDate != null && invoice.IssueDate.Value.ToString("dd.MM.yyyy").Contains(filter))
                {
                    new_list.Add(invoice);
                }
                else if (invoice.SupplierName.Nz().Contains(filter))
                {
                    new_list.Add(invoice);
                }
                else if (invoice.CustomerName.Nz().Contains(filter))
                {
                    new_list.Add(invoice);
                }
                else if (invoice.SupplierID.Nz().Contains(filter))
                {
                    new_list.Add(invoice);
                }
                else if (invoice.CustomerID.Nz().Contains(filter))
                {
                    new_list.Add(invoice);
                }
                else if (invoice.ID.Nz().Contains(filter))
                {
                    new_list.Add(invoice);
                }
            }
            InvoiceList_Filtered = new_list;
            bsInvoiceList.DataSource = new_list;
        }

        /// <summary>
        /// Stores a new SMTP password, encrypted with a short password the user types when sending.
        /// </summary>
        void ChangeEmailPassword()
        {
            var frm = new Form_SetEmailPassword();
            var rt = frm.ShowDialog(this);
            if (rt != DialogResult.OK) return;
            var psw_real = frm.RealPassword;
            var psw_weak = frm.WeakPassword;
            EncryptedEmailPassword = PasswordCrypt.EncryptStrongPassword(psw_weak, psw_real);
            UpdateSenderEmailPasswordStatus();
        }

        /// <summary>
        /// Decrypts the stored SMTP password with the short password typed on the send tab; null with a warning on failure.
        /// </summary>
        string GetSenderEmailPassword()
        {
            var weak_psw = tbSenderEmailPassword.Text;
            var encrypted_psw = MyData.Params.EInvoiceSenderEmailPassword;
            if (weak_psw.IsNOE())
            {
                MyMainForm.ShowWarning("Jānorāda e-pasta parole.");
                return null;
            }
            if (encrypted_psw.IsNOE())
            {
                MyMainForm.ShowWarning("Iestatijumos nav norādīta faktiskā e-pasta parole.");
                return null;
            }
            try
            {
                var real_psw = PasswordCrypt.DecryptStrongPassword(weak_psw, encrypted_psw);
                return real_psw;
            }
            catch (Exception)
            {
                MyMainForm.ShowWarning("Paroles dešifrēšana neizdevās, iespējams nav norādīta pareiza parole.");
                return null;
            }
        }

        /// <summary>
        /// Sends the ticked files by e-mail (Form_SendingEmails) with the chosen template, after checking the sender
        /// settings, the password, that all are valid, have a recipient e-mail and a full-invoice file.
        /// </summary>
        void SendEmails()
        {
            dgvInvoiceList.EndEdit();
            var selected_invoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            if (selected_invoices.Count == 0)
            {
                MyMainForm.ShowWarning("Neviens rēķins nav atzīmēts.");
                return;
            }
            var email = MyData.Params.EInvoiceSenderEmail;
            var emaiserver = MyData.Params.EInvoiceSenderEmailServer;
            var emaiserverport = MyData.Params.EInvoiceSenderEmailServerPort;
            if (email.IsNOE())
            {
                MyMainForm.ShowWarning("Nav norādīts e-pasts.");
                return;
            }
            var real_psw = GetSenderEmailPassword();
            if (real_psw == null) return;
            if (emaiserver.IsNOE() || emaiserverport == 0)
            {
                MyMainForm.ShowWarning("Nav norādīti e-pasta servera dati.");
                return;
            }
            if (bsSenderEmailTemplates.Count == 0 || bsSenderEmailTemplates.Current == null)
            {
                MyMainForm.ShowWarning("Nav norādīta e-pasta sagatave.");
                return;
            }
            var template = bsSenderEmailTemplates.Current as EInvoiceManagerConfig_EMailTemplate;
            var ct_notvalid = selected_invoices.Where(x => x.ValidationMessage != "Ok").Count();
            if (ct_notvalid > 0)
            {
                MyMainForm.ShowWarning($"{ct_notvalid} rēķinos ir atrastas ķļūdas.");
                return;
            }
            var ct_noemail = selected_invoices.Where(x => x.Email.IsNOE()).Count();
            if (ct_noemail > 0)
            {
                MyMainForm.ShowWarning($"{ct_noemail} rēķiniem nav norādīta saņēmēja e-pasta adrese.");
                return;
            }
            var ct_norealinvoice = selected_invoices.Where(x => x.InvoiceDocumentExtension.IsNOE()).Count();
            if (ct_norealinvoice > 0)
            {
                MyMainForm.ShowWarning($"{ct_norealinvoice} rēķiniem nav pievienots pilnais rēķins.");
                return;
            }
            Form_SendingEmails.SendEmails(selected_invoices, email, real_psw,
                emaiserver, emaiserverport, template, out var sentemails);
        }

        /// <summary>
        /// Shows the current file's lines.
        /// </summary>
        private void bsInvoiceList_CurrentChanged(object sender, EventArgs e)
        {
            var invoice = bsInvoiceList.Current as InvoiceView;
            if (invoice == null)
            {
                bsInvoiceLines.DataSource = new BindingList<InvoiceLine>();
                return;
            }
            bsInvoiceLines.DataSource = invoice.InvoiceLines;
        }

        /// <summary>
        /// Switches to the invoice detail tab.
        /// </summary>
        private void tsbShowInvoice_Click(object sender, EventArgs e)
        {
            var invoice = bsInvoiceList.Current as InvoiceView;
            if (invoice == null)
            {
                return;
            }
            tcTabs.SelectedTab = tpInvoice;
        }

        /// <summary>
        /// Toolbar: untick all.
        /// </summary>
        private void tsbSelectNoneInvoice_Click(object sender, EventArgs e)
        {
            SelectInvoicesNone();
        }

        /// <summary>
        /// Toolbar: tick all.
        /// </summary>
        private void tsbSelectAllInvoices_Click(object sender, EventArgs e)
        {
            SelectInvoicesAll();
        }

        /// <summary>
        /// Toolbar: validate ticked.
        /// </summary>
        private void tsbValidateSelected_Click(object sender, EventArgs e)
        {
            ValidateSelected();
        }

        /// <summary>
        /// Toolbar: validate all.
        /// </summary>
        private void tsbValidateAll_Click(object sender, EventArgs e)
        {
            ValidateAll();
        }

        /// <summary>
        /// Toolbar: validate current.
        /// </summary>
        private void tsbValidateCurrent_Click(object sender, EventArgs e)
        {
            ValidateCurrent();
        }

        /// <summary>
        /// Toolbar: move ticked.
        /// </summary>
        private void tsbMoveSelectedInvices_Click(object sender, EventArgs e)
        {
            MoveSelectedInvices();
        }

        /// <summary>
        /// Button: open the folder in Explorer.
        /// </summary>
        private void btShowFolder_Click(object sender, EventArgs e)
        {
            OpenInExplorerSelectedFolder();
        }

        /// <summary>
        /// Enter filters, Esc clears the filter.
        /// </summary>
        private void tbFilterInvoices_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Return)
            {
                FilterInvoiceList(tbFilterInvoices.Text);
            }
            if (e.KeyCode == Keys.Escape)
            {
                tbFilterInvoices.Text = null;
                FilterInvoiceList(null);
            }
        }

        /// <summary>
        /// Toolbar: open the full invoice.
        /// </summary>
        private void tsbShowRealInvoice_Click(object sender, EventArgs e)
        {
            ShowRealInvoice();
        }

        /// <summary>
        /// Menu: set the SMTP password.
        /// </summary>
        private void cmSetEmailPassword_Click(object sender, EventArgs e)
        {
            ChangeEmailPassword();
        }

        /// <summary>
        /// Send tab shown: count of ticked files, sender, templates.
        /// </summary>
        private void tpSendPerEmail_Enter(object sender, EventArgs e)
        {
            var selected_nvoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            lbSendEmailInfo.Text = $"Sūtīšanai tiek sagatavoti {selected_nvoices.Count} e-rēķini.";
            tbSenderEmail.Text = MyData.Params.EInvoiceSenderEmail;
            if (LoadedEInvoiceManagerConfig == null)
                LoadSenderTab();
        }

        /// <summary>
        /// Send tab left: saves the templates (see IsSenderChanged).
        /// </summary>
        private void tpSendPerEmail_Leave(object sender, EventArgs e)
        {
            if (!IsSenderChanged()) return;
            SaveSenderTab();
        }

        /// <summary>
        /// Adds a named e-mail template.
        /// </summary>
        private void tsbNewEmailTemplate_Click(object sender, EventArgs e)
        {
            cbSenderEmailTemplates.Focus();
            var frm = new Form_InputBox("", "Jaunās e-pasta sagataves nosaukumu.", "?");
            var rt = frm.ShowDialog(this);
            if (rt != DialogResult.OK) return;
            var name = frm.SelectedValue;
            if (name.IsNOE()) return;
            var new_template = new EInvoiceManagerConfig_EMailTemplate()
            {
                Name = name,
                Subject = "?",
                Body = "?",
            };
            EMailTemplates.Add(new_template);
            bsSenderEmailTemplates.Position = EMailTemplates.Count - 1;
        }

        /// <summary>
        /// Deletes the current template (the last one is kept).
        /// </summary>
        private void tsbDeleteEmailTemplate_Click(object sender, EventArgs e)
        {
            if (EMailTemplates.Count < 2) return;
            if (bsSenderEmailTemplates.Current == null) return;
            EMailTemplates.RemoveAt(bsSenderEmailTemplates.Position);
        }

        /// <summary>
        /// Renames the current template.
        /// </summary>
        private void tsbSenderEditTemplateName_Click(object sender, EventArgs e)
        {
            cbSenderEmailTemplates.Focus();
            if (EMailTemplates.Count == 0) return;
            if (bsSenderEmailTemplates.Current == null) return;
            var current = bsSenderEmailTemplates.Current as EInvoiceManagerConfig_EMailTemplate;
            var frm = new Form_InputBox("", "Jauns e-pasta sagataves nosaukums.", current.Name);
            var rt = frm.ShowDialog(this);
            if (rt != DialogResult.OK) return;
            var name = frm.SelectedValue;
            if (name.IsNOE()) return;
            current.Name = name;
            var pos = bsSenderEmailTemplates.Position;
            cbSenderEmailTemplates.DataSource = null;
            cbSenderEmailTemplates.DataSource = bsSenderEmailTemplates;
            cbSenderEmailTemplates.DisplayMember = "Name";
        }

        /// <summary>
        /// Menu: send.
        /// </summary>
        private void cmSendEmail_Click(object sender, EventArgs e)
        {
            SendEmails();
        }

        /// <summary>
        /// Suggests the SMTP server and port for gmail.com and inbox.lv addresses.
        /// </summary>
        private void tbSettingsEmail_Leave(object sender, EventArgs e)
        {
            var email = tbSettingsEmail.Text;
            if (email.IsNOE()) return;
            if (email == MyData.Params.EInvoiceSenderEmail) return;
            if (email.ToLower().EndsWith("gmail.com"))
            {
                tbSettingsEmailServer.Text = "smtp.gmail.com";
                tbSettingsEmailServerPort.Text = "587";
            }
            else
                if (email.ToLower().EndsWith("inbox.lv"))
                {
                    tbSettingsEmailServer.Text = "mail.inbox.lv";
                    tbSettingsEmailServerPort.Text = "465";
                }
        }


        /// <summary>
        /// Inserts text at the cursor in the body.
        /// </summary>
        void EmailBodyInsertText(string text)
        {
            var pos = tbSenderEmailBody.SelectionStart;
            var txt = tbSenderEmailBody.Text.Insert(pos, text);
            tbSenderEmailBody.Text = txt;
            tbSenderEmailBody.SelectionStart = pos + text.Length;
        }
        /// <summary>
        /// Inserts text at the cursor in the subject.
        /// </summary>
        void EmailSubjectInsertText(string text)
        {
            var pos = tbSenderEmailSubject.SelectionStart;
            var txt = tbSenderEmailSubject.Text.Insert(pos, text);
            tbSenderEmailSubject.Text = txt;
            tbSenderEmailSubject.SelectionStart = pos + text.Length;
        }
        /// <summary>
        /// Inserts a placeholder in the subject or the body, wherever the cursor is.
        /// </summary>
        void EmailTemplateInsertText(string text)
        {
            if (ActiveControl == tbSenderEmailSubject)
                EmailSubjectInsertText(text);
            else
                EmailBodyInsertText(text);
        }

        public static string TagSenderName = "{SūtītājaNosaukums}";  // placeholders replaced per invoice when sending (Form_SendingEmails)
        public static string TagReceiverName = "{SaņēmējaNosaukums}";
        public static string TagInvoiceID = "{RēķinaNumurs}";

        /// <summary>
        /// Inserts the sender-name placeholder.
        /// </summary>
        private void tsbTemplateCodeSenderName_Click(object sender, EventArgs e)
        {
            EmailTemplateInsertText(TagSenderName);
        }

        /// <summary>
        /// Inserts the receiver-name placeholder.
        /// </summary>
        private void tsbTemplateCodeReceiverName_Click(object sender, EventArgs e)
        {
            EmailTemplateInsertText(TagReceiverName);
        }

        /// <summary>
        /// Inserts the invoice-number placeholder.
        /// </summary>
        private void tsbTemplateCodeInvoiceId_Click(object sender, EventArgs e)
        {
            EmailTemplateInsertText(TagInvoiceID);
        }

        EdsApiClient EdsClient = new();  // keeps the EDS key password while the form is open

        /// <summary>
        /// Uploads the ticked (and valid) XML files to EDS for the current company in Form_SendingToEds (progress, status
        /// of each, errors). Then offers to open the EDS document list for the issue dates of the uploaded invoices up to
        /// today, positioned on the first uploaded document.
        /// </summary>
        async Task SendToEds()
        {
            dgvInvoiceList.EndEdit();
            var selected_invoices = InvoiceList_Filtered.Where(x => x.Checked).ToList();
            if (selected_invoices.Count == 0)
            {
                MyMainForm.ShowWarning("Neviens rēķins nav atzīmēts.");
                return;
            }
            var ct_notvalid = selected_invoices.Where(x => x.ValidationMessage != "Ok").Count();
            if (ct_notvalid > 0)
            {
                MyMainForm.ShowWarning($"{ct_notvalid} rēķinos ir atrastas ķļūdas.");
                return;
            }
            if (!MyMainForm.AskSomething($"Nosūtīt {selected_invoices.Count} e-rēķinus uz EDS " +
                $"({MyData.Params.CompName} {MyData.Params.CompRegNr})?", this)) return;
            if (!EdsClient.Init(this)) return;

            var dt1 = DateTime.Today;  // the day the upload started
            var uploaded = Form_SendingToEds.Upload(selected_invoices, EdsClient, this);
            if (uploaded.Count == 0) return;
            if (!MyMainForm.AskSomething("Atvērt EDS dokumentu sarakstu?", this)) return;

            // the list is loaded by the date of submission to EDS: today (from dt1, should the upload have passed midnight)
            var dt2 = DateTime.Today;
            var frm = MyMainForm.ShowForm(typeof(Form_EdsEinvoiceList)) as Form_EdsEinvoiceList;
            if (frm == null) return;
            await frm.ShowUploaded(EdsClient, dt1, dt2, uploaded.Select(x => x.Id));
        }

        private async void tsbSendToEDS_Click(object sender, EventArgs e)
        {
            await SendToEds();
        }

        /// <summary>
        /// Toolbar: import the current e-invoice as a warehouse document.
        /// </summary>
        private void tsbImportDoc_Click(object sender, EventArgs e)
        {
            ImportCurrentInvoice();
        }

        /// <summary>Registration or VAT number as compared: letters and digits only, upper case, without a leading "LV".</summary>
        static string NormRegNr(string regnr)
        {
            if (regnr.IsNOE()) return "";
            var s = new string(regnr.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
            return s.StartsWith("LV") ? s.Substring(2) : s;
        }

        /// <summary>True when the party's registration number or VAT number is our company's (Params).</summary>
        bool IsOurCompany(string regnr, string vatnr)
        {
            var myregnr = NormRegNr(MyData.Params.CompRegNr);
            var myvatnr = NormRegNr(MyData.Params.CompRegNrPVN);
            regnr = NormRegNr(regnr);
            vatnr = NormRegNr(vatnr);
            if (myregnr != "" && (regnr == myregnr || vatnr == myregnr)) return true;
            if (myvatnr != "" && (regnr == myvatnr || vatnr == myvatnr)) return true;
            return false;
        }

        /// <summary>
        /// Opens the import form (Form_EInvoiceImport) for the current e-invoice, after the checks: the file must be
        /// valid, of a kind that can be imported, and a received invoice (our own sales invoices are refused; when
        /// the customer in the file is not our company the user is asked). When a partner card of the supplier
        /// already has a warehouse document with the invoice's number and date, the invoice may have been imported
        /// already: the user is asked whether to go on.
        /// </summary>
        void ImportCurrentInvoice()
        {
            var invoice = bsInvoiceList.Current as InvoiceView;
            if (invoice == null)
            {
                MyMainForm.ShowWarning("Nav izvēlēts rēķins.", owner: this);
                return;
            }
            if (invoice.ValidationMessage != "Ok")
            {
                MyMainForm.ShowWarning("Rēķina fails nav derīgs (skatīt kļūdu sarakstu).\nImportēt var tikai derīgu e-rēķinu.", owner: this);
                return;
            }
            var kindmsg = Form_EInvoiceImport.CheckInvoiceKind(invoice);
            if (kindmsg != "Ok")
            {
                MyMainForm.ShowWarning(kindmsg, owner: this);
                return;
            }
            if (MyData.Params.CompRegNr.IsNOE() && MyData.Params.CompRegNrPVN.IsNOE())
            {
                MyMainForm.ShowWarning("Parametros nav norādīts uzņēmuma reģistrācijas numurs, " +
                    "tāpēc nevar noteikt, vai rēķins ir saņemts vai izrakstīts.", owner: this);
                return;
            }
            if (IsOurCompany(invoice.SupplierID, invoice.SupplierVatID))
            {
                MyMainForm.ShowWarning("Šis ir mūsu uzņēmuma izrakstīts (pārdošanas) rēķins.\n" +
                    "Importēt var tikai saņemtos rēķinus.", owner: this);
                return;
            }
            if (!IsOurCompany(invoice.CustomerID, invoice.CustomerVatID))
            {
                if (!MyMainForm.AskSomething(
                    $"Rēķina saņēmējs ({invoice.CustomerName}, reģ.nr. {invoice.CustomerID}) nav mūsu uzņēmums.\n\nVai turpināt?",
                    this)) return;
            }

            try
            {
                KlonsM.Classes.DataMLoader.CheckLoad();  // the partner list is needed for the check below
                var partners = EInvoiceItemMapper.FindPartners(invoice.SupplierID, invoice.SupplierVatID);
                EInvoiceItemMapper.SplitDocNumber(invoice.ID, out string sr, out string nr);
                if (sr != null && sr.Length > 10) sr = sr.Substring(0, 10);  // as the import cuts them
                if (nr != null && nr.Length > 20) nr = nr.Substring(0, 20);
                if (invoice.IssueDate != null && !nr.IsNOE())
                {
                    var dt = invoice.IssueDate.Value.Date;
                    var dr_partner = partners.FirstOrDefault(x => Form_EInvoiceImport.DocExists(x.ID, dt, sr, nr));
                    if (dr_partner != null)
                    {
                        if (!MyMainForm.AskSomething(
                            $"Partnerim {dr_partner.CODE} jau ir noliktavas dokuments {sr} {nr} ar datumu {dt:dd.MM.yyyy}.\n" +
                            "Iespējams, šis rēķins jau ir importēts.\n\nVai turpināt?", this)) return;
                    }
                }
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex, "Neizdevās pārbaudīt, vai rēķins jau ir importēts.");
                return;
            }

            var fm = MyMainForm.ShowFormM<Form_EInvoiceImport>();
            if (fm == null) return;
            fm.SetInvoice(invoice);
        }

        /// <summary>
        /// Called by the import form after it has moved an e-invoice file to another folder itself: if the file is
        /// in the list shown, its row is taken out, and the folder list (file counts) is refreshed. The import form
        /// does not depend on this form: it only tells the manager forms that happen to be open.
        /// </summary>
        public void FileMovedElsewhere(string oldfullfilename)
        {
            if (IsDisposed || oldfullfilename.IsNOE()) return;
            var invoice = InvoiceList_Full.FirstOrDefault(x =>
                string.Equals(x.FullFileName, oldfullfilename, StringComparison.OrdinalIgnoreCase));
            if (invoice != null)
            {
                InvoiceList_Filtered.Remove(invoice);
                InvoiceList_Full.Remove(invoice);
            }
            UpdateFolderList(silent: true);
        }
    }
}
