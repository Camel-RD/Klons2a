using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;
using KlonsF.Classes;
using KlonsF.ClassesF;
using KlonsLIB.Misc;

namespace KlonsF.FormsF_rep
{
    /// <summary>Modal list of the EDS transactions that make up one total in FormRep_EdsTp.</summary>
    public partial class FormRep_EdsTp2 : MyFormBaseF
    {
        public FormRep_EdsTp2()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            dgvRows.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvRows.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders;
        }

        public List<TPTransakcija> Rows;

        public static void ShowModal(List<TPTransakcija> rows)
        {
            var frm = new FormRep_EdsTp2();
            frm.Rows = rows;
            frm.ShowDialog(MyData.MyMainForm);
        }

        private void FormRep_EdsTp2_Load(object sender, EventArgs e)
        {

        }

        private void FormRep_EdsTp2_Shown(object sender, System.EventArgs e)
        {
            dgvRows.DataSource = Rows;
            dgvRows.AutoResizeRows();
        }

    }
}
