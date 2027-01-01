using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UblSharp;
using UblSharp.CommonAggregateComponents;
using NotyfyProp;
using UblSharp.UnqualifiedDataTypes;

namespace DataObjectsEI
{
    /// <summary>
    /// E-invoice in a flat form for the e-invoice manager (header, parties, totals, lines), read from a UBL invoice
    /// or credit note.
    /// </summary>
    public class Invoice : BindableComponent
    {
        public Invoice()
        {
            this.Note = string.Empty;
            this.CurrencyCode = "EUR";
            this.SupplierAddressCountry = "LV";
            this.CustomerAddressCountry = "LV";
        }

        /// <summary>
        /// Kind of document for display: "Rēķins", "Avansa rēķins" (386), "Gala rēķins" (has a prepaid amount),
        /// "Koriģējošs rēķins" (384, or 380 with a preceding invoice reference and no prepaid amount), "Kredītrēķins".
        /// </summary>
        public string DocType { get; set; }
        /// <summary>UBL InvoiceTypeCode / CreditNoteTypeCode as in the file (380, 381, 384, 386, ...).</summary>
        public string InvoiceTypeCode { get; set; }
        public string ID { get; set; }
        public DateTime? IssueDate { get; set; }
        public DateTime? DueDate { get; set; }
        public string PayerFinancialAccountID { get; set; }
        public string PayeeFinancialAccountID { get; set; }
        public string Note { get; set; }
        public string BillingReferenceId { get; set; }
        public DateTime? BillingReferenceIssueDate { get; set; }
        public string ContractDocumentReferenceId { get; set; }
        public string OrderReferenceId { get; set; }
        public string CurrencyCode { get; set; }
        public string SupplierName { get; set; }
        public string SupplierAddress { get; set; }
        public string SupplierAddressCountry { get; set; }
        public string SupplierEndpointID { get; set; }
        /// <summary>Supplier's registration number, see GetPartyRegNr.</summary>
        public string SupplierID { get; set; }
        /// <summary>Supplier's VAT number (PartyTaxScheme with TaxScheme VAT, BT-31).</summary>
        public string SupplierVatID { get; set; }
        public string CustomerName { get; set; }
        public string CustomerAddress { get; set; }
        public string CustomerAddressCountry { get; set; }
        public string CustomerEndpointID { get; set; }
        /// <summary>Customer's registration number, see GetPartyRegNr.</summary>
        public string CustomerID { get; set; }
        /// <summary>Customer's VAT number (PartyTaxScheme with TaxScheme VAT, BT-48).</summary>
        public string CustomerVatID { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal TotalAmountBeforeTax { get; set; }
        /// <summary>Sum of document-level allowances (BT-107); 0 when the document has none. Already deducted in TotalAmountBeforeTax.</summary>
        public decimal AllowanceTotalAmount { get; set; }
        /// <summary>Sum of document-level charges (BT-108); 0 when the document has none. Already added in TotalAmountBeforeTax.</summary>
        public decimal ChargeTotalAmount { get; set; }
        /// <summary>
        /// Amount already paid, e.g. the advance on a final invoice (BT-113); 0 when the document has none. Already
        /// deducted in TotalAmountPayable (BR-CO-16: payable = total with VAT - prepaid + rounding).
        /// </summary>
        public decimal PrepaidAmount { get; set; }
        /// <summary>
        /// Sum of the line net amounts (BT-106), before document-level allowances and charges and before VAT; line
        /// allowances and charges are already in it. Calculated: TotalAmountBeforeTax + allowances - charges (BR-CO-13).
        /// </summary>
        public decimal TotalAmountLines => TotalAmountBeforeTax + AllowanceTotalAmount - ChargeTotalAmount;
        public decimal TotalAmountTax { get; set; }
        public decimal TotalAmountPayable { get; set; }
        public BindingList<InvoiceLine> InvoiceLines { get; private set; } = new();
        /// <summary>
        /// Document-level allowances (BG-20) and charges (BG-21), each with its VAT category and rate: they change the
        /// taxable amount of that category. Their sums are AllowanceTotalAmount and ChargeTotalAmount.
        /// </summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<InvoiceAllowance> DocAllowances { get; private set; } = new();
        /// <summary>
        /// VAT breakdown of the file (BG-23), one entry per VAT category and rate: the taxable amount (that category's
        /// line amounts - document-level allowances + charges) and the VAT calculated on it.
        /// </summary>
        [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public List<InvoiceVatSubtotal> VatSubtotals { get; private set; } = new();

        public void ReadFrom(InvoiceType invoice)
        {
            InvoiceTypeCode = invoice.@__InvoiceTypeCode?.Value?.Trim();
            ID = invoice.ID;
            IssueDate = invoice.IssueDate;
            DueDate = FromDateType(invoice.DueDate);
            Note = invoice.Note.Any() ?
                invoice.Note.Select(x => x.Value).Aggregate((x1, x2) => x1 + "; " + x2) :
                null;
            CurrencyCode = invoice.DocumentCurrencyCode.Value;

            BillingReferenceId = invoice.BillingReference?.FirstOrDefault()?.InvoiceDocumentReference?.ID?.Value;
            BillingReferenceIssueDate = FromDateType(invoice.BillingReference?.FirstOrDefault()?.InvoiceDocumentReference?.IssueDate);

            ContractDocumentReferenceId = invoice.ContractDocumentReference?.FirstOrDefault()?.ID?.Value;
            OrderReferenceId = invoice.OrderReference?.ID?.Value;

            var paymentMeans = invoice.PaymentMeans?.FirstOrDefault();
            PayeeFinancialAccountID = paymentMeans?.PayeeFinancialAccount?.ID?.Value;
            PayerFinancialAccountID = paymentMeans?.PayerFinancialAccount?.ID?.Value;
            if (PayerFinancialAccountID is null)
                PayerFinancialAccountID = paymentMeans?.PaymentMandate?.PayerFinancialAccount?.ID?.Value;

            SupplierName = GetPartyName(invoice.AccountingSupplierParty?.Party);
            SupplierID = GetPartyRegNr(invoice.AccountingSupplierParty?.Party);
            SupplierVatID = GetPartyVatID(invoice.AccountingSupplierParty?.Party);
            SupplierEndpointID = invoice.AccountingSupplierParty.Party.EndpointID.Value;
            var address = invoice.AccountingSupplierParty?.Party?.PostalAddress;
            SupplierAddress = FormatAddress(address);
            SupplierAddressCountry = address?.Country?.IdentificationCode?.Value ?? SupplierAddressCountry;

            CustomerName = GetPartyName(invoice.AccountingCustomerParty?.Party);
            CustomerID = GetPartyRegNr(invoice.AccountingCustomerParty?.Party);
            CustomerVatID = GetPartyVatID(invoice.AccountingCustomerParty?.Party);
            CustomerEndpointID = invoice.AccountingCustomerParty.Party.EndpointID.Value;
            address = invoice.AccountingCustomerParty?.Party?.PostalAddress;
            CustomerAddress = FormatAddress(address);
            CustomerAddressCountry = address?.Country?.IdentificationCode?.Value ?? CustomerAddressCountry;

            TotalAmount = invoice.LegalMonetaryTotal.TaxInclusiveAmount.Value;
            TotalAmountBeforeTax = invoice.LegalMonetaryTotal.TaxExclusiveAmount.Value;
            // the backing fields: UblSharp's property getters would add the missing element to the document
            AllowanceTotalAmount = invoice.LegalMonetaryTotal.@__AllowanceTotalAmount?.Value ?? 0M;
            ChargeTotalAmount = invoice.LegalMonetaryTotal.@__ChargeTotalAmount?.Value ?? 0M;
            PrepaidAmount = invoice.LegalMonetaryTotal.@__PrepaidAmount?.Value ?? 0M;
            DocType = GetInvoiceDocType(InvoiceTypeCode, BillingReferenceId, PrepaidAmount);
            TotalAmountTax = TotalAmount - TotalAmountBeforeTax;
            TotalAmountPayable = invoice.LegalMonetaryTotal.PayableAmount.Value;

            ReadDocAllowances(invoice.AllowanceCharge);
            ReadVatSubtotals(invoice.TaxTotal);

            var lines = invoice.InvoiceLine.Select(x => new InvoiceLine(x)).ToList();
            InvoiceLines.Clear();
            foreach (var line in lines)
                InvoiceLines.Add(line);
        }


        public void ReadFrom(CreditNoteType creditnote)
        {
            DocType = "Kredītrēķins";
            InvoiceTypeCode = creditnote.@__CreditNoteTypeCode?.Value?.Trim();
            ID = creditnote.ID;
            IssueDate = creditnote.IssueDate;
            Note = creditnote.Note.Any() ?
                creditnote.Note.Select(x => x.Value).Aggregate((x1, x2) => x1 + "; " + x2) :
                null;
            CurrencyCode = creditnote.DocumentCurrencyCode.Value;

            BillingReferenceId = creditnote.BillingReference?.FirstOrDefault()?.InvoiceDocumentReference?.ID?.Value;
            BillingReferenceIssueDate = FromDateType(creditnote.BillingReference?.FirstOrDefault()?.InvoiceDocumentReference?.IssueDate);

            ContractDocumentReferenceId = creditnote.ContractDocumentReference?.FirstOrDefault()?.ID?.Value;
            OrderReferenceId = creditnote.OrderReference?.ID?.Value;

            var paymentMeans = creditnote.PaymentMeans?.FirstOrDefault();
            PayeeFinancialAccountID = paymentMeans?.PayeeFinancialAccount?.ID?.Value;
            PayerFinancialAccountID = paymentMeans?.PayerFinancialAccount?.ID?.Value;
            if (PayerFinancialAccountID is null)
                PayerFinancialAccountID = paymentMeans?.PaymentMandate?.PayerFinancialAccount?.ID?.Value;

            SupplierName = GetPartyName(creditnote.AccountingSupplierParty?.Party);
            SupplierID = GetPartyRegNr(creditnote.AccountingSupplierParty?.Party);
            SupplierVatID = GetPartyVatID(creditnote.AccountingSupplierParty?.Party);
            SupplierEndpointID = creditnote.AccountingSupplierParty.Party.EndpointID.Value;
            var address = creditnote.AccountingSupplierParty?.Party?.PostalAddress;
            SupplierAddress = FormatAddress(address);
            SupplierAddressCountry = address?.Country?.IdentificationCode?.Value ?? SupplierAddressCountry;

            CustomerName = GetPartyName(creditnote.AccountingCustomerParty?.Party);
            CustomerID = GetPartyRegNr(creditnote.AccountingCustomerParty?.Party);
            CustomerVatID = GetPartyVatID(creditnote.AccountingCustomerParty?.Party);
            CustomerEndpointID = creditnote.AccountingCustomerParty.Party.EndpointID.Value;
            address = creditnote.AccountingCustomerParty?.Party?.PostalAddress;
            CustomerAddress = FormatAddress(address);
            CustomerAddressCountry = address?.Country?.IdentificationCode?.Value ?? CustomerAddressCountry;

            TotalAmount = creditnote.LegalMonetaryTotal.TaxInclusiveAmount.Value;
            TotalAmountBeforeTax = creditnote.LegalMonetaryTotal.TaxExclusiveAmount.Value;
            AllowanceTotalAmount = creditnote.LegalMonetaryTotal.@__AllowanceTotalAmount?.Value ?? 0M;
            ChargeTotalAmount = creditnote.LegalMonetaryTotal.@__ChargeTotalAmount?.Value ?? 0M;
            PrepaidAmount = creditnote.LegalMonetaryTotal.@__PrepaidAmount?.Value ?? 0M;
            TotalAmountTax = TotalAmount - TotalAmountBeforeTax;
            TotalAmountPayable = creditnote.LegalMonetaryTotal.PayableAmount.Value;

            ReadDocAllowances(creditnote.AllowanceCharge);
            ReadVatSubtotals(creditnote.TaxTotal);

            var lines = creditnote.CreditNoteLine.Select(x => new InvoiceLine(x)).ToList();
            InvoiceLines.Clear();
            foreach (var line in lines)
                InvoiceLines.Add(line);
        }

        public void ReadFrom(InvoiceView invoice)
        {
            DocType = invoice.DocType;
            InvoiceTypeCode = invoice.InvoiceTypeCode;
            ID = invoice.ID;
            IssueDate = invoice.IssueDate;
            DueDate = invoice.DueDate;
            Note = invoice.Note;
            CurrencyCode = invoice.CurrencyCode;

            BillingReferenceId = invoice.BillingReferenceId;
            BillingReferenceIssueDate = invoice.BillingReferenceIssueDate;

            ContractDocumentReferenceId = invoice.ContractDocumentReferenceId;
            OrderReferenceId = invoice.OrderReferenceId;

            PayerFinancialAccountID = invoice.PayerFinancialAccountID;
            PayeeFinancialAccountID = invoice.PayeeFinancialAccountID;

            SupplierName = invoice.SupplierName;
            SupplierID = invoice.SupplierID;
            SupplierVatID = invoice.SupplierVatID;
            SupplierEndpointID = invoice.SupplierEndpointID;
            SupplierAddress = invoice.SupplierAddress;
            SupplierAddressCountry = invoice.SupplierAddressCountry;

            CustomerName = invoice.CustomerName;
            CustomerID = invoice.CustomerID;
            CustomerVatID = invoice.CustomerVatID;
            CustomerEndpointID = invoice.CustomerEndpointID;
            CustomerAddress = invoice.CustomerAddress;
            CustomerAddressCountry = invoice.CustomerAddressCountry;

            TotalAmount = invoice.TotalAmount;
            TotalAmountBeforeTax = invoice.TotalAmountBeforeTax;
            AllowanceTotalAmount = invoice.AllowanceTotalAmount;
            ChargeTotalAmount = invoice.ChargeTotalAmount;
            PrepaidAmount = invoice.PrepaidAmount;
            TotalAmountTax = invoice.TotalAmountTax;
            TotalAmountPayable = invoice.TotalAmountPayable;

            InvoiceLines.Clear();
            foreach (var line in invoice.InvoiceLines)
                InvoiceLines.Add(line);

            DocAllowances.Clear();
            DocAllowances.AddRange(invoice.DocAllowances);
            VatSubtotals.Clear();
            VatSubtotals.AddRange(invoice.VatSubtotals);
        }

        /// <summary>
        /// Reads the document-level allowances and charges (cac:AllowanceCharge of the document, not of the lines).
        /// </summary>
        void ReadDocAllowances(List<AllowanceChargeType> list)
        {
            DocAllowances.Clear();
            if (list == null) return;
            foreach (var x in list)
            {
                if (x == null) continue;
                var taxcategory = x.TaxCategory?.FirstOrDefault();
                var reasons = (x.AllowanceChargeReason ?? new())
                    .Select(r => r?.Value)
                    .Where(r => !string.IsNullOrWhiteSpace(r))
                    .Select(r => r.Trim())
                    .ToList();
                var item = new InvoiceAllowance()
                {
                    IsCharge = x.ChargeIndicator,
                    Amount = x.Amount?.Value ?? 0M,
                    VatCategory = taxcategory?.ID,
                    VatRate = taxcategory?.Percent ?? 0M,
                    Reason = reasons.Count == 0 ? null : string.Join("; ", reasons)
                };
                if (string.IsNullOrWhiteSpace(item.VatCategory)) item.VatCategory = null;
                else item.VatCategory = item.VatCategory.Trim();
                DocAllowances.Add(item);
            }
        }

        /// <summary>
        /// Reads the VAT breakdown: the subtotals of the first cac:TaxTotal that has any (a second TaxTotal, in the tax
        /// accounting currency, has none).
        /// </summary>
        void ReadVatSubtotals(List<TaxTotalType> list)
        {
            VatSubtotals.Clear();
            if (list == null) return;
            var subtotals = list
                .Where(x => x?.TaxSubtotal != null && x.TaxSubtotal.Count > 0)
                .Select(x => x.TaxSubtotal)
                .FirstOrDefault();
            if (subtotals == null) return;
            foreach (var x in subtotals)
            {
                if (x == null) continue;
                var taxcategory = x.TaxCategory;
                var item = new InvoiceVatSubtotal()
                {
                    TaxableAmount = x.TaxableAmount?.Value ?? 0M,
                    TaxAmount = x.TaxAmount?.Value ?? 0M,
                    VatCategory = taxcategory?.ID,
                    VatRate = taxcategory?.Percent ?? 0M
                };
                if (string.IsNullOrWhiteSpace(item.VatCategory)) item.VatCategory = null;
                else item.VatCategory = item.VatCategory.Trim();
                VatSubtotals.Add(item);
            }
        }

        /// <summary>
        /// Display kind of a UBL invoice. 380 is used both for a correcting invoice and for a final invoice after an
        /// advance, both with a preceding invoice reference; only the final invoice deducts a prepaid amount.
        /// </summary>
        public static string GetInvoiceDocType(string typecode, string billingreferenceid, decimal prepaidamount)
        {
            if (typecode == "386") return "Avansa rēķins";
            if (prepaidamount != 0M) return "Gala rēķins";
            if (typecode == "384") return "Koriģējošs rēķins";
            if (!string.IsNullOrEmpty(billingreferenceid)) return "Koriģējošs rēķins";
            return "Rēķins";
        }

        static DateTime? FromDateType(DateType dt)
        {
            if (dt is null) return null;
            return dt.Value.LocalDateTime;
        }

        /// <summary>
        /// Name of a party. UBL / Peppol can give it in several places; the first non-empty one is used:
        /// PartyName/Name (trading name, BT-28 / BT-45), PartyLegalEntity/RegistrationName (legal name, BT-27 / BT-44,
        /// mandatory in Peppol), PartyTaxScheme/RegistrationName. Missing lists and elements give null, not an error.
        /// </summary>
        static string GetPartyName(PartyType party)
        {
            if (party == null) return null;
            string[] names =
            [
                party.PartyName?.Select(x => x?.Name?.Value).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                party.PartyLegalEntity?.Select(x => x?.RegistrationName?.Value).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
                party.PartyTaxScheme?.Select(x => x?.RegistrationName?.Value).FirstOrDefault(x => !string.IsNullOrWhiteSpace(x)),
            ];
            return names.FirstOrDefault(x => !string.IsNullOrWhiteSpace(x))?.Trim();
        }

        static string FirstNonEmpty(IEnumerable<string> values) =>
            values?.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).FirstOrDefault();

        /// <summary>
        /// Registration number of a party: PartyLegalEntity/CompanyID (legal registration identifier, BT-30 / BT-47),
        /// else PartyIdentification/ID (party identifier, BT-29 / BT-46). Not the VAT number (see GetPartyVatID) nor the
        /// EndpointID. Our own e-invoices (EInvoiceTools) write the registration number in both places.
        /// </summary>
        static string GetPartyRegNr(PartyType party)
        {
            if (party == null) return null;
            return FirstNonEmpty(party.PartyLegalEntity?.Select(x => x?.CompanyID?.Value)) ??
                FirstNonEmpty(party.PartyIdentification?.Select(x => x?.ID?.Value));
        }

        /// <summary>VAT number of a party: PartyTaxScheme/CompanyID of the scheme with TaxScheme/ID = VAT.</summary>
        static string GetPartyVatID(PartyType party) =>
            FirstNonEmpty(party?.PartyTaxScheme?
                .Where(x => string.Equals(x?.TaxScheme?.ID?.Value?.Trim(), "VAT", StringComparison.OrdinalIgnoreCase))
                .Select(x => x.CompanyID?.Value));

        /// <summary>
        /// Address as one line: the structured parts (street, additional street, city, region, postal code) when there
        /// are any, else the free-text AddressLine/Line lines; null when there is no address.
        /// </summary>
        static string FormatAddress(AddressType address)
        {
            if (address == null) return null;
            string[] parts = [address.StreetName?.Value, address.AdditionalStreetName?.Value, address.CityName?.Value,
                address.CountrySubentity?.Value, address.PostalZone?.Value];
            var list = parts
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim())
                .ToList();
            if (list.Count == 0)
            {
                list = (address.AddressLine ?? new())
                    .Select(x => x?.Line?.Value)
                    .Where(x => !string.IsNullOrWhiteSpace(x))
                    .Select(x => x.Trim())
                    .ToList();
            }
            if (list.Count == 0) return null;
            return string.Join(", ", list);
        }
    }

    /// <summary>A document-level allowance or charge of an e-invoice (BG-20 / BG-21).</summary>
    public class InvoiceAllowance
    {
        /// <summary>True = a charge (added), false = an allowance (deducted).</summary>
        public bool IsCharge { get; set; }
        /// <summary>Amount without VAT as in the file, positive.</summary>
        public decimal Amount { get; set; }
        /// <summary>VAT category code (S, AE, Z, E, O, ...).</summary>
        public string VatCategory { get; set; }
        /// <summary>VAT percent; 0 when the file gives none.</summary>
        public decimal VatRate { get; set; }
        public string Reason { get; set; }
        /// <summary>Amount with its sign: a charge positive, an allowance negative.</summary>
        public decimal SignedAmount => IsCharge ? Amount : -Amount;
    }

    /// <summary>One entry of the VAT breakdown of an e-invoice (BG-23): a VAT category and rate with its taxable amount and VAT.</summary>
    public class InvoiceVatSubtotal
    {
        public string VatCategory { get; set; }
        public decimal VatRate { get; set; }
        public decimal TaxableAmount { get; set; }
        public decimal TaxAmount { get; set; }
    }
}
