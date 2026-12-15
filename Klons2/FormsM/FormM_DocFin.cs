using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using KlonsF.DataSets;
using KlonsM.Classes;
using KlonsLIB.Forms;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using KlonsF.Classes;
using KlonsLIB.Components;

namespace KlonsM.FormsM
{
    /// <summary>
    /// Accounting view of a warehouse document: shows the VAT summary and the proposed finance postings
    /// (accounts from the partner, item categories, VAT rate mapping), checks that every account, VAT code,
    /// document type and partner exists in finance, and creates or removes the linked finance document.
    /// Document types without automatic postings are booked in finance as a monthly summary instead.
    /// </summary>
    public partial class FormM_DocFin : MyFormBaseF
    {
        public FormM_DocFin()
        {
            InitializeComponent();
            CheckMyFontAndColors();
            dgvRepByPVNRate.AutoGenerateColumns = false;
            dgvAcc.AutoGenerateColumns = false;
            dgvRepByPVNRate.DisableAllColumnSorting();
            dgvAcc.DisableAllColumnSorting();
        }

        private void FormM_DocFin_Load(object sender, EventArgs e)
        {
            GetData();
            bsRepByPVNRate.DataSource = DocPVNRateRepRows;
            bsAccRows.DataSource = DocAccRepRows;
        }

        public int IdDoc;
        public List<DocPVNRateRepRow> DocPVNRateRepRows = new List<DocPVNRateRepRow>();
        public List<DocAccRepRow> DocAccRepRows = new List<DocAccRepRow>();
        public DocAccData DocFinData = null;

        public static void ShowDialog(int iddoc)
        {
            var fm = new FormM_DocFin();
            fm.IdDoc = iddoc;
            fm.ShowDialog();
        }

        /// <summary>
        /// Runs the VAT/posting calculation (PVNCalc.GetPVNData) and fills the two grids: VAT per rate with a total row, and
        /// the proposed postings (one line per debit/credit account and VAT-code combination). On calculation errors the error
        /// list is shown, both grids stay empty and "Iekontēt" refuses (DocFinData stays null).
        /// </summary>
        public void GetData()
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(IdDoc);
            if(dr_doc == null)
            {
                Close();
                return;
            }
            DocFinData = null;
            var pvndata = PVNCalc.GetPVNData(dr_doc);
            if (pvndata.Err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, pvndata.Err);
                return;
            }
            DocFinData = pvndata;
            DocPVNRateRepRows = new List<DocPVNRateRepRow>();
            DocAccRepRows = new List<DocAccRepRow>();
            var totalreprow = new DocPVNRateRepRow()
            {
                PVNRateId = "Kopā"
            };
            foreach (var x in pvndata.DocPVNTypeData)
            {
                var reprow = new DocPVNRateRepRow();
                reprow.SetFrom(x);
                DocPVNRateRepRows.Add(reprow);
                totalreprow.PVNBaze += reprow.PVNBaze;
                totalreprow.PVN += reprow.PVN;
                totalreprow.Total += reprow.Total;
                totalreprow.ReversePVN += reprow.ReversePVN;
            }
            DocPVNRateRepRows.Add(totalreprow);
            foreach(var x in pvndata.RowAccDataTotalB)
            {
                var reprow = new DocAccRepRow();
                reprow.SetFrom(x);
                DocAccRepRows.Add(reprow);
            }
        }

        /// <summary>
        /// Saves the finance document and postings (adapter manager of F_OPSD/F_OPS).
        /// </summary>
        public bool SaveDataF()
        {
            //if (!dgvAcc.EndEditX()) return false;

            if (!this.Validate()) return false;
            try
            {
                //DataTasks.SetNewIDs(admFinDoc);
                return admFinDoc.UpdateAll();
            }
            catch (Exception e)
            {
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }

        /// <summary>
        /// Saves the warehouse document's state; the result is not checked by the callers.
        /// </summary>
        public bool SaveDataM()
        {
            //if (!dgvAcc.EndEditX()) return false;

            if (!this.Validate()) return false;
            try
            {
                DataTasks.SetNewIDs(admStore);
                return admStore.UpdateAll();
            }
            catch (Exception e)
            {
                Form_Error.ShowException(e, "Neizdevās saglabāt izmaiņas.");
                return false;
            }
        }


        /// <summary>
        /// The finance document's partner: the issuing store when it is a partner (purchases, services received), otherwise
        /// the receiving store when it is one; null when neither side is a partner (write-ons, write-offs): the finance
        /// document then has no partner, for VAT reporting it is the company itself, the user may fill it in (owner, #M-39).
        /// </summary>
        public int? GetPartnerId(int iddoc)
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
            if (SomeDataDefs.IsStorePartner(dr_doc.XStoreOutType))
                return dr_doc.IDSTOREOUT;
            if (SomeDataDefs.IsStorePartner(dr_doc.XStoreInType))
                return dr_doc.IDSTOREIN;
            return null;
        }

        /// <summary>
        /// Balance accounts used by the proposed postings (debit and credit).
        /// </summary>
        public string[] GetAccFinList()
        {
            var ret = DocAccRepRows.Select(x => x.DebFin)
                .Union(DocAccRepRows.Select(x => x.CredFin))
                .ToArray();
            return ret;
        }

        /// <summary>
        /// VAT codes used by the proposed postings; empty codes are allowed.
        /// </summary>
        public string[] GetAccPVNList()
        {
            var ret = DocAccRepRows.Select(x => x.DebPVN)
                .Union(DocAccRepRows.Select(x => x.CredPVN))
                .Where(x => !x.IsNOE())
                .ToArray();
            return ret;
        }

        /// <summary>
        /// "OK" when every account is in the finance chart of accounts (AcP21), else a message listing the missing ones.
        /// </summary>
        public string TestAccFin(string[] accs)
        {
            var missingacc = new List<string>();
            foreach(var acc in accs)
            {
                var table_accplan = MyData.DataSetKlonsF.AcP21;
                if (table_accplan.FindByAC(acc) != null) continue;
                missingacc.Add(acc);
            }
            if (missingacc.Count == 0) return "OK";
            var ret = string.Join(", ", missingacc);
            ret = "Šie konti nav kontu plānā:\n" + ret;
            return ret;
        }

        /// <summary>
        /// "OK" when every VAT code is in the finance VAT code list (Acp25), else a message listing the missing ones.
        /// </summary>
        public string TestAccPVN(string[] accs)
        {
            var missingacc = new List<string>();
            foreach (var acc in accs)
            {
                var table_accplan = MyData.DataSetKlonsF.Acp25;
                if (table_accplan.FindByidx(acc) != null) continue;
                missingacc.Add(acc);
            }
            if (missingacc.Count == 0) return "OK";
            var ret = string.Join(", ", missingacc);
            ret = "Šie PVN kods nav kodu sarakstā:\n" + ret;
            return ret;
        }
        
        /// <summary>
        /// The partner store's code, or null without a partner.
        /// </summary>
        public string GetPartnerCode(int iddoc)
        {
            int? idpartner = GetPartnerId(iddoc);
            if (idpartner == null) return null;
            string clid = MyData.DataSetKlonsM.M_STORES.FindByID(idpartner.Value).CODE;
            return clid;
        }

        /// <summary>
        /// The partner store's code must also exist as a finance person (F_PERSONS.ClId); there is no automatic copy.
        /// Without a partner there is nothing to check.
        /// </summary>
        public string TestPartnerCode(int iddoc)
        {
            string clid = GetPartnerCode(iddoc);
            if (clid == null) return "OK";
            if (MyData.DataSetKlonsF.Persons.FindByClId(clid) == null)
                return $"Personu sarakstā nav personas ar kodu {clid}";
            return "OK";
        }

        /// <summary>
        /// Removes the warehouse document's finance document: the loaded copy (DataTasks.DetachFinDocByIdDocM) and the
        /// database rows at once (SP_M_DEL_FINDOC, by IDDOCM), outside the later save.
        /// </summary>
        public void DoDeleteFinDocA(int iddocm)
        {
            DataTasks.DetachFinDocByIdDocM(IdDoc);
            MyData.KlonsMQueriesTableAdapter.SP_M_DEL_FINDOC(iddocm);
        }

        /// <summary>
        /// Finance document type (F_DOCTYP) for each warehouse document type: waybills PPRks (purchase), PPRdi (sale), PPR
        /// (returns, external warehouse), credit notes, IPP (transfer), Akts (internal acts), Rēķ (services and invoices).
        /// The code must exist in the finance list (TestDocTypeCode).
        /// </summary>
        public string GetDocTypeCode(int iddoc)
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
            switch (dr_doc.XDocType)
            {
                case EDocType.Nenoteikts: return null;
                case EDocType.Iepirkums:
                    return "PPRks";
                case EDocType.Realizācija:
                    return "PPRdi";
                case EDocType.Atgriezts_piegādātājam:
                case EDocType.Atgriezts_no_pircēja:
                case EDocType.No_noliktavas:
                case EDocType.Uz_noliktavu:
                    return "PPR";
                case EDocType.Kredītrēķins_no_piegādātāja:
                case EDocType.Kredītrēķins_pircējam:
                    return "Kr.rēķ.";
                case EDocType.Pārvietots:
                    return "IPP";
                case EDocType.Sākuma_atlikums:
                case EDocType.Norakstīts:
                case EDocType.Pierakstīts:
                case EDocType.Izlietots:
                case EDocType.Saražots:
                    return "Akts";
                case EDocType.Saņemti_pakalpojumi:
                case EDocType.Sniegti_pakalpojumi:
                case EDocType.Iepirkuma_rēķins:
                case EDocType.Pārdošanas_rēķins:
                case EDocType.Avansa_rēķins:
                case EDocType.Kredītrēķins_vienkāršs:
                    return "Rēķ";
            }
            return null;
        }

        public string TestDocTypeCode(int iddoc)
        {
            var code = GetDocTypeCode(iddoc);
            var table = MyData.DataSetKlonsF.DocTyp;
            var dr = table.FindByid(code);
            if (dr != null) return "OK";
            var ret = $"Dokumentu veidu saraksts nesatur ierakstu ar kodu {code}";
            return ret;
        }

        /// <summary>
        /// Finance document text: the transaction type's name, or the document type's name when no transaction type is set.
        /// </summary>
        public string GetDocDescription(int iddoc)
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
            var descr = dr_doc.M_TRANSACTIONTYPERow.NAME;
            if (!descr.IsNOE() && descr != "?" && descr != ".?") return descr.ToLower();
            var dr_doctype = dr_doc.M_DOCTYPESRow;
            descr = dr_doctype.NAME?.ToLower();
            return descr;
        }

        /// <summary>
        /// Checks before "Iekontēt": the document is posted to stock and not yet to finance, its type gets automatic postings,
        /// finance has no unsaved document edits, and the partner, accounts, VAT codes and document type exist in finance.
        /// The calculation must have succeeded and produced posting lines.
        /// </summary>
        public ErrorList CanDoAccounting(int iddoc)
        {
            var ret = new ErrorList();
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);

            if (dr_doc.XState == EDocState.Iekontēts)
            {
                ret.AddError("", "Dokuments jau ir iekontēts.");
                return ret;
            }

            if (dr_doc.XState != EDocState.Iegrāmatots)
            {
                ret.AddError("", "Kontēšana netika veikta, jo dokuments nav iegrāmatots.");
                return ret;
            }

            if (!SomeDataDefs.AutoMakeFinOps(dr_doc.XDocType))
            {
                ret.AddError("", "Šim dokumenta veidam netiek veidots automātisks kontējums.\n"+
                    "Kontēšana jāveic par mēneša kopsavilkumam.");
                return ret;
            }

            if (DocFinData == null || DocFinData.Err.HasErrors)
            {
                ret.AddError("", "Kontējumu neizdevās aprēķināt.");
                return ret;
            }
            if (DocAccRepRows == null || DocAccRepRows.Count == 0)
            {
                ret.AddError("", "Nav kontējuma ierakstu.");
                return ret;
            }

            var table_fdocs = MyData.DataSetKlonsF.OPSd;
            var table_frows = MyData.DataSetKlonsF.OPS;
            if (table_fdocs.HasChanges() || table_frows.HasChanges())
                ret.AddError("", "Ir nesaglabātas izmaiņas finanšu grāmatvedības dokumentos.");

            var err = TestPartnerCode(iddoc);
            if (err != "OK") ret.AddError("", err);

            var accfin = GetAccFinList();
            err = TestAccFin(accfin);
            if (err != "OK") ret.AddError("", err);

            var accpvn = GetAccPVNList();
            err = TestAccPVN(accpvn);
            if (err != "OK") ret.AddError("", err);

            err = TestDocTypeCode(iddoc);
            if (err != "OK") ret.AddError("", err);

            // the finance columns are shorter than the warehouse ones
            if (!dr_doc.SR.IsNOE() && dr_doc.SR.Length > 6)
                ret.AddError("", "Dokumenta sērija garāka par 6 zīmēm, finanšu dokumentā to nevar ierakstīt.");
            if (!dr_doc.NR.IsNOE() && dr_doc.NR.Length > 15)
                ret.AddError("", "Dokumenta numurs garāks par 15 zīmēm, finanšu dokumentā to nevar ierakstīt.");

            return ret;
        }

        /// <summary>
        /// Marks the document "posted to finance"; <paramref name="hasautofinops"/> false means the accountant posts it by hand
        /// (no linked finance document).
        /// </summary>
        public void SetDocIekontēts(int iddoc, bool hasautofinops)
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
            dr_doc.XState = EDocState.Iekontēts;
            dr_doc.XDoAutoFinOps = hasautofinops;
        }

        /// <summary>
        /// Back to "posted to stock".
        /// </summary>
        public void ClearDocIekontēts(int iddoc)
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);
            dr_doc.XState = EDocState.Iegrāmatots;
            dr_doc.XDoAutoFinOps = false;
        }

        /// <summary>Builds (does not save) the finance document and postings from DocAccRepRows; false when there are none.</summary>
        public bool DoAccountingA(int iddoc)
        {
            if (DocAccRepRows == null || DocAccRepRows.Count == 0)
            {
                MyMainForm.ShowWarning("Nav kontējuma ierakstu.");
                return false;
            }

            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(iddoc);

            var table_fdocs = MyData.DataSetKlonsF.OPSd;
            var table_frows = MyData.DataSetKlonsF.OPS;

            var dr_fdoc = table_fdocs.NewOPSdRow();
            dr_fdoc.id = (int)MyData.KlonsFQueriesTableAdapter.SP_OPSD_ID();
            dr_fdoc.Dete = dr_doc.DT;
            dr_fdoc.ZNR = (int)MyData.KlonsFQueriesTableAdapter.SP_OPSD_GETNEXTNRFORYEARA(dr_fdoc.Dete.Year);
            dr_fdoc.ZU = MyData.CurrentUserName;
            dr_fdoc.ZDt = DateTime.Now;
            dr_fdoc.DocTyp = GetDocTypeCode(iddoc);
            // The finance columns are shorter than the warehouse ones (series 6 vs 10, number 15 vs 20, text 80 vs 200):
            // series and number are checked in CanDoAccounting, the generated text is cut.
            dr_fdoc.DocSt = dr_doc.SR;
            dr_fdoc.DocNr = dr_doc.NR;
            var clid = GetPartnerCode(iddoc);
            if (clid == null)
                dr_fdoc.SetClIdNull();
            else
                dr_fdoc.ClId = clid;
            var descr = GetDocDescription(iddoc);
            if (descr != null && descr.Length > 80) descr = descr.Substring(0, 80);
            dr_fdoc.Descr = descr;
            // As finance keeps them: total = the posting lines without self-assessed VAT, VAT = the VAT lines; both signed
            // as posted (#M-33).
            dr_fdoc.Summ = DocFinData.SumTotalRows();
            dr_fdoc.PVN = DocFinData.SumPVNRows();
            dr_fdoc.IDDOCM = iddoc;
            table_fdocs.Rows.Add(dr_fdoc);
            foreach(var accdata in DocAccRepRows)
            {
                var dr_frow = table_frows.NewOPSRow();
                dr_frow.id = (int)MyData.KlonsFQueriesTableAdapter.SP_OPS_ID();
                dr_frow.DocId = dr_fdoc.id;
                dr_frow.ZDt = DateTime.Now;
                dr_frow.AC11 = accdata.DebFin;
                dr_frow.AC15 = accdata.DebPVN;
                dr_frow.AC21 = accdata.CredFin;
                dr_frow.AC25 = accdata.CredPVN;
                dr_frow.Summ = accdata.Amount;
                dr_frow.SummC = accdata.Amount;
                dr_frow.Cur = "EUR";
                table_frows.Rows.Add(dr_frow);
            }
            return true;
        }

        /// <summary>
        /// "Iekontēt": creates the finance document for a posted warehouse document. Any previous finance document
        /// of it is deleted first; a new F_OPSD row (IDDOCM = warehouse document id, next yearly ZNR) and one F_OPS
        /// row per account/VAT-code combination from the VAT/accounting calculation are added and saved, then the
        /// warehouse document is marked Iekontēts. On save failure the new finance rows are removed again.
        /// Only balance accounts and VAT codes are filled – cash-flow and IIN dimensions do not apply to invoices.
        /// </summary>
        public bool DoAccounting()
        {
            var err = CanDoAccounting(IdDoc);
            if (err.HasErrors)
            {
                FormM_ErrorList.ShowErrorList(this, err);
                return false;
            }
            DoDeleteFinDocA(IdDoc);
            if (!DoAccountingA(IdDoc)) return false;
            bool rt = SaveDataF();
            if (!rt)
            {
                DoDeleteFinDocA(IdDoc);
                return false;
            }
            SetDocIekontēts(IdDoc, true);
            SaveDataM();
            return true;
        }

        /// <summary>
        /// "Manual posting": marks a posted document as posted to finance without creating a finance document
        /// (XDoAutoFinOps = false); the accountant books it by hand.
        /// </summary>
        public void DoUseManualAccounting()
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(IdDoc);

            if (dr_doc.XState == EDocState.Iekontēts)
            {
                MyMainForm.ShowWarning("Dokuments jau ir iekontēts.");
                return;
            }

            if (dr_doc.XState != EDocState.Iegrāmatots)
            {
                MyMainForm.ShowWarning("Dokuments nav iegrāmatots.");
                return;
            }

            if (DocAccRepRows.Count == 0)
            {
                MyMainForm.ShowWarning("Nav kontējuma ierakstu.");
                return;
            }

            if (!SomeDataDefs.AutoMakeFinOps(dr_doc.XDocType))
            {
                MyMainForm.ShowWarning("Šim dokumenta veidam netiek veidots automātisks kontējums.\n" +
                    "Kontēšana jāveic par mēneša kopsavilkumam.");
                return;
            }

            SetDocIekontēts(IdDoc, false);
            SaveDataM();
        }

        /// <summary>
        /// "Remove posting": deletes the linked finance document and returns the document to "posted to stock". For a
        /// manually posted document there is nothing linked; the user is told to remove those postings by hand.
        /// </summary>
        public void DoClearAccounting()
        {
            var dr_doc = MyData.DataSetKlonsM.M_DOCS.FindByID(IdDoc);

            if (dr_doc.XState != EDocState.Iekontēts)
            {
                MyMainForm.ShowWarning("Dokuments nav kontēts.");
                return;
            }

            if (!SomeDataDefs.AutoMakeFinOps(dr_doc.XDocType))
            {
                MyMainForm.ShowWarning("Šim dokumenta veidam netiek veidots kontējums.\n" +
                    "Kontēšana jāveic par mēneša kopsavilkumam.");
                return;
            }

            if (!dr_doc.XDoAutoFinOps)
            {
                MyMainForm.ShowWarning("Dokumentā ir norādīts, ka tas izmanto manuālu kontējumu.\n"+
                    "Dokuments tiks atzīmēts kā neiekontēts\n"+
                    "bet grāmatvedim pašam ir jādzēs veiktie kontējumi.");
            }
            
            DoDeleteFinDocA(IdDoc);
            var rt = SaveDataF();
            if (!rt) return;
            ClearDocIekontēts(IdDoc);
            SaveDataM();
        }

        private void btMakeFinDoc_Click(object sender, EventArgs e)
        {
            DoAccounting();
            DialogResult = DialogResult.OK;
        }

        private void btDeleteFinDoc_Click(object sender, EventArgs e)
        {
            DoClearAccounting();
            DialogResult = DialogResult.OK;
        }

        private void btCustomFinDoc_Click(object sender, EventArgs e)
        {
            DoUseManualAccounting();
            DialogResult = DialogResult.OK;
        }
    }

    /// <summary>
    /// VAT summary grid row: one per VAT rate code, plus the "Kopā" total row.
    /// </summary>
    public class DocPVNRateRepRow
    {
        public string PVNRateId { get; set; } = null;
        public string PVNRateName { get; set; } = null;
        public bool IsReversePVN { get; set; } = false;
        public string SIsReversePVN  => IsReversePVN ? "✕" : "";
        public decimal PVNBaze { get; set; } = 0M;
        public decimal PVNRate { get; set; } = 0M;
        public decimal PVN { get; set; } = 0M;
        public decimal ReversePVN { get; set; } = 0M;
        public decimal Total { get; set; } = 0M;

        public void SetFrom(DocPVNRateData data)
        {
            PVNRateId = data.PVNRateCode;
            PVNRateName = data.PVNRateName;
            IsReversePVN = data.IsReversePVN;
            PVNBaze = data.PVNBase;
            PVNRate = data.PVNRate;
            PVN = data.PVN;
            ReversePVN = data.ReversePVN;
            Total = data.PVNBase + data.PVN;
        }
    }

    /// <summary>
    /// Proposed finance posting line: debit/credit account and VAT code, amount.
    /// </summary>
    public class DocAccRepRow
    {
        public string DebFin { get; set; } = null;
        public string DebPVN { get; set; } = null;
        public string CredFin { get; set; } = null;
        public string CredPVN { get; set; } = null;
        public decimal Amount { get; set; } = 0M;

        public void SetFrom(RowAccDataTotalB data)
        {
            DebFin = data.Acc.DebFin;
            DebPVN = data.Acc.DebPVN;
            CredFin = data.Acc.CredFin;
            CredPVN = data.Acc.CredPVN;
            Amount = data.Amount;
        }
    }
}
