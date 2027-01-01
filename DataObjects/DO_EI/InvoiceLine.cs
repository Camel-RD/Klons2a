using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using UblSharp.CommonAggregateComponents;

namespace DataObjectsEI
{
    /// <summary>
    /// One e-invoice line for display (item, quantity, price, allowance, VAT).
    /// </summary>
    public class InvoiceLine : INotifyPropertyChanged
    {
        public InvoiceLine()
        {
            VatType = "S";
        }

        public InvoiceLine(InvoiceLineType line)
        {
            VatType = "S";
            ReadFrom(line);
        }

        public InvoiceLine(CreditNoteLineType line)
        {
            VatType = "S";
            ReadFrom(line);
        }

        public string ID { get; set; }
        /// <summary>Seller's item identifier (BT-155, SellersItemIdentification/ID), as in the file. Same as SellersItemId.</summary>
        public string ItemId { get; set; }
        /// <summary>
        /// Barcode of the item: the standard identifier (BT-157, usually a GTIN, see IsGtin); when the file has none, a
        /// barcode written in the non-Peppol BarcodeSymbologyID of an item identification; else null.
        /// </summary>
        public string ItemBarCode { get; set; }
        public string ItemName { get; set; }
        /// <summary>Item description (BT-154); several Description elements are joined with "; ".</summary>
        public string ItemDescription { get; set; }
        /// <summary>Seller's item identifier (BT-155): the supplier's own article code.</summary>
        public string SellersItemId { get => ItemId; set => ItemId = value; }
        /// <summary>Buyer's item identifier (BT-156): the customer's article code, when the supplier knows it.</summary>
        public string BuyersItemId { get; set; }
        /// <summary>Standard item identifier (BT-157), usually a GTIN / EAN barcode.</summary>
        public string StandardItemId { get; set; }
        /// <summary>Scheme of the standard item identifier (BT-157-1, ISO 6523 ICD list): 0160 = GTIN.</summary>
        public string StandardItemIdScheme { get; set; }
        /// <summary>Manufacturer's item identifier (plain UBL, not part of Peppol BIS); the first one given.</summary>
        public string ManufacturersItemId { get; set; }
        /// <summary>Catalogue item identifier (plain UBL, not part of Peppol BIS).</summary>
        public string CatalogueItemId { get; set; }
        /// <summary>Other item identifiers (plain UBL AdditionalItemIdentification): Name = scheme, when given.</summary>
        public List<InvoiceLineCode> AdditionalItemIds { get; private set; } = new();
        /// <summary>Item classification codes (BT-158, e.g. CN or CPV codes): Name = the list (BT-158-1). They identify a kind of goods, not an item.</summary>
        public List<InvoiceLineCode> ItemClassifications { get; private set; } = new();
        /// <summary>Item attributes (BT-160 name, BT-161 value); some suppliers write article codes here.</summary>
        public List<InvoiceLineCode> ItemProperties { get; private set; } = new();
        /// <summary>
        /// The partner's item code, the one shown in forms and saved in the item mapping: the seller's identifier; when
        /// the file has none, the manufacturer's, the catalogue or the first additional identifier; else null. The
        /// barcode (ItemBarCode) is shown beside it; the buyer's identifier is our own code and is not a partner's code.
        /// </summary>
        public string PartnerItemCode =>
            ItemId ?? ManufacturersItemId ?? CatalogueItemId ?? AdditionalItemIds.FirstOrDefault()?.Value;
        /// <summary>
        /// The codes to look up in the item mapping, in order, without repeats: the partner's item code, the barcode,
        /// then the remaining identifiers. The buyer's identifier is not among them (it is matched to our item codes).
        /// </summary>
        public List<string> GetMappingCodes()
        {
            string[] codes = [PartnerItemCode, ItemBarCode, StandardItemId, ItemId, ManufacturersItemId, CatalogueItemId,
                .. AdditionalItemIds.Select(x => x.Value)];
            return codes.Where(x => x != null).Distinct().ToList();
        }
        /// <summary>
        /// The standard identifier is a GTIN: scheme 0160, or no scheme and 8, 12, 13 or 14 digits.
        /// </summary>
        public bool IsGtin
        {
            get
            {
                if (StandardItemId == null) return false;
                if (StandardItemIdScheme == "0160") return true;
                if (StandardItemIdScheme != null) return false;
                int n = StandardItemId.Length;
                return (n == 8 || n == 12 || n == 13 || n == 14) && StandardItemId.All(c => c >= '0' && c <= '9');
            }
        }
        public decimal Quantity { get; set; }
        /// <summary>Unit for display: the UN/ECE code of the file, replaced by our unit code in the e-invoice manager when found.</summary>
        public string Unit { get; set; }
        /// <summary>Unit code as in the file (UN/ECE Recommendation 20 / 21, M_UNITS.CODE2).</summary>
        public string UnitCode { get; set; }
        /// <summary>Net price (BT-146) as in the file: the price of PriceBaseQuantity units.</summary>
        public decimal Price { get; set; }
        /// <summary>Number of units the price is given for (BT-149); 1 when the file has none.</summary>
        public decimal PriceBaseQuantity { get; set; } = 1M;
        /// <summary>Net price of one unit: Price / PriceBaseQuantity.</summary>
        public decimal UnitPrice => PriceBaseQuantity == 0M || PriceBaseQuantity == 1M ? Price : Price / PriceBaseQuantity;
        /// <summary>Line allowances and charges together: an allowance (discount) is negative, a charge positive.</summary>
        public decimal AllowanceCharge { get; set; }
        public decimal TotalAmountBeforeTax { get; set; }
        public decimal VatRate { get; set; }
        /// <summary>VAT category for display: the code of the file, replaced by a Latvian word in the e-invoice manager.</summary>
        public string VatType { get; set; }
        /// <summary>VAT category code as in the file (S, AE, Z, E, O, ...).</summary>
        public string VatCategory { get; set; }
        public decimal TotalAmount { get; set; }

        public void ReadFrom(InvoiceLineType line)
        {
            ID = line.ID;
            ReadItem(line.Item);
            Quantity = line.InvoicedQuantity.Value;
            Unit = line.InvoicedQuantity.unitCode;
            UnitCode = Unit;
            Price = line.Price.PriceAmount.Value;
            PriceBaseQuantity = GetBaseQuantity(line.Price);
            AllowanceCharge = 0M;
            if (line.AllowanceCharge != null)
                AllowanceCharge = line.AllowanceCharge
                    .Select(x => (x?.Amount?.Value ?? 0M) * (x.ChargeIndicator ? 1M : -1M))  // allowance negative, charge positive
                    .Sum();
            TotalAmountBeforeTax = line.LineExtensionAmount.Value;
            VatRate = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.Percent ?? 0M;
            VatType = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.ID;
            VatCategory = VatType;
            decimal vat = Math.Round(TotalAmountBeforeTax * VatRate / 100M, 2, MidpointRounding.AwayFromZero);  // as EInvoiceTools writes it
            TotalAmount = TotalAmountBeforeTax + vat;
        }

        public void ReadFrom(CreditNoteLineType line)
        {
            ID = line.ID;
            ReadItem(line.Item);
            Quantity = line.CreditedQuantity.Value;
            Unit = line.CreditedQuantity.unitCode;
            UnitCode = Unit;
            Price = line.Price.PriceAmount.Value;
            PriceBaseQuantity = GetBaseQuantity(line.Price);
            AllowanceCharge = 0M;
            if (line.AllowanceCharge != null)
                AllowanceCharge = line.AllowanceCharge
                    .Select(x => (x?.Amount?.Value ?? 0M) * (x.ChargeIndicator ? 1M : -1M))  // allowance negative, charge positive
                    .Sum();
            TotalAmountBeforeTax = line.LineExtensionAmount.Value;
            VatRate = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.Percent ?? 0M;
            VatType = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.ID;
            VatCategory = VatType;
            decimal vat = Math.Round(TotalAmountBeforeTax * VatRate / 100M, 2, MidpointRounding.AwayFromZero);  // as EInvoiceTools writes it
            TotalAmount = TotalAmountBeforeTax + vat;
        }

        /// <summary>
        /// Reads the item's name, description and identifiers. An item can be identified in several places of a UBL
        /// line and suppliers use them differently, so all of them are kept: SellersItemIdentification (BT-155),
        /// BuyersItemIdentification (BT-156), StandardItemIdentification with its scheme (BT-157),
        /// CommodityClassification (BT-158), AdditionalItemProperty (BT-160/161) and, from plain UBL outside Peppol BIS,
        /// ManufacturersItemIdentification, CatalogueItemIdentification and AdditionalItemIdentification. Empty and
        /// missing elements give null / empty lists.
        /// </summary>
        void ReadItem(ItemType item)
        {
            ItemName = Nz(item.Name?.Value);
            ItemDescription = null;
            ItemId = null;
            BuyersItemId = null;
            StandardItemId = null;
            StandardItemIdScheme = null;
            ManufacturersItemId = null;
            CatalogueItemId = null;
            ItemBarCode = null;
            AdditionalItemIds.Clear();
            ItemClassifications.Clear();
            ItemProperties.Clear();

            var descr = (item.Description ?? new())
                .Select(x => Nz(x?.Value))
                .Where(x => x != null)
                .ToList();
            if (descr.Count > 0) ItemDescription = string.Join("; ", descr);

            // UblSharp's getters may create a missing element as an empty object: harmless here, the document is only
            // read, and an empty identifier gives null
            var sellers = item.SellersItemIdentification;
            var buyers = item.BuyersItemIdentification;
            var standard = item.StandardItemIdentification;
            var catalogue = item.CatalogueItemIdentification;
            var manufacturers = (item.ManufacturersItemIdentification ?? new()).Where(x => x != null).ToList();
            var additional = (item.AdditionalItemIdentification ?? new()).Where(x => x != null).ToList();

            ItemId = GetId(sellers);
            BuyersItemId = GetId(buyers);
            StandardItemId = GetId(standard);
            if (StandardItemId != null)
                StandardItemIdScheme = Nz(standard.ID?.schemeID);
            CatalogueItemId = GetId(catalogue);
            ManufacturersItemId = manufacturers.Select(GetId).FirstOrDefault(x => x != null);

            foreach (var x in additional)
            {
                var id = GetId(x);
                if (id != null)
                    AdditionalItemIds.Add(new InvoiceLineCode(Nz(x.ID?.schemeID), id));
            }

            ItemBarCode = StandardItemId;
            if (ItemBarCode == null)
            {
                ItemIdentificationType[] all = [sellers, buyers, catalogue, .. manufacturers, .. additional];
                ItemBarCode = all
                    .Where(x => x != null)
                    .Select(x => Nz(x.BarcodeSymbologyID?.Value))
                    .FirstOrDefault(x => x != null);
            }

            foreach (var x in item.CommodityClassification ?? new())
            {
                var code = x?.ItemClassificationCode;
                var value = Nz(code?.Value);
                if (value != null)
                    ItemClassifications.Add(new InvoiceLineCode(Nz(code?.listID), value));
            }

            foreach (var x in item.AdditionalItemProperty ?? new())
            {
                var name = Nz(x?.Name?.Value);
                var value = Nz(x?.Value?.Value);
                if (name != null || value != null)
                    ItemProperties.Add(new InvoiceLineCode(name, value));
            }
        }

        static string GetId(ItemIdentificationType identification) => Nz(identification?.ID?.Value);

        /// <summary>Trimmed text; null when empty.</summary>
        static string Nz(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return value.Trim();
        }

        /// <summary>Price base quantity (BT-149); 1 when missing or 0.</summary>
        static decimal GetBaseQuantity(PriceType price)
        {
            var q = price?.BaseQuantity?.Value ?? 1M;
            return q == 0M ? 1M : q;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public virtual void OnPropertyChanged(PropertyChangedEventArgs args)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, args);
            }
        }
        public virtual void OnPropertyChanged(string propname)
        {
            OnPropertyChanged(new PropertyChangedEventArgs(propname));
        }

    }

    /// <summary>
    /// A named code of an e-invoice line: an identifier with its scheme, a classification code with its list, or an
    /// item attribute with its name.
    /// </summary>
    public class InvoiceLineCode
    {
        public InvoiceLineCode(string name, string value)
        {
            Name = name;
            Value = value;
        }

        public string Name { get; }
        public string Value { get; }

        public override string ToString() => Name == null ? Value : $"{Name}: {Value}";
    }
}
