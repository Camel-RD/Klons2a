using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using System.Xml;
using System.Xml.Linq;
using UblSharp;
using UblSharp.CommonAggregateComponents;
using UblSharp.UnqualifiedDataTypes;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsLIB.Misc;

namespace KlonsM.Classes;

// Converts warehouse invoices and credit notes to UBL e-invoices (UblSharp; Peppol BIS style): parties,
// lines, VAT categories derived from the partner VAT type and rate, totals; GetXML serialises them.
public static class EInvoiceTools
{
    public static decimal Round(decimal val, int k) => Math.Round(val, k, MidpointRounding.AwayFromZero);  // half away from zero, as in the rest of the warehouse module

    /// <summary>
    /// The document's counterparty: the receiving store if it is a Partneris, otherwise the issuing store. With a
    /// "Citi" counterparty this returns our own warehouse (ISSUES.md #M-2).
    /// </summary>
    public static KlonsMDataSet.M_STORESRow GetPartnerType(KlonsMDataSet.M_DOCSRow dr_doc)
    {
        if (dr_doc.XStoreInType == KlonsM.Classes.EStoreType.Partneris)
            return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1;
        else
            return dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1;
    }

    /// <summary>
    /// Builds a UBL 2.1 invoice (Peppol BIS Billing 3.0 / EN 16931): ID = series + number, type 380, buyer reference =
    /// the partner's registration number, our company as supplier, the partner as customer, lines in IDSEQ order, VAT
    /// breakdown and totals. With includeallowance the line price is the list price PRICE0 and the discount is an
    /// allowance (or a charge, if positive); otherwise the price is the net price PRICE. Line amounts are TPRICE; the
    /// totals take the document total SUMM (as calculated by PVNCalc) and subtract the e-invoice's own VAT sum to get
    /// the net total. Without a due date, today is used.
    /// </summary>
    public static InvoiceType ToEInvoice(KlonsMDataSet.M_DOCSRow dr_doc, bool includeallowance)
    {
        bool is_vat_payer = !string.IsNullOrWhiteSpace(MyCompanyData.CompRegNrPVN);
        var partner = GetPartnerType(dr_doc);

        InvoiceType topInvoice = new InvoiceType();
        topInvoice.Xmlns = new XmlSerializerNamespaces(new XmlQualifiedName[]
        {
            new XmlQualifiedName("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"),
            new XmlQualifiedName("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2")
        });

        topInvoice.ID = $"{dr_doc.SR} {dr_doc.NR}".Trim().Zn(); ;
        topInvoice.CustomizationID = "urn:cen.eu:en16931:2017#compliant#urn:fdc:peppol.eu:2017:poacc:billing:3.0";
        topInvoice.ProfileID = "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0";
        topInvoice.IssueDate = dr_doc.DT;
        topInvoice.DueDate = dr_doc.IsDUEDATENull() ? DateTime.Today : dr_doc.DUEDATE;  // Peppol needs a due date or payment terms (BR-CO-25): today when none is set
        // 386 prepayment invoice for an advance invoice, otherwise 380 commercial invoice. A correcting invoice and a final
        // invoice after an advance are both 380 with the preceding invoice reference below; the final one also has
        // PrepaidAmount (M_DOCS.PREPAID) in the totals.
        topInvoice.InvoiceTypeCode = dr_doc.XDocType == EDocType.Avansa_rēķins ? "386" : "380";
        topInvoice.BuyerReference = partner.REGNR;
        topInvoice.DocumentCurrencyCode = "EUR";

        topInvoice.Note = null;

        if (!dr_doc.CREDDOCNR.IsNOE())
        {
            topInvoice.BillingReference = new List<BillingReferenceType>{new()
            {
                InvoiceDocumentReference = new DocumentReferenceType()
                {
                    ID = $"{dr_doc.CREDDOCSR} {dr_doc.CREDDOCNR}".Trim().Zn(),
                    IssueDate = dr_doc.CREDDOCDT
                }
            }};
        }

        topInvoice.AccountingSupplierParty = MakeSupplierParty(is_vat_payer);
        topInvoice.AccountingCustomerParty = MakeCustomerParty(partner);
        topInvoice.PaymentMeans = MakePaymentMeans(partner);
        topInvoice.PaymentTerms = MakePaymentTerms(dr_doc);
        List<VatCategory> vatCategories = new List<VatCategory>();
        topInvoice.InvoiceLine = MakeInvoiceLineList(includeallowance);  // fills vatCategories as a side effect, so it must run before MakeTaxTotal
        topInvoice.TaxTotal = [MakeTaxTotal(vatCategories)];
        topInvoice.LegalMonetaryTotal = MakeMonetaryTotal();



        List<InvoiceLineType> MakeInvoiceLineList(bool includeallowance)
        {
            List<InvoiceLineType> invoiceLineList = new List<InvoiceLineType>();

            int i = 0;
            var drs = dr_doc.GetM_ROWSRows().OrderBy(x => x.IDSEQ).ThenBy(x => x.ID);
            foreach (var line in drs)
            {
                i++;
                var dr_item = line.M_ITEMSRow;
                string currentVatCategory = GetVATCategeoryId(line, is_vat_payer);
                InvoiceLineType invoiceLine = new InvoiceLineType();

                invoiceLine.ID = i.ToString();
                //invoiceLine.ID = line.ID.ToString();
                invoiceLine.Item = MakeItem();
                invoiceLine.Item.ClassifiedTaxCategory = [MakeItemTaxCategory()];
                invoiceLine.InvoicedQuantity = MakeQuantity();
                invoiceLine.Price = MakePrice();
                if (includeallowance)
                    invoiceLine.AllowanceCharge = MakeAllowanceCharge();
                invoiceLine.LineExtensionAmount = MakeAmount();
                MakeVatCategories();

                ItemType MakeItem()
                {
                    ItemType item = new ItemType();
                    item.Name = GetItemName(line);
                    item.SellersItemIdentification = new ItemIdentificationType()
                    {
                        ID = dr_item.BARCODE,
                        //BarcodeSymbologyID = dr_item.BARCODE
                    };
                    return item;
                }

                TaxCategoryType MakeItemTaxCategory()
                {
                    TaxCategoryType taxCategory = new()
                    {
                        ID = currentVatCategory
                    };
                    PercentType percent = null;
                    if (currentVatCategory == "S")
                    {
                        percent = line.M_PVNRATESRow.RATE;
                    }
                    else if (currentVatCategory == "AE" || currentVatCategory == "Z")
                    {
                        percent = 0.0M;
                    }
                    taxCategory.Percent = percent;
                    taxCategory.TaxScheme = new TaxSchemeType
                    {
                        ID = "VAT"
                    };
                    return taxCategory;
                }

                QuantityType MakeQuantity()
                {
                    var InvoicedQuantity = new QuantityType
                    {
                        unitCode = line.M_UNITSRow.CODE2,
                        Value = line.AMOUNT
                    };
                    return InvoicedQuantity;
                }

                PriceType MakePrice()
                {
                    var price = new PriceType
                    {
                        PriceAmount = new AmountType
                        {
                            currencyID = "EUR",
                            Value = includeallowance ? line.PRICE0 : line.PRICE  // list price with the discount as allowance, or the net price
                        }
                    };
                    return price;
                }

                AmountType MakeAmount()
                {
                    var lineExtensionAmount = new AmountType()
                    {
                        currencyID = "EUR",
                        Value = Round(line.TPRICE, 2)
                    };
                    return lineExtensionAmount;
                }

                List<AllowanceChargeType> MakeAllowanceCharge()
                {
                    if (line.DISCOUNT == 0f) return null;

                    var allowanceChargeList = new List<AllowanceChargeType>();
                    AllowanceChargeType allowanceCharge = new AllowanceChargeType();
                    allowanceCharge.AllowanceChargeReasonCode = new CodeType()
                    {
                        Value = line.DISCOUNT > 0f ? "ZZZ" : "95"  // charge: UNCL7161 "mutually defined"; allowance: UNCL5189 95 = discount
                    };
                    allowanceCharge.ChargeIndicator = line.DISCOUNT > 0f;  // DISCOUNT is negative for a discount; positive means a surcharge
                    allowanceCharge.BaseAmount = new AmountType()
                    {
                        currencyID = "EUR",
                        Value = Round(line.AMOUNT * line.PRICE0, 2)
                    };
                    allowanceCharge.MultiplierFactorNumeric = (decimal)Math.Abs(line.DISCOUNT);  // percent, as Peppol expects (20 = 20 %)
                    allowanceCharge.Amount = new AmountType
                    {
                        currencyID = "EUR",
                        Value = Math.Abs(Round(line.TPRICE, 2) - Round(line.AMOUNT * line.PRICE0, 2))
                    };
                    allowanceChargeList.Add(allowanceCharge);

                    return allowanceChargeList;
                }

                void MakeVatCategories()
                {
                    VatCategory vatItem = vatCategories.FirstOrDefault(x =>
                        x.Rate == line.M_PVNRATESRow.RATE && x.Category == currentVatCategory);
                    if (vatItem == null)
                    {
                        vatItem = new VatCategory
                        {
                            Rate = currentVatCategory == "S" ? line.M_PVNRATESRow.RATE : 0M,
                            Category = currentVatCategory
                        };
                        vatCategories.Add(vatItem);
                    }
                    vatItem.Base += line.TPRICE;
                }

                invoiceLineList.Add(invoiceLine);
            }
            return invoiceLineList;
        }



        MonetaryTotalType MakeMonetaryTotal()
        {
            MonetaryTotalType monetaryTotal = new MonetaryTotalType();

            decimal lineExtensionAmount = topInvoice.InvoiceLine.Sum(x =>
                x.LineExtensionAmount == null ? 0M : x.LineExtensionAmount.Value
            );

            monetaryTotal.LineExtensionAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = lineExtensionAmount
            };
            decimal doctotalamount = dr_doc.SUMM;
            decimal totalvatamount = topInvoice?.TaxTotal?.FirstOrDefault()?.TaxAmount?.Value ?? 0M;
            decimal taxExclusiveAmount = Round(doctotalamount - totalvatamount, 2);  // equals the sum of the line amounts only if PVNCalc's VAT equals the e-invoice's per-category VAT
            monetaryTotal.TaxExclusiveAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = taxExclusiveAmount
            };
            monetaryTotal.TaxInclusiveAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = Round(dr_doc.SUMM, 2)
            };
            // advance already paid (final invoice after an advance invoice): BR-CO-16 payable = total with VAT - prepaid
            decimal prepaid = Round(dr_doc.PREPAID, 2);
            if (prepaid != 0M)
            {
                monetaryTotal.PrepaidAmount = new AmountType
                {
                    currencyID = "EUR",
                    Value = prepaid
                };
            }
            monetaryTotal.PayableAmount = new AmountType
            {
                currencyID = "EUR",
                Value = Round(dr_doc.SUMM, 2) - prepaid
            };
            return monetaryTotal;
        }

        return topInvoice;
    }



    /// <summary>
    /// Builds a UBL credit note (type 381) the same way as ToEInvoice, with a billing reference to the original invoice
    /// when the document has one. Peppol: a credit note (381) carries positive quantities and amounts, which reduce what is
    /// owed. Credit notes are entered with negative quantities and totals in the program (and on the printed copy), so
    /// every quantity and amount is exported with the sign flipped (sg); prices stay positive.
    /// </summary>
    public static CreditNoteType ToECreditNote(KlonsMDataSet.M_DOCSRow dr_doc, bool includeallowance)
    {
        bool is_vat_payer = !string.IsNullOrWhiteSpace(MyCompanyData.CompRegNrPVN);
        var partner = GetPartnerType(dr_doc);
        const decimal sg = -1M;  // program sign (negative credit) → credit note sign (positive)

        CreditNoteType topCreditNote = new CreditNoteType();
        topCreditNote.Xmlns = new XmlSerializerNamespaces(new XmlQualifiedName[]
        {
            new XmlQualifiedName("cbc", "urn:oasis:names:specification:ubl:schema:xsd:CommonBasicComponents-2"),
            new XmlQualifiedName("cac", "urn:oasis:names:specification:ubl:schema:xsd:CommonAggregateComponents-2")
        });

        topCreditNote.ID = $"{dr_doc.SR} {dr_doc.NR}".Trim().Zn();
        topCreditNote.CustomizationID = "urn:cen.eu:en16931:2017#compliant#urn:fdc:peppol.eu:2017:poacc:billing:3.0";
        topCreditNote.ProfileID = "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0";
        topCreditNote.IssueDate = dr_doc.DT;
        topCreditNote.CreditNoteTypeCode = "381";
        topCreditNote.BuyerReference = partner.REGNR;
        topCreditNote.DocumentCurrencyCode = "EUR";

        topCreditNote.Note = null;

        if (!dr_doc.CREDDOCNR.IsNOE())
        {
            topCreditNote.BillingReference = new List<BillingReferenceType>{new()
            {
                InvoiceDocumentReference = new DocumentReferenceType()
                {
                    ID = $"{dr_doc.CREDDOCSR} {dr_doc.CREDDOCNR}".Trim().Zn(),
                    IssueDate = dr_doc.CREDDOCDT
                }
            }};
        }

        topCreditNote.AccountingSupplierParty = MakeSupplierParty(is_vat_payer);
        topCreditNote.AccountingCustomerParty = MakeCustomerParty(partner);
        topCreditNote.PaymentMeans = MakePaymentMeans(partner);
        topCreditNote.PaymentTerms = MakePaymentTerms(dr_doc);
        List<VatCategory> vatCategories = new List<VatCategory>();
        topCreditNote.CreditNoteLine = MakeCreditNoteLineList(includeallowance);
        topCreditNote.TaxTotal = [MakeTaxTotal(vatCategories)];
        topCreditNote.LegalMonetaryTotal = MakeMonetaryTotal();



        List<CreditNoteLineType> MakeCreditNoteLineList(bool includeallowance)
        {
            List<CreditNoteLineType> creditNoteLineList = new List<CreditNoteLineType>();

            int i = 0;
            var drs = dr_doc.GetM_ROWSRows().OrderBy(x => x.IDSEQ).ThenBy(x => x.ID);
            foreach (var line in drs)
            {
                i++;
                var dr_item = line.M_ITEMSRow;
                string currentVatCategory = GetVATCategeoryId(line, is_vat_payer);
                CreditNoteLineType creditNoteLine = new CreditNoteLineType();

                creditNoteLine.ID = i.ToString();
                //creditNoteLine.ID = line.ID.ToString();
                creditNoteLine.Item = MakeItem();
                creditNoteLine.Item.ClassifiedTaxCategory = [MakeItemTaxCategory()];
                creditNoteLine.CreditedQuantity = MakeQuantity();
                creditNoteLine.Price = MakePrice();
                if (includeallowance)
                    creditNoteLine.AllowanceCharge = MakeAllowanceCharge();
                creditNoteLine.LineExtensionAmount = MakeAmount();
                MakeVatCategories();

                ItemType MakeItem()
                {
                    ItemType item = new ItemType();
                    item.Name = GetItemName(line);
                    item.SellersItemIdentification = new ItemIdentificationType()
                    {
                        ID = dr_item.BARCODE,
                        //BarcodeSymbologyID = dr_item.BARCODE
                    };
                    return item;
                }

                TaxCategoryType MakeItemTaxCategory()
                {
                    TaxCategoryType taxCategory = new()
                    {
                        ID = currentVatCategory
                    };
                    PercentType percent = null;
                    if (currentVatCategory == "S")
                    {
                        percent = line.M_PVNRATESRow.RATE;
                    }
                    else if (currentVatCategory == "AE" || currentVatCategory == "Z")
                    {
                        percent = 0.0M;
                    }
                    taxCategory.Percent = percent;
                    taxCategory.TaxScheme = new TaxSchemeType
                    {
                        ID = "VAT"
                    };
                    return taxCategory;
                }

                QuantityType MakeQuantity()
                {
                    var InvoicedQuantity = new QuantityType
                    {
                        unitCode = line.M_UNITSRow.CODE2,
                        Value = sg * line.AMOUNT
                    };
                    return InvoicedQuantity;
                }

                PriceType MakePrice()
                {
                    var price = new PriceType
                    {
                        PriceAmount = new AmountType
                        {
                            currencyID = "EUR",
                            Value = includeallowance ? line.PRICE0 : line.PRICE
                        }
                    };
                    return price;
                }

                AmountType MakeAmount()
                {
                    var lineExtensionAmount = new AmountType()
                    {
                        currencyID = "EUR",
                        Value = sg * Round(line.TPRICE, 2)
                    };
                    return lineExtensionAmount;
                }

                List<AllowanceChargeType> MakeAllowanceCharge()
                {
                    if (line.DISCOUNT == 0f) return null;

                    var allowanceChargeList = new List<AllowanceChargeType>();
                    AllowanceChargeType allowanceCharge = new AllowanceChargeType();
                    allowanceCharge.AllowanceChargeReasonCode = line.DISCOUNT > 0f ? "ZZZ" : "95";
                    allowanceCharge.ChargeIndicator = line.DISCOUNT > 0f;
                    allowanceCharge.BaseAmount = new AmountType()
                    {
                        currencyID = "EUR",
                        Value = sg * Round(line.AMOUNT * line.PRICE0, 2)
                    };
                    allowanceCharge.MultiplierFactorNumeric = (decimal)Math.Abs(line.DISCOUNT);
                    allowanceCharge.Amount = new AmountType
                    {
                        currencyID = "EUR",
                        Value = Math.Abs(Round(line.TPRICE, 2) - Round(line.AMOUNT * line.PRICE0, 2))
                    };
                    allowanceChargeList.Add(allowanceCharge);

                    return allowanceChargeList;
                }

                void MakeVatCategories()
                {
                    VatCategory vatItem = vatCategories.FirstOrDefault(x =>
                        x.Rate == line.M_PVNRATESRow.RATE && x.Category == currentVatCategory);
                    if (vatItem == null)
                    {
                        vatItem = new VatCategory
                        {
                            Rate = currentVatCategory == "S" ? line.M_PVNRATESRow.RATE : 0M,
                            Category = currentVatCategory
                        };
                        vatCategories.Add(vatItem);
                    }
                    vatItem.Base += sg * line.TPRICE;
                }

                creditNoteLineList.Add(creditNoteLine);
            }
            return creditNoteLineList;
        }


        MonetaryTotalType MakeMonetaryTotal()
        {
            MonetaryTotalType monetaryTotal = new MonetaryTotalType();

            decimal lineExtensionAmount = topCreditNote.CreditNoteLine.Sum(x =>
                x.LineExtensionAmount == null ? 0M : x.LineExtensionAmount.Value
            );

            monetaryTotal.LineExtensionAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = lineExtensionAmount
            };
            decimal doctotalamount = sg * dr_doc.SUMM;
            decimal totalvatamount = topCreditNote?.TaxTotal?.FirstOrDefault()?.TaxAmount?.Value ?? 0M;
            decimal taxExclusiveAmount = Round(doctotalamount - totalvatamount, 2);
            monetaryTotal.TaxExclusiveAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = taxExclusiveAmount
            };
            monetaryTotal.TaxInclusiveAmount = new AmountType()
            {
                currencyID = "EUR",
                Value = Round(sg * dr_doc.SUMM, 2)
            };
            /*monetaryTotal.PrepaidAmount = new AmountType
            {
                currencyID = "EUR",
                Value = Math.Round(dr_doc.PREPAID.GetValueOrDefault(), 2)
            };*/
            monetaryTotal.PayableAmount = new AmountType
            {
                currencyID = "EUR",
                Value = Round(sg * dr_doc.SUMM, 2)
            };
            return monetaryTotal;
        }

        return topCreditNote;
    }


    /// <summary>
    /// The row's item name, or its alternative item text when one is chosen (as on the printed invoice).
    /// </summary>
    static string GetItemName(KlonsMDataSet.M_ROWSRow dr_row)
    {
        if (dr_row.IsIDITEMTEXTNull()) return dr_row.M_ITEMSRow.NAME;
        var dr_text = KlonsData.St.DataSetKlonsM.M_ITEMS_TEXTS.FindByID(dr_row.IDITEMTEXT);
        return dr_text?.TEXT ?? dr_row.M_ITEMSRow.NAME;
    }

    /// <summary>
    /// Our company as supplier: endpoint = VAT number, or "LV" + registration number, under scheme 9939 (Latvian VAT
    /// numbers); legal entity, postal address (if a street is set, country LV) and, for a VAT payer, the VAT registration.
    /// </summary>
    static SupplierPartyType MakeSupplierParty(bool is_vat_payer)
    {
        SupplierPartyType supplierParty = new SupplierPartyType();
        PartyType party = new PartyType();
        party.EndpointID = new IdentifierType()
        {
            schemeID = "9939",
            Value =
                MyCompanyData.CompRegNrPVN.Zn() ??
                (MyCompanyData.CompRegNr.IsNOE() ? "" : "LV" + MyCompanyData.CompRegNr) ??
                ""
        };

        party.PartyIdentification = new List<PartyIdentificationType>()
            {
                new PartyIdentificationType()
                {
                    ID = MyCompanyData.CompRegNr
                }
            };

        AddressType postalAddress = null;
        if (!MyCompanyData.CompAddrStreet.IsNOE())
        {
            postalAddress = new AddressType()
            {
                StreetName = MyCompanyData.CompAddrStreet,
                CityName = MyCompanyData.CompAddrCity.Zn(),  // Zn: no empty elements (PEPPOL-EN16931-R008)
                PostalZone = MyCompanyData.CompAddrInd.Zn(),
                CountrySubentity = MyCompanyData.CompAddrState.Zn(),
                Country = new CountryType
                {
                    IdentificationCode = "LV"
                }
            };
        }
        party.PostalAddress = postalAddress;

        party.PartyName = new List<PartyNameType>()
            {
                new PartyNameType()
                {
                    Name = MyCompanyData.CompName
                }
            };
        party.PartyLegalEntity = new List<PartyLegalEntityType>()
            {
                new()
                {
                    CompanyID = MyCompanyData.CompRegNr,
                    RegistrationName = MyCompanyData.CompName
                }
            };
        List<PartyTaxSchemeType> partyTaxScheme = null;
        if (is_vat_payer)
        {
            partyTaxScheme = [
                new PartyTaxSchemeType()
                {
                    CompanyID = MyCompanyData.CompRegNrPVN,
                    TaxScheme = new TaxSchemeType() { ID = "VAT" }
                }];
        }
        party.PartyTaxScheme = partyTaxScheme;
        supplierParty.Party = party;

        return supplierParty;
    }

    /// <summary>
    /// The partner as customer: endpoint = its VAT number, or country code + registration number, without dashes;
    /// legal entity, postal address if a street is set, VAT registration if it has a VAT number.
    /// </summary>
    static CustomerPartyType MakeCustomerParty(KlonsMDataSet.M_STORESRow partner)
    {
        CustomerPartyType customerParty = new CustomerPartyType();
        PartyType party = new PartyType();

        var partner_EndpointID = partner.PVNREGNR.Zn();
        partner_EndpointID ??= (partner.IsIDCOUNTRYNull() ? "" :
            partner.M_COUNTRIESRow.CODE2.Nz()) + partner.REGNR.Nz();
        partner_EndpointID = partner_EndpointID.Nz().Replace("-", "");

        party.EndpointID = new IdentifierType()
        {
            schemeID = "9939",
            Value = partner_EndpointID
        };
        party.PartyIdentification = new List<PartyIdentificationType>()
            {
                new PartyIdentificationType()
                {
                    ID = partner.REGNR.Nz()
                }
            };

        AddressType postalAddress = null;
        if (!partner.STREET.IsNOE())
        {
            postalAddress = new()
            {
                StreetName = partner.STREET,
                CityName = partner.CITY.Zn(),  // Zn: no empty elements (PEPPOL-EN16931-R008)
                PostalZone = partner.POSTALCODE.Zn(),
                CountrySubentity = partner.STATE.Zn(),
                Country = new CountryType()
                {
                    IdentificationCode = partner.IsIDCOUNTRYNull() ? "" : partner.M_COUNTRIESRow.CODE2.Nz()
                }
            };
        }

        party.PostalAddress = postalAddress;
        party.PartyName = [new() { Name = partner.NAME }];
        party.PartyLegalEntity = [new PartyLegalEntityType()
            {
                CompanyID = partner.REGNR,
                RegistrationName = partner.NAME
            }];
        List<PartyTaxSchemeType> partyTaxScheme = null;
        if (!partner.PVNREGNR.IsNOE())
        {
            partyTaxScheme = [new PartyTaxSchemeType
                {
                    CompanyID = partner.PVNREGNR,
                    TaxScheme = new TaxSchemeType { ID = "VAT" }
                }];
        }

        party.PartyTaxScheme = partyTaxScheme;
        customerParty.Party = party;
        return customerParty;
    }

    /// <summary>
    /// Payment means with our bank account as payee account and the partner's first bank account as payer account.
    /// </summary>
    static List<PaymentMeansType> MakePaymentMeans(KlonsMDataSet.M_STORESRow partner)
    {
        List<PaymentMeansType> listpaymentmeans = new List<PaymentMeansType>();
        PaymentMeansType paymentMeans = new PaymentMeansType();
        paymentMeans.PaymentMeansCode = new CodeType()
        {
            Value = "96"
        };
        FinancialAccountType payeeFinancialAccount = null;
        if (!MyCompanyData.BankAcc.IsNOE())
        {
            payeeFinancialAccount = new FinancialAccountType()
            {
                ID = MyCompanyData.BankAcc
            };
        }
        paymentMeans.PayeeFinancialAccount = payeeFinancialAccount;
        FinancialAccountType payerFinancialAccount = null;
        var partner_bankacc = partner.GetM_BANKACCOUNTSRows().FirstOrDefault();
        if (partner_bankacc != null && !partner_bankacc.ACCOUNT.IsNOE())
        {
            payerFinancialAccount = new FinancialAccountType()
            {
                ID = partner_bankacc.ACCOUNT
            };
        }
        paymentMeans.PayerFinancialAccount = payerFinancialAccount;
        listpaymentmeans.Add(paymentMeans);
        return listpaymentmeans;
    }

    /// <summary>
    /// The payment type's name as payment terms note, if set.
    /// </summary>
    static List<PaymentTermsType> MakePaymentTerms(KlonsMDataSet.M_DOCSRow dr_doc)
    {
        List<PaymentTermsType> paymentTerms = null;
        if (!dr_doc.IsIDPAYMENTTYPENull())
        {
            paymentTerms = new List<PaymentTermsType>()
            {
                new PaymentTermsType
                {
                    Note = new List<TextType>
                    {
                        new TextType
                        {
                            Value = dr_doc.M_PAYMENTTYPERow.NAME
                        }
                    }
                }
            };
        }
        return paymentTerms;
    }

    /// <summary>
    /// VAT total = sum of the categories' rounded VAT; one subtotal per category and rate.
    /// </summary>
    static TaxTotalType MakeTaxTotal(List<VatCategory> vatCategories)
    {
        TaxTotalType taxTotal = new TaxTotalType();
        taxTotal.TaxAmount = new AmountType()
        {
            currencyID = "EUR",
            Value = vatCategories.Sum(x => Round(x.VAT, 2))
        };
        taxTotal.TaxSubtotal = vatCategories
            .Select(MakeTaxSubtotal)
            .ToList();

        return taxTotal;
    }

    /// <summary>
    /// One VAT subtotal: taxable amount, VAT, category and rate (no rate for "O"), with an exemption reason for E/O
    /// ("Nav apliekams") and AE ("Reverss").
    /// </summary>
    static TaxSubtotalType MakeTaxSubtotal(VatCategory vatitem)
    {
        TaxSubtotalType taxSubtotal = new TaxSubtotalType();
        taxSubtotal.TaxableAmount = new AmountType
        {
            currencyID = "EUR",
            Value = Round(vatitem.Base, 2)
        };
        taxSubtotal.TaxAmount = new AmountType
        {
            currencyID = "EUR",
            Value = vatitem.VAT
        };
        TaxCategoryType taxCategory = new TaxCategoryType();
        List<TextType> taxExemptionReason = null;
        if (vatitem.Category == "E" || vatitem.Category == "O" || vatitem.Category == "AE")
        {
            taxExemptionReason = [new(){
                Value = ((vatitem.Category == "E" || vatitem.Category == "O") ? "Nav apliekams" : "Reverss")}];
        }
        taxCategory.TaxExemptionReason = taxExemptionReason;
        taxCategory.ID = vatitem.Category;
        taxCategory.Percent = null;
        if (vatitem.Category != "O")
        {
            (taxCategory.Percent = new PercentType()).Value = vatitem.Rate;
        }
        taxCategory.TaxScheme = new TaxSchemeType
        {
            ID = "VAT"
        };
        taxSubtotal.TaxCategory = taxCategory;
        return taxSubtotal;
    }

    /// <summary>
    /// Serialises an invoice to XML text.
    /// </summary>
    public static string GetXML(InvoiceType invoice)
    {
        return ToPeppolXml(invoice.ToXDocument());
    }

    /// <summary>
    /// Serialises a credit note to XML text.
    /// </summary>
    public static string GetXML(CreditNoteType creditNote)
    {
        return ToPeppolXml(creditNote.ToXDocument());
    }

    /// <summary>
    /// XML text without empty elements: Peppol rejects any element with no child elements and no text
    /// (PEPPOL-EN16931-R008), and UblSharp writes an empty element for an empty string. A required element that is
    /// dropped this way then shows up in validation as its own missing-field error, which names the actual field.
    /// </summary>
    static string ToPeppolXml(XDocument doc)
    {
        if (doc.Root != null) RemoveEmptyElements(doc.Root);
        return doc.ToString();
    }

    /// <summary>Bottom-up, so a parent left empty by removing its children is removed too (e.g. an empty Country).</summary>
    static void RemoveEmptyElements(XElement element)
    {
        foreach (var child in element.Elements().ToList())
        {
            RemoveEmptyElements(child);
            if (!child.HasElements && string.IsNullOrWhiteSpace(child.Value))
                child.Remove();
        }
    }


    /// <summary>
    /// VAT category of a row (UNCL5305): "O" (outside VAT) when our company is not a VAT payer, "AE" for a reverse
    /// charge rate, "Z" for a 0 % rate, otherwise "S". "E" (exempt) is never produced.
    /// </summary>
    public static string GetVATCategeoryId(KlonsMDataSet.M_ROWSRow dr_row, bool isvatpayer)
    {
        if (!isvatpayer) return "O";
        var dr_pvnrate = dr_row.M_PVNRATESRow;
        if (dr_pvnrate.ISREVERSE == 1) return "AE";
        if (dr_pvnrate.RATE == 0m) return "Z";
        return "S";
    }


    /// <summary>
    /// Accumulates one VAT category and rate: Base = sum of line amounts, VAT = Base × rate rounded to cents (VAT is
    /// calculated on the category total, not per line).
    /// </summary>
    public class VatCategory
    {
        public string Category { get; set; }
        public decimal Base { get; set; }
        public decimal Rate { get; set; }
        public decimal VAT => Round(Base * Rate / 100M, 2);
        public decimal Total => Base + (Category == "S" ? VAT : 0M);

    }

}
