using KlonsChatAdmin;
using Refit;
using System;
using System.Windows.Forms;

namespace KlonsChatAdmin
{
    /// <summary>
    /// Entry point of the support app (Form_Admin).
    /// </summary>
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            Application.SetHighDpiMode(HighDpiMode.SystemAware);
            ApplicationConfiguration.Initialize();
            Application.SetColorMode(SystemColorMode.Dark);
            ReflectionSupport.EnsureRegistered();
            Application.Run(new Form_Admin());
        }
    }
}