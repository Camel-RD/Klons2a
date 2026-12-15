using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using KlonsF.DataSets;
using KlonsLIB.Forms;
using KlonsLIB.Data;
using KlonsLIB.Misc;
using KlonsF.Classes;

namespace KlonsM.Classes
{
    /// <summary>
    /// <para>VAT and finance posting data of warehouse documents. A posting scheme (M_PVNRATES2) per VAT rate × partner
    /// VAT type × document type gives the debit/credit accounts of the net amount and of the VAT amount, each with a VAT
    /// return code; a scheme can be marked "same month" (for a credit note in its original's month) and "change sign".</para>
    /// <para>Reverse charge (VAT law art. 141–143.4; rates with M_PVNRATES.ISREVERSE) applies only between VAT-registered
    /// persons. Selling to a domestic VAT payer (IA), the seller charges no VAT: those sale schemes have no VAT accounts.
    /// The row's rate is editable on the document (default from the item); a reverse-charge rate with a partner that is not
    /// VAT-registered (IN, EN) is refused, the user picks the ordinary rate (owner, #M-42). The buyer accounts for the VAT
    /// itself, as input and output VAT at once (booked D 5731 M12 / K 5731 "0"): the purchase schemes' VAT line is posted.</para>
    /// <para>Self-assessed VAT (a VAT line with neither side on the partner's account: reverse charge, EU acquisitions) is
    /// posted but is not part of the document total, the printed totals or the finance document's total.</para>
    /// </summary>
    public static class PVNCalc
    {
        /// <summary>
        /// Full VAT and posting data of a document: per-row accounts (ReadRowData), VAT per rate (GetPVNData), then
        /// the account groups, posting lines and printed totals (GetAccData). Used for the document total (FormM_Doc), the
        /// printed invoice (InvoiceData) and the finance posting (FormM_DocFin). Errors (no rows, missing scheme or account) are in Err;
        /// on any error the per-rate and posting steps are skipped (TotalPVNData stays null, totals 0), and the callers stop on
        /// Err.HasErrors, so a document with one bad row gives no partial totals or postings.
        /// </summary>
        public static DocAccData GetPVNData(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            var ret = new DocAccData();
            ret.ReadRowData(dr_doc, true);
            if (ret.Err.HasErrors) return ret;
            ret.GetPVNData(dr_doc);
            ret.GetAccData(dr_doc);
            return ret;
        }

    }

    /// <summary>
    /// One document row: net amount (TPRICE), VAT rate, and the finance accounts and VAT codes of its net amount
    /// (AccBase) and of its VAT amount (AccPVN), as given by the posting scheme.
    /// </summary>
    public class RowPVNAndAccData
    {
        public int IdRow = 0;
        public decimal PVNBase = 0M;  // net amount = TPRICE
        public bool IsReversePVN = false;  // reverse-charge rate (M_PVNRATES.ISREVERSE)
        public string PVNRateCode = null;  // VAT rate code M_PVNRATES.CODE, e.g. "A21", "D21"
        public string PVNRateName = null;  // M_PVNRATES.NAME
        public decimal PVNRate = 0M;  // percent, e.g. 21

        public readonly AccDebCred AccBase = new AccDebCred();  // accounts and VAT codes for the net amount
        public readonly AccDebCred AccPVN = new AccDebCred();  // accounts and VAT codes for the VAT amount

        public EPVNType PVNType = EPVNType.Nenoteikts;  // the document's VAT type (M_DOCS.PVNTYPE): part of the scheme key
        public bool IsCreditDocInTheSameMonth = false;  // set by ReadFrom, not read elsewhere
        public bool ChangeSign = false;  // scheme flag CHANGESIGN: posting lines (not printed totals) take the opposite sign
        public bool PVNInTotal = false;  // the VAT line is charged to / by the partner (one side receivable or payable), so it is
                                         // part of the document total; false for self-assessed VAT (5731 on both sides)

        /// <summary>
        /// Reads one row. A reverse-charge rate with a partner that is not VAT-registered (IN, EN) is an error: reverse charge
        /// applies only between VAT-registered persons, the row needs the ordinary rate (#M-42). With readacc the accounts are
        /// resolved:
        /// - write-off, write-on: debit the receiving store's ACC21, credit the issuing store's ACC21; no VAT line;
        /// - the other internal types (transfer, opening balance, consumption, production; SomeDataDefs.IsInnerDoc): no
        ///   accounts, they are booked in finance as a monthly summary (#M-21);
        /// - every other type: the posting scheme M_PVNRATES2 for (VAT rate, document VAT type, document type), preferring the
        ///   "same month" variant for a credit note in its original's month. The template has none for services (14, 15),
        ///   purchase invoices (18) and, for invoice types 19–21, none except rates A21/P21 with a domestic VAT payer
        ///   (ISSUES.md #M-35).
        /// The scheme's placeholders become accounts via SomeDataDefs.GetAccT; the *_PVN columns are VAT return codes for
        /// each posting side. Only when the document says we are a VAT payer (WEVATPAYER) are the VAT line, the net line's VAT
        /// codes and the line texts taken; otherwise only the net accounts are posted, and no VAT is posted or added to the
        /// total for any document type. Intended (owner): a non-payer enters purchase prices including VAT (ISSUES.md #M-36).
        /// Returns "OK" or an error text.
        /// </summary>
        public string ReadFrom(KlonsMDataSet.M_ROWSRow dr_row, bool readacc)
        {
            var dr_doc = dr_row.M_DOCSRow;
            var dr_pvnrate = dr_row.M_PVNRATESRow;
            IdRow = dr_row.ID;
            PVNBase = dr_row.TPRICE;
            PVNRateCode = dr_pvnrate.CODE;
            PVNRateName = dr_pvnrate.NAME;
            PVNRate = dr_pvnrate.RATE;
            IsReversePVN = dr_pvnrate.ISREVERSE == 1;
            PVNType = dr_doc.XPVNType;
            IsCreditDocInTheSameMonth = false;
            PVNInTotal = false;

            ClearAcc();
            if (!readacc) return "OK";

            if (IsReversePVN &&
                (PVNType == EPVNType.Iekšzemē_neapliekama_persona || PVNType == EPVNType.Eiropas_kopienā_neapliekama_persona))
            {
                var pvntypecode = KlonsData.St.DataSetKlonsM.M_PVNTYPE.FindByID(dr_doc.PVNTYPE).CODE;
                var ret = $"Apgrieztās PVN maksāšanas likmi {PVNRateCode} nevar lietot, ja partneris nav PVN maksātājs " +
                    $"(PVN režīms: {pvntypecode}).\n";
                ret += $"Rindai jānorāda parastā PVN likme. Artikuls: {dr_row.M_ITEMSRow.BARCODE}";
                return ret;
            }

            if (dr_doc.XDocType == EDocType.Norakstīts ||
                dr_doc.XDocType == EDocType.Pierakstīts)
            {
                AccBase.DebFin = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREIN1.ACC21;
                AccBase.CredFin = dr_doc.M_STORESRowByFK_M_DOCS_IDSTOREOUT1.ACC21;
            }
            else if (SomeDataDefs.IsInnerDoc(dr_doc.XDocType))
            {
                // transfer, opening balance, consumption, production: no automatic posting (monthly summary)
            }
            else
            {
                var table_pvnrates2 = KlonsData.St.DataSetKlonsM.M_PVNRATES2;
                var doctp = dr_row.M_DOCSRow.XDocType;
                IsCreditDocInTheSameMonth = SomeDataDefs.IsCreditDocInTheSameMonth(dr_doc);

                // The ordinary lookup ignores the "same month" variants; one of those replaces it below if it exists.
                var dr_pvnrate2 = table_pvnrates2
                    .WhereX(x =>
                        x.IDRATE == dr_row.IDPVNRATE &&
                        x.XPvnType == PVNType &&
                        x.XDocType == doctp &&
                        !x.XInCurrentMonth)
                    .FirstOrDefault();

                if (IsCreditDocInTheSameMonth)
                {
                    var dr_pvnrate2a = table_pvnrates2
                        .WhereX(x =>
                            x.IDRATE == dr_row.IDPVNRATE &&
                            x.XPvnType == PVNType &&
                            x.XDocType == doctp &&
                            x.XInCurrentMonth)
                        .FirstOrDefault();
                    if (dr_pvnrate2a != null)
                        dr_pvnrate2 = dr_pvnrate2a;
                }

                if (dr_pvnrate2 == null)
                {
                    var pvntypecode = KlonsData.St.DataSetKlonsM.M_PVNTYPE.FindByID(dr_row.M_DOCSRow.PVNTYPE).CODE;
                    var ret = $"Nav izveidots kontējuma shēma priekš:\n";
                    ret += $"Likme: {PVNRateCode}\n";
                    ret += $"PVN režīms: {pvntypecode}\n";
                    ret += $"Darijuma veids: {dr_row.M_DOCSRow.M_DOCTYPESRow.CODE}";
                    return ret;
                }

                ChangeSign = dr_pvnrate2.XChangeSign;  // later-month customer returns / credit notes (negative amounts, opposite sides) and the same-month supplier credit note

                bool are_we_vat_payer = dr_doc.XWeVATPayer;

                AccBase.DebFin = SomeDataDefs.GetAccT(dr_row, dr_pvnrate2.XBaseDebFin);
                AccBase.CredFin = SomeDataDefs.GetAccT(dr_row, dr_pvnrate2.XBaseCredFin);

                if (are_we_vat_payer)
                {
                    AccBase.DebPVN = dr_pvnrate2.BASE_DEB_PVN;
                    AccBase.CredPVN = dr_pvnrate2.BASE_CRED_PVN;
                    AccBase.Text = GetBaseText(dr_pvnrate2);

                    AccPVN.DebFin = SomeDataDefs.GetAccT(dr_row, dr_pvnrate2.XPvnDebFin);
                    AccPVN.DebPVN = dr_pvnrate2.PVN_DEB_PVN;
                    AccPVN.CredFin = SomeDataDefs.GetAccT(dr_row, dr_pvnrate2.XPvnCredFin);
                    AccPVN.CredPVN = dr_pvnrate2.PVN_CRED_PVN;
                    AccPVN.Text = GetPVNText(dr_pvnrate2);
                    PVNInTotal = IsPartnerAcc(dr_pvnrate2.XPvnDebFin) || IsPartnerAcc(dr_pvnrate2.XPvnCredFin);
                }
            }

            // A placeholder ("?", ".?") or a one-sided pair. The message names the item category, but the account may as
            // well be a store's ACC21 (write-off/write-on) or the partner's ACC23/ACC53 (null when there is no partner).
            if (!AccBase.IsGood() || !AccPVN.IsGood())
            {
                var ret = "Noliktavai vai artikulu kategorijai ir nenoteikts kontējuma konts:\n";
                ret += $"Artikulu kategorija: {dr_row.M_ITEMSRow.M_ITEMS_CATRow.CODE}";
                return ret;
            }

            return "OK";
        }

        /// <summary>
        /// The partner's receivable or payable account.
        /// </summary>
        public static bool IsPartnerAcc(EAccountsForTemplates acc)
        {
            return acc == EAccountsForTemplates.Debitori || acc == EAccountsForTemplates.Kreditori;
        }

        /// <summary>
        /// Text of the net-amount line (M_PVNTEXTS.TAG1, e.g. "Ar PVN 21% likmi apliekamie darijumi").
        /// </summary>
        public static string GetBaseText(KlonsMDataSet.M_PVNRATES2Row dr_pvnrates2)
        {
            if (dr_pvnrates2.IsIDPVNTEXTNull()) return null;
            int id = dr_pvnrates2.IDPVNTEXT;
            return KlonsData.St.DataSetKlonsM.M_PVNTEXTS.FindByID(id)?.TAG1;
        }

        /// <summary>
        /// Text of the VAT line (M_PVNTEXTS.TAG2, e.g. "PVN 21%").
        /// </summary>
        public static string GetPVNText(KlonsMDataSet.M_PVNRATES2Row dr_pvnrates2)
        {
            if (dr_pvnrates2.IsIDPVNTEXTNull()) return null;
            int id = dr_pvnrates2.IDPVNTEXT;
            return KlonsData.St.DataSetKlonsM.M_PVNTEXTS.FindByID(id)?.TAG2;
        }

        /// <summary>
        /// Clears both account sets.
        /// </summary>
        public void ClearAcc()
        {
            AccBase.Clear();
            AccPVN.Clear();
        }

    }

    /// <summary>
    /// A posting pair: debit and credit account, each with its VAT code (for the VAT return), and the line text.
    /// Compared by value (Equals/GetHashCode), so it can be used as a grouping key.
    /// </summary>
    public class AccDebCred
    {
        public string DebFin = null;  // debit account
        public string DebPVN = null;  // VAT return code of the debit side
        public string CredFin = null;  // credit account
        public string CredPVN = null;  // VAT return code of the credit side
        public string Text = null;  // caption for the printed totals (M_PVNTEXTS TAG1/TAG2); null if the scheme has none, if we
                                    // are not a VAT payer, and for write-offs/write-ons. Part of the grouping key.

        /// <summary>
        /// Resets accounts, codes and text to null (nothing to post).
        /// </summary>
        public void Clear()
        {
            DebFin = null;
            DebPVN = null;
            CredFin = null;
            CredPVN = null;
            Text = null;
        }

        /// <summary>
        /// False if an account is the "?"/".?" placeholder, or exactly one side is empty (null or ""). Both empty is good
        /// (nothing to post).
        /// </summary>
        public bool IsGood()
        {
            if(DebFin == "?" || DebFin == ".?" ||
                CredFin == "?" || CredFin == ".?")
                return false;
            if (DebFin.IsNOE() != CredFin.IsNOE()) return false;
            return true;
        }

        /// <summary>
        /// True if either side is empty: such lines are not posted.
        /// </summary>
        public bool IsEmpty()
        {
            return (DebFin.IsNOE() || CredFin.IsNOE());
        }

        /// <summary>
        /// Value equality over accounts, codes and text.
        /// </summary>
        public override bool Equals(object obj)
        {
            if (obj == null || !(obj is AccDebCred oacc)) return false;
            return DebFin == oacc.DebFin && DebPVN == oacc.DebPVN &&
                CredFin == oacc.CredFin && CredPVN == oacc.CredPVN &&
                Text == oacc.Text;
        }

        /// <summary>
        /// Hash over the same fields as Equals.
        /// </summary>
        public override int GetHashCode()
        {
            return (DebFin, DebPVN, CredFin, CredPVN, Text).GetHashCode();
        }

        /// <summary>
        /// Copy.
        /// </summary>
        public AccDebCred Clone()
        {
            var ret = new AccDebCred()
            {
                DebFin = this.DebFin,
                DebPVN = this.DebPVN,
                CredFin = this.CredFin,
                CredPVN = this.CredPVN,
                Text = this.Text
            };
            return ret;
        }
    }

    /// <summary>
    /// VAT per rate code (GetPVNData), for the finance form's VAT table: net, and the VAT (or reverse-charge VAT) of the
    /// rows whose scheme posts a VAT line, rounded to cents. PVN and ReversePVN are exclusive by IsReversePVN.
    /// </summary>
    public class DocPVNRateData
    {
        public string PVNRateCode = null;
        public string PVNRateName = null;
        public decimal PVNBase = 0M;
        public bool IsReversePVN = false;
        public decimal PVNRate = 0M;
        public decimal PVN = 0M;
        public decimal ReversePVN = 0M;
        public string PVNBazeText = null;  // never assigned
        public string PVNText = null;  // never assigned
    }

    /// <summary>
    /// Rows grouped by (rate, reverse, accounts, sign flag, VAT in total): net sum and its VAT, unrounded. Split turns it
    /// into the net line and the VAT line.
    /// </summary>
    public class RowAccDataTotalA
    {
        public AccDebCred AccBase = null;
        public AccDebCred AccPVN = null;
        public decimal PVNBase = 0M;
        public decimal PVN = 0M;  // VAT of an ordinary group, 0 for reverse charge
        public decimal ReversePVN = 0M;  // VAT of a reverse-charge group
        public decimal PVNRate = 0M;
        public bool IsReverse = false;
        public bool ChangeSign = false;
        public bool PVNInTotal = false;  // see RowPVNAndAccData.PVNInTotal

        /// <summary>
        /// Not used. Compares AccBase/AccPVN by reference (operator !=), not by value.
        /// </summary>
        public bool EqualsA(RowAccDataTotalA racc)
        {
            if (PVNRate != racc.PVNRate) return false;
            if (IsReverse != racc.IsReverse) return false;
            if (AccBase != racc.AccBase) return false;
            if (AccPVN != racc.AccPVN) return false;
            if (ChangeSign != racc.ChangeSign) return false;
            return true;
        }

        /// <summary>
        /// Not used.
        /// </summary>
        public RowAccDataTotalA CloneA()
        {
            var ret = new RowAccDataTotalA()
            {
                AccBase = this.AccBase.Clone(),
                AccPVN = this.AccPVN.Clone(),
                PVNRate = this.PVNRate,
                IsReverse = this.IsReverse,
                ChangeSign = this.ChangeSign
            };
            return ret;
        }

        /// <summary>
        /// The net line (Tp 0, AccBase, PVNBase) and the VAT line (Tp 1, AccPVN, PVN or ReversePVN), with the sign flipped
        /// if asked. A reverse-charge VAT line exists only where the scheme has VAT accounts (purchases, owner, #M-22).
        /// </summary>
        public RowAccDataTotalB[] Split(bool changesign)
        {
            var pvn = IsReverse ? ReversePVN : PVN;
            var acc1 = new RowAccDataTotalB()
            {
                Acc = AccBase,
                Amount = changesign ? -PVNBase : PVNBase,
                Tp = 0,
                InTotal = true
            };
            var acc2 = new RowAccDataTotalB()
            {
                Acc = AccPVN,
                Amount = changesign ? -pvn : pvn,
                Tp = 1,
                InTotal = PVNInTotal
            };
            return new[] { acc1, acc2 };
        }
    }


    /// <summary>
    /// One posting line: accounts and amount; Tp 0 = net amount, 1 = VAT.
    /// </summary>
    public class RowAccDataTotalB
    {
        public AccDebCred Acc = null;
        public decimal Amount = 0M;
        public int Tp = 0;
        public bool InTotal = true;  // false for a self-assessed VAT line: posted, but not part of the document total

        /// <summary>
        /// Not used (reference comparison).
        /// </summary>
        public bool EqualsA(RowAccDataTotalB racc)
        {
            if (Acc != racc.Acc) return false;
            return true;
        }

        /// <summary>
        /// Not used.
        /// </summary>
        public RowAccDataTotalB CloneA()
        {
            var ret = new RowAccDataTotalB()
            {
                Acc = this.Acc.Clone()
            };
            return ret;
        }
    }

    /// <summary>
    /// One printed total line: text, amount; Tp 0 net, 1 VAT, 3 the grand total "KOPĀ".
    /// </summary>
    public class TotalPVNData
    {
        public string Text = null;
        public decimal Amount = 0M;
        public int Tp = 0;

        /// <summary>
        /// Not used.
        /// </summary>
        public bool EqualsA(TotalPVNData tpd)
        {
            if (Text != tpd.Text) return false;
            return true;
        }

        /// <summary>
        /// Not used.
        /// </summary>
        public TotalPVNData CloneA()
        {
            var ret = new TotalPVNData()
            {
                Text = this.Text,
                Amount = this.Amount,
                Tp = this.Tp
            };
            return ret;
        }
    }

    /// <summary>
    /// VAT and posting data of one document (see PVNCalc.GetPVNData).
    /// </summary>
    public class DocAccData
    {
        public readonly ErrorList Err = new ErrorList();  // row and document errors (ReadRowData); callers stop on HasErrors
        public List<RowPVNAndAccData> RowPVNData;  // one entry per row (ReadRowData)
        public List<RowAccDataTotalA> RowAccDataTotalA;  // rows grouped by rate and accounts (GetAccData)
        public List<RowAccDataTotalB> RowAccDataTotalB;  // posting lines for the finance document, sign-adjusted, rounded to cents
        public List<DocPVNRateData> DocPVNTypeData;  // VAT per rate code (display)
        public List<TotalPVNData> TotalPVNData;  // printed totals (never sign-flipped), plus "KOPĀ"
        public decimal PVNBase = 0M;  // document net total (set by GetAccData)
        public decimal PVN = 0M;  // document VAT total = sum of the printed VAT lines
        public decimal ReversePVN = 0M;  // reverse-charge VAT, from GetPVNData (4 decimals)
        public EPVNType PVNType = EPVNType.Nenoteikts;  // the document's VAT type; "not set" skips GetPVNData and GetAccData
        public bool IsCreditDocInTheSameMonth = false;  // set by ReadRowData, not read elsewhere

        /// <summary>
        /// Total of the posting lines without self-assessed VAT, signed as posted (FormM_DocFin, the finance document's
        /// total; finance keeps header SUMM = postings except self-assessed VAT).
        /// </summary>
        public decimal SumTotalRows()
        {
            if (RowAccDataTotalB == null || RowAccDataTotalB.Count == 0) return 0M;
            return RowAccDataTotalB
                .Where(x => x.InTotal)
                .Sum(x => x.Amount);
        }

        /// <summary>
        /// VAT of the posting lines (FormM_DocFin, the finance document's VAT).
        /// </summary>
        public decimal SumPVNRows()
        {
            if (RowAccDataTotalB == null || RowAccDataTotalB.Count == 0) return 0M;
            var pvn = RowAccDataTotalB
                .Where(x => x.Tp == 1)
                .Sum(x => x.Amount);
            return pvn;
        }

        /// <summary>
        /// Reads every row (RowPVNAndAccData.ReadFrom); row errors are collected in Err. False only when there are no rows.
        /// </summary>
        public bool ReadRowData(KlonsMDataSet.M_DOCSRow dr_doc, bool readacc)
        {
            Err.Clear();
            RowPVNData = new List<RowPVNAndAccData>();
            DocPVNTypeData = new List<DocPVNRateData>();
            RowAccDataTotalA = new List<RowAccDataTotalA>();
            RowAccDataTotalB = new List<RowAccDataTotalB>();
            var pvntype = dr_doc.XPVNType;
            PVNType = pvntype;
            IsCreditDocInTheSameMonth = SomeDataDefs.IsCreditDocInTheSameMonth(dr_doc);

            var drs_rows = dr_doc.GetM_ROWSRows().ToList();
            if (drs_rows.Count == 0)
            {
                Err.AddError("", "Dokumentam nav ierakstu.");
                return false;
            }
            foreach (var dr_row in drs_rows)
            {
                var pvndata = new RowPVNAndAccData();
                var rt = pvndata.ReadFrom(dr_row, readacc);
                if (rt != "OK")
                    Err.AddError("", rt);
                else
                    RowPVNData.Add(pvndata);
            }
            return true;
        }

        /// <summary>
        /// VAT per rate code, for display: net sum of the rate's rows; VAT = net of the rows whose scheme posts a VAT line ×
        /// rate, rounded to cents, into PVN or ReversePVN (#M-43). Nothing for a document whose VAT type is not set
        /// (Nenoteikts). The PVNBase/PVN set here are overwritten by GetAccData; ReversePVN stays.
        /// </summary>
        public void GetPVNData(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            PVNBase = 0M;
            PVN = 0M;
            ReversePVN = 0M;
            DocPVNTypeData = new List<DocPVNRateData>();

            if (RowPVNData == null || RowPVNData.Count == 0)
            {
                //throw new Exception("No row data.");
                return;
            }
                
            if (PVNType == EPVNType.Nenoteikts) return;

            var grps_rateid = RowPVNData
                .GroupBy(x => x.PVNRateCode)
                .ToList();
            foreach (var grp_rateid in grps_rateid)
            {
                var row_first = grp_rateid.First();
                var docpvndata = new DocPVNRateData()
                {
                    PVNRateCode = row_first.PVNRateCode,
                    PVNRateName = row_first.PVNRateName,
                    IsReversePVN = row_first.IsReversePVN,
                    PVNRate = row_first.PVNRate,
                    PVNBase = grp_rateid.Sum(x => x.PVNBase)
                };

                var pvnbase_posted = grp_rateid.Where(x => !x.AccPVN.IsEmpty()).Sum(x => x.PVNBase);
                decimal pvn = Math.Round(pvnbase_posted * docpvndata.PVNRate / 100M, 2, MidpointRounding.AwayFromZero);

                if (docpvndata.IsReversePVN)
                    docpvndata.ReversePVN = pvn;
                else
                    docpvndata.PVN = pvn;

                PVNBase += docpvndata.PVNBase;
                PVN += docpvndata.PVN;
                ReversePVN += docpvndata.ReversePVN;

                DocPVNTypeData.Add(docpvndata);
            }

        }

        /// <summary>
        /// Groups the rows by (rate, reverse, net accounts, VAT accounts, sign flag, VAT in total); VAT per group = net × rate,
        /// unrounded. Posting lines: each group's net line and VAT line (reverse-charge VAT too, where the scheme has VAT
        /// accounts), summed per account pair and rounded to cents; lines with an empty side or a 0.00 sum are dropped.
        /// Printed totals: the same without the sign flip and without self-assessed VAT lines, then summed per (net/VAT, text)
        /// (#M-32); PVN = sum of the VAT totals, and "KOPĀ" = net + VAT. With the VAT type not set, PVNBase is reset to 0
        /// and nothing is produced, so such a document totals 0; this
        /// is reached only if a scheme for "not set" exists, otherwise ReadFrom fails first (ISSUES.md #M-2), or for a transfer,
        /// write-off or write-on whose PVNTYPE was never recomputed; TotalPVNData is then empty, without "KOPĀ". VAT is rounded
        /// per VAT account pair, i.e. in practice per rate, as in the e-invoice.
        /// </summary>
        public void GetAccData(KlonsMDataSet.M_DOCSRow dr_doc)
        {
            PVNBase = 0M;
            PVN = 0M;
            //ReversePVN = 0M; - not changin this
            RowAccDataTotalA = new List<RowAccDataTotalA>();
            RowAccDataTotalB = new List<RowAccDataTotalB>();
            TotalPVNData = new List<TotalPVNData>();

            if (RowPVNData == null || RowPVNData.Count == 0)
            {
                //throw new Exception("No row data.");
                return;
            }

            if (PVNType == EPVNType.Nenoteikts) return;

            var grps_acc = RowPVNData
                .GroupBy(x => (x.PVNRate, x.IsReversePVN, x.AccBase, x.AccPVN, x.ChangeSign, x.PVNInTotal))
                .ToList();
            foreach (var grp_acc in grps_acc)
            {
                var accdata = new RowAccDataTotalA()
                {
                    IsReverse = grp_acc.Key.IsReversePVN,
                    PVNRate = grp_acc.Key.PVNRate,
                    AccBase = grp_acc.Key.AccBase.Clone(),
                    AccPVN = grp_acc.Key.AccPVN.Clone(),
                    PVNBase = grp_acc.Sum(x => x.PVNBase),
                    ChangeSign = grp_acc.Key.ChangeSign,
                    PVNInTotal = grp_acc.Key.PVNInTotal
                };

                decimal pvn = accdata.PVNBase * accdata.PVNRate / 100M;  // unrounded; rounded after summing per account pair

                if (accdata.IsReverse)
                    accdata.ReversePVN = pvn;
                else
                    accdata.PVN = pvn;

                PVNBase += accdata.PVNBase;

                RowAccDataTotalA.Add(accdata);
            }

            RowAccDataTotalB = RowAccDataTotalA
                .SelectMany(x => x.Split(x.ChangeSign))
                .Where(x => !x.Acc.IsEmpty())
                .GroupBy(x => x.Acc)
                .Select(x => new RowAccDataTotalB()
                {
                    Acc = x.Key,
                    Amount = Math.Round(x.Sum(y => y.Amount), 2, MidpointRounding.AwayFromZero),
                    Tp = x.First().Tp,
                    InTotal = x.First().InTotal
                })
                .Where(x => x.Amount != 0M)
                .OrderBy(x => x.Tp)
                .ToList();


            TotalPVNData = RowAccDataTotalA
                .SelectMany(x => x.Split(false))
                .Where(x => !x.Acc.IsEmpty() && x.InTotal)
                .GroupBy(x => x.Acc)
                .Select(x => new RowAccDataTotalB()
                {
                    Acc = x.Key,
                    Amount = Math.Round(x.Sum(y => y.Amount), 2, MidpointRounding.AwayFromZero),
                    Tp = x.First().Tp
                })
                .Where(x => x.Amount != 0M)
                .GroupBy(x => (x.Tp, x.Acc.Text))
                .Select(x => new TotalPVNData()
                {
                    Text = x.Key.Text,
                    Amount = x.Sum(y => y.Amount),
                    Tp = x.Key.Tp
                })
                .OrderBy(x => x.Tp)
                .ToList();

            PVN = TotalPVNData
                .Where(x => x.Tp == 1)
                .Sum(x => x.Amount);

            TotalPVNData.Add(new TotalPVNData()
            {
                Text = "KOPĀ",
                Amount = PVNBase + PVN,
                Tp = 3
            });
        }
    }
}
