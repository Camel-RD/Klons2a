using System;
using System.ComponentModel;

namespace DataObjectsEI
{
    /// <summary>
    /// One row of the line grid of the e-invoice import form (Form_EInvoiceImport). Each e-invoice line
    /// (ImportLineRow, the data) is shown as two grid rows, each a view of the same ImportLineRow: the invoice row
    /// (IsOurs = false) shows the line as in the file and is read-only; the import row (IsOurs = true) shows what goes
    /// into the warehouse document, and there the item, the coefficient and "leave out" can be changed.
    /// <para>The view has one property per grid column and returns the value of its kind; what is typed in goes to
    /// the ImportLineRow. The import row listens to its ImportLineRow and passes the changes on under the names of
    /// the view's properties, so the grid shows them (the values taken from our item - Name, Unit, Vat - are filled
    /// into the ImportLineRow by the form when the item changes). The invoice row's data does not change.</para>
    /// </summary>
    /// <summary>Matching state of an e-invoice line, shown by the color of the import row's first cell.</summary>
    public enum EImportLineState
    {
        None,  // nothing to show: an invoice row, or a line that is left out
        NoItem,  // our item is not chosen
        NotSaved,  // our item is chosen, but the item or coefficient is not (yet) saved in the partner's item mapping
        Saved  // our item is chosen and agrees with the item mapping (or was found without it, by our own code)
    }

    [global::PropertyChanged.DoNotNotify]  // the notifications are raised here by hand, from the ImportLineRow's
    public class ImportLineView : INotifyPropertyChanged
    {
        public ImportLineView(ImportLineRow row, bool isours)
        {
            Row = row ?? throw new ArgumentNullException(nameof(row));
            IsOurs = isours;
            if (isours) Row.PropertyChanged += Row_PropertyChanged;
        }

        /// <summary>The e-invoice line this row shows.</summary>
        public ImportLineRow Row { get; }

        /// <summary>False = the invoice row (data of the file), true = the import row (data for the document).</summary>
        public bool IsOurs { get; }

        /// <summary>Stops listening to the ImportLineRow; call when the view is taken out of the grid's list.</summary>
        public void Detach()
        {
            Row.PropertyChanged -= Row_PropertyChanged;
        }

        // ---- one property per grid column

        /// <summary>
        /// Line number of the file; shown on the invoice row only. On the import row the cell is empty and its back
        /// color shows State.
        /// </summary>
        public string LineId => IsOurs ? null : Row.LineId;

        /// <summary>Matching state of the line, for the import row; None on the invoice row.</summary>
        public EImportLineState State
        {
            get
            {
                if (!IsOurs || Row.Skip) return EImportLineState.None;
                if (Row.IdItem == null) return EImportLineState.NoItem;
                return Row.MapChanged ? EImportLineState.NotSaved : EImportLineState.Saved;
            }
        }

        /// <summary>
        /// Our item (M_ITEMS.ID) on the import row, where the picker column shows its code. Null on the invoice row:
        /// there the form writes the partner's item code (PartnerItemCode) into the cell.
        /// </summary>
        public int? IdItem
        {
            get => IsOurs ? Row.IdItem : null;
            set
            {
                if (IsOurs) Row.IdItem = value;
            }
        }

        /// <summary>The partner's item code, for the invoice row's cell of the item column.</summary>
        public string PartnerItemCode => Row.PartnerItemCode;

        /// <summary>Barcode of the file; shown on the invoice row only.</summary>
        public string BarCode => IsOurs ? null : Row.ItemBarCode;

        /// <summary>Item name: as in the file, or our item's name.</summary>
        public string Name => IsOurs ? Row.OurItemName : Row.ItemName;

        /// <summary>Quantity of the file, or of the document row (x coefficient).</summary>
        public decimal? Quantity => IsOurs ? Row.OurQuantity : Row.Quantity;

        /// <summary>
        /// Invoice row: the file's unit as our unit code, or the file's code (UN/ECE) when we have no such unit.
        /// Import row: our item's unit.
        /// </summary>
        public string Unit => IsOurs ? Row.OurUnit : (Row.Unit ?? Row.UnitCode);

        /// <summary>Our quantity = the file's quantity x coefficient; on the import row only.</summary>
        public decimal? Coef
        {
            get => IsOurs ? Row.Coef : null;
            set
            {
                if (IsOurs && value != null) Row.Coef = value.Value;
            }
        }

        /// <summary>Unit price of the file (before the line's allowances), or the net price of the document row.</summary>
        public decimal? Price => IsOurs ? Row.OurPrice : Row.UnitPrice;

        /// <summary>
        /// Invoice row: the line's allowances (-) and charges (+). Import row: the line's share of the document-level
        /// allowances and charges. Null when there are none.
        /// </summary>
        public decimal? Allowance
        {
            get
            {
                decimal d = IsOurs ? Row.DocAllowanceShare : Row.AllowanceCharge;
                return d == 0M ? null : d;
            }
        }

        /// <summary>Line net amount of the file, or the net amount of the document row.</summary>
        public decimal? Amount => IsOurs ? Row.OurAmount : Row.LineAmount;

        /// <summary>VAT: category and percent of the file ("21%", "AE 0%"), or the code of our VAT rate.</summary>
        public string Vat
        {
            get
            {
                if (IsOurs) return Row.OurPvnRate;
                var category = Row.VatCategory;
                return string.IsNullOrEmpty(category) || category == "S" ?
                    $"{Row.VatRate:0.##}%" : $"{category} {Row.VatRate:0.##}%";
            }
        }

        /// <summary>The line is left out of the document; changed on the import row.</summary>
        public bool Skip
        {
            get => Row.Skip;
            set
            {
                if (IsOurs) Row.Skip = value;
            }
        }

        /// <summary>How our item was found; on the import row only.</summary>
        public string MatchText => IsOurs ? Row.MatchText : null;

        // ---- notifications

        public event PropertyChangedEventHandler PropertyChanged;

        void Raise(string propertyname)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyname));
        }

        /// <summary>
        /// A property of the ImportLineRow changed: the same for the view's properties that show it. Always by name:
        /// a change without a property name would make a BindingList reset the whole grid.
        /// </summary>
        void Row_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                // the state is shown in the LineId cell, so a change of state is announced as a change of LineId
                case nameof(ImportLineRow.IdItem):
                    Raise(nameof(IdItem));
                    Raise(nameof(LineId));
                    break;
                case nameof(ImportLineRow.MapChanged): Raise(nameof(LineId)); break;
                case nameof(ImportLineRow.OurItemName): Raise(nameof(Name)); break;
                case nameof(ImportLineRow.OurUnit): Raise(nameof(Unit)); break;
                case nameof(ImportLineRow.OurPvnRate): Raise(nameof(Vat)); break;
                // the calculated values are named here too, in case the ImportLineRow does not announce them itself
                case nameof(ImportLineRow.Coef):
                    Raise(nameof(Coef));
                    Raise(nameof(Quantity));
                    Raise(nameof(Price));
                    break;
                case nameof(ImportLineRow.OurQuantity): Raise(nameof(Quantity)); break;
                case nameof(ImportLineRow.OurPrice): Raise(nameof(Price)); break;
                case nameof(ImportLineRow.OurAmount): Raise(nameof(Amount)); break;
                case nameof(ImportLineRow.DocAllowanceShare):
                    Raise(nameof(Allowance));
                    Raise(nameof(Amount));
                    Raise(nameof(Price));
                    break;
                case nameof(ImportLineRow.Skip):
                    Raise(nameof(Skip));
                    Raise(nameof(LineId));
                    break;
                case nameof(ImportLineRow.MatchText): Raise(nameof(MatchText)); break;
            }
        }
    }
}
