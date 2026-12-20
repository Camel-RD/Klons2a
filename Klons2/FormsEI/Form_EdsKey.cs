using KlonsF.Classes;
using KlonsLIB;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.Classes;
using KlonsM.Classes.EdsEInvoiceAPI;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;

namespace KlonsM.FormsEI
{
    /// <summary>
    /// Imports the EDS API private key file for the current company: encrypts it with the typed password and stores it
    /// with the API certificate id in EInvoiceManagerConfig.xml, one entry per company tax reg. nr.
    /// </summary>
    public partial class Form_EdsKey : MyFormBaseF
    {
        public Form_EdsKey()
        {
            InitializeComponent();
            CheckMyFontAndColors();
        }

        string RegNr => MyData.Params.CompRegNr;

        private void Form_EdsKey_Load(object sender, EventArgs e)
        {
            Text = $"Saglabāt EDS API sertifikātu ({MyData.Params.CompName} {RegNr})";
            var cfg = EInvoiceManagerConfig.Load(MyData.EInvoiceManagerConfigFileName);
            var key = cfg.GetEdsKey(RegNr);
            if (key != null)
                tbKeyId.Text = key.KeyId;
        }

        bool DoSave()
        {
            var keyid = tbKeyId.Text.Trim();
            var keyfile = tbKeyFile.Text.Trim();
            var psw = tbPassword.Text;
            if (EInvoiceManagerConfig.NormalizeRegNr(RegNr) == "")
            {
                MyMainForm.ShowWarning("Uzņēmuma parametros nav norādīts reģistrācijas numurs.");
                return false;
            }
            if (keyid == "")
            {
                MyMainForm.ShowWarning("Jānorāda atslēgas id.");
                return false;
            }
            if (keyfile == "" || !File.Exists(keyfile))
            {
                MyMainForm.ShowWarning("Jānorāda atslēgas fails.");
                return false;
            }
            if (psw.IsNOE())
            {
                MyMainForm.ShowWarning("Jānorāda parole.");
                return false;
            }

            byte[] pkcs8;
            try
            {
                pkcs8 = EdsKeyTools.ReadPrivateKey(keyfile);
            }
            catch (Exception ex)
            {
                MyMainForm.ShowWarning("Neizdevās nolasīt atslēgas failu.\n" + ex.Message);
                return false;
            }
            if (!EdsKeyTools.IsValidRsaPkcs8(pkcs8))
            {
                MyMainForm.ShowWarning("Fails nesatur derīgu PKCS#8 RSA privāto atslēgu.");
                return false;
            }

            var key = new EInvoiceManagerConfig_EdsKey()
            {
                RegNr = RegNr,
                KeyId = keyid,
                SavedAt = DateTime.Now,
            };
            Cursor = Cursors.WaitCursor;
            try
            {
                key.SetPrivateKey(pkcs8, psw);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
            Array.Clear(pkcs8);

            // reload just before saving, so other settings in the file are kept as they are now
            var cfg = EInvoiceManagerConfig.Load(MyData.EInvoiceManagerConfigFileName);
            cfg.SetEdsKey(key);
            if (!cfg.Save(MyData.EInvoiceManagerConfigFileName))
            {
                MyMainForm.ShowWarning("Neizdevās saglabāt iestatījumu failu.");
                return false;
            }
            return true;
        }

        private void tbKeyFile_ButtonClicked(object sender, EventArgs e)
        {
            var fbd = new OpenFileDialog()
            {
                Title = "Norādi EDS API sertifikāta failu.",
            };
            var rt = fbd.ShowDialog(this);
            if (rt != DialogResult.OK) return;
            tbKeyFile.Text = fbd.FileName;
        }

        private void cmSave_Click(object sender, EventArgs e)
        {
            if (!DoSave()) return;
            DialogResult = DialogResult.OK;
            Close();
        }


    }
}
