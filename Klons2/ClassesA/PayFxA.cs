using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsA.Classes
{
    /// <summary>
    /// One pay component's tax figures (salary, a bonus, sick pay, ...) with a caption and position for the
    /// tax-split display (FormA_PayFx).
    /// </summary>
    public class PayFx2 : PayFx
    {
        /// <summary>Position title (shown in the tax-split display).</summary>
        public string Position { get; set; } = null;
        /// <summary>Component name shown in the tax-split display (fixed Latvian texts such as "Darba samaksa", or the
        /// addition's name).</summary>
        public string Caption { get; set; } = null;

        /// <summary>
        /// Empty component; rates are set with SetFrom.
        /// </summary>
        public PayFx2(bool hasProgressiveIIN = true) : base(hasProgressiveIIN)
        {
        }

        /// <summary>
        /// Component with the rates and divided reliefs of a period.
        /// </summary>
        public PayFx2(CalcRInfo cri):base(cri)
        {
        }

        /// <summary>
        /// Copies amounts, rates, caption and position.
        /// </summary>
        public virtual void SetFrom(PayFx2 from)
        {
            base.SetFrom(from);
            Caption = from.Caption;
            Position = from.Position;
        }

        /// <summary>
        /// Copies all amounts (including PayNs/PayNt and the computed DNS, IIN, cash), rates and position, not the
        /// caption. Used to take a difference (copy the running total, then subtract the earlier state) and to seed the
        /// salary, average-pay, sick-pay and vacation components (not bonuses, which come from BonusCalcInfo). There only
        /// Pay is set and the copied PayNs/PayNt are cleared (the component has no untaxed income of its own). The block A
        /// information rows keep the copy on purpose (Pay +=, then Subtract).
        /// </summary>
        public virtual void SetFrom(PayFxA from)
        {
            base.SetFrom(from);
            Position = from.Position;
        }

    }

    /// <summary>
    /// Distributes a person's computed social insurance, IIN and cash over the pay components (salary, average-pay
    /// based pay, sick pay, vacation pay, bonuses) so each component's net amount is known – needed for reports
    /// and for paying out components separately. Used directly for a person with one position (SalaryCalcInfo.PFxA);
    /// PayFxB does the same on a multi-position person's total and splits each component over the positions.
    /// </summary>
        /// <remarks>
        /// How the tax is split: components are added one by one (<see cref="AddIncrementallyAndRound(PayFx2)"/>). Each
        /// time the running total is recalculated, and the component gets the difference in DNS, used reliefs, IIN and
        /// cash. So the order of the Do* calls decides which component benefits from the reliefs and the lower band:
        /// salary first, then bonuses, average-pay days, sick pay, vacation, later bonuses. The callers set
        /// <see cref="PayFx.IinEx"/> after the row's own IIN calculation, i.e. to the reliefs the row actually used, so the
        /// split uses the same reliefs. The total's DNS and IIN should then equal the row's (DNS from CalcSAI, IIN from
        /// CalcIIN: same rules, rounded at other points, so a cent off is possible); nothing checks it. Post-IIN items
        /// are added as they are, without DNS/IIN: deductions change cash only, additions only income.
        /// </remarks>
    public class PayFxA : PayFx
    {
        /// <summary>
        /// Position title shown in the tax-split display.
        /// </summary>
        public string Position { get; set; } = null;
        /// <summary>
        /// The components added so far, in order (for the display).
        /// </summary>
        public List<PayFx2> Rows = new List<PayFx2>();

        /// <summary>
        /// Sick-pay component.
        /// </summary>
        public PayFx2 PFx_sickpay = null;
        /// <summary>
        /// Vacation-pay component (blocks B + D, all vacation of this month).
        /// </summary>
        public PayFx2 PFx_vacation = null;
        /// <summary>
        /// Information only: the tax that the earlier-paid vacation (block A, already part of B) would carry on top
        /// of the total. Not added to the total.
        /// </summary>
        public PayFx2 PFx_vacation_prev = null;

        /// <summary>
        /// Additions known before vacation/sick pay (fixed amounts, % of month salary or of pay); taxed right after the
        /// salary.
        /// </summary>
        public List<PayFx2> TempRows0 = new List<PayFx2>();
        /// <summary>Additions computed after vacation/sick pay (incl. net-agreed ones); taxed after vacation.</summary>
        public List<PayFx2> TempRows1 = new List<PayFx2>();
        /// <summary>Post-IIN additions and deductions; added without tax (DoPayFxA_BonusSimpleAdd).</summary>
        public List<PayFx2> TempRows2 = new List<PayFx2>();

        /// <summary>
        /// Empty splitter; rates are set with SetFrom.
        /// </summary>
        public PayFxA(bool hasProgressiveIIN = true) : base(hasProgressiveIIN)
        {
        }

        /// <summary>
        /// Splitter with the row's rates and reliefs.
        /// </summary>
        public PayFxA(CalcRInfo cri):base(cri)
        {
        }


        /// <summary>
        /// Adds time/piece pay as the first component.
        /// </summary>
        public void DoPayFxA_Salary(decimal val)
        {
            if (val == 0.0M) return;
            var px_salary = new PayFx2();
            px_salary.SetFrom(this);  // rates; the total is still empty here (salary goes first), so the copied amounts are 0
            px_salary.Caption = "Darba samaksa";
            px_salary.Pay = val;
            AddIncrementallyAndRound(px_salary);
        }

        /// <summary>
        /// Adds the pay for days paid at average earnings.
        /// </summary>
        public void DoPayFxA_AvPay(decimal val)
        {
            if (val == 0.0M) return;
            var px_avpay = new PayFx2();
            px_avpay.SetFrom(this);
            px_avpay.PayNs = 0.0M;
            px_avpay.PayNt = 0.0M;
            px_avpay.Caption = "Vidējās izpeļņas dienas";
            px_avpay.Pay = val;
            AddIncrementallyAndRound(px_avpay);
        }

        /// <summary>
        /// Adds employer-paid sick pay.
        /// </summary>
        public void DoPayFxA_SickPay(decimal val)
        {
            if (val == 0.0M) return;
            PFx_sickpay = new PayFx2();
            PFx_sickpay.SetFrom(this);
            PFx_sickpay.PayNs = 0.0M;
            PFx_sickpay.PayNt = 0.0M;
            PFx_sickpay.Caption = "Slimības nauda";
            PFx_sickpay.Pay = val;
            AddIncrementallyAndRound(PFx_sickpay);
        }

        /// <summary>
        /// Adds vacation pay (B + D). For block A only the information row PFx_vacation_prev is computed (tax on
        /// top of the current total, then the total is not changed). Only positive amounts are handled: vacation pay
        /// counted into the month's income is never negative (owner, ISSUES.md #A-66). The vacation advance paid with
        /// this month's cash and netted off next month does not pass through here.
        /// </summary>
        public void DoPayFxA_Vacation(decimal val, decimal val_prev)
        {
            if (val_prev > 0.0M)
            {
                PFx_vacation_prev = new PayFx2();
                PFx_vacation_prev.SetFrom(this);
                PFx_vacation_prev.Caption = "Iepriekš izmaksātā atv.n.";
                PFx_vacation_prev.Pay += val_prev;
                PFx_vacation_prev.CalcAllAndRound();
                PFx_vacation_prev.Subtract(this);
            }
            if (val > 0.0M)
            {
                PFx_vacation = new PayFx2();
                PFx_vacation.SetFrom(this);
                PFx_vacation.PayNs = 0.0M;
                PFx_vacation.PayNt = 0.0M;
                PFx_vacation.Caption = "Atvaļinājuma nauda";
                PFx_vacation.Pay = val;
                AddIncrementallyAndRound(PFx_vacation);
            }
        }

        /// <summary>
        /// Adds bonuses one by one; each is taxed incrementally. The objects are BonusCalcInfo.BonusPfx entries: their DNS,
        /// IIN and cash are overwritten here, and BonusCalcInfo.CalcCash copies that cash into the calculation report.
        /// </summary>
        public void DoPayFxA_Bonus(IEnumerable<PayFx2> pfxs)
        {
            foreach (var pfx in pfxs)
            {
                pfx.IinEx = this.IinEx;  // no effect: AddIncrementallyAndRound copies IinEx from the total (row.SetFrom)
                AddIncrementallyAndRound(pfx);
            }
        }

        /// <summary>
        /// Adds post-IIN items as they are (no tax recalculation): deductions after tax and bonuses computed from net pay.
        /// </summary>
        public void DoPayFxA_BonusSimpleAdd(IEnumerable<PayFx2> pfxs)
        {
            foreach (var pfx in pfxs)
            {
                Add(pfx);
            }
            Rows.AddRange(pfxs);
        }

        /// <summary>
        /// Older alternative: adds several components at once and splits the tax by their IIN base. Only reached from
        /// PayFxB's AddEqually overloads, which are not called (the calls are commented out).
        /// </summary>
        public void AddEqally(PayFx2[] rows)
        {
            var p1 = new PayFx();
            p1.SetFrom(this);
            decimal fulliinbase = 0.0M;
            foreach (var pr in rows)
            {
                AddPay(pr);
                pr.DNS = pr.Pay * pr.Sr;
                fulliinbase += pr.Pay + pr.PayNs - pr.DNS;
            }
            CalcAll();
            var p2 = new PayFx();
            p2.SetFrom(this);
            p2.Subtract(p1);
            foreach (var pr in rows)
            {
                decimal iinbase = pr.Pay + pr.PayNs - pr.DNS;
                pr.UsedIinEx = p2.UsedIinEx * iinbase / fulliinbase;
                pr.IIN = p2.IIN * iinbase / fulliinbase;
                pr.Cash = iinbase + pr.PayNt - pr.IIN;
            }
            Rows.AddRange(rows);
        }

        /// <summary>
        /// Rounded AddEqually: DNS by component, IIN and reliefs by IIN base, exact cents. Not used (see AddEqually).
        /// </summary>
        public void AddEqallyAndRound(PayFx2[] rows)
        {
            var p1 = new PayFx();
            p1.SetFrom(this);
            foreach (var pr in rows)
            {
                AddPayRound(pr);
                pr.DNS = RoundA(pr.Pay * pr.Sr);
            }
            CalcAllAndRound();
            var p2 = new PayFx();
            p2.SetFrom(this);
            p2.Subtract(p1);

            MakeExactSum(p2.DNS, rows, d => d.DNS, (d, dval) => d.DNS = dval);
            decimal fulliinbase = rows.Sum(pr => pr.Pay + pr.PayNs - pr.DNS);

            foreach (var pr in rows)
            {
                decimal iinbase = pr.Pay + pr.PayNs - pr.DNS;
                pr.UsedIinEx = RoundA(p2.UsedIinEx * iinbase / fulliinbase);
                pr.IIN = RoundA(p2.IIN * iinbase / fulliinbase);
                pr.Cash = iinbase + pr.PayNt - pr.IIN;
            }
            MakeExactSum(p2.Cash, rows, d => d.Cash, (d, dval) => d.Cash = dval);
            MakeExactSum(p2.UsedIinEx, rows, d => d.UsedIinEx, (d, dval) => d.UsedIinEx = dval);
            foreach (var pr in rows)
            {
                pr.IIN  = pr.Pay + pr.PayNs + pr.PayNt - pr.DNS - pr.Cash;
            }
            Rows.AddRange(rows);
        }


        /// <summary>
        /// Array version of PayFx.MakeExactSum (0.01 steps until the parts add up; whole cents assumed; same caveats).
        /// Not called: the splits use PayFx.MakeExactSum or Utils.MakeExactSum.
        /// </summary>
        public static decimal MakeExactSum(decimal sum, decimal[] list)
        {
            decimal cursum = list.Sum(d => d);
            if (cursum == sum) return cursum;
            decimal addsumd = cursum < sum ? 0.01M : -0.01M;
            if (cursum == 0.0M)
            {
                while (true)
                {
                    for (int i = 0; i < list.Length; i++)
                    {
                        list[i] += addsumd;
                        cursum += addsumd;
                        if (cursum == sum) return cursum;
                    }
                }
            }
            while (true)
            {
                for (int i = 0; i < list.Length; i++)
                {
                    if (list[i] == 0.0M) continue;
                    list[i] += addsumd;
                    cursum += addsumd;
                    if (cursum == sum) return cursum;
                }
            }
        }

        /// <summary>
        /// <para>Builds a table [i, j] whose row sums are <paramref name="dd1"/> and column sums <paramref name="dd2"/>, in cents.
        /// Used to divide the person's relief kinds (rows) over positions (columns) given what each position used.
        /// Cells start at dd1[i] × dd2[j] / total, truncated to cents; the missing cents are added one by one where both
        /// the row and the column are still short (see below).</para>
        /// <para>Throws if the two totals differ: SalaryCalcTInfo.MakeExactIINExSplit relies on the positions' used reliefs
        /// adding up to the person's corrected relief kinds. The missing cents are added (or, for negative amounts,
        /// taken) while both the row and the column still miss in that direction; with rows and columns of mixed signs an
        /// exact table may not exist, and the result can then be a cent off.</para>
        /// </summary>
        public static decimal[,] MakeExactSplit(decimal[] dd1, decimal[] dd2)
        {
            decimal sdd1 = dd1.Sum();
            decimal sdd2 = dd2.Sum();
            if (sdd1 != sdd2) throw new ArgumentException();
            int ct1 = dd1.Length, ct2 = dd2.Length;
            var ret = new decimal[ct1, ct2];
            if (sdd1 == 0.0M) return ret;
            if (ct1 == 1 && ct2 == 1)
            {
                ret[0, 0] = dd1[0];
                return ret;
            }
            if (ct1 == 1)
            {
                for (int i = 0; i < dd2.Length; i++)
                        ret[0, i] = dd2[i];
                return ret;
            }
            if (ct2 == 1)
            {
                for (int i = 0; i < dd1.Length; i++)
                    ret[i, 0] = dd1[i];
                return ret;
            }

            decimal[] m1 = new decimal[ct1];
            decimal[] m2 = new decimal[ct2];

            for (int i = 0; i < dd1.Length; i++)
            {
                for (int j = 0; j < dd2.Length; j++)
                {
                    decimal v = Math.Truncate(dd1[i] * dd2[j] / sdd2 * 100.0M) / 100.0M;
                    ret[i, j] = v;
                    m1[i] += v;
                    m2[j] += v;
                }
            }

            // The missing cents: a cell gets 0.01 (−0.01 for negative amounts, which truncation moved towards zero)
            // while both its row and its column still miss in that direction.
            bool b;
            do
            {
                b = false;
                for (int i = 0; i < ct1; i++)
                {
                    for (int j = 0; j < ct2; j++)
                    {
                        decimal r1 = dd1[i] - m1[i];
                        decimal r2 = dd2[j] - m2[j];
                        if (r1 == 0.0M || r2 == 0.0M || Math.Sign(r1) != Math.Sign(r2)) continue;
                        decimal st = r1 > 0.0M ? 0.01M : -0.01M;
                        ret[i, j] += st;
                        m1[i] += st;
                        m2[j] += st;
                        b = true;
                    }
                }
            } while (b);

            return ret;
        }


        /// <summary>
        /// Unrounded incremental add (see the class remarks). Unused: only reached from PayFxB.AddIncrementally(rows,
        /// topart), which is not called.
        /// </summary>
        public void AddIncrementally(PayFx2 row)
        {
            var p1 = new PayFx();
            p1.SetFrom(this);
            AddPay(row);
            CalcAll();
            var p2 = new PayFx();
            p2.SetFrom(this);
            p2.Subtract(p1);

            row.DNS = p2.DNS;
            row.UsedIinEx = p2.UsedIinEx;
            row.IIN = p2.IIN;
            row.Cash = p2.Cash;

            Rows.Add(row);
        }

        /// <summary>
        /// Adds one component: recalculates the rounded total and gives the component the difference.
        /// </summary>
        public void AddIncrementallyAndRound(PayFx2 row)
        {
            var p1 = new PayFx();
            p1.SetFrom(this);
            AddPayRound(row);  // rounds the component's amounts in place, then adds them
            CalcAllAndRound();
            // The component gets the difference of two rounded totals, so all components add up exactly to the
            // total. After SetFrom + Subtract every amount is a delta, except IinEx, which stays the total's.
            row.SetFrom(this);
            row.Subtract(p1);
            Rows.Add(row);
        }

        /// <summary>
        /// AddIncrementally for each component. Unused (only reached from PayFxB's unused overload).
        /// </summary>
        public void AddIncrementally(PayFx2[] rows)
        {
            foreach (var pr in rows)
                AddIncrementally(pr);
        }

        /// <summary>
        /// AddIncrementallyAndRound for each component, in order. Unused (only reached from PayFxB's unused overload).
        /// </summary>
        public void AddIncrementallyAndRound(PayFx2[] rows)
        {
            foreach (var pr in rows)
                AddIncrementallyAndRound(pr);
        }

        /// <summary>
        /// Adds a person-level component incrementally, then splits its tax over the per-position rows
        /// (PayFx.SplitAndRound); PayFxB's override then adds the rows to its parts.
        /// </summary>
        public void AddIncrementallySplitAndRound(PayFx2 rowt, PayFx2[] rows)
        {
            var p1 = new PayFx();
            p1.SetFrom(this);
            AddPayRound(rowt);
            CalcAllAndRound();
            rowt.SetFrom(this);
            rowt.Subtract(p1);

            SplitAndRound(rowt, rows);

            Rows.Add(rowt);
        }


    }
}
