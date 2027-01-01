using System;
using System.ComponentModel;

namespace DataObjectsEI
{
    /// <summary>How an e-invoice line was matched to our item (EInvoiceItemMapper.Match).</summary>
    public enum EItemMatch
    {
        None,  // not matched
        BuyersCode,  // the line's buyer's item identifier is our item code
        MapCode,  // item mapping row of the partner, by one of the line's codes
        OurBarcode,  // the line's barcode is our item code
        MapName,  // item mapping row of the partner without a code, by the item name
        Manual  // chosen by the user in the import form
    }

    /// <summary>
    /// One row of the line grid of the e-invoice import form (Form_EInvoiceImport): an e-invoice line (read-only
    /// columns from the file) and what it becomes in the warehouse document. The user chooses IdItem, Coef and Skip;
    /// the "Our..." columns are filled by the form from M_ITEMS / M_UNITS / M_PVNRATES each time IdItem changes.
    /// The grid shows each ImportLineRow as two rows, through two ImportLineView objects.
    /// </summary>
    public class ImportLineRow : INotifyPropertyChanged
    {
        public ImportLineRow()
        {
        }

        public ImportLineRow(InvoiceLine line)
        {
            Line = line;
        }

        /// <summary>The e-invoice line.</summary>
        public InvoiceLine Line { get; set; }

        // ---- from the file
        public string LineId => Line?.ID;
        public string PartnerItemCode => Line?.PartnerItemCode;
        public string ItemBarCode => Line?.ItemBarCode;
        public string ItemName => Line?.ItemName;
        public decimal Quantity => Line?.Quantity ?? 0M;
        /// <summary>Unit code of the file (UN/ECE).</summary>
        public string UnitCode => Line?.UnitCode;
        /// <summary>
        /// Our unit code (M_UNITS.CODE) for the file's unit code, filled by the form; null when we have no such unit
        /// (the grid then shows the file's code).
        /// </summary>
        public string Unit { get; set; }
        /// <summary>Net price of one unit of the file (price / base quantity), before the line's allowances.</summary>
        public decimal UnitPrice => Line?.UnitPrice ?? 0M;
        /// <summary>Line allowances (negative) and charges (positive).</summary>
        public decimal AllowanceCharge => Line?.AllowanceCharge ?? 0M;
        /// <summary>Line net amount of the file (allowances and charges of the line included, VAT not).</summary>
        public decimal LineAmount => Line?.TotalAmountBeforeTax ?? 0M;
        public decimal VatRate => Line?.VatRate ?? 0M;
        /// <summary>VAT category code of the file (S, AE, Z, E, O).</summary>
        public string VatCategory => Line?.VatCategory;

        // ---- chosen by the user
        /// <summary>Our item (M_ITEMS.ID); null while not chosen.</summary>
        public int? IdItem { get; set; }
        /// <summary>Our quantity = the file's quantity x Coef. 1 when the units are the same.</summary>
        public decimal Coef { get; set; } = 1M;
        /// <summary>The line is left out of the document.</summary>
        public bool Skip { get; set; }

        // ---- filled by the form
        /// <summary>How the item was found.</summary>
        public EItemMatch Match { get; set; } = EItemMatch.None;
        /// <summary>Match as a short text for the grid.</summary>
        public string MatchText { get; set; }
        /// <summary>
        /// The item or coefficient differs from the partner's item mapping (or there is no mapping row yet): the
        /// "save mapping" command has something to write for this line.
        /// </summary>
        public bool MapChanged { get; set; }
        public string OurItemCode { get; set; }
        public string OurItemName { get; set; }
        public string OurUnit { get; set; }
        /// <summary>VAT rate of the document row (M_PVNRATES.ID); null while not determined.</summary>
        public int? IdPvnRate { get; set; }
        public string OurPvnRate { get; set; }
        /// <summary>
        /// This line's share of the document-level allowances (negative) and charges (positive) of the e-invoice,
        /// which are spread over the lines.
        /// </summary>
        public decimal DocAllowanceShare { get; set; }

        // ---- calculated
        /// <summary>Quantity of the document row: Quantity x Coef.</summary>
        public decimal OurQuantity => Quantity * (Coef == 0M ? 1M : Coef);
        /// <summary>Net amount of the document row: the line's net amount with its share of the document-level allowances and charges.</summary>
        public decimal OurAmount => LineAmount + DocAllowanceShare;
        /// <summary>Net price of the document row, not rounded: OurAmount / OurQuantity (0 when the quantity is 0).</summary>
        public decimal OurPrice => OurQuantity == 0M ? 0M : OurAmount / OurQuantity;
        /// <summary>The line is ready for the document: left out, or has an item and a VAT rate.</summary>
        public bool IsReady => Skip || (IdItem != null && IdPvnRate != null);

        /// <summary>Empties the columns taken from our item (IdItem is left as it is).</summary>
        public void ClearItemData()
        {
            OurItemCode = null;
            OurItemName = null;
            OurUnit = null;
            IdPvnRate = null;
            OurPvnRate = null;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
