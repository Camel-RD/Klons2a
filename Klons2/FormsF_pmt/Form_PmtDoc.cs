using EInvoiceLib;
using java.time;
using KlonsA.Forms;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsF.Forms;
using KlonsLIB.Components;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using KlonsM.FormsM;
using MathNet.Numerics;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Xml;
using UblSharp.CommonAggregateComponents;

namespace KlonsF.FormsF_pmt
{
    /// <summary>
    /// One payment-order batch: payer account, type (TP = 1 → salary payments, category purpose SALA) and the
    /// transfers (F_PMT_TRFTRX: payee partner, amount, payment details). Payee name, IBAN and bank come from the
    /// partner list at export time. <see cref="ExportPMT"/> validates, numbers and writes the XML file.
    /// </summary>
    public partial class Form_PmtDoc : MyFormBaseF, IMyDgvTextboxEditingControlEvents2
    {
        /// <summary>
        /// Standard form setup.
        /// </summary>
        public Form_PmtDoc()
        {
            InitializeComponent();
            CheckMyFontAndColors();
        }

        /// <summary>
        /// Moves to a loaded batch by ID. Not used (SelectDoc filters instead).
        /// </summary>
        public bool FindDoc(int iddoc)
        {
            if (bsDocs.Count == 0) return false;
            for (int i = 0; i < bsDocs.Count; i++)
            {
                var dr = (bsDocs[i] as DataRowView).Row as klonsDataSet.F_PMT_MSGRow;
                if (dr.ID != iddoc) continue;
                bsDocs.Position = i;
                ActiveDocId = iddoc;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Shows only the given batch (filter on the binding source).
        /// </summary>
        public bool SelectDoc(int iddoc)
        {
            bsDocs.Filter = $"ID = {iddoc}";
            return bsDocs.Count > 0;
        }

        /// <summary>
        /// Opens the form as a dialog on one batch (from Form_PmtDocList).
        /// </summary>
        public static bool ShowDocMyDialog(int iddoc)
        {
            var form = KlonsData.St.MyMainForm.ShowFormDialog(typeof(Form_PmtDoc)) as Form_PmtDoc;
            bool rt = form.SelectDoc(iddoc);
            if (!rt)
            {
                form.Close();
                KlonsData.St.MyMainForm.ShowError("Neizdevās atvērt dokumentu.");
                return false;
            }
            return true;
        }

        public int? ActiveDocId = null;  // set by FindDoc; not read

        /// <summary>
        /// Hooks the DataTable events: message number formatting and batch totals.
        /// </summary>
        private void Form_PmtDoc_Load(object sender, EventArgs e)
        {
            MyData.DataSetKlonsF.F_PMT_MSG.ColumnChanged += F_PMT_MSG_ColumnChanged;
            MyData.DataSetKlonsF.F_PMT_TRFTRX.F_PMT_TRFTRXRowChanged += F_PMT_TRFTRX_F_PMT_TRFTRXRowChanged;
            MyData.DataSetKlonsF.F_PMT_TRFTRX.F_PMT_TRFTRXRowDeleting += F_PMT_TRFTRX_F_PMT_TRFTRXRowDeleting;
            CheckSave();
        }

        /// <summary>
        /// Unhooks what Load hooked.
        /// </summary>
        private void Form_PmtDoc_FormClosed(object sender, FormClosedEventArgs e)
        {
            MyData.DataSetKlonsF.F_PMT_MSG.ColumnChanged -= F_PMT_MSG_ColumnChanged;
            MyData.DataSetKlonsF.F_PMT_TRFTRX.F_PMT_TRFTRXRowChanged -= F_PMT_TRFTRX_F_PMT_TRFTRXRowChanged;
            MyData.DataSetKlonsF.F_PMT_TRFTRX.F_PMT_TRFTRXRowDeleting -= F_PMT_TRFTRX_F_PMT_TRFTRXRowDeleting;
        }

        private klonsDataSet.F_PMT_MSGRow last_list_RowDeleting_parent = null;

        /// <summary>
        /// Recomputes the batch's total and count after a transfer is added, changed or deleted (for a deleted row the
        /// batch is found through the original IDMSG or the parent remembered in RowDeleting).
        /// </summary>
        private void F_PMT_TRFTRX_F_PMT_TRFTRXRowChanged(object sender, klonsDataSet.F_PMT_TRFTRXRowChangeEvent e)
        {
            if (e.Action == DataRowAction.Commit) return;

            klonsDataSet.F_PMT_MSGRow dr = null;

            if (e.Row.RowState == DataRowState.Deleted ||
                e.Row.RowState == DataRowState.Detached)
            {
                if (e.Row.HasVersion(DataRowVersion.Original))
                {
                    int listid = (int)e.Row["IDMSG", DataRowVersion.Original];
                    dr = MyData.DataSetKlonsF.F_PMT_MSG.FindByID(listid);
                }
                else
                {
                    if (e.Action == DataRowAction.Delete)
                        dr = last_list_RowDeleting_parent;
                }
            }
            else
            {
                dr = e.Row.F_PMT_MSGRow;
            }
            if (dr == null) return;
            CheckListTotal(dr);
        }

        /// <summary>
        /// Remembers the batch of a transfer being deleted.
        /// </summary>
        private void F_PMT_TRFTRX_F_PMT_TRFTRXRowDeleting(object sender, klonsDataSet.F_PMT_TRFTRXRowChangeEvent e)
        {
            last_list_RowDeleting_parent = e.Row.F_PMT_MSGRow;
        }

        /// <summary>
        /// A changed message number is formatted into MSGIDSTR (Params.PmtMsgIdFmt; plain number if the format is invalid).
        /// </summary>
        private void F_PMT_MSG_ColumnChanged(object sender, DataColumnChangeEventArgs e)
        {
            if (e.Column.ColumnName == "MSGID")
            {
                var dr = e.Row as klonsDataSet.F_PMT_MSGRow;
                try
                {
                    dr.MSGIDSTR = dr.MSGID.ToString(MyData.Params.PmtMsgIdFmt);
                }
                catch (Exception)
                {
                    dr.MSGIDSTR = dr.MSGID.ToString();
                }
            }
        }

        /// <summary>
        /// Writes the batch's total amount and transfer count, if changed.
        /// </summary>
        private void CheckListTotal(klonsDataSet.F_PMT_MSGRow listrow)
        {
            if (listrow == null || listrow.RowState == DataRowState.Deleted ||
                listrow.RowState == DataRowState.Detached) return;
            var (total, ct) = SumTotal(listrow);
            if (listrow.AMOUNT != total) listrow.AMOUNT = total;
            if (listrow.CT != ct) listrow.CT = ct;
        }

        /// <summary>
        /// Sum and count of the batch's transfers.
        /// </summary>
        private (decimal, int) SumTotal(klonsDataSet.F_PMT_MSGRow listrow)
        {
            if (listrow == null || listrow.RowState == DataRowState.Deleted ||
                listrow.RowState == DataRowState.Detached) return (0.0M, 0);
            decimal ret = 0.0M;
            var rows = listrow.GetF_PMT_TRFTRXRows();
            foreach (var row in rows)
            {
                ret += row.AMOUNT;
            }
            return (ret, rows.Length);
        }

        /// <summary>
        /// Ends grid edits, replaces temporary IDs (DataTasksF.SetNewIDs) and saves.
        /// </summary>
        public override bool SaveData()
        {
            if (!dgvRows.EndEditX()) return false;

            if (!this.Validate()) return false;
            try
            {
                DataTasksF.SetNewIDs(myAdapterManager1);
                bool rt = myAdapterManager1.UpdateAll();
                CheckSave();
                return rt;
            }
            catch (Exception e)
            {
                CheckSave();
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        /// <summary>
        /// Colours the save button by unsaved changes.
        /// </summary>
        private void CheckSave()
        {
            SetSaveButton(bsRows.HasChanges() || bsDocs.HasChanges());
        }

        /// <summary>
        /// Turns the save button red (unsaved) or normal.
        /// </summary>
        private void SetSaveButton(bool red)
        {
            bnavDocs.SetSaveButtonRed(red);
        }

        /// <summary>
        /// Deletes the current transfer (the navigator is bound to the transfers, bsRows) and saves.
        /// </summary>
        public void DeleteCurrent()
        {
            bnavDocs.DeleteCurrent();
            SaveData();
        }

        /// <summary>
        /// Puts a picked payee code into the payee cell's editor.
        /// </summary>
        private void SetCurrentDocEditorValue(string value)
        {
            if (ActiveControl == null) return;
            try
            {
                dgvRows.BeginEdit(false);
                if (dgvRows.EditingControl is MyMcComboBox cb1)
                {
                    cb1.SelectedValue = value;
                }
                else if (dgvRows.EditingControl is MyPickRowTextBox2 cb2)
                {
                    cb2.SelectedValue = value;
                }
                dgvRows.EndEdit();
            }
            catch (Exception) { }
        }

        /// <summary>
        /// Payee picker (finance partner list, Form_Persons).
        /// </summary>
        public string GetClId(string clid)
        {
            return Form_Persons.GetClId(clid);
        }

        /// <summary>
        /// Payee picker for the current cell.
        /// </summary>
        public void GetClId()
        {
            var clid = dgvRows.IsCurrentCellInEditMode ?
                dgvRows.EditingControl.Text :
                dgvRows.CurrentCell.FormattedValue as string;
            var rt = GetClId(clid);
            if (rt == null) return;
            SetCurrentDocEditorValue(rt);
        }

        /// <summary>
        /// Pick button in the payee cell.
        /// </summary>
        void IMyDgvTextboxEditingControlEvents2.OnButtonClicked(MyDgvTextboxEditingControl2 control)
        {
            if (control.DataSource == bsPersons)
            {
                GetClId();
                return;
            }
        }

        /// <summary>
        /// Double click on the payee column opens the partner list as a picker.
        /// </summary>
        private void dgvRowsGetCellValue(object sender, int colind)
        {
            Action<string> act =
                value =>
                {
                    try
                    {
                        if (value != null && dgvRows.CurrentCell != null)
                        {
                            dgvRows.BeginEdit(false);
                            dgvRows.EditingControl.Text = value;
                            dgvRows.EndEdit();

                        }
                        dgvRows.Select();
                        if (dgvRows.EditingControl != null)
                            ActiveControl = dgvRows.EditingControl;
                    }
                    finally
                    {
                        dgvRows.GoingToDialog = false;
                    }
                };
            if (colind == dgcRowsCLID.Index)
            {
                dgvRows.GoingToDialog = true;
                MyMainForm.ShowFormPersonsDialog(act);
                return;
            }
        }

        /// <summary>
        /// See dgvRowsGetCellValue.
        /// </summary>
        private void DgvRows_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            dgvRowsGetCellValue(sender, e.ColumnIndex);
        }

        /// <summary>
        /// Ctrl+Del deletes the current transfer, Shift+Ins adds one, F4 opens the payee picker.
        /// </summary>
        private void dgvRows_MyKeyDown(object sender, KeyEventArgs e)
        {
            if (dgvRows.CurrentCell == null) return;
            if (e.KeyCode == Keys.Delete && e.Control)
            {
                DeleteCurrent();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.Insert && e.Shift)
            {
                if (!dgvRows.EndEdit()) return;
                dgvRows.MoveToNewRow();
                e.Handled = true;
                return;
            }
            if (e.KeyCode == Keys.F4)
            {
                if (dgvRows.CurrentCell.ColumnIndex == dgcRowsCLID.Index)
                {
                    GetClId();
                }
                e.Handled = true;
                return;
            }

        }

        /// <summary>
        /// Toolbar: save.
        /// </summary>
        private void tsbSave_Click(object sender, EventArgs e)
        {
            SaveData();
        }

        /// <summary>
        /// Refreshes the save button.
        /// </summary>
        private void dgvRows_MyCheckForChanges(object sender, EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Refreshes the save button.
        /// </summary>
        private void DgvDoc_MyCheckForChanges(object sender, System.EventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Refreshes the save button.
        /// </summary>
        private void bsRows_ListChanged(object sender, ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Refreshes the save button.
        /// </summary>
        private void BsDocs_ListChanged(object sender, System.ComponentModel.ListChangedEventArgs e)
        {
            if (IsLoading) return;
            CheckSave();
        }

        /// <summary>
        /// Confirms deleting a transfer with Del.
        /// </summary>
        private void dgvRows_UserDeletingRow(object sender, DataGridViewRowCancelEventArgs e)
        {
            e.Cancel = e.Row.IsNewRow || !AskCanDelete();
        }

        /// <summary>
        /// Confirms the navigator's delete.
        /// </summary>
        private void bnavDocs_ItemDeleting(object sender, CancelEventArgs e)
        {
            e.Cancel = !AskCanDelete();
        }

        /// <summary>
        /// Highest transaction (end-to-end) number: Params counter, database maximum and loaded rows.
        /// </summary>
        public int GetLastTrxId()
        {
            int id1 = MyData.Params.PmtLastTrxId;
            var table_trx = MyData.DataSetKlonsF.F_PMT_TRFTRX;
            int id2 = id1;
            int? maxid = MyData.KlonsFQueriesTableAdapter.SP_F_PMT_GETMAXTRXID();
            if (maxid.HasValue) id2 = maxid.Value;
            if (id1 < id2) id1 = id2;
            if (table_trx.Count > 0)
                id2 = table_trx.Max(x => x.ID2);
            if (id1 < id2) id1 = id2;
            return id1;
        }

        /// <summary>
        /// A new transfer gets a provisional sequence number TRXnnn (renumbered at export) and the next end-to-end
        /// number, formatted with Params.PmtTrxIdFmt.
        /// </summary>
        private void DgvRows_DefaultValuesNeeded(object sender, DataGridViewRowEventArgs e)
        {
            int id_nr = bsRows.Count;
            int id_trx = GetLastTrxId() + 1;
            e.Row.Cells[dgcRowsID1.Index].Value = id_nr;
            e.Row.Cells[dgcRowsID1STR.Index].Value = id_nr.ToString("TRX000");
            e.Row.Cells[dgcRowsID2.Index].Value = id_trx;
            string id_trx_s = "";
            try
            {
                id_trx_s = id_trx.ToString(MyData.Params.PmtTrxIdFmt);
            }
            catch (Exception)
            {
                MyMainForm.ShowWarning("Nekorekts transakcijas npk. formāts");
                id_trx_s = id_trx.ToString();
            }
            e.Row.Cells[dgcRowsID2STR.Index].Value = id_trx_s;
        }

        /// <summary>
        /// Shows the payee's name, registration number and IBAN from the partner list.
        /// </summary>
        private void dgvRows_CellFormatting(object sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.Value == null || e.Value == DBNull.Value) return;
            var clid = e.Value as string;
            if (clid == null) return;
            var dr_person = MyData.DataSetKlonsF.Persons.FindByClId(clid);
            if (dr_person == null) return;
            if (e.ColumnIndex == dgcRowsCLIDFull.Index)
            {
                e.Value = dr_person?.Name ?? "";
                e.FormattingApplied = true;
            }
            if (e.ColumnIndex == dgcRowsCLIDRegNr.Index)
            {
                e.Value = dr_person?.RegNr ?? "";
                e.FormattingApplied = true;
            }
            if (e.ColumnIndex == dgcRowsCLIDAccount.Index)
            {
                e.Value = dr_person?.BankAcc ?? "";
                e.FormattingApplied = true;
            }
        }

        /// <summary>
        /// Refreshes the row after the payee changes, so its name and IBAN show.
        /// </summary>
        private void dgvRows_CellEndEdit(object sender, DataGridViewCellEventArgs e)
        {
            if (e.ColumnIndex == dgcRowsCLID.Index)
            {
                dgvRows.RefreshCurrent();
            }
        }

        /// <summary>
        /// Export: numbers the transfers TRX001… (InstrId), sets the batch date, count and control sum, saves,
        /// validates the payees, builds the pain.001.001.09 XML and lets the user choose the file. Only after a
        /// successful save of the file are the PARAMS message/transaction counters advanced.
        /// Returns "Ok", "Failure" (error already shown) or a message to show.
        /// </summary>
        public string ExportPMT(bool includeregnr)
        {
            if (!SaveData()) return "Neizdevās saglabāt datus";
            var dr_doc = bsDocs.CurrentDataRow as klonsDataSet.F_PMT_MSGRow;
            if (dr_doc == null) return "Maksājuma uzdevums nav atrasts.";
            var drs = dr_doc.GetF_PMT_TRFTRXRows()
                .OrderBy(x => x.ID1)
                .ThenBy(x => x.ID)
                .ToArray();
            if (drs.Length == 0)
            {
                return "Maksājuma uzdevums ir tukšs.";
            }
            for (int i = 0; i < drs.Length; i++)
            {
                drs[i].ID1 = i + 1;
                drs[i].ID1STR = (i + 1).ToString("TRX000");
            }
            dr_doc.DT = DateTime.Now;
            dr_doc.CT = drs.Length;
            dr_doc.AMOUNT = drs.Sum(x => x.AMOUNT);
            if (!SaveData()) return "Neizdevās saglabāt datus";
            var err = CheckData(dr_doc, includeregnr);
            if (err.HasErrors)
            {
                Form_ErrorList.ShowErrorList(MyMainForm, err);
                return "Failure";
            }

            var xdoc = MakeXML(dr_doc, false);
            if (xdoc == null) return "Failure";
            var fnm = KlonsLIB.Misc.Utils.DateToString(dr_doc.DT) + " " + dr_doc.MSGIDSTR;
            fnm = xdoc.SaveWithBrowse("PMTEXPORTFOLDER", fnm);
            if (fnm == null) return "Failure";

            if (MyData.Params.PmtLastMsgId < dr_doc.MSGID)
                MyData.Params.PmtLastMsgId = dr_doc.MSGID;
            if (MyData.Params.PmtLastTrxId < drs.Last().ID2)
                MyData.Params.PmtLastTrxId = drs.Last().ID2;
            MyData.Params.Save();

            return "Ok";
        }

        /// <summary>Validates each transfer: payee exists, positive amount, name, bank code and IBAN present (and registration number if required).</summary>
        public ErrorList CheckData(klonsDataSet.F_PMT_MSGRow dr_doc, bool includeregnr)
        {
            var ret = new ErrorList();
            var drs = dr_doc.GetF_PMT_TRFTRXRows();
            if (drs.Length == 0)
            {
                ret.AddError("", "Maksājuma uzdevums ir tukšs.");
                return ret;
            }
            var table_persons = MyData.DataSetKlonsF.Persons;
            var plist = drs
                .Select(x => table_persons.FindByClId(x.CLID))
                .ToArray();
            for (int i = 0; i < drs.Length; i++)
            {
                var dr_trx = drs[i];
                var dr_person = plist[i];
                if (dr_person == null)
                {
                    ret.AddError(drs[i].CLID, "Persona nav atrasta.");
                    continue;
                }
                if (dr_trx.AMOUNT <= 0.0M)
                {
                    ret.AddError(dr_person.Name, "Nekorekta pārskaitjuma summa.");
                }
                if (dr_person.Name.IsNOE())
                {
                    ret.AddError(dr_person.ClId, "Personai nav norādīts nosaukums / vārts, uzvārds.");
                }
                if (dr_person.BankId.IsNOE())
                {
                    ret.AddError(dr_person.Name, "Personai nav norādīts bankas kods.");
                }
                if (dr_person.BankAcc.IsNOE())
                {
                    ret.AddError(dr_person.Name, "Personai nav norādīts bankas konts.");
                }
                if (includeregnr && dr_person.RegNr.IsNOE())
                {
                    ret.AddError(dr_person.Name, "Personai nav norādīts reģistrācjas numurs.");
                }
            }
            return ret;
        }

        /// <summary>
        /// Builds an ISO 20022 <c>pain.001.001.09</c> customer credit transfer initiation: group header (message id,
        /// count, control sum, company as initiating party), one PmtInf block (SEPA service level, SALA purpose for
        /// salary batches, requested execution date = batch date, debtor account and BIC) and one CdtTrfTxInf per
        /// transfer with EUR amount, creditor name and IBAN and unstructured remittance text.
        /// </summary>
        /// <remarks>
        /// Returns null (after a message) if the payer account is not in the loaded list. With
        /// <paramref name="includeregnr"/> (currently never true) natural persons would also be written under OrgId.
        /// </remarks>
        public MyXmlDoc MakeXML(klonsDataSet.F_PMT_MSGRow dr_doc, bool includeregnr)
        {
            var xdoc = new MyXmlDoc();
            XmlElement Document = xdoc.CreateElement("Document");
            Document.SetAttribute("xmlns:xsi", "http://www.w3.org/2001/XMLSchema-instance");
            Document.SetAttribute("xmlns", "urn:iso:std:iso:20022:tech:xsd:pain.001.001.09");
            xdoc.AppendChild(Document);
            var CstmrCdtTrfInitn = xdoc.XE(Document, "CstmrCdtTrfInitn");

            var GrpHdr = xdoc.XE(CstmrCdtTrfInitn, "GrpHdr");
            xdoc.XE(GrpHdr, "MsgId", dr_doc.MSGIDSTR);
            xdoc.XE(GrpHdr, "CreDtTm", dr_doc.DT, true);
            xdoc.XE(GrpHdr, "NbOfTxs", dr_doc.CT);
            xdoc.XE(GrpHdr, "CtrlSum", dr_doc.AMOUNT);
            var InitgPty = xdoc.XE(GrpHdr, "InitgPty");
            xdoc.XE(InitgPty, "Nm", MyData.Params.CompName);

            var PmtInf = xdoc.XE(CstmrCdtTrfInitn, "PmtInf");
            var pmtid = dr_doc.MSGID.ToString("PMT0000");
            xdoc.XE(PmtInf, "PmtInfId", pmtid);
            xdoc.XE(PmtInf, "PmtMtd", "TRF");
            xdoc.XE(PmtInf, "NbOfTxs", dr_doc.CT);
            xdoc.XE(PmtInf, "CtrlSum", dr_doc.AMOUNT);
            var PmtTpInf = xdoc.XE(PmtInf, "PmtTpInf");
            var SvcLvl = xdoc.XE(PmtTpInf, "SvcLvl");
            xdoc.XE(SvcLvl, "Cd", "SEPA");

            if (dr_doc.TP == 1)
            {
                var CtgyPurp = xdoc.XE(PmtTpInf, "CtgyPurp");
                xdoc.XE(CtgyPurp, "Cd", "SALA");
            }

            var ReqdExctnDt = xdoc.XE(PmtInf, "ReqdExctnDt");
            xdoc.XE(ReqdExctnDt, "Dt", dr_doc.DT, false);
            var Dbtr = xdoc.XE(PmtInf, "Dbtr");
            xdoc.XE(Dbtr, "Nm", MyData.Params.CompName);
            var DbtrAcct = xdoc.XE(PmtInf, "DbtrAcct");
            var Id = xdoc.XE(DbtrAcct, "Id");
            var dr_acc = MyData.DataSetKlonsF.F_PMT_ACCOUNTS.FindByID(dr_doc.ACCOUNT);
            if (dr_acc == null)
            {
                MyMainForm.ShowWarning("Maksātāja konts nav atrasts. Nolasiet datus no jauna.");
                return null;
            }
            var acc = dr_acc.ACCOUNT;
            xdoc.XE(Id, "IBAN", acc);
            var DbtrAgt = xdoc.XE(PmtInf, "DbtrAgt");
            var FinInstnId = xdoc.XE(DbtrAgt, "FinInstnId");
            xdoc.XE(FinInstnId, "BICFI", dr_acc.BANK);

            var drs_trx = dr_doc.GetF_PMT_TRFTRXRows().OrderBy(x => x.ID1).ToArray();
            foreach(var dr_trx in drs_trx)
            {
                var CdtTrfTxInf = xdoc.XE(PmtInf, "CdtTrfTxInf");
                var PmtId = xdoc.XE(CdtTrfTxInf, "PmtId");
                xdoc.XE(PmtId, "InstrId", dr_trx.ID1STR);
                xdoc.XE(PmtId, "EndToEndId", dr_trx.ID2STR);
                var Amt = xdoc.XE(CdtTrfTxInf, "Amt");
                var InstdAmt = xdoc.XE(Amt, "InstdAmt", dr_trx.AMOUNT);
                var Ccy = xdoc.CreateAttribute("Ccy");
                Ccy.AppendChild(xdoc.CreateTextNode("EUR"));
                InstdAmt.Attributes.Append(Ccy);

                var Cdtr = xdoc.XE(CdtTrfTxInf, "Cdtr");
                var dr_person = MyData.DataSetKlonsF.Persons.FindByClId(dr_trx.CLID);
                xdoc.XE(Cdtr, "Nm", dr_person.Name);

                if (includeregnr)
                {
                    var Cdtr_Id = xdoc.XE(Cdtr, "Id");
                    var Cdtr_Id_OrgId = xdoc.XE(Cdtr_Id, "OrgId");
                    var Cdtr_Id_OrgId_Othr = xdoc.XE(Cdtr_Id_OrgId, "Othr");
                    xdoc.XE(Cdtr_Id_OrgId_Othr, "Id", dr_person.RegNr);
                    var Cdtr_Id_OrgId_Othr_SchmeNm = xdoc.XE(Cdtr_Id_OrgId_Othr, "SchmeNm");
                    var schmeNm = dr_person.TP2 == "JP" ? "COID" : "NIDN";
                    xdoc.XE(Cdtr_Id_OrgId_Othr_SchmeNm, "Cd", schmeNm);
                }

                var CdtrAcct = xdoc.XE(CdtTrfTxInf, "CdtrAcct");
                var CdtrAcctId = xdoc.XE(CdtrAcct, "Id");
                xdoc.XE(CdtrAcctId, "IBAN", dr_person.BankAcc);
                var RmtInf = xdoc.XE(CdtTrfTxInf, "RmtInf");
                xdoc.XENZ(RmtInf, "Ustrd", dr_trx.DETAILS);
            }

            return xdoc;
        }


        /// <summary>
        /// Toolbar: export the batch to a pain.001 file.
        /// </summary>
        private void tsbExport_Click(object sender, EventArgs e)
        {
            var rt = ExportPMT(false);
            if (rt != "Ok" && rt != "Failure")
            {
                MyMainForm.ShowWarning(rt);
            }
        }

    }
}
