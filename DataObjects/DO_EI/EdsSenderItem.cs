using System;
using System.ComponentModel;

namespace DataObjectsEI
{
    /// <summary>
    /// One row of the EDS upload list (customer, invoice, EDS id given on upload, status).
    /// </summary>
    public class EdsSenderItem : INotifyPropertyChanged
    {
        public string CustomerName { get; set; }
        public string InvoiceID { get; set; }
        public long? EdsId { get; set; }
        public string Status { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
    }
}
