using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using KlonsF.DataSets;
using KlonsLIB.Misc;
using KlonsLIB.Data;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// Pay lists, step B: for a payout that covers only part of a salary sheet row, which part of the pay, reliefs,
    /// DNS and IIN it covers, so that IIN is counted in the month it is paid. Called by DataTasks.FillPayRowC and
    /// the pay-list reports.
    /// </summary>
    public class PayListCalcInfo
    {
        /// <summary>
        /// Shared instance for filling pay lists (no report rows).
        /// </summary>
        public static PayListCalcInfo Static = new PayListCalcInfo(false);

        /// <summary>
        /// Report mode: collect the steps in RepRows and don't write to the pay-list row.
        /// </summary>
        public bool PreparingReport = false;
        /// <summary>
        /// Report rows (FormA_PayCalc).
        /// </summary>
        public List<PayCalcRow> RepRows = null;
        /// <summary>
        /// Person, position title and the period captions of the report.
        /// </summary>
        public int idp = -1;
        public string Name = null;
        public string PosTitle = null;
        public string Dates1 = null;
        public string Dates2 = null;

        public PayListCalcInfo() { }
        /// <summary>
        /// New calculator; with <paramref name="preparingreport"/> it collects report rows.
        /// </summary>
        public PayListCalcInfo(bool preparingreport)
        {
            PreparingReport = preparingreport;
            if (PreparingReport)
                RepRows = new List<PayCalcRow>();
        }


        /// <summary>
        /// Report "which sheets this payout settles": one row per sheet from SP_PAY_MATCHLISTS_21.
        /// </summary>
        public void MakeReportB(KlonsADataSet.PAYLISTS_RRow dr)
        {
            idp = dr.IDP;
            int idam = dr.IDAM;
            Name = DataTasks.GetPersonName(idp);
            PosTitle = DataTasks.GetPositionTitle(idam);
            Dates1 = Utils.DateToString(dr.PAYLISTSRow.DT);
            Dates2 = Utils.DateToString(dr.DT1) + " - " + Utils.DateToString(dr.DT2);
            var ad = new KlonsF.DataSets.KlonsARepDataSetTableAdapters.SP_PAY_MATCHLISTS_2XTableAdapter();
            var tab = ad.GetDataBy_SP_PAY_MATCHLISTS_21(dr.ID);
            for (int i = 0; i < tab.Count; i++)
            {
                var dri = tab[i];
                var dts = Utils.DateToString(dri.DT1) + " - " + Utils.DateToString(dri.DT2);
                var cr = new PayCalcRow(dts);
                cr.SetFrom(dri);
                RepRows.Add(cr);
            }
        }

        /// <summary>
        /// <para>Tax split for one pay-list row. The matching procedure (SP_A_PAY_MATCHLISTS_*) settles the payout against
        /// the person-position's sheets oldest first and returns at most two partly settled sheets: sheet 1 (IDSHR1, cash
        /// PAY1, share R1 of that sheet's pay) and sheet 2 (IDSHR2, PAY2, R2). Sheets settled in full in between are not
        /// here: their IIN is added by the procedure.</para>
        /// <para>For each partly settled sheet (R &lt; 1) this works out which part of the sheet's pay, reliefs, DNS and IIN
        /// the cash covers (Calc2), from the sheet's totals (SetFromA1/B1) and what earlier payouts already covered
        /// (SetFromA2/B2), and writes it to the row's _1/_2 columns. Returns "OK" or an error text.</para>
        /// </summary>
        public string Calc(KlonsADataSet.PAYLISTS_RRow dr,
            KlonsARepDataSet.SP_PAY_MATCHLISTS_1XRow dr_x)
        {
            var sr1 = new PayCalcRow();
            var paid1 = new PayCalcRow();
            PayCalcRow rpay1 = null;
            var sr2 = new PayCalcRow();
            var paid2 = new PayCalcRow();
            PayCalcRow rpay2 = null;

            if (PreparingReport)
            {
                idp = dr.IDP;
                Name = DataTasks.GetPersonName(idp);
                PosTitle = DataTasks.GetPositionTitle(dr_x.IDAM);
            }

            if (!dr_x.IsIDSHR1Null() && dr.R1 < 1.0f)
            {
                sr1.SetFromA1(dr_x);
                paid1.SetFromA2(dr_x);
                sr1.HAS_TAXDOC = DataTasks.IsPersonWithTaxDoc(dr.IDP, sr1.DT1, sr1.DT2);
                paid1.HAS_TAXDOC = sr1.HAS_TAXDOC;
                if (PreparingReport)
                {
                    Dates1 = Utils.DateToString(sr1.DT1) + " - " + Utils.DateToString(sr1.DT2);
                    RepRows.Add(new PayCalcRow("Aprēķins 1") { IsTitle = true });
                }
                var ret = Calc2(sr1, paid1, dr_x.PAY1, out rpay1);
                if (ret != "OK")
                {
                    if (!PreparingReport)
                        PayCalcRow.Empty.WriteTo1(dr);
                    return ret;
                }
                if (!PreparingReport)
                    rpay1.WriteTo1(dr);
            }
            else
            {
                if (!PreparingReport)
                    PayCalcRow.Empty.WriteTo1(dr);
            }

            if (!dr_x.IsIDSHR2Null() && dr.R2 < 1.0f)
            {
                sr2.SetFromB1(dr_x);
                paid2.SetFromB2(dr_x);
                sr2.HAS_TAXDOC = DataTasks.IsPersonWithTaxDoc(dr.IDP, sr2.DT1, sr2.DT2);
                paid2.HAS_TAXDOC = sr2.HAS_TAXDOC;
                if (PreparingReport)
                {
                    Dates2 = Utils.DateToString(sr2.DT1) + " - " + Utils.DateToString(sr2.DT2);
                    RepRows.Add(new PayCalcRow("Aprēķins 2") { IsTitle = true });
                }
                var ret = Calc2(sr2, paid2, dr_x.PAY2, out rpay2);
                if (ret != "OK")
                {
                    if (!PreparingReport)
                        PayCalcRow.Empty.WriteTo2(dr);
                    return ret;
                }
                if (!PreparingReport)
                    rpay2.WriteTo2(dr);
            }
            else
            {
                if (!PreparingReport)
                    PayCalcRow.Empty.WriteTo2(dr);
            }

            return "OK";
        }


        /// <summary>
        /// <para>Part of sheet row <paramref name="sr"/> covered by this payout's net amount <paramref name="pay"/> (the part of
        /// the pay-list row's PAY matched to this sheet), given the net amount <paramref name="paid"/>.CASH already matched by
        /// earlier payouts. CASH here is net pay, as the sheet's PAY: income less DNS and IIN, including the net value of
        /// the not-paid (NP) parts. The withholdings (MINUS_AFTER_IIN, which include the NP gross) are settled in the pay
        /// list before the cash (FormA_PayLists), so they already make net pay available here.</para>
        /// <list type="number">
        /// <item>Everything left fits: the whole remainder (sr − paid), so the totals per sheet end up exact.</item>
        /// <item>Otherwise this payout = SettledAt(earlier + this) − SettledAt(earlier). SettledAt follows the settling
        /// order (owner): the NP parts first, then the rest of the pay in proportion. What earlier payouts settled is
        /// traced by replaying the same order for their net amount, so the NP parts need not be stored.</item>
        /// </list>
        /// </summary>
        public string Calc2(PayCalcRow sr, PayCalcRow paid, decimal pay, out PayCalcRow rpay)
        {
            sr.CASH_NOTPAID = sr.RecalcCashNotPaid();
            paid.CASH_NOTPAID = paid.RecalcCashNotPaid();

            rpay = new PayCalcRow();
            rpay.SetFrom(sr);
            rpay.SubtractThat(paid);
            rpay.CASH_REQ = pay;

            if (PreparingReport)
            {
                RepRows.Add(sr.AsCopy("No algas apr."));
                RepRows.Add(paid.AsCopy("Jau izmaksāts"));
                RepRows.Add(rpay.AsCopy("Atlicis"));
            }

            if (rpay.CASH <= pay)
            {
                if (PreparingReport)
                    RepRows.Add(rpay.AsCopy("Aprēķins"));
                return "OK";
            }

            if (rpay.PAY_TAXED == 0.0M && rpay.PAY_NOSAI == 0.0M && rpay.PAY_NOTTAXED == 0.0M)
            {
                rpay = new PayCalcRow();
                return "OK";
            }

            var s0 = SettledAt(sr, paid.CASH);
            var s1 = SettledAt(sr, paid.CASH + pay);
            s0.RecalcAndRound();
            s1.RecalcAndRound();

            rpay = new PayCalcRow();
            rpay.SetFrom(s1);
            rpay.SubtractThat(s0);
            rpay.CASH_REQ = pay;

            if (PreparingReport)
            {
                RepRows.Add(s0.AsCopy("Nokārtots iepriekš"));
                RepRows.Add(s1.AsCopy("Nokārtots pēc"));
                RepRows.Add(rpay.AsCopy("Aprēķins"));
            }

            return "OK";
        }

        /// <summary>
        /// <para>What of sheet row <paramref name="sr"/> is settled once net pay <paramref name="net"/> has been matched to it,
        /// by the settling order (owner): first the not-paid (NP) parts (untaxed and taxed PF/LI/HI, gifts and other
        /// additions not paid in cash), taxed as the first income; when <paramref name="net"/> doesn't cover their net value,
        /// the same fraction of each. Then the rest of the pay in proportion (Calc1), taxed on top of the NP parts. Not
        /// rounded.</para>
        /// </summary>
        public PayCalcRow SettledAt(PayCalcRow sr, decimal net)
        {
            var zero = new PayCalcRow();
            zero.SetFrom(sr);
            zero.SubtractThat(sr);

            if (net >= sr.CASH)
            {
                var all = new PayCalcRow();
                all.SetFrom(sr);
                return all;
            }
            if (net <= 0.0M) return zero;

            // the NP parts alone (PF/LI/HI are always NP); reliefs: the sheet's
            var srNP = new PayCalcRow();
            srNP.SetFrom(sr);
            srNP.PAY_TAXED = Math.Min(sr.PAY_TAXED, sr.NOTPAID_TAXED);
            srNP.PAY_NOSAI = Math.Min(sr.PAY_NOSAI, sr.NOTPAID_NOSAI);
            srNP.PAY_NOTTAXED = Math.Min(sr.PAY_NOTTAXED, sr.NOTPAID_NOTTAXED);
            srNP.NOTPAID_TAXED = srNP.PAY_TAXED;
            srNP.NOTPAID_NOSAI = srNP.PAY_NOSAI;
            srNP.NOTPAID_NOTTAXED = srNP.PAY_NOTTAXED;
            srNP.CASH = sr.CASH_NOTPAID;

            var st = zero;
            if (srNP.PAY_TAXED != 0.0M || srNP.PAY_NOSAI != 0.0M || srNP.PAY_NOTTAXED != 0.0M)
            {
                Calc1(srNP, zero, Math.Min(net, srNP.CASH), out PayCalcRow np);
                // Calc1 leaves the NP and PF/LI/HI fields whole; scale them to the part settled
                decimal rt = srNP.PAY_TAXED == 0.0M ? 0.0M : np.PAY_TAXED / srNP.PAY_TAXED;
                decimal rs = srNP.PAY_NOSAI == 0.0M ? 0.0M : np.PAY_NOSAI / srNP.PAY_NOSAI;
                decimal rn = srNP.PAY_NOTTAXED == 0.0M ? 0.0M : np.PAY_NOTTAXED / srNP.PAY_NOTTAXED;
                np.NOTPAID_TAXED = srNP.NOTPAID_TAXED * rt;
                np.NOTPAID_NOSAI = srNP.NOTPAID_NOSAI * rs;
                np.NOTPAID_NOTTAXED = srNP.NOTPAID_NOTTAXED * rn;
                np.PFT = sr.PFT * rt;
                np.LIT = sr.LIT * rt;
                np.HIT = sr.HIT * rt;
                np.PFNT = sr.PFNT * rn;
                np.LINT = sr.LINT * rn;
                np.HINT = sr.HINT * rn;
                st = zero.AsCopy(null);
                st.AddThat(np);
            }

            if (net > st.CASH)
            {
                Calc1(sr, st, net - st.CASH, out PayCalcRow rest);
                // with the NP parts settled in full, the remainder has no NP or PF/LI/HI left
                rest.NOTPAID_TAXED = 0.0M;
                rest.NOTPAID_NOSAI = 0.0M;
                rest.NOTPAID_NOTTAXED = 0.0M;
                rest.PFT = rest.LIT = rest.HIT = 0.0M;
                rest.PFNT = rest.LINT = rest.HINT = 0.0M;
                rest.CASH_NOTPAID = 0.0M;
                st.AddThat(rest);
            }
            return st;
        }


        /// <summary>
        /// <para>Proportional part: the same fraction of each unpaid pay type (sr − paid) whose net cash is
        /// <paramref name="pay"/> (PayFx.IncPayByIncCash), recalculated forward from what is
        /// already paid. rpay = the increase in pay, DNS, IIN, cash and used reliefs; the other fields (NOTPAID_*, PFT/LIT/HIT,
        /// PFNT/LINT/HINT) stay the whole unscaled remainder sr − paid, and Calc2 adds them to paid2 as they are.
        /// CASH_NOTPAID = the increase in the cash value of the NP parts covered so far.</para>
        /// </summary>
        public string Calc1(PayCalcRow sr, PayCalcRow paid, decimal pay, out PayCalcRow rpay)
        {
            rpay = new PayCalcRow();

            rpay.SetFrom(sr);
            rpay.SubtractThat(paid);
            rpay.CASH_REQ = pay;

            if (rpay.CASH == 0.0M) return "OK";
            if (rpay.PAY_TAXED == 0.0M && rpay.PAY_NOSAI == 0.0M && rpay.PAY_NOTTAXED == 0.0M) return "OK";

            var pfx = new PayFx();
            var pfx2 = new PayFx();
            var pfx3 = new PayFx();
            paid.SetTo(pfx, sr);
            pfx2.SetFrom(pfx);
            pfx.IncPayByIncCash(pay, rpay.PAY_TAXED, rpay.PAY_NOSAI, rpay.PAY_NOTTAXED);
            pfx3.SetFrom(pfx);
            pfx.CalcAll();
            pfx.Subtract(pfx2);
            rpay.SetFrom(pfx);

            pfx3.Pay = Math.Min(pfx3.Pay, sr.NOTPAID_TAXED);
            pfx3.PayNs = Math.Min(pfx3.PayNs, sr.NOTPAID_NOSAI);
            pfx3.PayNt = Math.Min(pfx3.PayNt, sr.NOTPAID_NOTTAXED);

            pfx3.CalcAll();
            rpay.CASH_NOTPAID = pfx3.Cash - paid.CASH_NOTPAID;

            return "OK";
        }


    }

    // PFT, LIT, HIT are included in PAY_TAXED
    // PFNT, LINT, HINT are included in PAY_NOTTAXED
    /// <summary>
    /// <para>One set of pay-list amounts: a sheet row's totals, what is already paid, or a part of a payout. PFT/LIT/HIT
    /// are included in PAY_TAXED, PFNT/LINT/HINT in PAY_NOTTAXED. NOTPAID_* = the not-paid (NP) parts of each pay type,
    /// CASH_NOTPAID = their net cash value. CASH_REQ = the cash requested (report only).</para>
    /// </summary>
    public class PayCalcRow
    {
        public static PayCalcRow Empty = new PayCalcRow();

        /// <summary>Report heading row (only Caption is shown).</summary>
        public bool IsTitle { get; set; } = false;
        /// <summary>Report caption of the row.</summary>
        public string Caption { get; set; } = null;
        /// <summary>Person, position and salary sheet row (A_SALARY_SHEETS_R) the amounts belong to.</summary>
        public int? ID_P { get; set; } = null;
        public int ID_AM { get; set; } = 0;
        public int? ID_SHR { get; set; } = null;
        /// <summary>Period of the salary sheet (the progressive-rate and threshold rules use DT1).</summary>
        public DateTime DT1 { get; set; }
        public DateTime DT2 { get; set; }
        
        /// <summary>IIN rate in % (lower band); IIN_RATE2 the higher band.</summary>
        public decimal IIN_RATE { get; set; } = 0.0M;
        public decimal IIN_RATE2 { get; set; } = 0.0M;
        /// <summary>Employee social insurance (DNS) rate in %.</summary>
        public decimal SI_RATE { get; set; } = 0.0M;

        /// <summary>Taxed pay (salary, vacation, sick pay, taxed additions incl. taxed PF/LI/HI).</summary>
        public decimal PAY_TAXED { get; set; } = 0.0M;
        /// <summary>Pay without social insurance (NoSAI additions; retired type, kept for old data).</summary>
        public decimal PAY_NOSAI { get; set; } = 0.0M;
        /// <summary>Untaxed pay (untaxed additions incl. untaxed PF/LI/HI).</summary>
        public decimal PAY_NOTTAXED { get; set; } = 0.0M;
        /// <summary>Not-paid (NP) parts of each pay type: PF/LI/HI and additions not paid in cash, e.g. gifts.</summary>
        public decimal NOTPAID_TAXED { get; set; } = 0.0M;
        public decimal NOTPAID_NOSAI { get; set; } = 0.0M;
        public decimal NOTPAID_NOTTAXED { get; set; } = 0.0M;
        /// <summary>Untaxed minimum used (neapliekamais minimums).</summary>
        public decimal UNTAXED_MINIMUM { get; set; } = 0.0M;
        /// <summary>Relief for dependants used.</summary>
        public decimal IINEX_DEPENDANTS { get; set; } = 0.0M;
        /// <summary>Extra relief used (disability, repressed person, resistance member); IINEX2_TP its type.</summary>
        public decimal IINEX2 { get; set; } = 0.0M;
        public short IINEX2_TP { get; set; } = 0;
        /// <summary>Employee social insurance (DNS) amount.</summary>
        public decimal DNSI { get; set; } = 0.0M;
        /// <summary>Taxed pension fund / life insurance with savings / without savings parts (included in PAY_TAXED).</summary>
        public decimal PFT { get; set; } = 0.0M;
        public decimal LIT { get; set; } = 0.0M;
        public decimal HIT { get; set; } = 0.0M;
        /// <summary>Untaxed pension fund / life insurance parts (included in PAY_NOTTAXED).</summary>
        public decimal PFNT { get; set; } = 0.0M;
        public decimal LINT { get; set; } = 0.0M;
        public decimal HINT { get; set; } = 0.0M;
        public decimal PFLIHINT => PFNT + LINT + HINT;
        /// <summary>Relief for deductible expenses used.</summary>
        public decimal IINEX_EXP { get; set; } = 0.0M;
        /// <summary>Personal income tax.</summary>
        public decimal IIN { get; set; } = 0.0M;
        /// <summary>Cash requested for this payout (report only).</summary>
        public decimal CASH_REQ { get; set; } = 0.0M;
        /// <summary>Net cash: the sheet's PAY, or the cash of the payouts.</summary>
        public decimal CASH { get; set; } = 0.0M;
        /// <summary>Net cash value of the NP parts.</summary>
        public decimal CASH_NOTPAID { get; set; } = 0.0M;

        /// <summary>Tax book with this employer in the sheet's period; null = decide from the reliefs.</summary>
        public bool? HAS_TAXDOC { get; set; } = null;


        public PayCalcRow() { }

        public PayCalcRow(string cap)
        {
            Caption = cap;
        }

        /// <summary>
        /// Copy with a report caption.
        /// </summary>
        public PayCalcRow AsCopy(string cap = null)
        {
            var cr = new PayCalcRow(cap);
            cr.SetFrom(this);
            return cr;
        }

        /// <summary>
        /// Copies all amounts and the period, rates and tax-book flag.
        /// </summary>
        public void SetFrom(PayCalcRow cr)
        {
            ID_P = cr.ID_P;
            ID_AM = cr.ID_AM;
            ID_SHR = cr.ID_SHR;

            DT1 = cr.DT1;
            DT2 = cr.DT2;

            IIN_RATE = cr.IIN_RATE;
            IIN_RATE2 = cr.IIN_RATE2;
            SI_RATE = cr.SI_RATE;

            PAY_TAXED = cr.PAY_TAXED;
            PAY_NOSAI = cr.PAY_NOSAI;
            PAY_NOTTAXED = cr.PAY_NOTTAXED;
            NOTPAID_TAXED = cr.NOTPAID_TAXED;
            NOTPAID_NOSAI = cr.NOTPAID_NOSAI;
            NOTPAID_NOTTAXED = cr.NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM = cr.UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = cr.IINEX_DEPENDANTS;
            IINEX2 = cr.IINEX2;
            IINEX2_TP = cr.IINEX2_TP;
            DNSI = cr.DNSI;

            PFT = cr.PFT;
            LIT = cr.LIT;
            HIT = cr.HIT;
            PFNT = cr.PFNT;
            LINT = cr.LINT;
            HINT = cr.HINT;

            IINEX_EXP = cr.IINEX_EXP;
            IIN = cr.IIN;
            CASH = cr.CASH;
            CASH_NOTPAID = cr.CASH_NOTPAID;

            HAS_TAXDOC = cr.HAS_TAXDOC;
        }

        /// <summary>
        /// Subtracts the amounts (not rates, period or IINEX2_TP).
        /// </summary>
        public void SubtractThat(PayCalcRow cr)
        {
            PAY_TAXED -= cr.PAY_TAXED;
            PAY_NOSAI -= cr.PAY_NOSAI;
            PAY_NOTTAXED -= cr.PAY_NOTTAXED;
            NOTPAID_TAXED -= cr.NOTPAID_TAXED;
            NOTPAID_NOSAI -= cr.NOTPAID_NOSAI;
            NOTPAID_NOTTAXED -= cr.NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM -= cr.UNTAXED_MINIMUM;
            IINEX_DEPENDANTS -= cr.IINEX_DEPENDANTS;
            IINEX2 -= cr.IINEX2;
            DNSI -= cr.DNSI;

            PFT -= cr.PFT;
            LIT -= cr.LIT;
            HIT -= cr.HIT;
            PFNT -= cr.PFNT;
            LINT -= cr.LINT;
            HINT -= cr.HINT;

            IINEX_EXP -= cr.IINEX_EXP;
            IIN -= cr.IIN;
            CASH -= cr.CASH;
            CASH_NOTPAID -= cr.CASH_NOTPAID;
        }

        /// <summary>
        /// Adds the amounts.
        /// </summary>
        public void AddThat(PayCalcRow cr)
        {
            PAY_TAXED += cr.PAY_TAXED;
            PAY_NOSAI += cr.PAY_NOSAI;
            PAY_NOTTAXED += cr.PAY_NOTTAXED;
            NOTPAID_TAXED += cr.NOTPAID_TAXED;
            NOTPAID_NOSAI += cr.NOTPAID_NOSAI;
            NOTPAID_NOTTAXED += cr.NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM += cr.UNTAXED_MINIMUM;
            IINEX_DEPENDANTS += cr.IINEX_DEPENDANTS;
            IINEX2 += cr.IINEX2;
            DNSI += cr.DNSI;

            PFT += cr.PFT;
            LIT += cr.LIT;
            HIT += cr.HIT;
            PFNT += cr.PFNT;
            LINT += cr.LINT;
            HINT += cr.HINT;

            IINEX_EXP += cr.IINEX_EXP;
            IIN += cr.IIN;
            CASH += cr.CASH;
            CASH_NOTPAID += cr.CASH_NOTPAID;
        }

        /// <summary>
        /// Sheet 1's row totals (VA1_*: from the salary sheet row).
        /// </summary>
        public void SetFromA1(KlonsARepDataSet.SP_PAY_MATCHLISTS_1XRow dr_x)
        {
            ID_P = dr_x.IsIDPNull() ? (int?)null : dr_x.IDP;
            ID_AM = dr_x.IDAM;
            ID_SHR = dr_x.IDSHR1;

            DT1 = dr_x.VA_SHEET_DT1;
            DT2 = dr_x.VA_SHEET_DT2;

            IIN_RATE = dr_x.VA_IIN_RATE;
            IIN_RATE2 = dr_x.VA_IIN_RATE2;
            SI_RATE = dr_x.VA_SI_RATE;

            PAY_TAXED = dr_x.VA1_PAY_TAXED;
            PAY_NOSAI = dr_x.VA1_PAY_NOSAI;
            PAY_NOTTAXED = dr_x.VA1_PAY_NOTTAXED;
            NOTPAID_TAXED = dr_x.VA1_NOTPAID_TAXED;
            NOTPAID_NOSAI = dr_x.VA1_NOTPAID_NOSAI;
            NOTPAID_NOTTAXED = dr_x.VA1_NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM = dr_x.VA1_UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = dr_x.VA1_IINEX_DEPENDANTS;
            IINEX2 = dr_x.VA1_IINEX2;
            IINEX2_TP = dr_x.VA1_IINEX2_TP;
            DNSI = dr_x.VA1_DNSI;

            PFT = dr_x.VA1_PF_T;
            LIT = dr_x.VA1_LI_T;
            HIT = dr_x.VA1_HI_T;
            PFNT = dr_x.VA1_PF_NT;
            LINT = dr_x.VA1_LI_NT;
            HINT = dr_x.VA1_HI_NT;

            IINEX_EXP = dr_x.VA1_IINEX_EXP;
            IIN = dr_x.VA1_IIN;
            CASH = dr_x.VA1_PAY;

        }

        /// <summary>
        /// What earlier payouts covered of sheet 1 (VA2_*: sums of the _1/_2 columns of earlier pay lists). NP
        /// parts and taxed PF/LI/HI are not stored there, so they stay 0.
        /// </summary>
        public void SetFromA2(KlonsARepDataSet.SP_PAY_MATCHLISTS_1XRow dr_x)
        {
            ID_P = dr_x.IsIDPNull() ? (int?)null : dr_x.IDP;
            ID_AM = dr_x.IDAM;
            ID_SHR = dr_x.IDSHR1;

            DT1 = dr_x.VA_SHEET_DT1;
            DT2 = dr_x.VA_SHEET_DT2;

            IIN_RATE = dr_x.VA_IIN_RATE;
            IIN_RATE2 = dr_x.VA_IIN_RATE2;
            SI_RATE = dr_x.VA_SI_RATE;

            PAY_TAXED = dr_x.VA2_PAY_TAXED;
            PAY_NOSAI = dr_x.VA2_PAY_NOSAI;
            PAY_NOTTAXED = dr_x.VA2_PAY_NOTTAXED;

            UNTAXED_MINIMUM = dr_x.VA2_UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = dr_x.VA2_IINEX_DEPENDANTS;
            IINEX2 = dr_x.VA2_IINEX2;
            IINEX2_TP = dr_x.VA1_IINEX2_TP;
            DNSI = dr_x.VA2_DNSI;

            PFNT = dr_x.VA2_PF_NT;
            LINT = dr_x.VA2_LI_NT;
            HINT = dr_x.VA2_HI_NT;

            IINEX_EXP = dr_x.VA2_IINEX_EXP;
            IIN = dr_x.VA2_IIN;
            CASH = dr_x.VA2_PAY;

        }
        /// <summary>
        /// Sheet 2's row totals (VB1_*).
        /// </summary>
        public void SetFromB1(KlonsARepDataSet.SP_PAY_MATCHLISTS_1XRow dr_x)
        {
            ID_P = dr_x.IsIDPNull() ? (int?)null : dr_x.IDP;
            ID_AM = dr_x.IDAM;
            ID_SHR = dr_x.IDSHR2;

            DT1 = dr_x.VB_SHEET_DT1;
            DT2 = dr_x.VB_SHEET_DT2;

            IIN_RATE = dr_x.VB_IIN_RATE;
            IIN_RATE2 = dr_x.VB_IIN_RATE2;
            SI_RATE = dr_x.VB_SI_RATE;

            PAY_TAXED = dr_x.VB1_PAY_TAXED;
            PAY_NOSAI = dr_x.VB1_PAY_NOSAI;
            PAY_NOTTAXED = dr_x.VB1_PAY_NOTTAXED;
            NOTPAID_TAXED = dr_x.VB1_NOTPAID_TAXED;
            NOTPAID_NOSAI = dr_x.VB1_NOTPAID_NOSAI;
            NOTPAID_NOTTAXED = dr_x.VB1_NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM = dr_x.VB1_UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = dr_x.VB1_IINEX_DEPENDANTS;
            IINEX2 = dr_x.VB1_IINEX2;
            IINEX2_TP = dr_x.VB1_IINEX2_TP;
            DNSI = dr_x.VB1_DNSI;

            PFT = dr_x.VB1_PF_T;
            LIT = dr_x.VB1_LI_T;
            HIT = dr_x.VB1_HI_T;
            PFNT = dr_x.VB1_PF_NT;
            LINT = dr_x.VB1_LI_NT;
            HINT = dr_x.VB1_HI_NT;

            IINEX_EXP = dr_x.VB1_IINEX_EXP;
            IIN = dr_x.VB1_IIN;
            CASH = dr_x.VB1_PAY;
        }

        /// <summary>
        /// What earlier payouts covered of sheet 2 (VB2_*), as SetFromA2.
        /// </summary>
        public void SetFromB2(KlonsARepDataSet.SP_PAY_MATCHLISTS_1XRow dr_x)
        {
            ID_P = dr_x.IsIDPNull() ? (int?)null : dr_x.IDP;
            ID_AM = dr_x.IDAM;
            ID_SHR = dr_x.IDSHR2;

            DT1 = dr_x.VB_SHEET_DT1;
            DT2 = dr_x.VB_SHEET_DT2;

            IIN_RATE = dr_x.VB_IIN_RATE;
            IIN_RATE2 = dr_x.VB_IIN_RATE2;
            SI_RATE = dr_x.VB_SI_RATE;

            PAY_TAXED = dr_x.VB2_PAY_TAXED;
            PAY_NOSAI = dr_x.VB2_PAY_NOSAI;
            PAY_NOTTAXED = dr_x.VB2_PAY_NOTTAXED;
            UNTAXED_MINIMUM = dr_x.VB2_UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = dr_x.VB2_IINEX_DEPENDANTS;
            IINEX2 = dr_x.VB2_IINEX2;
            IINEX2_TP = dr_x.VB1_IINEX2_TP;
            DNSI = dr_x.VB2_DNSI;

            PFNT = dr_x.VB2_PF_NT;
            LINT = dr_x.VB2_LI_NT;
            HINT = dr_x.VB2_HI_NT;

            IINEX_EXP = dr_x.VB2_IINEX_EXP;
            IIN = dr_x.VB2_IIN;
            CASH = dr_x.VB2_PAY;
        }

        /// <summary>
        /// One settled sheet for the MakeReportB report.
        /// </summary>
        public void SetFrom(KlonsARepDataSet.SP_PAY_MATCHLISTS_2XRow dr_x)
        {
            ID_SHR = dr_x.ID_SHR;

            DT1 = dr_x.DT1;
            DT2 = dr_x.DT2;

            IIN_RATE = dr_x.IIN_RATE;
            IIN_RATE2 = dr_x.IIN_RATE2;
            SI_RATE = dr_x.SI_RATE;

            PAY_TAXED = dr_x.PAY_TAXED;
            PAY_NOSAI = dr_x.PAY_NOSAI;
            PAY_NOTTAXED = dr_x.PAY_NOTTAXED;
            NOTPAID_TAXED = dr_x.NOTPAID_TAXED;
            NOTPAID_NOSAI = dr_x.NOTPAID_NOSAI;
            NOTPAID_NOTTAXED = dr_x.NOTPAID_NOTTAXED;

            UNTAXED_MINIMUM = dr_x.UNTAXED_MINIMUM;
            IINEX_DEPENDANTS = dr_x.IINEX_DEPENDANTS;
            IINEX2 = dr_x.IINEX2;
            IINEX2_TP = dr_x.IINEX2_TP;
            DNSI = dr_x.DNSI;

            PFT = dr_x.PF_T;
            LIT = dr_x.LI_T;
            HIT = dr_x.HI_T;
            PFNT = dr_x.PF_NT;
            LINT = dr_x.LI_NT;
            HINT = dr_x.HI_NT;

            IINEX_EXP = dr_x.IINEX_EXP;
            IIN = dr_x.IIN;
            CASH = dr_x.PAY;
        }

        /// <summary>
        /// Writes the part covered of sheet 1 to the pay-list row's _1 columns (skipped when unchanged). CASH, the NP
        /// parts and the taxed PF/LI/HI parts are not stored.
        /// </summary>
        public void WriteTo1(KlonsADataSet.PAYLISTS_RRow dr)
        {
            if ((dr.IsID_SHR_1Null() ? (int?)null : dr.ID_SHR_1) == ID_SHR &&
                dr.PAY_TAXED_1 == PAY_TAXED &&
                dr.PAY_NOSAI_1 == PAY_NOSAI &&
                dr.PAY_NOTTAXED_1 == PAY_NOTTAXED &&
                dr.UNTAXED_MINIMUM_1 == UNTAXED_MINIMUM &&
                dr.IINEX_DEPENDANTS_1 == IINEX_DEPENDANTS &&
                dr.IINEX2_1 == IINEX2 &&
                dr.IINEX2_TP_1 == IINEX2_TP &&
                dr.DNSI_1 == DNSI &&
                dr.PFNT_1 == PFNT &&
                dr.LINT_1 == LINT &&
                dr.HINT_1 == HINT &&
                dr.IINEX_EXP_1 == IINEX_EXP &&
                dr.IIN_1 == IIN) return;

            dr.BeginEdit();

            if(ID_SHR == null)
                dr.SetID_SHR_1Null();
            else
                dr.ID_SHR_1 = ID_SHR.Value;
            dr.PAY_TAXED_1 = PAY_TAXED;
            dr.PAY_NOSAI_1 = PAY_NOSAI;
            dr.PAY_NOTTAXED_1 = PAY_NOTTAXED;
            dr.UNTAXED_MINIMUM_1 = UNTAXED_MINIMUM;
            dr.IINEX_DEPENDANTS_1 = IINEX_DEPENDANTS;
            dr.IINEX2_1 = IINEX2;
            dr.IINEX2_TP_1 = IINEX2_TP;
            dr.DNSI_1 = DNSI;
            dr.PFNT_1 = PFNT;
            dr.LINT_1 = LINT;
            dr.HINT_1 = HINT;
            dr.IINEX_EXP_1 = IINEX_EXP;
            dr.IIN_1 = IIN;

            dr.EndEdit();
        }

        /// <summary>
        /// As WriteTo1, for sheet 2 (_2 columns).
        /// </summary>
        public void WriteTo2(KlonsADataSet.PAYLISTS_RRow dr)
        {
            if ((dr.IsID_SHR_2Null()? (int?)null : dr.ID_SHR_2) == ID_SHR &&
                dr.PAY_TAXED_2 == PAY_TAXED &&
                dr.PAY_NOSAI_2 == PAY_NOSAI &&
                dr.PAY_NOTTAXED_2 == PAY_NOTTAXED &&
                dr.UNTAXED_MINIMUM_2 == UNTAXED_MINIMUM &&
                dr.IINEX_DEPENDANTS_2 == IINEX_DEPENDANTS &&
                dr.IINEX2_2 == IINEX2 &&
                dr.IINEX2_TP_2 == IINEX2_TP &&
                dr.DNSI_2 == DNSI &&
                dr.PFNT_2 == PFNT &&
                dr.LINT_2 == LINT &&
                dr.HINT_2 == HINT &&
                dr.IINEX_EXP_2 == IINEX_EXP &&
                dr.IIN_2 == IIN) return;

            dr.BeginEdit();

            if (ID_SHR == null)
                dr.SetID_SHR_2Null();
            else
                dr.ID_SHR_2 = ID_SHR.Value;
            dr.PAY_TAXED_2 = PAY_TAXED;
            dr.PAY_NOSAI_2 = PAY_NOSAI;
            dr.PAY_NOTTAXED_2 = PAY_NOTTAXED;
            dr.UNTAXED_MINIMUM_2 = UNTAXED_MINIMUM;
            dr.IINEX_DEPENDANTS_2 = IINEX_DEPENDANTS;
            dr.IINEX2_2 = IINEX2;
            dr.IINEX2_TP_2 = IINEX2_TP;
            dr.DNSI_2 = DNSI;
            dr.PFNT_2 = PFNT;
            dr.LINT_2 = LINT;
            dr.HINT_2 = HINT;
            dr.IINEX_EXP_2 = IINEX_EXP;
            dr.IIN_2 = IIN;

            dr.EndEdit();
        }

        /// <summary>
        /// Loads this row (what is already paid) into a calculator; the available reliefs come from the sheet
        /// <paramref name="fromsr"/>, the used ones from this row. Progressive mode is set for all dates from 2018 (see
        /// PayFx.GetIINMargin). Without a known tax-book flag: tax book if there are reliefs.
        /// </summary>
        public void SetTo(PayFx pfx, PayCalcRow fromsr)
        {
            pfx.Ir = IIN_RATE / 100.0M;
            pfx.Ir2 = IIN_RATE2 / 100.0M;
            pfx.Sr = SI_RATE / 100.0M;
            pfx.IM = PayFx.GetIINMargin(DT1);

            pfx.IinEx = 
                fromsr.UNTAXED_MINIMUM + 
                fromsr.IINEX_DEPENDANTS + 
                fromsr.IINEX2 + 
                fromsr.IINEX_EXP;

            pfx.UsedIinEx =
                UNTAXED_MINIMUM +
                IINEX_DEPENDANTS +
                IINEX2 +
                IINEX_EXP;

            pfx.HasProgressiveIIN = DT1 >= PayFx.ProgressiveIINStartDate;
            if (HAS_TAXDOC == null)
                pfx.HasTaxDoc = pfx.IinEx > 0.0M;
            else
                pfx.HasTaxDoc = HAS_TAXDOC.Value;

            pfx.Pay = PAY_TAXED;
            pfx.PayNs = PAY_NOSAI;
            pfx.PayNt = PAY_NOTTAXED;

            pfx.DNS = DNSI;

            pfx.IIN = IIN;
            pfx.Cash = CASH;
        }

        /// <summary>
        /// Loads this row into a calculator, all its reliefs counted as available and used.
        /// </summary>
        public void SetTo(PayFx pfx)
        {
            pfx.Ir = IIN_RATE / 100.0M;
            pfx.Ir2 = IIN_RATE2 / 100.0M;
            pfx.Sr = SI_RATE / 100.0M;
            pfx.IM = PayFx.GetIINMargin(DT1);

            pfx.IinEx =
                UNTAXED_MINIMUM +
                IINEX_DEPENDANTS +
                IINEX2 +
                IINEX_EXP;

            pfx.UsedIinEx = pfx.IinEx;

            pfx.HasProgressiveIIN = DT1 >= PayFx.ProgressiveIINStartDate;
            if (HAS_TAXDOC == null)
                pfx.HasTaxDoc = pfx.IinEx > 0.0M;
            else
                pfx.HasTaxDoc = HAS_TAXDOC.Value;

            pfx.Pay = PAY_TAXED;
            pfx.PayNs = PAY_NOSAI;
            pfx.PayNt = PAY_NOTTAXED;

            pfx.DNS = DNSI;

            pfx.IIN = IIN;
            pfx.Cash = CASH;
        }

        /// <summary>
        /// Takes pay, DNS, IIN and cash from a calculator; scales the four relief amounts to the calculator's used relief.
        /// </summary>
        public void SetFrom(PayFx pfx)
        {
            PAY_TAXED = pfx.Pay;
            PAY_NOSAI = pfx.PayNs;
            PAY_NOTTAXED = pfx.PayNt;

            DNSI = pfx.DNS;

            decimal d1 =
                UNTAXED_MINIMUM +
                IINEX_DEPENDANTS +
                IINEX2 +
                IINEX_EXP;

            if (d1 > 0.0M)
            {
                decimal r = pfx.UsedIinEx / d1;
                UNTAXED_MINIMUM *= r;
                IINEX_DEPENDANTS *= r;
                IINEX2 *= r;
                IINEX_EXP *= r;
            }

            IIN = pfx.IIN;
            CASH = pfx.Cash;

            HAS_TAXDOC = pfx.HasTaxDoc;
        }

        /// <summary>
        /// Net cash value of the NP parts (each capped at its pay type) as if they were the whole pay.
        /// </summary>
        public decimal RecalcCashNotPaid()
        {
            CASH_NOTPAID = 0.0M;
            if (NOTPAID_TAXED == 0.0M && NOTPAID_NOSAI == 0.0M && NOTPAID_NOTTAXED == 0.0M) return 0.0M;
            var pfx = new PayFx();
            SetTo(pfx);
            pfx.Pay = Math.Min(PAY_TAXED, NOTPAID_TAXED);
            pfx.PayNs = Math.Min(PAY_NOSAI, NOTPAID_NOSAI);
            pfx.PayNt = Math.Min(PAY_NOTTAXED, NOTPAID_NOTTAXED);
            pfx.CalcAll();
            CASH_NOTPAID = pfx.Cash;
            return CASH_NOTPAID;
        }

        /// <summary>
        /// Unrounded recalculation plus CASH_NOTPAID. Not called anywhere.
        /// </summary>
        public void RecalcA()
        {
            var pfx = new PayFx();
            SetTo(pfx);
            pfx.CalcAll();
            SetFrom(pfx);

            CASH_NOTPAID = 0.0M;
            if (NOTPAID_TAXED == 0.0M && NOTPAID_NOSAI == 0.0M && NOTPAID_NOTTAXED == 0.0M) return;

            pfx.Pay = Math.Min(PAY_TAXED, NOTPAID_TAXED);
            pfx.PayNs = Math.Min(PAY_NOSAI, NOTPAID_NOSAI);
            pfx.PayNt = Math.Min(PAY_NOTTAXED, NOTPAID_NOTTAXED);
            pfx.CalcAll();
            CASH_NOTPAID = pfx.Cash;
        }

        /// <summary>
        /// Rounds the amounts to cents, recalculates rounded, splits the used relief exactly over the four relief
        /// amounts, and recomputes CASH_NOTPAID.
        /// </summary>
        public void RecalcAndRound()
        {
            PAY_TAXED = KlonsData.RoundA(PAY_TAXED, 2);
            PAY_NOSAI = KlonsData.RoundA(PAY_NOSAI, 2);
            PAY_NOTTAXED = KlonsData.RoundA(PAY_NOTTAXED, 2);
            NOTPAID_TAXED = KlonsData.RoundA(NOTPAID_TAXED, 2);
            NOTPAID_NOSAI = KlonsData.RoundA(NOTPAID_NOSAI, 2);
            NOTPAID_NOTTAXED = KlonsData.RoundA(NOTPAID_NOTTAXED, 2);
            PFNT = KlonsData.RoundA(PFNT, 2);
            LIT = KlonsData.RoundA(LIT, 2);
            HIT = KlonsData.RoundA(HIT, 2);
            PFT = KlonsData.RoundA(PFT, 2);
            LINT = KlonsData.RoundA(LINT, 2);
            HINT = KlonsData.RoundA(HINT, 2);

            var pfx = new PayFx();
            SetTo(pfx);
            pfx.CalcAllAndRound();
            SetFrom(pfx);

            if (pfx.IinEx > 0.0M)
            {
                UNTAXED_MINIMUM = KlonsData.RoundA(UNTAXED_MINIMUM, 2);
                IINEX_DEPENDANTS = KlonsData.RoundA(IINEX_DEPENDANTS, 2);
                IINEX2 = KlonsData.RoundA(IINEX2, 2);
                IINEX_EXP = KlonsData.RoundA(IINEX_EXP, 2);
                var dd = new decimal[] { UNTAXED_MINIMUM, IINEX_DEPENDANTS, IINEX2, IINEX_EXP };
                PayFxA.MakeExactSum(pfx.UsedIinEx, dd);
                UNTAXED_MINIMUM = dd[0];
                IINEX_DEPENDANTS = dd[1];
                IINEX2 = dd[2];
                IINEX_EXP = dd[3];
            }

            CASH_NOTPAID = 0.0M;
            if (NOTPAID_TAXED == 0.0M && NOTPAID_NOSAI == 0.0M && NOTPAID_NOTTAXED == 0.0M) return;

            pfx.Pay = Math.Min(PAY_TAXED, NOTPAID_TAXED);
            pfx.PayNs = Math.Min(PAY_NOSAI, NOTPAID_NOSAI);
            pfx.PayNt = Math.Min(PAY_NOTTAXED, NOTPAID_NOTTAXED);
            pfx.CalcAllAndRound();
            CASH_NOTPAID = pfx.Cash;
        }

    }

}
