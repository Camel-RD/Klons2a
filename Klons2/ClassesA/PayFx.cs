using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using KlonsF.Classes;

namespace KlonsA.Classes
{
    /// <summary>
    /// Payroll tax arithmetic for one amount of pay (one position, one sheet row or a total): employee social
    /// insurance (VSAOI, DNS), personal income tax (IIN) and net cash, plus the inverse – which gross pay yields a
    /// wanted net amount (GetPayByIncCash*).
    /// <para>
    /// Income parts: <see cref="Pay"/> = taxable and subject to social insurance; <see cref="PayNs"/> = taxable but
    /// not subject to social insurance; <see cref="PayNt"/> = not taxed. <see cref="IinEx"/> = IIN reliefs available
    /// (untaxed minimum, dependants, disability …), <see cref="UsedIinEx"/> = part actually used.
    /// Rates come from A_RATES via CalcRInfo: Sr employee social-insurance rate, Ir basic IIN rate, Ir2 higher rate,
    /// IM monthly threshold for the higher rate.
    /// </para>
    /// </summary>
    public class PayFx
    {
        /// <summary>Basic IIN rate as a fraction (A_RATES IIN_LIKME / 100). The defaults are the 2018 values and are
        /// overwritten by <see cref="SetFrom(CalcRInfo)"/> or <see cref="SetFrom(PayFx)"/>, or set directly by the caller
        /// (BonusCalcInfo.CalcFromEndC sets Ir, Ir2, Sr and IM itself).</summary>
        public decimal Ir { get; set; } = 0.2M;
        /// <summary>Higher IIN rate (IIN_LIKME_2) for 2018–2024. Outside those years CalcRInfo sets it equal to
        /// <see cref="Ir"/>, which is what keeps the single-rate formulas below correct where they are written with Ir2.</summary>
        public decimal Ir2 { get; set; } = 0.23M;
        /// <summary>Employee social insurance rate (DNS, darba ņēmēja VSAOI) as a fraction; applies to <see cref="Pay"/> only.</summary>
        public decimal Sr { get; set; } = 0.11M;

        /// <summary>Income that is subject to both social insurance and IIN.</summary>
        public decimal Pay { get; set; } = 0.0M;
        /// <summary>Income subject to IIN but not to social insurance ("NoSAI").</summary>
        public decimal PayNs { get; set; } = 0.0M;
        /// <summary>Income that is neither taxed nor insured; only passes through to <see cref="Cash"/>.</summary>
        public decimal PayNt { get; set; } = 0.0M;
        /// <summary>IIN reliefs available for this amount (untaxed minimum, dependants, disability, ...), in EUR of base.</summary>
        public decimal IinEx { get; set; } = 0.0M; 
        /// <summary>The part of <see cref="IinEx"/> actually used; less than IinEx when the base is too small.</summary>
        public decimal UsedIinEx { get; set; } = 0.0M;

        /// <summary>Employee social insurance = Pay × Sr.</summary>
        public decimal DNS { get; set; } = 0.0M;
        /// <summary>Personal income tax withheld.</summary>
        public decimal IIN { get; set; } = 0.0M;
        /// <summary>Net amount: Pay + PayNs + PayNt − DNS − IIN.</summary>
        public decimal Cash { get; set; } = 0.0M;

        /// <summary>True for periods inside 2018–2024 (<see cref="ProgressiveIINStartDate"/>..<see cref="ProgressiveIINEndDate"/>):
        /// selects the two-rate formulas.</summary>
        public bool HasProgressiveIIN { get; set; } = false;
        /// <summary>The employee has submitted the tax book (algas nodokļa grāmatiņa) to this employer, i.e. this is the
        /// main place of work. Without it, 2018–2024 withholding uses the higher rate on all income.</summary>
        public bool HasTaxDoc { get; set; } = false;

        /// <summary>Monthly income threshold for the higher rate (A_RATES IIN_SLIEKSNIS_1); 0 means "no threshold".</summary>
        public decimal IM = 1667.0M;
        // Progressive withholding (20% up to 1667 EUR/month, 23% above, with a tax book) applied 2018–2024. From
        // 2025 the employer withholds a single 25.5% on the whole monthly income for employees insured in Latvia
        // (the 33% annual-income rate is settled through the solidarity tax / annual return), so the single-rate
        // branch is used again. The monthly 33% withholding above 8775 EUR for employees without Latvian social
        // insurance (A1 certificate) is not modelled.
        public static readonly DateTime ProgressiveIINStartDate = new DateTime(2018, 1, 1);
        public static readonly DateTime ProgressiveIINEndDate = new DateTime(2024, 12, 31);

        /// <summary>Empty calculator with the default rates. Callers set the rates with SetFrom before calculating;
        /// note the default is progressive.</summary>
        public PayFx(bool hasProgressiveIIN = true)
        {
            HasProgressiveIIN = hasProgressiveIIN;
        }

        /// <summary>Calculator with the person's rates and divided reliefs for the period (see <see cref="SetFrom(CalcRInfo)"/>).</summary>
        public PayFx(CalcRInfo cri)
        {
            SetFrom(cri);
        }

        /// <summary>Sets the three income parts.</summary>
        public void SetPay(decimal pay, decimal payns, decimal paynt)
        {
            Pay = pay;
            PayNs = payns;
            PayNt = paynt;
        }

        /// <summary>Copies amounts, rates and mode flags from another calculator.</summary>
        public virtual void SetFrom(PayFx from)
        {
            Pay = from.Pay;
            PayNs = from.PayNs;
            PayNt = from.PayNt;
            IinEx = from.IinEx;
            UsedIinEx = from.UsedIinEx;
            DNS = from.DNS;
            IIN = from.IIN;
            Cash = from.Cash;

            Ir = from.Ir;
            Ir2 = from.Ir2;
            Sr = from.Sr;
            IM = from.IM;
            HasTaxDoc = from.HasTaxDoc;
            HasProgressiveIIN = from.HasProgressiveIIN;
        }

        /// <summary>
        /// Takes rates, threshold, tax-book flag and mode from the person's rate info for the period. Rates in
        /// CalcRInfo are percentages, here fractions. Reliefs are <c>ExDivided</c>: the month's reliefs already divided
        /// between this employer's income parts.
        /// </summary>
        public virtual void SetFrom(CalcRInfo from)
        {
            Ir = from.RateIIN / 100.0M;
            Ir2 = from.RateIIN2 / 100.0M;
            Sr = from.RateDNSN / 100.0M;
            IM = from.IINMargin;
            HasTaxDoc = from.HasTaxDoc;
            HasProgressiveIIN = from.UseProgresiveIINRate;
            IinEx = from.ExDivided.SumIINExemptsAll();
        }

        /// <summary>Adds the amounts of another calculator. <see cref="IinEx"/> is deliberately not added: reliefs belong
        /// to the person and month, not to each part.</summary>
        public void Add(PayFx from)
        {
            if (from == null) return;
            Pay += from.Pay;
            PayNs += from.PayNs;
            PayNt += from.PayNt;
            //IinEx += from.IinEx;
            UsedIinEx += from.UsedIinEx;
            DNS += from.DNS;
            IIN += from.IIN;
            Cash += from.Cash;
        }

        /// <summary>Subtracts the amounts of another calculator (IinEx left alone, as in <see cref="Add"/>).</summary>
        public void Subtract(PayFx from)
        {
            Pay -= from.Pay;
            PayNs -= from.PayNs;
            PayNt -= from.PayNt;
            UsedIinEx -= from.UsedIinEx;
            DNS -= from.DNS;
            IIN -= from.IIN;
            Cash -= from.Cash;
        }

        /// <summary>Rounds to cents, half away from zero.</summary>
        public static decimal RoundA(decimal d)
        {
            return KlonsData.RoundA(d, 2);
        }

        /// <summary>
        /// Computes DNS and IIN without rounding (used inside iterative and proportional calculations):
        /// <list type="bullet">
        /// <item>Single rate: IIN = (Pay + PayNs − DNS − reliefs) × Ir, reliefs limited to the available base.</item>
        /// <item>Progressive with tax book, income ≤ IM: same as single rate.</item>
        /// <item>Progressive with tax book, income &gt; IM: (IM − DNS − reliefs) × Ir + (income − IM) × Ir2; if negative,
        /// IIN = 0 and the unused part of the reliefs is given back.</item>
        /// <item>Progressive without tax book (no reliefs should apply): (income − reliefs) × Ir2 − DNS × Ir, floored at
        /// zero – see ISSUES.md #A-1.</item>
        /// </list>
        /// </summary>
        public decimal CalcIIN()
        {
            DNS = Pay * Sr;
            // Single rate (before 2018, and from 2025): one rate on income after DNS and reliefs.
            if (!HasProgressiveIIN)
            {
                UsedIinEx = Math.Min(Pay + PayNs - DNS, IinEx);
                IIN = (Pay + PayNs - DNS - UsedIinEx) * Ir;
                return IIN;
            }

            if (HasTaxDoc)
            {
                // Main employer, 2018–2024: below the threshold this is the single-rate formula with Ir.
                if (IM == 0M || Pay + PayNs <= IM)
                {
                    UsedIinEx = Math.Min(Pay + PayNs - DNS, IinEx);
                    IIN = (Pay + PayNs - DNS - UsedIinEx) * Ir;
                    return IIN;
                }
                else
                {
                    UsedIinEx = IinEx;
                    // Above the threshold: the first IM euros less DNS and reliefs at Ir, the excess over IM at Ir2.
                    // DNS and reliefs are all taken from the lower band. If that band goes negative (reliefs larger than
                    // IM − DNS), the excess reliefs reduce the upper band's tax at Ir; if the total is still negative,
                    // IIN is 0 and the unused reliefs (IIN / Ir) are given back.
                    decimal iin1 = (IM - Pay * Sr - IinEx) * Ir;
                    decimal iin2 = (Pay + PayNs - IM) * Ir2;
                    IIN = iin1 + iin2;
                    if (IIN < 0.0M)
                    {
                        UsedIinEx += IIN / Ir;
                        IIN = 0.0M;
                    }
                    return IIN;
                }
            }
            else
            {
                UsedIinEx = IinEx;
                // No tax book, 2018–2024: all income at Ir2, DNS credited at Ir (ISSUES.md #A-1). If negative, IIN is 0
                // and UsedIinEx is set to the relief at which IIN would just reach 0.
                IIN = (Pay + PayNs - UsedIinEx) * Ir2 - DNS * Ir;
                if(IIN < 0.0M)
                {
                    IIN = 0.0M;
                    UsedIinEx = Pay + PayNs - DNS * Ir / Ir2;  // relief amount that makes (Pay + PayNs − x) × Ir2 = DNS × Ir
                }
                return IIN;
            }
        }

        /// <summary>Same as <see cref="CalcIIN"/> but rounds inputs and results to cents (half away from zero).</summary>
        public decimal CalcIINAndRound()
        {
            Pay = RoundA(Pay);
            PayNs = RoundA(PayNs);
            PayNt = RoundA(PayNt);
            IinEx = RoundA(IinEx);
            DNS = RoundA(Pay * Sr);

            if (!HasProgressiveIIN)
            {
                UsedIinEx = Math.Min(Pay + PayNs - DNS, IinEx);
                IIN = (Pay + PayNs - DNS - UsedIinEx) * Ir;
                IIN = RoundA(IIN);
                return IIN;
            }

            if (HasTaxDoc)
            {
                if (IM == 0M || Pay + PayNs <= IM)
                {
                    UsedIinEx = Math.Min(Pay + PayNs - DNS, IinEx);
                    IIN = (Pay + PayNs - DNS - UsedIinEx) * Ir;
                    IIN = RoundA(IIN);
                    return IIN;
                }
                else
                {
                    UsedIinEx = IinEx;
                    // Same banding as CalcIIN, on rounded DNS; the tax is rounded once, after adding the bands.
                    decimal iin1 = (IM - DNS - IinEx) * Ir;
                    decimal iin2 = (Pay + PayNs - IM) * Ir2;
                    IIN = RoundA(iin1 + iin2);
                    if (IIN < 0.0M)
                    {
                        UsedIinEx += RoundA(IIN / Ir);
                        IIN = 0.0M;
                    }
                    return IIN;
                }
            }
            else
            {
                UsedIinEx = IinEx;
                IIN = RoundA((Pay + PayNs - UsedIinEx) * Ir2 - DNS * Ir);
                if (IIN < 0.0M)
                {
                    IIN = 0.0M;
                    UsedIinEx = RoundA(Pay + PayNs - DNS * Ir / Ir2);
                }
                return IIN;
            }
        }


        /// <summary>Net cash = all income − employee social insurance − IIN (unrounded).</summary>
        public decimal CalcAll()
        {
            DNS = Pay * Sr;
            decimal iin = CalcIIN();
            Cash = Pay + PayNs + PayNt - DNS - iin;
            return Cash;
        }

        /// <summary>Rounded variant of <see cref="CalcAll"/>: amounts, DNS and IIN in cents, cash as the remainder.
        /// Used by the tax split (PayFxA/PayFxB), pay lists and the vacation calculation; the sheet's own DNS and IIN come
        /// from SalaryCalcInfo/SalaryCalcTInfo.</summary>
        public decimal CalcAllAndRound()
        {
            CalcIINAndRound();
            Cash = Pay + PayNs + PayNt - DNS - IIN;
            return Cash;
        }


        /// <summary>Adds only the income parts of another calculator.</summary>
        public void AddPay(PayFx pfrom)
        {
            Pay += pfrom.Pay;
            PayNs += pfrom.PayNs;
            PayNt += pfrom.PayNt;
        }

        /// <summary>Rounds the other calculator's income parts to cents (changing it), then adds them.</summary>
        public void AddPayRound(PayFx pfrom)
        {
            pfrom.Pay = RoundA(pfrom.Pay);
            pfrom.PayNs = RoundA(pfrom.PayNs);
            pfrom.PayNt = RoundA(pfrom.PayNt);
            Pay += pfrom.Pay;
            PayNs += pfrom.PayNs;
            PayNt += pfrom.PayNt;
        }

        /// <summary>
        /// Inverse calculation: the new total gross <see cref="Pay"/> at which net cash is <paramref name="dcash"/>
        /// higher than with the current pay (e.g. a bonus agreed as a net amount). For dcash &lt;= 0 the current pay (no
        /// gross added). Single rate and progressive without tax book use GetPayByIncCashA (written
        /// with Ir2 and the DNS credit at Ir, exact for both: IIN = (P + PayNs − IinEx)·Ir2 − DNS·Ir); progressive with
        /// tax book uses GetPayByIncCashB.
        /// </summary>
        public decimal GetPayByIncCash(decimal dcash)
        {
            if (dcash <= 0.0M) return Pay;
            if (!HasProgressiveIIN) return GetPayByIncCashA(dcash);
            if (HasTaxDoc) return GetPayByIncCashB(dcash);
            return GetPayByIncCashA(dcash);
        }

        /// <summary>
        /// Single rate. Net cash per extra euro of gross is (1 − Sr) while the reliefs still cover the base, then
        /// (1 − Sr)(1 − Ir). The code is written with Ir2: in single-rate periods CalcRInfo sets Ir2 = Ir, so
        /// px1 = (IinEx − PayNs) / (1 − Sr) and the second slope is (1 − Sr)(1 − Ir). Returns the new total gross
        /// <see cref="Pay"/>, not the increase.
        /// </summary>
        public decimal GetPayByIncCashA(decimal dcash)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay;
            decimal dcashleft = dcash;

            decimal px1 = (IinEx - PayNs) * Ir2 / (Ir2 - Sr * Ir);  // gross at which IIN starts (reliefs used up)

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                decimal dcash1 = dpay1 * (1 - Sr);
                dcash1 = Math.Min(dcash1, dcashleft);
                dpay1 = dcash1 / (1 - Sr);
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = 0.0M;
            if (dcashleft > 0.0M)
            {
                decimal dcash2 = dcashleft;
                dpay2 = dcash2 / (1 - Sr - Ir2 + Sr * Ir);
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            return calcpay;
        }

        /// <summary>
        /// Progressive with tax book (2018–2024). Gross is raised through up to four zones, each with its own net
        /// cash per gross euro:
        /// <list type="number">
        /// <item>up to px1, where the reliefs stop covering the base: (1 − Sr), no IIN;</item>
        /// <item>up to px2 = the threshold IM: (1 − Sr)(1 − Ir);</item>
        /// <item>up to px3, only when reliefs exceed the lower band: IIN stays 0, (1 − Sr);</item>
        /// <item>beyond: 1 − Sr − Ir2 + Sr·Ir (Ir2 on the gross, DNS credited at Ir).</item>
        /// </list>
        /// px3 solves (IM − Sr·P − IinEx)·Ir + (P + PayNs − IM)·Ir2 = 0. Returns the new total gross.
        /// </summary>
        public decimal GetPayByIncCashB(decimal dcash)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay;
            decimal payleft1 = Math.Max(IM - Pay - PayNs, 0.0M);  // unused
            decimal dcashleft = dcash;

            decimal px1 = (IinEx - PayNs) / (1.0M - Sr);
            decimal px2 = IM - PayNs;
            decimal px3 = (IinEx * Ir - PayNs * Ir2 + IM * (Ir2 - Ir)) / (Ir2 - Sr * Ir);
            px1 = Math.Min(px1, px2);
            px3 = Math.Max(px2, px3);

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                decimal dcash1 = dpay1 * (1 - Sr);
                dcash1 = Math.Min(dcash1, dcashleft);
                dpay1 = dcash1 / (1 - Sr);
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = px2 - calcpay;
            if (dpay2 > 0.0M && dcashleft > 0.0M)
            {
                decimal dcash2 = dpay2 * (1 - Sr) * (1 - Ir);
                dcash2 = Math.Min(dcash2, dcashleft);
                dpay2 = dcash2 / (1 - Sr) / (1 - Ir);
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            decimal dpay3 = px3 - calcpay;
            if (dpay3 > 0.0M && dcashleft > 0.0M)
            {
                decimal dcash3 = dpay3 * (1 - Sr);
                dcash3 = Math.Min(dcash3, dcashleft);
                dpay3 = dcash3 / (1 - Sr);
                calcpay += dpay3;
                dcashleft -= dcash3;
            }

            decimal dpay4 = 0.0M;
            if (dcashleft > 0.0M)
            {
                decimal dcash4 = dcashleft;
                dpay4 = dcash4 / (1 - Sr - Ir2 + Ir * Sr);
                calcpay += dpay4;
                dcashleft -= dcash4;
            }

            return calcpay;
        }

        /// <summary>No-relief variant of the top zone only: net per gross 1 − Sr − Ir2 + Sr·Ir. Not called anywhere.</summary>
        public decimal GetPayByIncCashC(decimal dcash)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay;
            decimal dcashleft = dcash;

            decimal dpay1 = 0.0M;
            if (dcashleft > 0.0M)
            {
                decimal dcash1 = dcashleft;
                dpay1 = dcash1 / (1 - Sr - Ir2 + Sr * Ir);
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            return calcpay;
        }

        /// <summary>
        /// Not called (was meant for progressive without tax book; GetPayByIncCashA is used instead). It uses the
        /// single-rate zones ((1 − Sr), then (1 − Sr)(1 − Ir)), which give too little gross in that mode.
        /// </summary>
        public decimal GetPayByIncCashD(decimal dcash)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay;
            decimal dcashleft = dcash;

            decimal px1 = (IinEx - PayNs) / (1.0M - Sr);

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                decimal dcash1 = dpay1 * (1 - Sr);
                dcash1 = Math.Min(dcash1, dcashleft);
                dpay1 = dcash1 / (1 - Sr);
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = 0.0M;
            if (dcashleft > 0.0M)
            {
                decimal dcash2 = dcashleft;
                dpay2 = dcash2 / (1 - Sr) / (1 - Ir);
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            return calcpay;
        }

        /// <summary>
        /// Partial payout (PayListCalcInfo): given what is already paid (this calculator's Pay/PayNs/PayNt) and the
        /// still unpaid parts <paramref name="apay"/>, <paramref name="apayns"/>, <paramref name="apaynt"/>, finds the
        /// fraction x (0..1) of the unpaid parts that raises net cash by <paramref name="dcash"/>. The same fraction
        /// is taken of all three parts, capped at the whole remainder. Adds the chosen parts to Pay/PayNs/PayNt.
        /// The return value is meant to be the net cash covered, but the last zone subtracts the whole remaining
        /// dcash even when x was capped, so it returns dcash (and zone 1 can overstate when xx1 &gt; 1). The only caller,
        /// PayListCalcInfo.Calc1, ignores it and recalculates forward. Zones as in GetPayByIncCash*.
        /// A remainder with only untaxed pay is handled here (the zone formulas divide by the taxed and NoSAI parts):
        /// untaxed pay passes into cash in full, so x = dcash / apaynt.
        /// </summary>
        public decimal IncPayByIncCash(decimal dcash, decimal apay, decimal apayns, decimal apaynt)
        {
            if (apay == 0.0M && apayns == 0.0M)
            {
                if (dcash <= 0.0M || apaynt <= 0.0M) return 0.0M;
                decimal x = Math.Min(1.0M, dcash / apaynt);
                PayNt += apaynt * x;
                return apaynt * x;
            }
            if (!HasProgressiveIIN) return IncPayByIncCashA(dcash, apay, apayns, apaynt);
            if(HasTaxDoc) return IncPayByIncCashB(dcash, apay, apayns, apaynt);
            return IncPayByIncCashD(dcash, apay, apayns, apaynt);
        }


        /// <summary>Single rate. Zone 1 (reliefs cover the base): untaxed pay passes in full, Pay at (1 − Sr).
        /// Zone 2: Pay at (1 − Sr)(1 − Ir), PayNs at (1 − Ir), PayNt in full.</summary>
        public decimal IncPayByIncCashA(decimal dcash, decimal apay, decimal apayns, decimal apaynt)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay + PayNs + PayNt;
            decimal dcashleft = dcash;

            decimal xx1 = (IinEx - Pay * (1 - Sr) - PayNs) / (apay * (1 - Sr) + apayns);  // fraction at which reliefs are used up
            decimal px1 = Pay + PayNs + PayNt;
            decimal px2 = px1;
            px1 += (apay + apayns + apaynt) * xx1;
            px2 += apay + apayns + apaynt;

            px1 = Math.Min(px1, px2);

            decimal xs = 0.0M;
            decimal x1 = 0M, x2 = 0M;
            decimal dcash1 = 0M, dcash2 = 0M;

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                dcash1 = (apay * (1 - Sr) + apayns + apaynt) * xx1;
                dcash1 = Math.Min(dcash1, dcashleft);
                x1 = dcash1 / (apay * (1 - Sr) + apayns + apaynt);
                x1 = Math.Min(1.0M, x1);
                xs = x1;
                dpay1 = (apay + apayns + apaynt) * x1;
                Pay += apay * x1;
                PayNs += apayns * x1;
                PayNt += apaynt * x1;
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = px2 - calcpay;
            if (dpay2 > 0.0M && dcashleft > 0.0M)
            {
                dcash2 = dcashleft;
                x2 = dcash2 / (apay * (1 - Sr) * (1 - Ir) + apayns * (1 - Ir) + apaynt);
                x2 = Math.Min(1.0M - xs, x2);
                xs += x2;
                dpay2 = (apay + apayns + apaynt) * x2;
                Pay += apay * x2;
                PayNs += apayns * x2;
                PayNt += apaynt * x2;
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            return dcash - dcashleft;

        }


        /// <summary>
        /// Progressive with tax book: four zones as in <see cref="GetPayByIncCashB"/>, expressed as fractions of the
        /// remainder: xx1 = reliefs used up, xx2 = income reaches IM, xx3 = IIN becomes positive above IM.
        /// </summary>
        public decimal IncPayByIncCashB(decimal dcash, decimal apay, decimal apayns, decimal apaynt)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay + PayNs + PayNt;
            decimal dcashleft = dcash;

            decimal xx1 = (IinEx - Pay * (1 - Sr) - PayNs) / (apay * (1 - Sr) + apayns);
            decimal xx2 = (IM - Pay - PayNs) / (apay + apayns);  // fraction at which income reaches the threshold
            decimal xx3 = -(Pay * (Ir2 - Sr * Ir) + PayNs * Ir2 - IM * (Ir2 - Ir) - IinEx * Ir);
            xx3 /= (apay * (Ir2 - Sr * Ir) + apayns * Ir2);

            xx1 = Math.Min(xx1, xx2);
            xx3 = Math.Max(xx3, xx2);

            decimal px1 = Pay + PayNs + PayNt;
            decimal px2 = IM + PayNt;
            decimal px3 = px1;
            px1 += (apay + apayns + apaynt) * xx1;
            px3 += (apay + apayns + apaynt) * xx3;

            px1 = Math.Min(px1, px2);
            px3 = Math.Max(px2, px3);

            decimal xs = 0.0M;
            decimal x1 = 0M, x2 = 0M, x3 = 0M, x4 = 0M;
            decimal dcash1 = 0M, dcash2 = 0M, dcash3 = 0M, dcash4 = 0M;

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                dcash1 = (apay * (1 - Sr) + apayns + apaynt) * xx1;
                dcash1 = Math.Min(dcash1, dcashleft);
                x1 = dcash1 / (apay * (1 - Sr) + apayns + apaynt);
                x1 = Math.Min(1.0M, x1);
                xs = x1;
                dpay1 = (apay + apayns + apaynt) * x1;
                Pay += apay * x1;
                PayNs += apayns * x1;
                PayNt += apaynt * x1;
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = px2 - calcpay;
            if (dpay2 > 0.0M && dcashleft > 0.0M)
            {
                dcash2 = (apay * (1 - Sr) * (1 - Ir) + apayns * (1 - Ir) + apaynt) * (xx2 - xs);
                dcash2 = Math.Min(dcash2, dcashleft);
                x2 = dcash2 / (apay * (1 - Sr) * (1 - Ir) + apayns * (1 - Ir) + apaynt);
                x2 = Math.Min(1.0M - xs, x2);
                xs += x2;
                dpay2 = (apay + apayns + apaynt) * x2;
                Pay += apay * x2;
                PayNs += apayns * x2;
                PayNt += apaynt * x2;
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            decimal dpay3 = px3 - calcpay;
            if (dpay3 > 0.0M && dcashleft > 0.0M)
            {
                dcash3 = (apay * (1 - Sr) + apayns + apaynt) * (xx3-xs);
                dcash3 = Math.Min(dcash3, dcashleft);
                x3 = dcash3 / (apay * (1 - Sr) + apayns + apaynt);
                x3 = Math.Min(1.0M - xs, x3);
                xs += x3;
                dpay3 = (apay + apayns + apaynt) * x3;
                Pay += apay * x3;
                PayNs += apayns * x3;
                PayNt += apaynt * x3;
                calcpay += dpay3;
                dcashleft -= dcash3;
            }

            decimal dpay4 = 0.0M;
            if (dcashleft > 0.0M)
            {
                dcash4 = dcashleft;
                x4 = dcash4 / (apay * (1 - Sr - Ir2 + Ir * Sr) + apayns * (1 - Ir2) + apaynt);
                x4 = Math.Min(1.0M - xs, x4);
                xs += x4;
                dpay4 = (apay + apayns + apaynt) * x4;
                Pay += apay * x4;
                PayNs += apayns * x4;
                PayNt += apaynt * x4;
                calcpay += dpay4;
                dcashleft -= dcash4;
            }

            return dcash - dcashleft;

        }

        /// <summary>Top-zone-only variant (no reliefs, everything at Ir2 with DNS credited at Ir). Not called anywhere.</summary>
        public decimal IncPayByIncCashC(decimal dcash, decimal apay, decimal apayns, decimal apaynt)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay + PayNs + PayNt;
            decimal dcashleft = dcash;

            decimal px1 = Pay + PayNs + PayNt;
            px1 += apay + apayns + apaynt;

            decimal x1 = 0M;
            decimal dcash1 = 0M;

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M && dcashleft > 0.0M)
            {
                dcash1 = dcashleft;
                x1 = dcash1 / (apay * (1 - Sr - Ir2 + Sr * Ir) + apayns * (1 - Ir2) + apaynt);
                x1 = Math.Min(1.0M, x1);
                dpay1 = (apay + apayns + apaynt) * x1;
                Pay += apay * x1;
                PayNs += apayns * x1;
                PayNt += apaynt * x1;
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            return dcash - dcashleft;
        }

        /// <summary>Progressive without tax book. Zone 1 until (base − reliefs)·Ir2 = DNS·Ir; then net per euro
        /// 1 − Sr − Ir2 + Sr·Ir on Pay, 1 − Ir2 on PayNs. Matches CalcIIN for this mode.</summary>
        public decimal IncPayByIncCashD(decimal dcash, decimal apay, decimal apayns, decimal apaynt)
        {
            if (dcash <= 0.0M) return 0.0M;

            decimal calcpay = Pay + PayNs + PayNt;
            decimal dcashleft = dcash;

            decimal xx1 = ((IinEx - Pay - PayNs) * Ir2 + Pay * Sr * Ir) / ((apay + apayns) * Ir2 - apay * Sr * Ir);
            decimal px1 = Pay + PayNs + PayNt;
            decimal px2 = px1;
            px1 += (apay + apayns + apaynt) * xx1;
            px2 += apay + apayns + apaynt;

            px1 = Math.Min(px1, px2);

            decimal xs = 0.0M;
            decimal x1 = 0M, x2 = 0M;
            decimal dcash1 = 0M, dcash2 = 0M;

            decimal dpay1 = px1 - calcpay;
            if (dpay1 > 0.0M)
            {
                dcash1 = (apay * (1 - Sr) + apayns + apaynt) * xx1;
                dcash1 = Math.Min(dcash1, dcashleft);
                x1 = dcash1 / (apay * (1 - Sr) + apayns + apaynt);
                x1 = Math.Min(1.0M, x1);
                xs = x1;
                dpay1 = (apay + apayns + apaynt) * x1;
                Pay += apay * x1;
                PayNs += apayns * x1;
                PayNt += apaynt * x1;
                calcpay += dpay1;
                dcashleft -= dcash1;
            }

            decimal dpay2 = px2 - calcpay;
            if (dpay2 > 0.0M && dcashleft > 0.0M)
            {
                dcash2 = dcashleft;
                x2 = dcash2 / (apay * (1 - Sr - Ir2 + Sr*Ir) + apayns * (1 - Ir2) + apaynt);
                x2 = Math.Min(1.0M - xs, x2);
                xs += x2;
                dpay2 = (apay + apayns + apaynt) * x2;
                Pay += apay * x2;
                PayNs += apayns * x2;
                PayNt += apaynt * x2;
                calcpay += dpay2;
                dcashleft -= dcash2;
            }

            return dcash - dcashleft;

        }

        /// <summary>
        /// Moves a rounding difference onto the rows in 0.01 steps until they add up to <paramref name="sum"/>. The steps go
        /// to the non-zero rows (all rows if every row is 0), largest absolute amount first, round robin; null rows are
        /// skipped. A remainder below a cent (amounts with more decimals) goes to the largest row. Always ends.
        /// </summary>
        public static decimal MakeExactSum(decimal sum, IEnumerable<PayFx> list,
            Func<PayFx, decimal> fgetval, Action<PayFx, decimal> fsetval)
        {
            var rows = list.Where(d => d != null).ToList();
            decimal cursum = rows.Sum(d => fgetval(d));
            if (cursum == sum || rows.Count == 0) return cursum;
            decimal step = cursum < sum ? 0.01M : -0.01M;
            var takers = rows.Where(d => fgetval(d) != 0.0M).ToList();
            if (takers.Count == 0) takers = rows;
            takers = takers.OrderByDescending(d => Math.Abs(fgetval(d))).ToList();
            int k = 0;
            while (Math.Abs(sum - cursum) >= 0.01M)
            {
                var r = takers[k % takers.Count];
                fsetval(r, fgetval(r) + step);
                cursum += step;
                k++;
            }
            if (cursum != sum)
            {
                var r = takers[0];
                fsetval(r, fgetval(r) + (sum - cursum));
                cursum = sum;
            }
            return cursum;
        }

        /// <summary>
        /// <para>Splits one component's tax figures (<paramref name="rowt"/>, already computed on the person total) over
        /// its per-position rows: DNS by insured pay (<c>Pay</c>) and used reliefs by the IIN base <c>Pay + PayNs − DNS</c>,
        /// rounded and made exact with MakeExactSum. A provisional IIN share by IIN base gives each row's cash
        /// (base + PayNt − IIN); cash is made exact, and IIN is then taken as the remainder, so each row satisfies
        /// cash = income − DNS − IIN. Null rows (positions without
        /// this component) are skipped.</para>
        /// <para>The rows' income must add up to rowt's (callers pass shares that do; nothing checks it), otherwise the
        /// rows' IIN no longer adds up to rowt.IIN. When there is no IIN base at all (only untaxed income), IIN and reliefs
        /// are split equally and each row's cash is its own income − DNS − IIN.</para>
        /// </summary>
        public static void SplitAndRound(PayFx rowt, PayFx[] rows)
        {
            var erows = rows.Where(d => d != null);

            decimal dnsbase = erows.Sum(pr => pr.Pay);  // DNS is split by insured pay (equally if there is none)
            if(dnsbase == 0.0M)
            {
                int ct = erows.Count();
                foreach (var pr in erows)
                    pr.DNS = RoundA(rowt.DNS / ct);
            }
            else
            {
                foreach (var pr in erows)
                {
                    pr.DNS = RoundA(rowt.DNS * pr.Pay / dnsbase);
                }
            }

            MakeExactSum(rowt.DNS, rows, d => d.DNS, (d, dval) => d.DNS = dval);

            decimal fulliinbase = erows  // IIN, used reliefs and cash are split by the IIN base Pay + PayNs − DNS
                .Sum(pr => pr.Pay + pr.PayNs - pr.DNS);


            // No IIN base (the component is untaxed income only, e.g. an untaxed % addition): IIN and reliefs (normally 0)
            // are split equally; the cash follows each row's own income, so unequal untaxed shares keep their own net.
            if (fulliinbase == 0.0M)
            {
                int ct = erows.Count();
                foreach (var pr in erows)
                {
                    pr.UsedIinEx = RoundA(rowt.UsedIinEx / ct);
                    pr.IIN = RoundA(rowt.IIN / ct);
                    pr.Cash = pr.Pay + pr.PayNs + pr.PayNt - pr.DNS - pr.IIN;
                }
            }
            else
            {
                foreach (var pr in erows)
                {
                    decimal iinbase = pr.Pay + pr.PayNs - pr.DNS;
                    pr.UsedIinEx = RoundA(rowt.UsedIinEx * iinbase / fulliinbase);
                    pr.IIN = RoundA(rowt.IIN * iinbase / fulliinbase);
                    pr.Cash = iinbase + pr.PayNt - pr.IIN;
                }
            }

            MakeExactSum(rowt.Cash, rows, d => d.Cash, (d, dval) => d.Cash = dval);
            MakeExactSum(rowt.UsedIinEx, rows, d => d.UsedIinEx, (d, dval) => d.UsedIinEx = dval);
            foreach (var pr in erows)
            {
                // IIN is recomputed as the remainder, so each row satisfies Cash = income − DNS − IIN exactly and the
                // rows' IIN adds up to the total's (given the exact sums above, and provided the rows' income adds up
                // to rowt's).
                pr.IIN = pr.Pay + pr.PayNs + pr.PayNt - pr.DNS - pr.Cash;
            }

        }

        /// <summary>
        /// Monthly income threshold for the higher IIN rate: none before 2018, 1667 EUR (20 004 / 12) in 2018–2024,
        /// 8775 EUR (105 300 / 12) from 2025. The 2025 value matters only where the progressive branch runs: pay
        /// lists (PayListCalcInfo.SetTo) enable it for all dates from 2018, which is harmless only because the sheets
        /// store the second rate equal to the first from 2025.
        /// </summary>
        public static decimal GetIINMargin(DateTime dt)
        {
            if (dt < ProgressiveIINStartDate) return 0.0M;
            if (dt > ProgressiveIINEndDate) return 8775.0M;
            else return 1667.0M;
        }


    }
}
