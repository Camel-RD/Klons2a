using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using KlonsF.Classes;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;

namespace KlonsM.FormsEI
{
    /// <summary>
    /// Chooses the target folder when the e-invoice manager moves the selected files to another folder (it must differ
    /// from the current one). The folders are the subfolders of the e-invoice folder at any depth, shown as in the
    /// manager (EInvoiceFolderList); the result is the folder's path relative to the e-invoice folder.
    /// </summary>
    public partial class Form_SelectFolder : MyFormBaseF
    {
        public Form_SelectFolder()
        {
            SetupMenuRenderer();
            InitializeComponent();
            CheckMyFontAndColors();
            EInvoiceFolderList.SetupCombo(cbInvoiceFolder);
        }

        public string SelectedFolder = null;
        public string CurrentFolder = null;

        private void Form_SelectFolder_Load(object sender, EventArgs e)
        {

        }

        public static string SelectFolder(string currentfolder, IEnumerable<EInvoiceFolderItem> folders, int count_selectedfiles)
        {
            var frm = new Form_SelectFolder();
            frm.CurrentFolder = currentfolder;
            EInvoiceFolderList.FillCombo(frm.cbInvoiceFolder, folders);
            frm.label2.Text = $"Norādi mapi uz kuru pārvietot {count_selectedfiles} failus no mapes [{currentfolder}]";
            var rt = frm.ShowDialog();
            if (rt != DialogResult.OK) return null;
            return frm.SelectedFolder;
        }

        /// <summary>
        /// The drop-down list is opening: refresh the subfolders and their file counts from the e-invoice folder.
        /// </summary>
        private void cbInvoiceFolder_DropDown(object sender, EventArgs e)
        {
            var folder = MyData.Params.EInvoiceFolder;
            if (folder.IsNOE() || !System.IO.Directory.Exists(folder)) return;
            EInvoiceFolderList.RefreshCombo(cbInvoiceFolder, folder);
        }

        private void cmOk_Click(object sender, EventArgs e)
        {
            var folder = (cbInvoiceFolder.SelectedItem as EInvoiceFolderItem)?.RelativePath;
            if (folder == null)
            {
                MyData.MyMainForm.ShowWarning("Nav norādīta mape.",owner: this);
                return;
            }
            if (string.Equals(folder, CurrentFolder, StringComparison.OrdinalIgnoreCase))
            {
                MyData.MyMainForm.ShowWarning("Jāizvēlas mapi, kas atšķiras no pašreizējās.", owner: this);
                return;
            }
            SelectedFolder = folder;
            DialogResult = DialogResult.OK;
        }

        private void cmCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
        }
    }
}
