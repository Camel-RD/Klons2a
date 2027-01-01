using System;
using System.ComponentModel;

namespace DataObjectsEI
{
    /// <summary>
    /// One row of the store grid of the e-invoice import form (Form_EInvoiceImport): our store or the partner. Only
    /// IdStore is chosen by the user; the other columns are filled by the form from the M_STORES row (and its bank
    /// account) each time IdStore changes.
    /// </summary>
    public class ImportStoreRow : INotifyPropertyChanged
    {
        public int? IdStoreOur { get; set; }
        public string CodeOur { get; set; }
        public string NameOur { get; set; }
        /// <summary>M_STORES.ID; null while not chosen.</summary>
        public int? IdStore { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string RegNr { get; set; }
        public string VatRegNr { get; set; }
        public string Address { get; set; }
        public string BankAccount { get; set; }

        /// <summary>Empties the columns taken from M_STORES (IdStore is left as it is).</summary>
        public void ClearStoreData()
        {
            Code = null;
            Name = null;
            RegNr = null;
            VatRegNr = null;
            Address = null;
            BankAccount = null;
        }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
