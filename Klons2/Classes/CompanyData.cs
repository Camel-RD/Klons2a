using System.ComponentModel;
using System.Reflection;
using KlonsLIB.Components;
using DataObjectsA;

namespace KlonsF.Classes
{
    /// <summary>
    /// Company details for the editing form: every property named "_X" is loaded from and saved to PARAMS key X.
    /// </summary>
    public class CompanyData : DataObjectsA.CompanyData
    {
        private KlonsData MyData => KlonsData.St;

        public void LoadData()
        {
            PropertyInfo[] pri = this.GetType().GetProperties();
            foreach (var pr in pri)
            {
                if (!pr.Name.StartsWith("_")) continue;
                var param_name = pr.Name.Substring(1);
                var param_value = MyData.Params.GetParamStr(param_name);
                pr.SetValue(this, param_value, null);
            }
        }

        public void SaveData()
        {
            PropertyInfo[] pri = this.GetType().GetProperties();
            foreach (var pr in pri)
            {
                if (!pr.Name.StartsWith("_")) continue;
                var param_name = pr.Name.Substring(1);
                var param_value = (string)pr.GetValue(this, null);
                MyData.Params.SetParamStr(param_name, param_value);
            }
        }
    }
}
