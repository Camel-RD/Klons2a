using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Reflection;
using System.Configuration;

namespace Klons2
{
    /// <summary>
    /// Gives the dataset project access to the application settings (connection strings of the table adapters) and a
    /// reflection helper.
    /// </summary>
    public static class GetSettings
    {
        public static PropertyInfo GetProp(this Type type, string propName)
        {
            PropertyInfo prop = null;
            while (type != null)
            {
                prop = type.GetProperty(propName, BindingFlags.Public |
                    BindingFlags.Instance | BindingFlags.Static |
                    BindingFlags.NonPublic);
                if (prop != null) break;

                type = type.BaseType;
            }
            return prop;
        }

        public static ApplicationSettingsBase Settings => KlonsF.Settings.Default;

    }
}
