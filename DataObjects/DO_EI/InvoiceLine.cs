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
        public string ItemId { get; set; }
        public string ItemBarCode { get; set; }
        public string ItemName { get; set; }
        public decimal Quantity { get; set; }
        public string Unit { get; set; }
        public decimal Price { get; set; }
        /// <summary>Line allowances and charges together: an allowance (discount) is negative, a charge positive.</summary>
        public decimal AllowanceCharge { get; set; }
        public decimal TotalAmountBeforeTax { get; set; }
        public decimal VatRate { get; set; }
        public string VatType { get; set; }
        public decimal TotalAmount { get; set; }

        public void ReadFrom(InvoiceLineType line)
        {
            ID = line.ID;
            ItemName = line.Item.Name;
            ItemId = line.Item.SellersItemIdentification?.ID?.Value;
            ItemBarCode = line.Item.SellersItemIdentification?.BarcodeSymbologyID?.Value;
            Quantity = line.InvoicedQuantity.Value;
            Unit = line.InvoicedQuantity.unitCode;
            Price = line.Price.PriceAmount.Value;
            AllowanceCharge = 0M;
            if (line.AllowanceCharge != null)
                AllowanceCharge = line.AllowanceCharge
                    .Select(x => (x?.Amount?.Value ?? 0M) * (x.ChargeIndicator ? 1M : -1M))  // allowance negative, charge positive
                    .Sum();
            TotalAmountBeforeTax = line.LineExtensionAmount.Value;
            VatRate = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.Percent ?? 0M;
            VatType = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.ID;
            decimal vat = Math.Round(TotalAmountBeforeTax * VatRate / 100M, 2, MidpointRounding.AwayFromZero);  // as EInvoiceTools writes it
            TotalAmount = TotalAmountBeforeTax + vat;
        }

        public void ReadFrom(CreditNoteLineType line)
        {
            ID = line.ID;
            ItemName = line.Item.Name;
            ItemId = line.Item.SellersItemIdentification?.ID?.Value;
            ItemBarCode = line.Item.SellersItemIdentification?.BarcodeSymbologyID?.Value;
            Quantity = line.CreditedQuantity.Value;
            Unit = line.CreditedQuantity.unitCode;
            Price = line.Price.PriceAmount.Value;
            AllowanceCharge = 0M;
            if (line.AllowanceCharge != null)
                AllowanceCharge = line.AllowanceCharge
                    .Select(x => (x?.Amount?.Value ?? 0M) * (x.ChargeIndicator ? 1M : -1M))  // allowance negative, charge positive
                    .Sum();
            TotalAmountBeforeTax = line.LineExtensionAmount.Value;
            VatRate = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.Percent ?? 0M;
            VatType = line.Item.ClassifiedTaxCategory.FirstOrDefault()?.ID;
            decimal vat = Math.Round(TotalAmountBeforeTax * VatRate / 100M, 2, MidpointRounding.AwayFromZero);  // as EInvoiceTools writes it
            TotalAmount = TotalAmountBeforeTax + vat;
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
}
