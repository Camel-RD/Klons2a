using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NotyfyProp;

namespace DataObjectsFM
{
    /// <summary>
    /// Data object for a MySourceGrid property sheet or a binding form: one property per field, PropertyChanged woven
    /// in by Fody (that is why DataObjects is a separate project). Warehouse settings (FormM_Params).
    /// </summary>
    public class ParamsMData : BindableComponent
    {
        public string _MainnStoreCode { get; set; }
        public int _DecimalsInPrices { get; set; }
        public int _CheckIsGoneOnSturtUp { get; set; }
    }
}
