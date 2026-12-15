using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsA.Classes
{
    /// <summary>
    /// <para>Tax split for a person with several positions. Each component (salary, bonuses, sick pay, vacation)
    /// is added incrementally to the person total, as in PayFxA, and the component's tax is then split over the
    /// positions (<see cref="Parts"/>, one PayFxA per position) by SplitAndRound. Each position's PayFxA collects its
    /// shares, so SalaryCalcTInfo can give each position row its IIN and the display can show the split.</para>
    /// <para>Why: IIN is computed per person (one set of reliefs, one threshold), but the salary sheet holds a row per
    /// position, so the person's IIN has to be divided between the positions.</para>
    /// <para>What must add up (nothing checks it): the per-position amounts of each component must add up to the
    /// person amount; the total's DNS and IIN should equal TotalSI's (DNS from CalcSAI, IIN from CalcIIN: same rules,
    /// rounded at other points, so a cent off is possible); the parts' used reliefs must add up to TotalSI's, or
    /// MakeExactSplit throws (they do because the caller sets IinEx to the reliefs TotalSI used). <c>Parts[i].IIN</c>
    /// becomes the position row's IIN (FillRowFromParentA), while the row's DNS comes from SalaryCalcTInfo.CalcSAI. The
    /// parts' DNS is rounded once per component, the row's once per position, so they can differ by a few cents, and a
    /// row's cash can differ from its part's by as much. DoPayFxB_BonusSimpleAdd
    /// runs after FillRowFromParentA and only affects the display.</para>
    /// </summary>
    public class PayFxB : PayFxA
    {
        /// <summary>
        /// One part per position, in LinkedSCI order; also set as each position's SalaryCalcInfo.PFxA.
        /// </summary>
        public List<PayFxA> Parts = new List<PayFxA>();

        /// <summary>
        /// Person-level additions taken with the salary (like PayFxA.TempRows0); each CalcRet holds the person row and
        /// the positions' shares.
        /// </summary>
        public List<BonusCalcInfo.CalcRet> TempCRets0 = new List<BonusCalcInfo.CalcRet>();
        /// <summary>Additions computed after vacation/sick pay (like PayFxA.TempRows1).</summary>
        public List<BonusCalcInfo.CalcRet> TempCRets1 = new List<BonusCalcInfo.CalcRet>();
        /// <summary>Post-IIN additions and deductions (like PayFxA.TempRows2).</summary>
        public List<BonusCalcInfo.CalcRet> TempCRets2 = new List<BonusCalcInfo.CalcRet>();

        /// <summary>
        /// Empty person-level splitter.
        /// </summary>
        public PayFxB(bool hasProgressiveIIN = true) : base(hasProgressiveIIN)
        {
            Position = "KOPĀ";
        }

        /// <summary>
        /// Person-level splitter with the person's rates.
        /// </summary>
        public PayFxB(CalcRInfo cri):base(cri)
        {
            Position = "KOPĀ";
        }

        /// <summary>
        /// Creates one part per position with the person's rates and reliefs.
        /// </summary>
        public void InitParts(SalaryCalcTInfo pcti)
        {
            for (int i = 0; i < pcti.LinkedSCI.Length; i++)
            {
                var lsc = pcti.LinkedSCI[i];
                var partpfx = new PayFxA();
                partpfx.SetFrom(this);
                lsc.PFxA = partpfx;
                partpfx.Position = lsc.PositionTitle;
                Parts.Add(partpfx);
            }
        }

        /// <summary>
        /// Salary: person total <paramref name="valt"/>, per-position amounts <paramref name="vals"/> (LinkedSCI order;
        /// must add up to valt, or the positions' IIN shares drift). The person row is added incrementally and its tax
        /// split to the position rows (AddIncrementallySplitAndRound). The other Do* methods follow the same pattern.
        /// Each row is seeded with SetFrom (rates, reliefs) and its copied PayNs/PayNt cleared.
        /// </summary>
        public void DoPayFxB_Salary(decimal valt, decimal[] vals)
        {
            if (valt == 0.0M) return;
            var PFx_salary = new PayFx2();
            PFx_salary.SetFrom(this);
            PFx_salary.Caption = "Darba samaksa";
            PFx_salary.Pay = valt;
            PFx_salary.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
            PFx_salary.PayNt = 0.0M;

            var partpfxs = new PayFx2[Parts.Count];
            for (int i = 0; i < Parts.Count; i++)
            {
                var partpfx = Parts[i];
                var pfx_salary = new PayFx2();
                pfx_salary.SetFrom(partpfx);
                pfx_salary.Caption = "Darba samaksa";
                pfx_salary.Pay = vals[i];
                pfx_salary.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
                pfx_salary.PayNt = 0.0M;
                partpfxs[i] = pfx_salary;
            }
            //AddEqallyAndRound(partpfxs, Parts);
            AddIncrementallySplitAndRound(PFx_salary, partpfxs);
        }

        /// <summary>
        /// Average-pay days, split by position amounts (as DoPayFxB_Salary).
        /// </summary>
        public void DoPayFxB_AvPay(decimal valt, decimal[] vals)
        {
            if (valt == 0.0M) return;
            var PFx_avpay = new PayFx2();
            PFx_avpay.SetFrom(this);
            PFx_avpay.Caption = "Vidējās izpeļņas dienas";
            PFx_avpay.Pay = valt;
            PFx_avpay.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
            PFx_avpay.PayNt = 0.0M;

            var partpfxs = new PayFx2[Parts.Count];
            for (int i = 0; i < Parts.Count; i++)
            {
                var partpfx = Parts[i];
                var pfx_avpay = new PayFx2();
                pfx_avpay.SetFrom(partpfx);
                pfx_avpay.Caption = "Vidējās izpeļņas dienas";
                pfx_avpay.Pay = vals[i];
                pfx_avpay.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
                pfx_avpay.PayNt = 0.0M;
                partpfxs[i] = pfx_avpay;
            }
            //AddEqallyAndRound(partpfxs, Parts);
            AddIncrementallySplitAndRound(PFx_avpay, partpfxs);
        }

        /// <summary>
        /// Sick pay, split by position amounts (as DoPayFxB_Salary); each part also keeps its share as PFx_sickpay.
        /// </summary>
        public void DoPayFxB_SickPay(decimal valt, decimal[] vals)
        {
            if (valt == 0.0M) return;
            PFx_sickpay = new PayFx2();
            PFx_sickpay.SetFrom(this);
            PFx_sickpay.Caption = "Slimības nauda";
            PFx_sickpay.Pay = valt;
            PFx_sickpay.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
            PFx_sickpay.PayNt = 0.0M;

            var partpfxs = new PayFx2[Parts.Count];
            for (int i = 0; i < Parts.Count; i++)
            {
                var partpfx = Parts[i];
                var PFxA_sickpay = new PayFx2();
                PFxA_sickpay.SetFrom(partpfx);
                partpfx.PFx_sickpay = PFxA_sickpay;
                PFxA_sickpay.Caption = "Slimības nauda";
                PFxA_sickpay.Pay = vals[i];
                PFxA_sickpay.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
                PFxA_sickpay.PayNt = 0.0M;
                partpfxs[i] = PFxA_sickpay;
            }
            //PFxB.AddEqallyAndRound(partpfxs, PFxB.Parts);
            AddIncrementallySplitAndRound(PFx_sickpay, partpfxs);
        }

        /// <summary>
        /// Vacation pay (B + D), split by position amounts (as DoPayFxB_Salary); each part also keeps its share as
        /// PFx_vacation. Returns only on 0 (PayFxA skips negatives); vacation pay is never negative (ISSUES.md #A-66).
        /// </summary>
        public void DoPayFxB_Vacation(decimal valt, decimal[] vals)
        {
            if (valt == 0.0M) return;
            PFx_vacation = new PayFx2();
            PFx_vacation.SetFrom(this);
            PFx_vacation.Caption = "Atvaļinājuma nauda";
            PFx_vacation.Pay = valt;
            PFx_vacation.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
            PFx_vacation.PayNt = 0.0M;

            var partpfxs = new PayFx2[Parts.Count];
            for (int i = 0; i < Parts.Count; i++)
            {
                var partpfx = Parts[i];
                var PFxA_vacation = new PayFx2();
                PFxA_vacation.SetFrom(partpfx);
                partpfx.PFx_vacation = PFxA_vacation;
                PFxA_vacation.Caption = "Atvaļinājuma nauda";
                PFxA_vacation.Pay = vals[i];
                PFxA_vacation.PayNs = 0.0M;  // seeded from the running total: no untaxed income of its own
                PFxA_vacation.PayNt = 0.0M;
                partpfxs[i] = PFxA_vacation;
            }
            //PFxB.AddEqallyAndRound(partpfxs, PFxB.Parts);
            AddIncrementallySplitAndRound(PFx_vacation, partpfxs);
        }

        /// <summary>
        /// Information row for block A (as in PayFxA): the tax of the earlier-paid vacation on top of the current
        /// total, kept as a difference row (the total is not changed), then split to the positions. The per-position
        /// rows start from the part's totals, so their untaxed income is cleared: the difference row has none, and
        /// the rows' income must add up to it for SplitAndRound.
        /// </summary>
        public void DoPayFxB_VacationPrev(decimal valt, decimal[] vals)
        {
            if (valt == 0.0M) return;
            PFx_vacation_prev = new PayFx2();
            PFx_vacation_prev.SetFrom(this);
            PFx_vacation_prev.Caption = "Iepriekš izmaksātā atv.n.";
            PFx_vacation_prev.Pay += valt;
            PFx_vacation_prev.CalcAllAndRound();
            PFx_vacation_prev.Subtract(this);

            var partpfxs = new PayFx2[Parts.Count];
            for (int i = 0; i < Parts.Count; i++)
            {
                var partpfx = Parts[i];
                var PFxA_vacation_prev = new PayFx2();
                PFxA_vacation_prev.SetFrom(partpfx);
                partpfx.PFx_vacation_prev = PFxA_vacation_prev;
                PFxA_vacation_prev.Caption = "Iepriekš izmaksātā atv.n.";
                PFxA_vacation_prev.Pay = vals[i];
                PFxA_vacation_prev.PayNs = 0.0M;
                PFxA_vacation_prev.PayNt = 0.0M;
                partpfxs[i] = PFxA_vacation_prev;
            }
            SplitAndRound(PFx_vacation_prev, partpfxs);
        }

        /// <summary>
        /// Each bonus: person-level row taxed incrementally, then split to the positions' shares. The shares are the
        /// positions' BonusCalcInfo.BonusPfx entries, so their DNS, IIN and cash are overwritten and show in the
        /// calculation report (BonusCalcInfo.CalcCashT).
        /// </summary>
        public void DoPayFxB_Bonus(List<BonusCalcInfo.CalcRet> crets)
        {
            foreach (var cret in crets)
            {
                cret.PfxT.IinEx = IinEx;  // no effect: the add copies IinEx from the total (rowt.SetFrom)
                AddIncrementallySplitAndRound(cret.PfxT, cret.Pfxs);
            }
        }

        /// <summary>
        /// Post-IIN items, added without tax: the person row to the total, each position's share to its part (only the
        /// tax-split display uses the parts here).
        /// </summary>
        public void DoPayFxB_BonusSimpleAdd(List<BonusCalcInfo.CalcRet> crets)
        {
            foreach (var cret in crets)
            {
                Add(cret.PfxT);
                Rows.Add(cret.PfxT);
                for (int i = 0; i < cret.Pfxs.Length; i++)
                {
                    var pfx = cret.Pfxs[i];
                    if (pfx == null) continue;
                    Parts[i].Add(pfx);
                    Parts[i].Rows.Add(pfx);
                }
            }
        }

        /// <summary>
        /// Older variants that add components to one part or to all parts at once. Not called (calls commented out).
        /// </summary>
        public void AddEqally(PayFx2[] rows, PayFxA topart)
        {
            base.AddEqally(rows);
            foreach(var pr in rows)
                topart.Add(pr);
            topart.Rows.AddRange(rows);
        }

        /// <summary>Rounded AddEqally into one part. Not called.</summary>
        public void AddEqallyAndRound(PayFx2[] rows, PayFxA topart)
        {
            base.AddEqallyAndRound(rows);
            foreach (var pr in rows)
                topart.Add(pr);
            topart.Rows.AddRange(rows);
        }

        /// <summary>AddEqally, each row into the matching part. Not called.</summary>
        public void AddEqally(PayFx2[] rows, List<PayFxA> topart)
        {
            if (rows.Length != topart.Count) throw new ArgumentException();
            base.AddEqally(rows);
            for(int i = 0; i < rows.Length; i++)
            {
                var part = topart[i];
                var row = rows[i];
                part.Add(row);
                part.Rows.Add(row);
            }
        }

        /// <summary>Rounded AddEqally, each row into the matching part. Not called (the calls are commented out).</summary>
        public void AddEqallyAndRound(PayFx2[] rows, List<PayFxA> topart)
        {
            if (rows.Length != topart.Count) throw new ArgumentException();
            base.AddEqallyAndRound(rows);
            for (int i = 0; i < rows.Length; i++)
            {
                var part = topart[i];
                var row = rows[i];
                part.Add(row);
                part.Rows.Add(row);
            }
        }

        /// <summary>Incremental add of several rows into one part. Not called.</summary>
        public void AddIncrementally(PayFx2[] rows, PayFxA topart)
        {
            base.AddIncrementally(rows);
            foreach (var pr in rows)
                topart.Add(pr);
            topart.Rows.AddRange(rows);
        }

        /// <summary>Rounded incremental add of several rows into one part. Not called.</summary>
        public void AddIncrementallyAndRound(PayFx2[] rows, PayFxA topart)
        {
            base.AddIncrementallyAndRound(rows);
            foreach (var pr in rows)
                topart.Add(pr);
            topart.Rows.AddRange(rows);
        }

        /// <summary>
        /// Person-level add and split (see PayFxA), then each position's share is added to its part. Hides the base
        /// method (<c>new</c>, not virtual): called through a PayFxA reference, the base runs and Parts are not updated.
        /// Throws if there isn't one row per part (null rows are allowed).
        /// </summary>
        public new void AddIncrementallySplitAndRound(PayFx2 rowt, PayFx2[] rows)
        {
            if (rows.Length != Parts.Count) throw new ArgumentException();
            base.AddIncrementallySplitAndRound(rowt, rows);
            for (int i = 0; i < rows.Length; i++)
            {
                var pfx = rows[i];
                if (pfx == null) continue;
                var part = Parts[i];
                part.Add(pfx);
                part.Rows.Add(pfx);
            }
        }

    }
}
