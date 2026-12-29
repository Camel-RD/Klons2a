using Refit;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace KlonsF
{
    /// <summary>
    /// Program entry point: DPI mode, default font (Microsoft Sans Serif 10), culture lv-LV with "." as decimal and a
    /// space as group separator (exits if that fails), then the main window Form_Main.
    /// </summary>
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            //SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetDefaultFont(new Font(new FontFamily("Microsoft Sans Serif"), 10f));
            if (!AdjustCurrentCulture()) return;
            ReflectionSupport.EnsureRegistered();
            Application.Run(new Form_Main());
        }

        /// <summary>
        /// Switches the process to Latvian culture (dates dd.mm.yyyy, Latvian sorting and month names) but
        /// forces '.' as the decimal separator and a space as the group separator. Amounts are typed, parsed
        /// and exported with '.', and much parsing code (Utils.StringToDate, decimal.Parse) relies on this
        /// culture being set process-wide before any form is created.
        /// </summary>
        /// <returns>false if the culture is not available; the application then exits.</returns>
        static bool AdjustCurrentCulture()
        {
            try
            {
                var ci_lv = new CultureInfo("lv-LV", true);
                ci_lv.NumberFormat.NumberDecimalSeparator = ".";
                ci_lv.NumberFormat.NumberGroupSeparator = " ";
                CultureInfo.CurrentCulture = ci_lv;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Neizdevās nomainīt reģionālos iestatijumus uz 'lv-LV'.", "kļūda",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            return true;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();
    }
}
