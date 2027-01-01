using DataObjectsEI;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsLIB;
using KlonsLIB.Components;
using KlonsLIB.Components.RtfTables;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;
using KlonsM.FormsM;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;

namespace KlonsM.FormsEI
{
    public partial class Form_EInvoiceImport : MyFormBaseF, IMyDgvTextboxEditingControlEvents2
    {
        public Form_EInvoiceImport()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            ImportStoreRowList = new BindingList<ImportStoreRow>();
            ImportStoreRow = new ImportStoreRow();
            ImportStoreRowList.Add(ImportStoreRow);
            bsImportStores.DataSource = ImportStoreRowList;
            ImportStoreRow.PropertyChanged += ImportStoreRow_PropertyChanged;
            DecimalsInPrices = MyData.Params.DECIMALSINPRICES;
            dgvLines.CellBeginEdit += dgvLines_CellBeginEdit;
            dgvLines.CellPainting += dgvLines_CellPainting;
            InvoiceRowForeColor = ColorThemeHelper.ColorBetween(
                MyColorTheme.ControlColor, MyColorTheme.ControlTextColor, InvoiceRowForeColorFactor);
            //DarkerBackColor = ColorThemeHelper.ColorBetween(MyColorTheme.WindowColor, MyColorTheme.WindowTextColor, 0.1f);
            DarkerBackColor = MyColorTheme.ControlColor;
            var windowcolor = MyColorTheme.WindowColor;
            StateColorNoItem = ColorThemeHelper.ColorBetween(windowcolor, Color.Orange, StateColorFactor);
            StateColorNotSaved = ColorThemeHelper.ColorBetween(windowcolor, Color.DodgerBlue, StateColorFactor);
            StateColorSaved = ColorThemeHelper.ColorBetween(windowcolor, Color.LimeGreen, StateColorFactor);
        }

        // back colors of the first cell of an import row, by the line's matching state (ImportLineView.State). Each is
        // blended with the window color of the color theme: window color + factor x (color - window color), so on a
        // dark window they are dark and on a light one pale
        const float StateColorFactor = 0.5f;  // 0 = the window color, 1 = the full color
        Color StateColorNoItem;  // orange: our item is not chosen
        Color StateColorNotSaved;  // blue: chosen, but not saved in the partner's item mapping
        Color StateColorSaved;  // green: chosen and saved (or found by our own code)

        const float InvoiceRowForeColorFactor = 0.8f;  // 0 = the back color (invisible), 1 = the full text color
        // text color of the invoice rows of the line grid, dimmed: back color + factor x (text color - back color),
        // from the control colors of the form's color theme
        Color InvoiceRowForeColor;
        Color DarkerBackColor;

        Invoice Invoice;
        ImportStoreRow ImportStoreRow;
        BindingList<ImportStoreRow> ImportStoreRowList;
        BindingList<ImportLineRow> ImportLineRowList;  // the e-invoice lines: the data all the import logic works on
        BindingList<ImportLineView> ImportLineViewList;  // what the line grid shows: two views of each line (invoice row, import row)
        Font Defaultfont;
        Font Boldfont;
        EInvoiceItemMapper Mapper;  // the item mapping of the chosen partner
        List<ImportLineRow> DocAllowanceLines = new();  // the extra lines (one per VAT rate) holding the document-level allowances / charges, when they are not split
        int DecimalsInPrices = 2;
        bool settingUp = false;  // the form itself is changing the rows: the row change handlers do nothing

        /// <summary>ID of the warehouse document made by "Importēt"; null while nothing has been imported.</summary>
        public int? ImportedDocId { get; private set; }

        // the e-invoice file, copied from the InvoiceView in SetInvoice: "import and move" moves it without the
        // e-invoice manager, which may be closed or showing other files by then
        string SourceFileName;  // full name of the XML file; null when the invoice did not come from a file
        string SourceDocumentExtension;  // extension of the same-named "full invoice" file (e.g. ".pdf"); null when there is none

        private void Form_EInvoiceImport_Load(object sender, EventArgs e)
        {

        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            EnsureFonts();
            dgvStores.Height = dgvStores.ColumnHeadersHeight + dgvStores.RowTemplate.Height + SystemInformation.HorizontalScrollBarHeight + 4;
        }


        /// <summary>The fonts of the description text; SetInvoice can be called before the form is shown.</summary>
        void EnsureFonts()
        {
            if (Defaultfont != null) return;
            Defaultfont = tbDocData.Font;
            Boldfont = new Font(Defaultfont, FontStyle.Bold);
        }

        /// <summary>
        /// Shows an e-invoice for import: the description, the partner found by registration or VAT number, our main
        /// warehouse, and the lines matched to our items through the partner's item mapping. Document-level
        /// allowances and charges are split between the lines (the toolbar can put them in a line of their own).
        /// </summary>
        public void SetInvoice(Invoice invoice)
        {
            Invoice = invoice;
            var invoiceview = invoice as InvoiceView;
            SourceFileName = invoiceview?.FullFileName;
            SourceDocumentExtension = invoiceview?.InvoiceDocumentExtension;
            ImportedDocId = null;
            tsbImportDrop.Enabled = true;
            DocAllowanceLines.Clear();
            tbDocData.Clear();

            var importlines = invoice.InvoiceLines.Select(x => new ImportLineRow(x)).ToList();
            foreach (var row in importlines)
            {
                row.Unit = FindOurUnitCode(row.UnitCode);
                row.PropertyChanged += ImportLineRow_PropertyChanged;
            }
            ImportLineRowList = new BindingList<ImportLineRow>(importlines);
            RebuildLineViews();

            settingUp = true;
            try
            {
                var partners = EInvoiceItemMapper.FindPartners(invoice.SupplierID, invoice.SupplierVatID);
                ImportStoreRow.IdStore = partners.Count > 0 ? partners[0].ID : null;
                ImportStoreRow.IdStoreOur = FindOurDefaultStore();
                if (partners.Count == 0)
                    WriteOutBoldColoredText("Piegādātājs nav atrasts partneru sarakstā pēc reģ.nr. / PVN reģ.nr.\r\n", Color.Red);
                else if (partners.Count > 1)
                    WriteOutBoldColoredText($"Ar šo reģ.nr. ir {partners.Count} partneru kartītes: " +
                        string.Join(", ", partners.Select(x => x.CODE)) + "\r\n", Color.Red);
            }
            finally
            {
                settingUp = false;
            }
            dgvStores.Refresh();
            SetInvoiceDescription(invoice);  // after the warnings above, which stay at the top

            LoadMapper();
            MatchAllLines(false);
            if (DocAllowanceAmount != 0M) SplitDocAllowance(false);

            // show the beginning of the description, not its end
            tbDocData.Select(0, 0);
            tbDocData.ScrollToCaret();
        }

        /// <summary>
        /// Makes the grid's list anew from the lines: for each line its invoice row and, under it, its import row.
        /// Called when the set of lines changes (a new invoice, the extra allowance lines added or removed).
        /// </summary>
        void RebuildLineViews()
        {
            if (ImportLineViewList != null)
                foreach (var view in ImportLineViewList) view.Detach();
            var views = new List<ImportLineView>();
            foreach (var row in ImportLineRowList)
            {
                views.Add(new ImportLineView(row, false));
                views.Add(new ImportLineView(row, true));
            }
            ImportLineViewList = new BindingList<ImportLineView>(views);
            bsLines.DataSource = ImportLineViewList;
        }

        /// <summary>
        /// Our unit code (M_UNITS.CODE) for a unit code of the file (UN/ECE, M_UNITS.CODE2); null when we have no unit
        /// with that code.
        /// </summary>
        string FindOurUnitCode(string unitcode)
        {
            var idunits = EInvoiceItemMapper.FindUnitsId(unitcode);
            if (idunits == null) return null;
            return MyData.DataSetKlonsM.M_UNITS.FindByID(idunits.Value)?.CODE;
        }

        /// <summary>The e-invoice line of the grid's current row (either of its two rows); null when there is none.</summary>
        ImportLineRow CurrentLine => (bsLines.Current as ImportLineView)?.Row;

        /// <summary>Our warehouse proposed as the receiver: the main store (Params.MAINSTORE), else the only warehouse.</summary>
        int? FindOurDefaultStore()
        {
            var stores = MyData.DataSetKlonsM.M_STORES
                .Where(x => x.RowState != DataRowState.Deleted && x.XStoreType == EStoreType.Noliktava)
                .ToList();
            var maincode = MyData.Params.MAINSTORE;
            if (!maincode.IsNOE())
            {
                var dr = stores.FirstOrDefault(x => x.CODE == maincode);
                if (dr != null) return dr.ID;
            }
            return stores.Count == 1 ? stores[0].ID : null;
        }

        /// <summary>
        /// Writes the e-invoice into the text box as formatted text with tables (RtfTable): the title, a table of
        /// the header fields, the two parties side by side, the lines, the document-level allowances and charges, and
        /// the VAT breakdown with the totals. The user can select and copy any part of it, e.g. the supplier's data for
        /// a new partner card.
        /// </summary>
        public void SetInvoiceDescription(Invoice invoice)
        {
            string Dt(DateTime? dt) => dt == null ? "" : dt.Value.ToString("dd.MM.yyyy");
            string Amount(decimal d) => d.ToString("N2");
            string Number(decimal d) => d.ToString("0.######");
            string Vat(string category, decimal rate) =>
                category.IsNOE() || category == "S" ? $"{rate:0.##}%" : $"{category} {rate:0.##}%";

            // the colors of the form's color theme: cells as the text box (window colors), header rows as controls
            var theme = MyColorTheme;
            var bordercolor = theme.BorderColor;
            var headercolor = DarkerBackColor;
            var headertextcolor = theme.ControlTextColor;
            var textcolor = theme.WindowTextColor;

            RtfTable NewTable(bool borders = true)
            {
                var table = new RtfTable() { BorderColor = bordercolor, Indent = 60 };
                table.Format.ForeColor = textcolor;
                // a table without border definitions is still shown with grid lines by the RichTextBox, so a table
                // "without borders" gets borders in the text box's background color
                if (!borders) table.BorderColor = tbDocData.BackColor;
                return table;
            }

            void AddColumn(RtfTable table, double? widthcm, RtfAlignment alignment = RtfAlignment.Left)
            {
                var column = new RtfTableColumn();
                if (widthcm != null) column.Width = RtfUnits.FromCm(widthcm.Value);
                column.Format.Alignment = alignment;
                table.Columns.Add(column);
            }

            void MakeHeaderRow(RtfTableRow row)
            {
                row.Format.Bold = true;
                row.Format.BackColor = headercolor;
                row.Format.ForeColor = headertextcolor;
                row.Format.Alignment = RtfAlignment.Center;
            }

            // a heading always follows a table, and a table ends with an empty line of its own: no line is added before
            void Heading(string text) => WriteOutBoldText(text + "\r\n");

            WriteOutBoldText($"{invoice.DocType}  Nr. {invoice.ID}\r\n\r\n");

            // ---- header fields: label and value, without borders; empty values are left out
            var table_header = NewTable(false);
            AddColumn(table_header, 4.5);
            AddColumn(table_header, null);
            table_header.Columns[0].Format.Bold = true;
            void HeaderRow(string label, string value)
            {
                if (!value.IsNOE()) table_header.AddRow(label, value);
            }
            HeaderRow("Rēķina numurs", invoice.ID);
            HeaderRow("Izrakstīšanas datums", Dt(invoice.IssueDate));
            HeaderRow("Apmaksas termiņš", Dt(invoice.DueDate));
            HeaderRow("Valūta", invoice.CurrencyCode);
            HeaderRow("Rēķina veida kods", invoice.InvoiceTypeCode);
            HeaderRow("Iepriekšējais rēķins", $"{invoice.BillingReferenceId}  {Dt(invoice.BillingReferenceIssueDate)}".Trim());
            HeaderRow("Pasūtījums", invoice.OrderReferenceId);
            HeaderRow("Līgums", invoice.ContractDocumentReferenceId);
            HeaderRow("Piezīmes", invoice.Note);
            if (table_header.Rows.Count > 0) tbDocData.AppendTable(table_header);

            // ---- the parties side by side
            Heading("Puses");
            var table_parties = NewTable();
            AddColumn(table_parties, 3.0);
            AddColumn(table_parties, null);
            AddColumn(table_parties, null);
            table_parties.Columns[0].Format.Bold = true;
            MakeHeaderRow(table_parties.AddRow("", "Piegādātājs", "Pircējs"));
            table_parties.AddRow("Nosaukums", invoice.SupplierName, invoice.CustomerName);
            table_parties.AddRow("Reģ.nr.", invoice.SupplierID, invoice.CustomerID);
            table_parties.AddRow("PVN reģ.nr.", invoice.SupplierVatID, invoice.CustomerVatID);
            table_parties.AddRow("Adrese",
                $"{invoice.SupplierAddress}, {invoice.SupplierAddressCountry}".Trim(' ', ','),
                $"{invoice.CustomerAddress}, {invoice.CustomerAddressCountry}".Trim(' ', ','));
            table_parties.AddRow("Bankas konts", invoice.PayeeFinancialAccountID, invoice.PayerFinancialAccountID);
            tbDocData.AppendTable(table_parties);

            // ---- lines
            if (invoice.InvoiceLines.Count > 0)
            {
                Heading("Rindas");
                var table_lines = NewTable();
                AddColumn(table_lines, 1.0, RtfAlignment.Center);  // npk.
                AddColumn(table_lines, 3.0);  // kods
                AddColumn(table_lines, 3.0);  // svītrkods
                AddColumn(table_lines, null);  // nosaukums
                AddColumn(table_lines, 1.8, RtfAlignment.Right);  // daudz.
                AddColumn(table_lines, 1.3, RtfAlignment.Center);  // mērv.
                AddColumn(table_lines, 2.0, RtfAlignment.Right);  // cena
                AddColumn(table_lines, 1.8, RtfAlignment.Right);  // atlaide
                AddColumn(table_lines, 2.2, RtfAlignment.Right);  // summa
                AddColumn(table_lines, 1.6, RtfAlignment.Center);  // PVN
                MakeHeaderRow(table_lines.AddRow("npk.", "kods", "svītrkods", "nosaukums", "daudz.", "mērv.", "cena",
                    "atlaide", "summa", "PVN"));
                foreach (var line in invoice.InvoiceLines)
                {
                    var row = table_lines.AddRow(
                        line.ID,
                        line.PartnerItemCode,
                        line.ItemBarCode,
                        line.ItemName,
                        Number(line.Quantity),
                        line.Unit,
                        Number(line.UnitPrice),
                        line.AllowanceCharge == 0M ? "" : Amount(line.AllowanceCharge),
                        Amount(line.TotalAmountBeforeTax),
                        Vat(line.VatCategory, line.VatRate));
                    // the description, when it says more than the name, under the name in smaller italics
                    if (!line.ItemDescription.IsNOE() && line.ItemDescription != line.ItemName)
                    {
                        var run = row.Cells[3].AddRun("\n" + line.ItemDescription);
                        run.Format.Italic = true;
                    }
                }
                var row_total = table_lines.AddRow("", "", "", "Kopā rindas", "", "", "", "",
                    Amount(invoice.TotalAmountLines), "");
                row_total.Format.Bold = true;
                tbDocData.AppendTable(table_lines);
            }

            // ---- document-level allowances and charges
            if (invoice.DocAllowances.Count > 0)
            {
                Heading("Dokumenta atlaides un papildus izmaksas");
                var table_allowances = NewTable();
                AddColumn(table_allowances, 3.0);  // veids
                AddColumn(table_allowances, null);  // iemesls
                AddColumn(table_allowances, 1.6, RtfAlignment.Center);  // PVN
                AddColumn(table_allowances, 2.5, RtfAlignment.Right);  // summa
                MakeHeaderRow(table_allowances.AddRow("veids", "iemesls", "PVN", "summa"));
                foreach (var x in invoice.DocAllowances)
                {
                    table_allowances.AddRow(
                        x.IsCharge ? "izmaksas" : "atlaide",
                        x.Reason,
                        Vat(x.VatCategory, x.VatRate),
                        Amount(x.SignedAmount));
                }
                tbDocData.AppendTable(table_allowances);
            }
            else if (invoice.AllowanceTotalAmount != 0M || invoice.ChargeTotalAmount != 0M)
            {
                WriteOutText($"Dokumenta atlaides: {Amount(invoice.AllowanceTotalAmount)}, " +
                    $"papildus izmaksas: {Amount(invoice.ChargeTotalAmount)}\r\n");
            }

            // ---- VAT breakdown
            if (invoice.VatSubtotals.Count > 0)
            {
                Heading("PVN");
                var table_vat = NewTable();
                AddColumn(table_vat, 3.0, RtfAlignment.Center);  // likme
                AddColumn(table_vat, 3.5, RtfAlignment.Right);  // apliekamā summa
                AddColumn(table_vat, 3.0, RtfAlignment.Right);  // PVN
                MakeHeaderRow(table_vat.AddRow("likme", "apliekamā summa", "PVN"));
                foreach (var x in invoice.VatSubtotals)
                    table_vat.AddRow(Vat(x.VatCategory, x.VatRate), Amount(x.TaxableAmount), Amount(x.TaxAmount));
                tbDocData.AppendTable(table_vat);
            }

            // ---- totals
            Heading("Kopsummas");
            var table_totals = NewTable();
            AddColumn(table_totals, 6.5);
            AddColumn(table_totals, 3.0, RtfAlignment.Right);
            table_totals.AddRow("Rindu summa", Amount(invoice.TotalAmountLines));
            if (invoice.AllowanceTotalAmount != 0M)
                table_totals.AddRow("Dokumenta atlaides", Amount(-invoice.AllowanceTotalAmount));
            if (invoice.ChargeTotalAmount != 0M)
                table_totals.AddRow("Dokumenta papildus izmaksas", Amount(invoice.ChargeTotalAmount));
            table_totals.AddRow("Summa bez PVN", Amount(invoice.TotalAmountBeforeTax));
            table_totals.AddRow("PVN", Amount(invoice.TotalAmountTax));
            table_totals.AddRow("Summa ar PVN", Amount(invoice.TotalAmount)).Format.Bold = true;
            if (invoice.PrepaidAmount != 0M)
                table_totals.AddRow("Samaksāts avansā", Amount(-invoice.PrepaidAmount));
            table_totals.AddRow("Summa apmaksai", Amount(invoice.TotalAmountPayable)).Format.Bold = true;
            tbDocData.AppendTable(table_totals);
        }

        public void WriteOutText(string text)
        {
            EnsureFonts();
            tbDocData.Select(tbDocData.TextLength, 0);
            tbDocData.SelectionFont = Defaultfont;
            tbDocData.AppendText(text);
        }

        public void WriteOutBoldText(string text)
        {
            EnsureFonts();
            tbDocData.Select(tbDocData.TextLength, 0);
            tbDocData.SelectionFont = Boldfont;
            tbDocData.AppendText(text);
            tbDocData.SelectionFont = Defaultfont;
        }


        public void WriteOutBoldColoredText(string text, Color color)
        {
            EnsureFonts();
            tbDocData.Select(tbDocData.TextLength, 0);
            var c = tbDocData.SelectionColor;
            tbDocData.SelectionColor = color;
            tbDocData.SelectionFont = Boldfont;
            tbDocData.AppendText(text);
            tbDocData.SelectionColor = c;
            tbDocData.SelectionFont = Defaultfont;
        }

        /// <summary>
        /// "Ok" when this kind of e-invoice can be imported, else why not: only invoices in EUR; credit notes, advance
        /// invoices and final invoices with a prepaid amount are not imported yet. Also used by the e-invoice manager
        /// before the form is opened.
        /// </summary>
        public static string CheckInvoiceKind(Invoice invoice)
        {
            if (invoice == null) return "Nav rēķina datu.";
            if (!string.Equals(invoice.CurrencyCode, "EUR", StringComparison.OrdinalIgnoreCase))
                return $"Rēķina valūta ir {invoice.CurrencyCode}; importēt var tikai EUR rēķinus.";
            if (invoice.DocType == "Kredītrēķins" || invoice.InvoiceTypeCode == "381")
                return "Kredītrēķinu imports pagaidām nav izveidots.";
            if (invoice.InvoiceTypeCode == "386" || invoice.PrepaidAmount != 0M)
                return "Avansa un gala rēķinu imports pagaidām nav izveidots.";
            return "Ok";
        }

        /// <summary>"Ok", or what is missing for making the document.</summary>
        public string ValidateData()
        {
            if (Invoice == null || ImportLineRowList == null)
                return "Nav rēķina datu.";
            if (ImportStoreRow.IdStore is null)
                return "Nav norādīts partneris.";
            if (ImportStoreRow.IdStoreOur is null)
                return "Nav norādīta mūsu noliktava.";
            var dr_partner = MyData.DataSetKlonsM.M_STORES.FindByID(ImportStoreRow.IdStore.Value);
            var dr_our = MyData.DataSetKlonsM.M_STORES.FindByID(ImportStoreRow.IdStoreOur.Value);
            if (dr_partner == null || dr_partner.XStoreType != EStoreType.Partneris)
                return "Piegādātājam jābūt ar veidu 'partneris'.";
            if (dr_our == null ||
                (dr_our.XStoreType != EStoreType.Noliktava && dr_our.XStoreType != EStoreType.Pakalpojumi))
                return "Saņēmējam jābūt ar veidu 'noliktava' vai 'pakalpojumi'.";
            var kindmsg = CheckInvoiceKind(Invoice);
            if (kindmsg != "Ok") return kindmsg;
            var lines = ImportLineRowList.Where(x => !x.Skip).ToList();
            if (lines.Count == 0)
                return "Nav nevienas importējamas rindas.";
            foreach (var line in lines)
            {
                if (line.IdItem is null)
                    return $"Rindai {line.LineId} nav norādīts artikuls.";
                if (line.IdPvnRate is null)
                    return $"Rindai {line.LineId} nav noteikta PVN likme.";
                if (line.Coef <= 0M)
                    return $"Rindai {line.LineId} koeficientam jābūt lielākam par 0.";
            }
            return "Ok";
        }

        #region ---- matching

        /// <summary>Makes the mapper of the chosen partner and reads the partner's mapping rows.</summary>
        void LoadMapper()
        {
            int idstore = ImportStoreRow.IdStore ?? 0;  // 0: no partner, only the direct matches by our item code work
            Mapper = new EInvoiceItemMapper(idstore);
            if (idstore != 0) Mapper.Load();
        }

        static string GetMatchText(EItemMatch match) => match switch
        {
            EItemMatch.BuyersCode => "mūsu kods rēķinā",
            EItemMatch.MapCode => "pēc koda",
            EItemMatch.OurBarcode => "mūsu svītrkods",
            EItemMatch.MapName => "pēc nosaukuma",
            EItemMatch.Manual => "norādīts",
            _ => ""
        };

        /// <summary>
        /// Matches the lines to our items. With keepmanual the lines whose item the user chose are left as they are.
        /// </summary>
        void MatchAllLines(bool keepmanual)
        {
            if (ImportLineRowList == null) return;
            if (Mapper == null) LoadMapper();
            settingUp = true;
            try
            {
                foreach (var row in ImportLineRowList)
                {
                    if (DocAllowanceLines.Contains(row) && row.IdItem != null) continue;
                    if (keepmanual && row.Match == EItemMatch.Manual) continue;
                    var result = Mapper.Match(row.Line);
                    row.IdItem = result.IdItem;
                    row.Coef = result.Coef;
                    row.Match = result.Match;
                    row.MapChanged = false;
                    UpdateLineFromItem(row);
                }
            }
            finally
            {
                settingUp = false;
            }
            dgvLines.Refresh();
        }

        /// <summary>
        /// The line's item changed: the values shown from our item (code, name, unit), the VAT rate with its code, and
        /// the match text. The grid's import row shows them through the line's change notifications.
        /// </summary>
        void UpdateLineFromItem(ImportLineRow row)
        {
            var dr_item = row.IdItem == null ? null : MyData.DataSetKlonsM.M_ITEMS.FindByID(row.IdItem.Value);
            row.OurItemCode = dr_item?.BARCODE;
            row.OurItemName = dr_item?.NAME;
            row.OurUnit = dr_item?.M_UNITSRow?.CODE;
            row.IdPvnRate = FindPvnRate(row, out bool agrees);
            var dr_rate = row.IdPvnRate == null ? null : MyData.DataSetKlonsM.M_PVNRATES.FindByID(row.IdPvnRate.Value);
            row.OurPvnRate = dr_rate?.CODE;
            var text = GetMatchText(row.Match);
            if (row.IdItem != null && !agrees) text = (text + " PVN?").Trim();
            row.MatchText = text;
        }

        /// <summary>
        /// VAT rate (M_PVNRATES) of the document row. The item's own rate when it agrees with the file (reverse charge
        /// for category AE, the same percent otherwise); else the first rate that agrees; else the item's rate with
        /// agrees = false, for the user to check in the document. Null while the line has no item.
        /// </summary>
        int? FindPvnRate(ImportLineRow row, out bool agrees)
        {
            agrees = true;
            if (row.IdItem == null) return null;
            var dr_item = MyData.DataSetKlonsM.M_ITEMS.FindByID(row.IdItem.Value);
            if (dr_item == null) return null;
            bool reverse = row.VatCategory == "AE";
            decimal rate = row.VatCategory == "S" || row.VatCategory.IsNOE() ? row.VatRate : 0M;

            bool Agrees(KlonsMDataSet.M_PVNRATESRow dr) =>
                reverse ? dr.ISREVERSE == 1 : dr.ISREVERSE != 1 && dr.RATE == rate;

            var table_rates = MyData.DataSetKlonsM.M_PVNRATES;
            var dr_rate = table_rates.FindByID(dr_item.PVNRATE);
            if (dr_rate != null && Agrees(dr_rate)) return dr_rate.ID;
            var dr_rate2 = table_rates
                .Where(x => x.RowState != DataRowState.Deleted)
                .OrderBy(x => x.ID)
                .FirstOrDefault(Agrees);
            if (dr_rate2 != null) return dr_rate2.ID;
            agrees = false;
            return dr_rate?.ID;
        }

        /// <summary>
        /// The user changed a line: a new item makes the match "chosen by the user" and sets the VAT rate; a changed
        /// item or coefficient marks the line as differing from the saved mapping.
        /// </summary>
        private void ImportLineRow_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (settingUp) return;
            if (sender is not ImportLineRow row) return;
            if (e.PropertyName != nameof(ImportLineRow.IdItem) && e.PropertyName != nameof(ImportLineRow.Coef)) return;
            settingUp = true;
            try
            {
                if (e.PropertyName == nameof(ImportLineRow.IdItem))
                {
                    row.Match = row.IdItem == null ? EItemMatch.None : EItemMatch.Manual;
                    UpdateLineFromItem(row);
                }
                row.MapChanged = row.IdItem != null;
            }
            finally
            {
                settingUp = false;
            }
            dgvLines.Refresh();
        }

        /// <summary>
        /// Another partner was chosen: the item mapping is the partner's, so the lines are matched again (the items
        /// the user chose are kept).
        /// </summary>
        private void ImportStoreRow_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (settingUp) return;
            if (e.PropertyName == nameof(DataObjectsEI.ImportStoreRow.IdStore))
            {
                LoadMapper();
                MatchAllLines(true);
            }
            dgvStores.Refresh();
        }

        /// <summary>
        /// Saves the current line's item in the partner's item mapping, keyed by the partner's item code, the barcode
        /// or the item name.
        /// </summary>
        void SaveMappingOfCurrentLine(EMapKey key)
        {
            if (!dgvLines.EndEditX()) return;
            var row = CurrentLine;
            if (row == null) return;
            if (ImportStoreRow.IdStore == null)
            {
                MyMainForm.ShowWarning("Nav norādīts partneris.", owner: this);
                return;
            }
            if (row.IdItem == null)
            {
                MyMainForm.ShowWarning("Rindai nav norādīts mūsu artikuls.", owner: this);
                return;
            }
            if (Mapper == null || Mapper.IdStore != ImportStoreRow.IdStore.Value) LoadMapper();
            try
            {
                var dr_map = Mapper.SetMapping(row.Line, row.IdItem.Value, row.Coef, key);
                if (dr_map == null)
                {
                    string what = key == EMapKey.Code ? "koda" : key == EMapKey.BarCode ? "svītrkoda" : "nosaukuma";
                    MyMainForm.ShowWarning($"Rēķina rindai nav {what}.", owner: this);
                    return;
                }
                EInvoiceItemMapper.Save();
            }
            catch (Exception ex)
            {
                MyData.DataSetKlonsM.M_ITEMS_MAP.RejectChanges();
                Form_Error.ShowException(ex, "Neizdevās saglabāt artikula piesaisti.");
                return;
            }
            settingUp = true;
            try
            {
                row.MapChanged = false;
                row.Match = key == EMapKey.Name ? EItemMatch.MapName : EItemMatch.MapCode;
                UpdateLineFromItem(row);
            }
            finally
            {
                settingUp = false;
            }
            dgvLines.Refresh();
        }

        #endregion

        #region ---- document-level allowances and charges

        /// <summary>Document-level charges less allowances of the e-invoice (negative = a discount).</summary>
        decimal DocAllowanceAmount => Invoice == null ? 0M : Invoice.ChargeTotalAmount - Invoice.AllowanceTotalAmount;

        /// <summary>
        /// The document-level allowances and charges summed by VAT category and rate (charges positive, allowances
        /// negative). Each changes the taxable amount of its own rate, so it must stay with lines of that rate. When
        /// the file has only the totals, one entry without a category (it goes to all lines).
        /// </summary>
        List<(string VatCategory, decimal VatRate, decimal Amount)> GetDocAllowancesByRate()
        {
            var ret = new List<(string VatCategory, decimal VatRate, decimal Amount)>();
            if (Invoice == null) return ret;
            if (Invoice.DocAllowances.Count == 0)
            {
                if (DocAllowanceAmount != 0M) ret.Add((null, 0M, DocAllowanceAmount));
                return ret;
            }
            ret = Invoice.DocAllowances
                .GroupBy(x => (x.VatCategory, x.VatRate))
                .Select(g => (g.Key.VatCategory, g.Key.VatRate, g.Sum(x => x.SignedAmount)))
                .Where(x => x.Item3 != 0M)
                .ToList();
            return ret;
        }

        static bool SameRate(ImportLineRow row, string vatcategory, decimal vatrate) =>
            vatcategory == null || (row.VatCategory == vatcategory && row.VatRate == vatrate);

        static string RateText(string vatcategory, decimal vatrate) =>
            vatcategory == null ? "" : $"{vatcategory} {vatrate:0.##}%";

        void RemoveDocAllowanceLines()
        {
            if (DocAllowanceLines.Count == 0) return;
            foreach (var row in DocAllowanceLines)
            {
                row.PropertyChanged -= ImportLineRow_PropertyChanged;
                ImportLineRowList.Remove(row);
            }
            DocAllowanceLines.Clear();
            RebuildLineViews();
        }

        /// <summary>
        /// Splits the document-level allowances and charges between the lines. Each VAT category and rate is split
        /// separately, between the lines of the same category and rate in proportion to their amounts, so the taxable
        /// amount per rate stays as in the file; the rounding remainder goes to the largest line of the rate. An
        /// amount whose rate has no lines (or only left-out ones) is not split, and the user is told.
        /// </summary>
        void SplitDocAllowance(bool showmessages)
        {
            if (ImportLineRowList == null) return;
            RemoveDocAllowanceLines();
            foreach (var row in ImportLineRowList) row.DocAllowanceShare = 0M;
            var groups = GetDocAllowancesByRate();
            if (groups.Count == 0)
            {
                if (showmessages) MyMainForm.ShowInfo("Rēķinam nav dokumenta atlaižu / papildus izmaksu.", "", this);
                dgvLines.Refresh();
                return;
            }
            var notsplit = new List<string>();
            foreach (var g in groups)
            {
                var rows = ImportLineRowList
                    .Where(x => !x.Skip && x.LineAmount != 0M && SameRate(x, g.VatCategory, g.VatRate))
                    .ToList();
                decimal sum = rows.Sum(x => x.LineAmount);
                if (rows.Count == 0 || sum == 0M)
                {
                    notsplit.Add($"{g.Amount:N2} (PVN {RateText(g.VatCategory, g.VatRate)})");
                    continue;
                }
                decimal used = 0M;
                foreach (var row in rows)
                {
                    decimal share = Math.Round(g.Amount * row.LineAmount / sum, 2, MidpointRounding.AwayFromZero);
                    row.DocAllowanceShare += share;
                    used += share;
                }
                var row_max = rows.OrderByDescending(x => Math.Abs(x.LineAmount)).First();
                row_max.DocAllowanceShare += g.Amount - used;
            }
            dgvLines.Refresh();
            if (notsplit.Count > 0)
            {
                var msg = "Nav rindu ar atbilstošu PVN likmi, pa kurām sadalīt: " + string.Join(", ", notsplit) +
                    ".\nŠīs summas var pievienot papildus rindā.";
                if (showmessages) MyMainForm.ShowWarning(msg, owner: this);
                else WriteOutBoldColoredText(msg.Replace("\n", " ") + "\r\n", Color.Red);
            }
        }

        /// <summary>
        /// Puts the document-level allowances and charges in lines of their own (quantity 1), one per VAT category
        /// and rate, each to be given an item (usually a service). An allowance line has a negative amount.
        /// </summary>
        void AddDocAllowanceLine()
        {
            if (ImportLineRowList == null) return;
            var groups = GetDocAllowancesByRate();
            if (groups.Count == 0)
            {
                MyMainForm.ShowInfo("Rēķinam nav dokumenta atlaižu / papildus izmaksu.", "", this);
                return;
            }
            RemoveDocAllowanceLines();
            foreach (var row in ImportLineRowList) row.DocAllowanceShare = 0M;
            var first = ImportLineRowList.FirstOrDefault()?.Line;
            int k = 0;
            foreach (var g in groups)
            {
                k++;
                // without a category in the file: as the first line
                string vatcategory = g.VatCategory ?? first?.VatCategory ?? "S";
                decimal vatrate = g.VatCategory == null ? (first?.VatRate ?? 0M) : g.VatRate;
                var reasons = Invoice.DocAllowances
                    .Where(x => x.VatCategory == g.VatCategory && x.VatRate == g.VatRate && !x.Reason.IsNOE())
                    .Select(x => x.Reason)
                    .Distinct()
                    .ToList();
                string name = reasons.Count > 0 ? string.Join("; ", reasons) :
                    g.Amount < 0M ? "Dokumenta atlaide" : "Dokumenta papildus izmaksas";
                var line = new InvoiceLine()
                {
                    ID = "+" + k,
                    ItemName = name,
                    Quantity = 1M,
                    Price = g.Amount,
                    TotalAmountBeforeTax = g.Amount,
                    VatRate = vatrate,
                    VatType = vatcategory,
                    VatCategory = vatcategory
                };
                var newrow = new ImportLineRow(line);
                settingUp = true;
                try
                {
                    var result = (Mapper ?? new EInvoiceItemMapper(0)).Match(line);
                    newrow.IdItem = result.IdItem;
                    newrow.Match = result.Match;
                    UpdateLineFromItem(newrow);
                }
                finally
                {
                    settingUp = false;
                }
                newrow.PropertyChanged += ImportLineRow_PropertyChanged;
                DocAllowanceLines.Add(newrow);
                ImportLineRowList.Add(newrow);
            }
            RebuildLineViews();
        }

        #endregion

        #region ---- making the document

        decimal RoundPrice(decimal price) => Math.Round(price, DecimalsInPrices, MidpointRounding.AwayFromZero);

        /// <summary>
        /// True when the partner already has a warehouse document with this number (SR + " " + NR, case ignored) on
        /// this date. Asked from the database, so documents not loaded in the program are found too; throws on a
        /// database error.
        /// </summary>
        public static bool DocExists(int idpartner, DateTime dt, string sr, string nr)
        {
            var ad = KlonsData.St.KlonsMTableAdapterManager.M_DOCSTableAdapter;
            var table = ad.GetDataBy_sp_m_filterdocs_01(dt, dt, null, null, idpartner, null, null);
            string Key(string s1, string s2) => ((s1 ?? "").Trim() + " " + (s2 ?? "").Trim()).Trim().ToUpperInvariant();
            var key = Key(sr, nr);
            return table.Any(x => Key(x["SR"] as string, x["NR"] as string) == key);
        }

        /// <summary>Folder of the source file relative to the e-invoice folder (as the folder lists show it), else its own name.</summary>
        string GetSourceSubFolder()
        {
            var dir = Path.GetDirectoryName(SourceFileName);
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
        /// Asks for the subfolder of the e-invoice folder to move the file to (the manager's folder dialog). Returns
        /// its full path; null, after a message, when the file can't be moved or the user cancelled.
        /// </summary>
        string AskFolderToMoveTo()
        {
            if (SourceFileName.IsNOE() || !File.Exists(SourceFileName))
            {
                MyMainForm.ShowWarning("Rēķina fails nav atrasts; to nevar pārvietot.\nRēķinu var importēt bez pārvietošanas.", owner: this);
                return null;
            }
            var basefolder = MyData.Params.EInvoiceFolder;
            if (basefolder.IsNOE() || !Directory.Exists(basefolder))
            {
                MyMainForm.ShowWarning("Nav norādīta vai nav atrasta e-rēķinu mape.", owner: this);
                return null;
            }
            var folders = EInvoiceFolderList.ReadFolders(basefolder);
            var destfolder = Form_SelectFolder.SelectFolder(GetSourceSubFolder(), folders, 1);
            if (destfolder == null) return null;
            var destfolderfull = Path.Combine(basefolder, destfolder);
            var destfile = Path.Combine(destfolderfull, Path.GetFileName(SourceFileName));
            if (File.Exists(destfile))
            {
                MyMainForm.ShowWarning($"Mapē [{destfolder}] jau ir fails ar šādu nosaukumu.", owner: this);
                return null;
            }
            return destfolderfull;
        }

        /// <summary>
        /// Moves the e-invoice XML file and its same-named "full invoice" file to the folder; if the second can't be
        /// moved, the first is moved back and the error is thrown. Open e-invoice manager forms are told, so the file
        /// leaves their list.
        /// </summary>
        void MoveSourceFile(string destfolderfull)
        {
            var oldfilename = SourceFileName;
            var newfilename = Path.Combine(destfolderfull, Path.GetFileName(oldfilename));
            File.Move(oldfilename, newfilename);
            if (!SourceDocumentExtension.IsNOE())
            {
                var name = Path.GetFileNameWithoutExtension(oldfilename) + SourceDocumentExtension;
                var olddocname = Path.Combine(Path.GetDirectoryName(oldfilename), name);
                if (File.Exists(olddocname))
                {
                    try
                    {
                        File.Move(olddocname, Path.Combine(destfolderfull, name));
                    }
                    catch (Exception)
                    {
                        File.Move(newfilename, oldfilename);
                        throw;
                    }
                }
            }
            SourceFileName = newfilename;
            foreach (var fm in Application.OpenForms.OfType<Form_EInvoiceManager>().ToList())
                fm.FileMovedElsewhere(oldfilename);
        }

        /// <summary>
        /// Compares the document's rows with the VAT breakdown of the file, per VAT category and rate: the taxable
        /// amount (the sum of the row totals) and the VAT calculated on it as the file does (amount x rate, rounded to
        /// cents; none for the categories without VAT). Returns a text for each difference.
        /// </summary>
        List<string> CompareWithVatSubtotals(Dictionary<(string VatCategory, decimal VatRate), decimal> rowsbyrate)
        {
            var ret = new List<string>();
            if (Invoice.VatSubtotals.Count == 0) return ret;
            var keys = rowsbyrate.Keys
                .Concat(Invoice.VatSubtotals.Select(x => (x.VatCategory, x.VatRate)))
                .Distinct()
                .ToList();
            foreach (var key in keys)
            {
                decimal ours = rowsbyrate.TryGetValue(key, out decimal d) ? d : 0M;
                var subtotals = Invoice.VatSubtotals
                    .Where(x => x.VatCategory == key.Item1 && x.VatRate == key.Item2)
                    .ToList();
                decimal theirs = subtotals.Sum(x => x.TaxableAmount);
                decimal theirvat = subtotals.Sum(x => x.TaxAmount);
                decimal ourvat = key.Item1 == "S" ?
                    Math.Round(ours * key.Item2 / 100M, 2, MidpointRounding.AwayFromZero) : 0M;
                string rate = RateText(key.Item1, key.Item2);
                if (ours != theirs)
                    ret.Add($"PVN {rate}: apliekamā summa dokumentā {ours:N2}, rēķinā {theirs:N2}.");
                if (ourvat != theirvat)
                    ret.Add($"PVN {rate}: PVN no dokumenta rindām {ourvat:N2}, rēķinā {theirvat:N2}.");
            }
            return ret;
        }

        /// <summary>
        /// Takes a document that could not be made or saved out of the DataSet again, with its rows; other unsaved
        /// changes in the tables are left alone.
        /// </summary>
        void RemoveNewDoc(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            if (dr_doc == null || dr_doc.RowState != DataRowState.Added) return;
            try
            {
                foreach (var dr_row in dr_doc.GetM_ROWSRows().ToList())
                    if (dr_row.RowState == DataRowState.Added) dr_row.Delete();
                dr_doc.Delete();
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Makes a draft warehouse document from the e-invoice and opens it in FormM_Doc: a purchase (received
        /// services when the receiver is a services store) from the partner to our store, dated by the issue date, numbered
        /// by the invoice number split at the first space. Row price = the line's net amount (with its share of the
        /// document-level allowances) / quantity, rounded to the price decimals, discount 0; row total = quantity x
        /// price as in FormM_Doc, so it can differ from the file by rounding, which is reported with the totals.
        /// With movefile the target folder is asked first and the e-invoice file is moved there once the document is
        /// saved, before the document is opened.
        /// </summary>
        void DoImport(bool movefile)
        {
            if (ImportedDocId != null) return;
            if (!dgvStores.EndEditX()) return;
            if (!dgvLines.EndEditX()) return;
            var msg = ValidateData();
            if (msg != "Ok")
            {
                MyMainForm.ShowWarning(msg, owner: this);
                return;
            }

            // the target folder is asked first, so that cancelling it leaves nothing done
            string movetofolder = null;
            if (movefile)
            {
                movetofolder = AskFolderToMoveTo();
                if (movetofolder == null) return;
            }

            int idpartner = ImportStoreRow.IdStore.Value;
            int idour = ImportStoreRow.IdStoreOur.Value;
            var dt = (Invoice.IssueDate ?? DateTime.Today).Date;
            bool numberfits = EInvoiceItemMapper.SplitDocNumber(Invoice.ID, out string sr, out string nr);
            if (nr.IsNOE())
            {
                MyMainForm.ShowWarning("Rēķinam nav numura.", owner: this);
                return;
            }
            if (sr != null && sr.Length > 10) sr = sr.Substring(0, 10);
            if (nr.Length > 20) nr = nr.Substring(0, 20);

            try
            {
                if (DocExists(idpartner, dt, sr, nr))
                {
                    if (!MyMainForm.AskSomething(
                        $"Šim partnerim jau ir dokuments {sr} {nr} ar datumu {dt:dd.MM.yyyy}.\n" +
                        "Iespējams, rēķins jau ir importēts.\n\nVai turpināt?", this)) return;
                }
            }
            catch (Exception ex)
            {
                Form_Error.ShowException(ex, "Neizdevās pārbaudīt, vai dokuments jau ir importēts.");
                return;
            }

            var lines = ImportLineRowList.Where(x => !x.Skip).ToList();
            var table_docs = MyData.DataSetKlonsM.M_DOCS;
            var table_rows = MyData.DataSetKlonsM.M_ROWS;
            var table_items = MyData.DataSetKlonsM.M_ITEMS;
            // the receiver decides the type: a warehouse receives a purchase, a services store received services
            bool toservices = MyData.DataSetKlonsM.M_STORES.FindByID(idour).XStoreType == EStoreType.Pakalpojumi;

            KlonsMDataSet.M_DOCSRow dr_doc = null;
            decimal linestotal = 0M;
            decimal rowstotal = 0M;
            var rowsbyrate = new Dictionary<(string VatCategory, decimal VatRate), decimal>();  // document row totals per VAT category and rate of the file
            try
            {
                dr_doc = table_docs.NewM_DOCSRow();
                dr_doc.DT = dt;
                if (sr != null) dr_doc.SR = sr;
                dr_doc.NR = nr;
                dr_doc.XDocType = toservices ? EDocType.Saņemti_pakalpojumi : EDocType.Iepirkums;
                dr_doc.XState = EDocState.Melnraksts;
                dr_doc.IDSTOREOUT = idpartner;
                dr_doc.IDSTOREIN = idour;
                dr_doc.XWeVATPayer = !MyData.Params.CompRegNrPVN.IsNOE();
                if (Invoice.DueDate != null) dr_doc.DUEDATE = Invoice.DueDate.Value.Date;
                dr_doc.IDSEQ = DataTasks.GetNextIdSeq();
                table_docs.AddM_DOCSRow(dr_doc);
                // as FormM_Doc does when the type or a store changes
                dr_doc.XPVNType = SomeDataDefs.GetPVNType(dr_doc.XDocType, dr_doc.XStoreInType, dr_doc.XStoreOutType,
                    dr_doc.XStoreInPVNType, dr_doc.XStoreOutPVNType);
                DataTasks.UpdateDocAcc(dr_doc);

                foreach (var line in lines)
                {
                    var dr_item = table_items.FindByID(line.IdItem.Value);
                    decimal amount = Math.Round(line.OurQuantity, 4, MidpointRounding.AwayFromZero);
                    decimal lineamount = Math.Round(line.OurAmount, 2, MidpointRounding.AwayFromZero);
                    decimal price = amount == 0M ? 0M : RoundPrice(lineamount / amount);
                    decimal tprice = Math.Round(amount * price, 2, MidpointRounding.AwayFromZero);
                    linestotal += lineamount;
                    rowstotal += tprice;
                    var ratekey = (line.VatCategory, line.VatRate);
                    rowsbyrate[ratekey] = (rowsbyrate.TryGetValue(ratekey, out decimal d) ? d : 0M) + tprice;

                    var dr_row = table_rows.NewM_ROWSRow();
                    dr_row.IDDOC = dr_doc.ID;
                    dr_row.M_DOCSRow = dr_doc;
                    dr_row.IDITEM = dr_item.ID;
                    dr_row.UNITS = dr_item.UNITS;
                    dr_row.IDPVNRATE = line.IdPvnRate.Value;
                    dr_row.ACC6 = dr_item.M_ITEMS_CATRow.ACC6;
                    dr_row.ACC7 = dr_item.M_ITEMS_CATRow.ACC7;
                    dr_row.AMOUNT = amount;
                    dr_row.DISCOUNT = 0f;
                    dr_row.PRICE0 = price;
                    dr_row.PRICE = price;
                    dr_row.TPRICE = tprice;
                    dr_row.BUYPRICE = price;  // on purchases the price is the cost (SomeDataDefs.PriceIsBuyPrice)
                    dr_row.TBUYPRICE = tprice;
                    table_rows.AddM_ROWSRow(dr_row);
                }
                DataTasks.UpdateIdSeq(dr_doc);

                var docpvndata = PVNCalc.GetPVNData(dr_doc);
                if (!docpvndata.Err.HasErrors)
                    dr_doc.SUMM = docpvndata.PVNBase + docpvndata.PVN;
            }
            catch (Exception ex)
            {
                RemoveNewDoc(dr_doc);
                Form_Error.ShowException(ex, "Neizdevās izveidot dokumentu.");
                return;
            }

            if (!SaveData())
            {
                RemoveNewDoc(dr_doc);
                return;
            }

            ImportedDocId = dr_doc.ID;
            tsbImportDrop.Enabled = false;

            var notes = new List<string>();
            if (!numberfits)
                notes.Add($"Rēķina numurs \"{Invoice.ID}\" neietilpst sērijā (10) un numurā (20): saglabāts kā \"{sr} {nr}\".");
            if (rowstotal != linestotal)
                notes.Add($"Rindu summa dokumentā {rowstotal:N2} atšķiras no rēķina rindu summas {linestotal:N2} (cenu noapaļošana).");
            if (linestotal != Invoice.TotalAmountBeforeTax)
                notes.Add($"Importēto rindu summa {linestotal:N2} atšķiras no rēķina summas bez PVN {Invoice.TotalAmountBeforeTax:N2}.");
            if (dr_doc.SUMM != Invoice.TotalAmount)
                notes.Add($"Dokumenta summa {dr_doc.SUMM:N2} atšķiras no rēķina summas ar PVN {Invoice.TotalAmount:N2}.");
            notes.AddRange(CompareWithVatSubtotals(rowsbyrate));
            if (ImportLineRowList.Any(x => !x.Skip && x.MapChanged))
                notes.Add("Ir rindas, kuru artikula piesaiste nav saglabāta.");
            if (notes.Count > 0)
                MyMainForm.ShowWarning("Dokuments izveidots.\n\n" + string.Join("\n", notes), owner: this);

            if (movefile)
            {
                try
                {
                    MoveSourceFile(movetofolder);
                }
                catch (Exception ex)
                {
                    Form_Error.ShowException(ex, "Dokuments izveidots, bet failu pārvietot neizdevās.");
                }
            }

            DataMLoader.LoadRowsByFilter(dr_doc.ID, true);
            FormM_Doc.ShowDocMyDialog(dr_doc.ID);
        }

        #endregion

        public override bool SaveData()
        {
            if (!dgvStores.EndEditX()) return false;
            if (!dgvLines.EndEditX()) return false;
            if (!Validate()) return false;
            try
            {
                DataTasks.SetNewIDs(myAdapterManager1);
                bool rt = myAdapterManager1.UpdateAll();
                return rt;
            }
            catch (Exception e)
            {
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        public int? GetStoreId(string code)
        {
            return FormM_Stores.GetStoreId(code);
        }

        public int? GetItemId(string code)
        {
            return FormM_Items.GetItemId(code);
        }

        private void SetCurrentStoreId(int storeid)
        {
            if (dgvStores.CurrentCell == null) return;
            try
            {
                var dr_store = MyData.DataSetKlonsM.M_STORES.FindByID(storeid);
                if (dr_store == null) return;
                dgvStores.BeginEdit(false);
                if (dgvStores.EditingControl is MyMcComboBox c1)
                {
                    c1.SelectedValue = storeid;
                }
                else if (dgvStores.EditingControl is MyPickRowTextBox2 c2)
                {
                    c2.Text = dr_store.CODE;
                }
                dgvStores.EndEdit();
            }
            catch (Exception) { }
        }

        private void SetCurrentLineItemId(int itemid)
        {
            if (dgvLines.CurrentCell == null) return;
            try
            {
                var dr_item = MyData.DataSetKlonsM.M_ITEMS.FindByID(itemid);
                if (dr_item == null) return;
                dgvLines.BeginEdit(false);
                var s = dgvLines.EditingControl.GetType().Name;
                if (dgvLines.EditingControl is MyMcComboBox c1)
                {
                    c1.SelectedValue = itemid;
                }
                else if (dgvLines.EditingControl is MyPickRowTextBox2 c2)
                {
                    c2.Text = dr_item.BARCODE;
                }
                dgvLines.EndEdit();
            }
            catch (Exception) { }
        }

        private void SetCurrentLineCellValue(int value)
        {
            if (dgvLines.CurrentCell == null) return;
            try
            {
                dgvLines.BeginEdit(false);
                var c = dgvLines.EditingControl as KlonsLIB.Components.MyMcComboBox;
                if (c != null) c.SelectedValue = value;
                var c2 = dgvLines.EditingControl as KlonsLIB.Components.MyPickRowTextBox2;
                if (c2 != null) c2.SelectedValue = value;
                dgvLines.EndEdit();
            }
            catch (Exception) { }
        }



        public void GetStoreId()
        {
            var dv = dgvStores.CurrentCell.FormattedValue as string;
            var rt = GetStoreId(dv);
            if (rt == null) return;
            SetCurrentStoreId(rt.Value);
        }


        public void GetItemID()
        {
            var cv = dgvLines.CurrentCell.FormattedValue as string;
            var ret = GetItemId(cv);
            if (ret == null) return;
            //var dr = (dgvRows.CurrentRow.DataBoundItem as DataRowView).Row as KlonsMDataSet.M_ROWSRow;
            SetCurrentLineItemId(ret.Value);
        }

        private void dgvStores_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;
            var dr_importstore = (ImportStoreRow)dgvStores.GetDataItem(e.RowIndex);
            if (dr_importstore == null) return;

            if (e.ColumnIndex == dgcStoresNameOur.Index)
            {
                if (!dr_importstore.IdStoreOur.HasValue) return;
                int id_store = dr_importstore.IdStoreOur.Value;
                var dr_store = MyData.DataSetKlonsM.M_STORES.FindByID(id_store);
                if (dr_store == null) return;

                e.Value = dr_store.NAME;
                e.FormattingApplied = true;
            }
            else
            {
                if (!dr_importstore.IdStore.HasValue) return;
                int id_store = dr_importstore.IdStore.Value;
                var dr_store = MyData.DataSetKlonsM.M_STORES.FindByID(id_store);
                if (dr_store == null) return;

                if (e.ColumnIndex == dgcStoresName.Index)
                {
                    e.Value = dr_store.NAME;
                    e.FormattingApplied = true;
                    return;
                }
                if (e.ColumnIndex == dgcStoresRegNr.Index)
                {
                    e.Value = dr_store.REGNR;
                    e.FormattingApplied = true;
                    return;
                }
                if (e.ColumnIndex == dgcStoresVatRegNr.Index)
                {
                    e.Value = dr_store.PVNREGNR;
                    e.FormattingApplied = true;
                    return;
                }
                if (e.ColumnIndex == dgcStoresAddress.Index)
                {
                    e.Value = dr_store.ADDR;
                    e.FormattingApplied = true;
                    return;
                }
                if (e.ColumnIndex == dgcStoresBankAccount.Index)
                {
                    var dr_bankaccount = dr_store.GetM_BANKACCOUNTSRows().FirstOrDefault();
                    if (dr_bankaccount != null)
                    {
                        e.Value = dr_bankaccount.ACCOUNT;
                        e.FormattingApplied = true;
                    }
                    return;
                }

            }
        }

        /// <summary>
        /// Line grid. An invoice row is shown on the control back color of the color theme with dimmed text
        /// (InvoiceRowForeColor), to tell it from the import row under it; in its cell of the item column, which is
        /// bound to our item and so is empty there, the partner's
        /// item code is written. Everything else comes from the ImportLineView properties.
        /// </summary>
        private void dgvLines_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            var view = dgvLines.GetDataItem(e.RowIndex) as ImportLineView;
            if (view == null) return;
            if (view.IsOurs)
            {
                // the matching state, as the back color of the import row's first cell
                if (e.ColumnIndex == dgcLineLineId.Index)
                {
                    switch (view.State)
                    {
                        case EImportLineState.NoItem: e.CellStyle.BackColor = StateColorNoItem; break;
                        case EImportLineState.NotSaved: e.CellStyle.BackColor = StateColorNotSaved; break;
                        case EImportLineState.Saved: e.CellStyle.BackColor = StateColorSaved; break;
                    }
                }
                return;
            }

            e.CellStyle.BackColor = DarkerBackColor;
            e.CellStyle.ForeColor = InvoiceRowForeColor;

            if (e.ColumnIndex == dgcLineIdItem.Index)
            {
                e.Value = view.PartnerItemCode ?? "";
                e.FormattingApplied = true;
            }
        }

        /// <summary>Line grid: only the import rows can be edited (item, coefficient, leave out).</summary>
        private void dgvLines_CellBeginEdit(object sender, DataGridViewCellCancelEventArgs e)
        {
            var view = dgvLines.GetDataItem(e.RowIndex) as ImportLineView;
            if (view == null || !view.IsOurs) e.Cancel = true;
        }

        /// <summary>Line grid: an invoice row has no "leave out" check box, its cell is painted empty.</summary>
        private void dgvLines_CellPainting(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != dgcLineSkip.Index) return;
            var view = dgvLines.GetDataItem(e.RowIndex) as ImportLineView;
            if (view == null || view.IsOurs) return;
            e.Paint(e.ClipBounds, DataGridViewPaintParts.Background | DataGridViewPaintParts.SelectionBackground |
                DataGridViewPaintParts.Border | DataGridViewPaintParts.Focus);
            e.Handled = true;
        }

        private void tsbMapByCode_Click(object sender, EventArgs e)
        {
            SaveMappingOfCurrentLine(EMapKey.Code);
        }

        private void tsbMapByBarCode_Click(object sender, EventArgs e)
        {
            SaveMappingOfCurrentLine(EMapKey.BarCode);
        }

        private void tsbMapByName_Click(object sender, EventArgs e)
        {
            SaveMappingOfCurrentLine(EMapKey.Name);
        }

        private void tsbSplitBetweenRows_Click(object sender, EventArgs e)
        {
            SplitDocAllowance(true);
        }

        private void tsbAddLine_Click(object sender, EventArgs e)
        {
            AddDocAllowanceLine();
        }

        private void tsbImport_Click(object sender, EventArgs e)
        {
            DoImport(false);
        }

        private void tsbImportAndMove_Click(object sender, EventArgs e)
        {
            DoImport(true);
        }

        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsStores)
            {
                GetStoreId();
                return;
            }
            if (control.DataSource == bsItems)
            {
                GetItemID();
                return;
            }
        }


    }
}
