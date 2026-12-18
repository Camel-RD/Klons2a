using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace KlonsLIB.Misc
{
    /// <summary>
    /// Names the property holding the data source that a data-member property refers to (for design-time editors).
    /// </summary>
    public class RelatedDataSourceAttribute : Attribute
    {
        public string DataSourcePorpertyName { get; set; } = null;

        public RelatedDataSourceAttribute(string dataSourcePorpName)
        {
            DataSourcePorpertyName = dataSourcePorpName;
        }
    }

}
