using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using KlonsF.Classes;

namespace KlonsF.Forms
{
    /// <summary>Grid view of the VAT return annex rows (documents per partner), opened from the VAT return and VAT check reports.</summary>
    public partial class Form_PVN_Piel : MyFormBaseF
    {
        public Form_PVN_Piel()
        {
            InitializeComponent();
            CheckMyFontAndColors();
        }

        private void Form_PVN_Piel_Load(object sender, EventArgs e)
        {
        }

    }
}
