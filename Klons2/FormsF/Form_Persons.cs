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
using KlonsF.DataSets;
using KlonsLIB.Components;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using KlonsM.Classes;
using KlonsM.FormsM;

namespace KlonsF.Forms
{
    /// <summary>
    /// Business partners (F_PERSONS): short code CLID used in documents, name, registration and VAT numbers,
    /// legal form, address, bank. Inactive partners (ACT = 0) can be hidden. Editor and picker.
    /// </summary>
    public partial class Form_Persons : MyFormBaseF
    {
        public Form_Persons()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            cbAct.SelectedIndex = 0;
            CheckFilter();
        }

        public static string GetClId(string clid)
        {
            var fm = new Form_Persons();
            //fm.tbCode.Text = code;
            fm.SelectedValue = clid;
            fm.StartPosition = FormStartPosition.CenterParent;
            fm.FindPerson(clid);
            var ret = fm.ShowMyDialogModal();
            if (ret != DialogResult.OK) return null;
            return fm.SelectedValue;
        }

        private void FormPersons_Load(object sender, EventArgs e)
        {
            CheckSave();
            if (!SelectedValue.IsNOE())
                FindPerson(SelectedValue);

        }
        private void FormPersons_Shown(object sender, EventArgs e)
        {
            dgvPersons.DataSource = bsPersons;
        }

        public void FindPerson(string clid)
        {
            if (bsPersons.Count == 0) return;
            if (clid.IsNOE()) return;
            for (int i = 0; i < bsPersons.Count; i++)
            {
                var dr = (bsPersons[i] as DataRowView).Row as klonsDataSet.PersonsRow;
                if (dr.ClId == clid)
                {
                    bsPersons.Position = i;
                    return;
                }
            }
        }

        /// <summary>
        /// Text for a DataView LIKE pattern: apostrophes doubled, the wildcard and bracket characters * % [ ] taken
        /// literally (wrapped in brackets), so a name like O'Brien can be searched.
        /// </summary>
        private static string EscapeLike(string s)
        {
            var sb = new System.Text.StringBuilder(s.Length + 8);
            foreach (var c in s)
            {
                if (c == '\'') sb.Append("''");
                else if (c == '*' || c == '%' || c == '[' || c == ']') sb.Append('[').Append(c).Append(']');
                else sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Client-side filter on name / registration number (substring) and the active flag.
        /// </summary>
        private void CheckFilter()
        {
            string fs = "", s1 = "", s2 = "", s = tbSearch.Text;
            int k = cbAct.SelectedIndex;
            if (s == "" && k == 0)
            {
                bsPersons.RemoveFilter();
            }
            else
            {
                if (k == 1)
                    s1 = "ACT = 1";
                if (s != "")
                    s2 = string.Format("(Name LIKE '*{0}*' OR RegNr LIKE '*{0}*')", EscapeLike(s));
                if (s1 != "" && s2 != "")
                    fs = s1 + " AND " + s2;
                else
                    fs = s1 + s2;
                bsPersons.Filter = fs;
            }
        }

        private void tbSearch_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Return)
            {
                CheckFilter();
            }
            if (e.KeyChar == (char)Keys.Escape)
            {
                tbSearch.Text = null;
                CheckFilter();
                e.Handled = true;
            }
        }

        private void tbClid_Enter(object sender, EventArgs e)
        {
            tbClid.SelectAll();
        }

        private void tbSearch_Enter(object sender, EventArgs e)
        {
            tbSearch.SelectAll();
        }

        private void dgvPersons_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Return)
            {
                SelectCurrent();
                e.Handled = true;
            }
        }

        private void tbClid_RowSelectedEvent(object sender, RowSelectedEventArgs e)
        {
            SetSelectedValue(e.Value);
        }

        private void SelectCurrent()
        {
            if (dgvPersons.CurrentRow == null || dgvPersons.CurrentRow.IsNewRow) return;
            string clid = dgvPersons.CurrentRow.Cells[0].Value.AsString();
            if (!dgvPersons.EndEdit()) return;
            if (!SaveData()) return;
            if (!this.IsMyDialog) return;
            SetSelectedValue(clid);
        }

        private void dgvPersons_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            SelectCurrent();
        }

        private void dgvPersons_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Escape)
            {
                SetSelectedValue(null);
            }
        }

        private void bnavPersons_ItemDeleting(object sender, CancelEventArgs e)
        {
            e.Cancel = !AskCanDelete();
        }

        private void dgvPersons_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            if (e.Row.IsNewRow || !AskCanDelete()) e.Cancel = true;
        }

        private void dgvPersons_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                dgvPersons.MoveToNewRow();
                e.Handled = true;
            }
            if (e.Control && e.KeyCode == Keys.Delete)
            {
                bnavPersons.DeleteCurrent();
                e.Handled = true;
            }
        }

        private void cbAct_SelectedIndexChanged(object sender, EventArgs e)
        {
            CheckFilter();
        }

        private void dgvPersons_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex == dgvPersons.NewRowIndex) return;

            var dr = dgvPersons.GetDataRow(e.RowIndex) as klonsDataSet.PersonsRow;
            if (dr == null) return;

            if (e.ColumnIndex == dgcBankId.Index)
            {
                string s = dgvPersons.CurrentRow.Cells[dgcBankId.Index].Value.AsString();
                dr.Bank = DataTasksF.GetBankName(s);
                dgvPersons.InvalidateRow(e.RowIndex);
            }
            else if (e.ColumnIndex == dgcRegNr.Index)
            {
                string s = dgvPersons.CurrentRow.Cells[dgcRegNr.Index].Value.AsString();
                if (!string.IsNullOrEmpty(s) && s.Length == 11)
                {
                    dr.PVNRegNr = "LV" + s;
                    dgvPersons.InvalidateRow(e.RowIndex);
                }
            }
        }


        private void SetSaveButton(bool red)
        {
            bnavPersons.SetSaveButton(tsbSave, red);
        }

        public override bool SaveData()
        {
            if (!dgvPersons.EndEditX()) return false;
            var ret = bsPersons.SaveTable();
            CheckSave();
            return ret != EBsSaveResult.Error;
        }

        private void CheckSave()
        {
            SetSaveButton(bsPersons.HasChanges());
        }


        private void tsbSave_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        private void dgvPersons_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        private void bsPersons_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            SetSaveButton(bsPersons.HasChanges());
        }

        private void button1_Click(object sender, EventArgs e)
        {
            dgvPersons.DataSource = null;
            var table = MyData.DataSetKlonsF.Persons;
            for (int i = 130002; i < 200000; i++)
            {
                var new_dr = table.NewPersonsRow();
                new_dr.ClId = $"client {i:000000}";
                new_dr.Name  = $"Client {i:000000}";
                table.AddPersonsRow(new_dr);
                if (i % 10000 == 0)
                    bsPersons.SaveTable();
            }
            bsPersons.SaveTable();
            dgvPersons.DataSource = bsPersons;
        }
    }
}
