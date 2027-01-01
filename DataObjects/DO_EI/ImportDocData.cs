using System;
using NotyfyProp;

namespace DataObjectsEI
{
    /// <summary>
    /// Header of the warehouse document to be made from an e-invoice (Form_EInvoiceImport): the values the user may
    /// have to correct before the document is created. Proposed from the file: date = issue date, SR / NR = the
    /// invoice number split at the first space, type by the kind of e-invoice and of the matched items.
    /// </summary>
    public class ImportDocData : BindableComponent
    {
        /// <summary>Document date (M_DOCS.DT).</summary>
        public DateTime DT { get; set; }
        /// <summary>Series, at most 10 characters.</summary>
        public string SR { get; set; }
        /// <summary>Number, at most 20 characters.</summary>
        public string NR { get; set; }
        /// <summary>Document type (M_DOCTYPES.ID).</summary>
        public int TP { get; set; }
        public DateTime? DUEDATE { get; set; }
        /// <summary>Preceding invoice of a credit note or a final invoice (M_DOCS.CREDDOCDT / CREDDOCSR / CREDDOCNR).</summary>
        public DateTime? CREDDOCDT { get; set; }
        public string CREDDOCSR { get; set; }
        public string CREDDOCNR { get; set; }
    }
}
