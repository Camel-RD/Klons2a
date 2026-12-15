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
    /// <para>
    /// Calculator for <b>one person as a whole</b>. An employee may hold <b>several positions</b> in the
    /// same month, and each position may need separate accounting - so the pay is recorded and accounted
    /// per position (<see cref="SalaryCalcInfo"/>, one <c>A_SALARY_SHEETS_R</c> row per position).
    /// The <i>person</i>, however, is one taxpayer: this class calculates her once, over all her positions
    /// together, and then splits the result back to the individual positions.
    /// </para>
    /// <para>
    /// Why a separate calculator is needed: the person level rules cannot be applied per position -
    /// the IIN reliefs and the higher-rate threshold apply to the <i>person</i> per month,
    /// bonuses are paid from the person's total pay, and a bonus agreed as a net amount must be
    /// worked out from the person's combined tax position. Calculating each
    /// row separately would grant the exemptions several times and would produce a different tax.
    /// </para>
    /// <para>
    /// Object structure:
    /// <list type="bullet">
    /// <item><description><see cref="F:KlonsA.Classes.SalaryCalcTInfo.SRS"/> - the row set being calculated;</description></item>
    /// <item><description><see cref="F:KlonsA.Classes.SalaryCalcTInfo.LinkedSCI"/> - one <see cref="SalaryCalcInfo"/>
    /// per position of the person (each keeps its own sub-calculators and its own <c>CalcR</c>);</description></item>
    /// <item><description><see cref="F:KlonsA.Classes.SalaryCalcTInfo.TotalSI"/> - the person total, kept in
    /// <see cref="SalarySheetRowSetInfo.TotalPersonPay"/> and stored in the KOPĀ row;</description></item>
    /// <item><description><see cref="F:KlonsA.Classes.SalaryCalcTInfo.PFxB"/> - the splitter that turns the total into
    /// per-position amounts (<see cref="PayFxB"/>, one <c>PayFxA</c> part per position).</description></item>
    /// </list>
    /// </para>
    /// <para>
    /// Order inside <see cref="M:KlonsA.Classes.SalaryCalcTInfo.FillRow"/>: sync the plusminus rows, build the per-row
    /// calculators, work time, rates and reliefs (<c>CalcRf</c>), bonuses measured before the average pay and SAI,
    /// average pay, sick pay and vacation pay, bonuses measured from the pay and after SAI, SAI
    /// (<see cref="M:KlonsA.Classes.SalaryCalcTInfo.CalcSAI"/>), net-agreed bonuses, IIN
    /// (<see cref="M:KlonsA.Classes.SalaryCalcTInfo.CalcIIN"/>), split everything into the rows
    /// (<see cref="M:KlonsA.Classes.SalaryCalcTInfo.MakeExactIINExSplit"/>), final bonuses and the vacation
    /// advances. See <see cref="M:KlonsA.Classes.SalaryCalcTInfo.FillRow"/> for the step-by-step list.
    /// </para>
    /// <para>
    /// A set with a single row needs no merging - <see cref="M:KlonsA.Classes.SalaryCalcTInfo.FillRow"/> recognises that
    /// (<see cref="SalarySheetRowSetInfo.IsSingleRow"/>) and simply delegates to that row's
    /// <see cref="SalaryCalcInfo"/>, so <c>LinkedSCI</c> is used but <c>PFxB</c> is not created.
    /// </para>
    /// </summary>
    public class SalaryCalcTInfo
    {
        /// <summary>Report mode: keep the component calculators (work pay, vacation, sick, bonuses) for printing.</summary>
        public bool PreparingReport = false;
        /// <summary>The person's rows in the sheet: the KOPĀ (total) row and one row per position.</summary>
        public SalarySheetRowSetInfo SRS = null;
        /// <summary>Person-wide results; for a single-position person this is the position's own SalaryInfo.</summary>
        public SalaryInfo TotalSI = null;
        /// <summary>One calculator per position, in the order of <c>SRS.LinkedRows</c>.</summary>
        public SalaryCalcInfo[] LinkedSCI = null;

        /// <summary>Average-pay calculator; the person-level instance. Its rates are passed on to the positions.</summary>
        public AvPayCalcInfo AvPayCalc = null;
        /// <summary>Sick-pay calculator; kept only in report mode, otherwise local to <see cref="CalcSickDays"/>.</summary>
        public SickDayCalcInfo SickDayCalc = null;
        /// <summary>Vacation-pay calculator (person and positions).</summary>
        public VacationCalcInfo VacationCalc = null;
        /// <summary>Work-pay calculator for the whole row set (<see cref="WorkPayCalcTInfo"/>); dropped after use unless in report mode.</summary>
        public WorkPayCalcTInfo WorkPayCalc = null;
        /// <summary>Bonus calculator over all the person's SALARY_PLUSMINUS rows; each position gets a filtered copy.</summary>
        public BonusCalcInfo BonusCalc = null;
        /// <summary>Person-wide rates, reliefs and tax mode for the period (see <see cref="CalcRf"/>).</summary>
        public CalcRInfo CalcR = null;

        /// <summary>Average-pay rates are known (first supplier wins, see <see cref="SetAvPayFrom(AvPayCalcInfo, decimal, decimal, decimal)"/>).</summary>
        public bool IsAvPayCalcDone = false;
        /// <summary>Person's average pay per hour.</summary>
        public decimal AvPayRateHour = 0.0M;
        /// <summary>Person's average pay per work day.</summary>
        public decimal AvPayRateDay = 0.0M;
        /// <summary>Person's average pay per calendar day.</summary>
        public decimal AvPayRateCalendarDay = 0.0M;

        /// <summary>Needs the person's row set with a total row and at least one position row.</summary>
        /// <param name="srs">The row set to calculate: the KOPĀ row and the position rows.</param>
        /// <param name="si">Initial person total; FillRow replaces it (with the position's SalaryInfo for one position,
        /// with a fresh one for several).</param>
        /// <param name="filllist">Report mode, see <see cref="PreparingReport"/>.</param>
        public SalaryCalcTInfo(SalarySheetRowSetInfo srs, SalaryInfo si, bool filllist)
        {
            if (srs?.TotalRow == null || srs.LinkedRows == null || srs.LinkedRows.Length == 0)
                throw new Exception("Bad init.");
            PreparingReport = filllist;
            SRS = srs;
            TotalSI = si;
            if (PreparingReport)
            {

            }
        }

        /// <summary>
        /// Distributes the person's IIN, reliefs and cash over the pay components (salary, bonuses, sick pay, vacation)
        /// and over the positions (<c>PFxB.Parts</c>), so each position row gets its share of the person's tax.
        /// </summary>
        public PayFxB PFxB = null;

        /// <summary>
        /// One value per position, in position order. Feeds the <c>PayFxB.DoPayFxB_*(total, values[])</c> calls,
        /// which need the person total and the position parts together.
        /// </summary>
        private decimal[] GetValues(Func<SalaryInfo, decimal> fval)
        {
            return LinkedSCI.Select(d => fval(d.SI)).ToArray();
        }


        /// <summary>
        /// <para>Calculates the person. A single-position person is delegated to that position's
        /// <see cref="SalaryCalcInfo.FillRow"/> and <see cref="TotalSI"/> becomes the position's SalaryInfo.</para>
        /// <para>Several positions, in this order (the order matters because bonuses can be a percentage of earlier
        /// results):</para>
        /// <list type="number">
        /// <item>work time and time pay per position and summed (<see cref="MakeWorkTime"/>); rates and reliefs
        /// for the person (<see cref="CalcRf"/>) and for each position (<c>CalcRR</c>);</item>
        /// <item>fixed bonuses; the wanted net amounts of net-agreed bonuses are added up (<c>CalcFromEndAT</c>, the
        /// gross is found later in <c>CalcFromEndCT</c>); bonuses as % of planned
        /// monthly pay and of salary;</item>
        /// <item>average-pay days, sick pay and vacation pay (<see cref="FillRowVcSdc"/>);</item>
        /// <item>bonuses as % of pay including vacation and sick pay, and of pay before social insurance; then
        /// social insurance (<see cref="CalcSAI"/>) and bonuses as % of pay after it;</item>
        /// <item>net-agreed bonuses (<c>CalcFromEndCT</c>, which may change the gross, hence a second CalcSAI);</item>
        /// <item>IIN on the person total (<see cref="CalcIIN"/>), then split by PFxB to components and positions
        /// with exact cent sums; bonuses as % of net pay;</item>
        /// <item>advance/vacation-advance and payable amounts (<c>_PAYT</c>) for the total and each position.</item>
        /// </list>
        /// <para>New calculations always use calculation version 2; report mode reuses the version stored on the row,
        /// so a report reproduces the original calculation.</para>
        /// </summary>
        public ErrorList FillRow()
        {
            IsAvPayCalcDone = false;


            var dt1 = SRS.SalarySheet.DT1;
            var dt2 = SRS.SalarySheet.DT2;

            var err_list = new ErrorList();
            ErrorList err = null;

            // -- should be done in initialization
            //CheckLinkedRows(DrTotalRow.IDP);

            SRS.CheckAlgasPS();

            LinkedSCI = new SalaryCalcInfo[SRS.LinkedRows.Length];
            for (int i = 0; i < SRS.LinkedRows.Length; i++)
            {
                LinkedSCI[i] = new SalaryCalcInfo(SRS.LinkedRows[i], new SalaryInfo(), PreparingReport);
                SRS.LinkedRows[i].TotalPositionPay = LinkedSCI[i].SI;
            }

            if (SRS.IsSingleRow())
            {
                var sci = LinkedSCI[0];
                TotalSI = sci.SI;
                SRS.TotalPersonPay = TotalSI;
                err = sci.FillRow();
                err_list.AddRange(err);
                SRS.TotalPersonPay = sci.SI;

                return err_list;
            }

            BonusCalcInfo bonus_am;

            TotalSI = new SalaryInfo();

            if (PreparingReport)
                TotalSI._CALC_VER = SRS.TotalRow.Row.CALC_VER;
            else
                TotalSI._CALC_VER = KlonsData.CalcVersion;

            SRS.TotalPersonPay = TotalSI;
            SRS.TotalRow.TotalPositionPay = TotalSI;

            MakeWorkTime(); // updates all rows and TotalPersonPay
            CalcRf(dt1, dt2, TotalSI._CALC_VER);

            var drs_bonust = SRS.GetAlgasAllPSRows();

            BonusCalc = new BonusCalcInfo(CalcR, drs_bonust, PreparingReport);

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lr = SRS.LinkedRows[i];
                var lsc = LinkedSCI[i];

                bonus_am = BonusCalc.Filter(
                    d =>
                    d.IsIDANull() ||
                    (!d.IsIDANull() &&
                    d.IDA == lr.Row.IDAM));

                lsc.BonusCalc = bonus_am;

                lsc.SR.CheckAlgasPS();
                // Before version 3 the positions ran with version 0 here (a new SalaryInfo); kept for reports of older rows.
                if (TotalSI._CALC_VER >= KlonsData.VersionRef(3))
                    lsc.SI._CALC_VER = TotalSI._CALC_VER;
                lsc.CalcRR(dt1, dt2, lsc.SI._CALC_VER);
            }
            LinkedSCI[0].BonusCalc.TakeRoundingError = true;  // the first position absorbs the rounding of split bonuses


            PFxB = new PayFxB();

            var cret1 = BonusCalc.CalcNotProcT(this, 0);
            BonusCalc.CalcFromEndAT(this);

            var cret2 = BonusCalc.CalcProcT(this, EBonusFrom.FromMonthSalary, d=>d.PlanedWorkPay);
            var cret3 = BonusCalc.CalcProcT(this, EBonusFrom.FromPay, d=>d._SALARY);

            TotalSI._FORAVPAYCALC_BRUTO += BonusCalc.ForAvpayCalc;
            foreach(var sci in LinkedSCI) 
                sci.SI._FORAVPAYCALC_BRUTO += sci.BonusCalc.ForAvpayCalc;

            PFxB.TempCRets0.AddRange(cret1);
            PFxB.TempCRets0.AddRange(cret2);
            PFxB.TempCRets0.AddRange(cret3);

            //SummForAvPayCalcBruto(); //--allredy done

            // avpay1/avpay2: average-pay amounts before and after FillRowVcSdc. The difference was meant for
            // PFxB.DoPayFxB_AvPay, which is commented out; the values are now unused.
            decimal[] avpay1 = GetAvPay();
            decimal savpay1 = avpay1.Sum();

            err = FillRowVcSdc();
            if (err.HasErrors) return err;

            decimal[] avpay2 = GetAvPay();
            decimal savpay2 = avpay2.Sum();
            if (savpay2 > savpay1)
            {
                for (int i = 0; i < avpay1.Length; i++)
                    avpay2[i] -= avpay1[i];
                //PFxB.DoPayFxB_AvPay(savpay2 - savpay1, avpay2);
            }


            cret1 = BonusCalc.CalcProcT(this, EBonusFrom.FromPayAndVacSick, 
                d=> 
                d._SALARY +
                d._SALARY_AVPAY_FREE_DAYS +
                d._SICKDAYS_PAY + 
                d._VACATION_PAY_CURRENT);

            cret2 = BonusCalc.CalcProcT(this, EBonusFrom.FromPayBeforeSAI,
                d =>
                d._SALARY +
                d._SALARY_AVPAY_FREE_DAYS +
                d._SICKDAYS_PAY +
                d._VACATION_PAY_CURRENT +
                d._PLUS_TAXED);

            CalcSAI();

            cret3 = BonusCalc.CalcProcT(this, EBonusFrom.FromPayAfterSAI,
                d =>
                d._AMOUNT_BEFORE_SN -
                d._DNSN_AMOUNT);

            PFxB.TempCRets1.AddRange(cret1);
            PFxB.TempCRets1.AddRange(cret2);
            PFxB.TempCRets1.AddRange(cret3);


         
            //done in BonusCalc.Calc
            //Summ1();


            decimal payAfterSAI =
                TotalSI._AMOUNT_BEFORE_SN -
                TotalSI._DNSN_AMOUNT +
                TotalSI._PLUS_NOSAI +
                TotalSI._PLUS_AUTHORS_FEES -
                TotalSI._MINUS_BEFORE_IIN;

            TotalSI._AMOUNT_BEFORE_IIN = payAfterSAI;

            // see ISSUES.md #A-11 – _PLUS_NOSAI isn't part of _AMOUNT_BEFORE_SN, so subtracting it here is wrong
            // (it is passed separately as brutonosai).
            decimal curbruto =
                TotalSI._AMOUNT_BEFORE_SN -
                TotalSI._PLUS_NOSAI +
                TotalSI._PLUS_AUTHORS_FEES -
                TotalSI._MINUS_BEFORE_IIN;

            decimal iinexempts1 = TotalSI.SumIINExemptsAll();

            List<BonusCalcInfo.CalcRet> rpfx = null;
            var plusfromendbruto = BonusCalc.CalcFromEndCT(
                sct: this,
                totalinex: iinexempts1,
                curbruto: curbruto,
                brutonosai: TotalSI._PLUS_NOSAI,
                brutomargin: CalcR.IINMargin,
                useprogressiveiin: CalcR.UseProgresiveIINRate,
                hastaxdoc: CalcR.HasTaxDoc,
                iinrate1: TotalSI._RATE_IIN,
                iinrate2: TotalSI._RATE_IIN2,
                dnsrate: TotalSI._RATE_DNSN,
                divby: LinkedSCI.Length,
                rpfx: out rpfx);

            PFxB.TempCRets1.AddRange(rpfx);

            if (plusfromendbruto != 0.0M)
            {
                CalcSAI();

                // recomputed but not used: CalcIIN computes its own
                payAfterSAI =
                    TotalSI._AMOUNT_BEFORE_SN -
                    TotalSI._DNSN_AMOUNT +
                    TotalSI._PLUS_NOSAI +
                    TotalSI._PLUS_AUTHORS_FEES -
                    TotalSI._MINUS_BEFORE_IIN;
            }


            CalcIIN();

            // % rows with the base "no summas IIN aprēķinam" (as in SalaryCalcInfo.FillRow): the person's IIN base after the
            // reliefs used. The positions have no IIN base of their own; their shares follow their income after social
            // insurance and deductions, scaled to the person's base (the last position takes the rounding difference).
            Func<SalaryInfo, decimal> fiinbase0 = d =>
                d._AMOUNT_BEFORE_SN - d._DNSN_AMOUNT + d._PLUS_NOSAI + d._PLUS_AUTHORS_FEES - d._MINUS_BEFORE_IIN;
            decimal iinbase0 = fiinbase0(TotalSI);
            Func<SalaryInfo, decimal> fiinbase = d =>
                d == TotalSI ? TotalSI._AMOUNT_BEFORE_IIN :
                iinbase0 == 0.0M ? 0.0M : fiinbase0(d) * TotalSI._AMOUNT_BEFORE_IIN / iinbase0;
            PFxB.TempCRets1.AddRange(BonusCalc.CalcProcT(this, EBonusFrom.FromPayBeforeIIN, fiinbase,
                t => t != EBonusType.MinusAfterIIN));
            PFxB.TempCRets2.AddRange(BonusCalc.CalcProcT(this, EBonusFrom.FromPayBeforeIIN, fiinbase,
                t => t == EBonusType.MinusAfterIIN));

            TotalSI._TOTAL_BEFORE_TAXES =
                TotalSI._AMOUNT_BEFORE_SN +
                TotalSI._PLUS_NOTTAXED +
                TotalSI._PLUS_NOSAI +
                TotalSI._PLUS_AUTHORS_FEES;

            TotalSI._PAY =
                TotalSI._TOTAL_BEFORE_TAXES -
                TotalSI._DNSN_AMOUNT -
                TotalSI._IIN_AMOUNT;


            // Split the person's IIN over the pay components and positions (each Do* step takes its share).
            PFxB.SetFrom(CalcR);
            PFxB.IinEx = TotalSI.SumIINExemptsAll();
            PFxB.InitParts(this);

            PFxB.DoPayFxB_Salary(TotalSI._SALARY, GetValues(d => d._SALARY));
            PFxB.DoPayFxB_Bonus(PFxB.TempCRets0);
            PFxB.DoPayFxB_AvPay(
                TotalSI._SALARY_AVPAY_FREE_DAYS,
                GetValues(d => d._SALARY_AVPAY_FREE_DAYS));
            PFxB.DoPayFxB_SickPay(
                TotalSI._SICKDAYS_PAY,
                GetValues(d => d._SICKDAYS_PAY));
            PFxB.DoPayFxB_VacationPrev(
                TotalSI._VACATION_PAY_PREV,
                GetValues(d => d._VACATION_PAY_PREV));
            PFxB.DoPayFxB_Vacation(
                TotalSI._VACATION_PAY_CURRENT,
                GetValues(d => d._VACATION_PAY_CURRENT));

            CorrectVacCash();  // copy the vacation IIN/cash from PFxB into the vacation report rows
            PFxB.DoPayFxB_Bonus(PFxB.TempCRets1);

            MakeExactIINExSplit();

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsc = LinkedSCI[i];
                lsc.FillRowFromParentA(PFxB.Parts[i].IIN);
            }


            cret1 = BonusCalc.CalcNotProcT(this, 1);
            cret2 = BonusCalc.CalcProcT(this, EBonusFrom.FromPayAfterIIN,
                d => d._PAY);


            PFxB.TempCRets2.AddRange(cret1);
            PFxB.TempCRets2.AddRange(cret2);
            PFxB.DoPayFxB_BonusSimpleAdd(PFxB.TempCRets2);
            BonusCalc.CalcCashT(this);


            //  ?????? ?????
            //Summ1();

            TotalSI._MINUS_AFTER_IIN +=
                TotalSI._PLUS_NP_TAXED +
                TotalSI._PLUS_NP_NOTTAXED +
                TotalSI._PLUS_NP_NOSAI;

            //---Negatīva izmaksājamā summa ir OK
            // The vacation advance paid last period is netted off now; the advance paid now (net of its own
            // taxes, computed in VacationNextCalcRow) becomes next period's _VACATION_ADVANCE_PREV.
            TotalSI._VACATION_ADVANCE_CURRENT = -TotalSI._VACATION_ADVANCE_PREV;

            TotalSI._VACATION_ADVANCE_NEXT =
                TotalSI._VACATION_ADVANCE_PREV +
                TotalSI._VACATION_ADVANCE_CURRENT +
                TotalSI._VACATION_CASH_NEXT;

            TotalSI._ADVANCE = 
                TotalSI._VACATION_CASH_NEXT + 
                TotalSI._VACATION_ADVANCE_CURRENT;

            TotalSI._PAYT =
                TotalSI._PAY +
                TotalSI._ADVANCE -
                TotalSI._MINUS_AFTER_IIN;

            TotalSI._FORAVPAYCALC_PAYOUT = TotalSI._PAY;

            TotalSI._PAY0 = CalcPay0();  // see CalcPay0

            if (SRS?.SalarySheet?.DR_Likmes != null)
                TotalSI._URVN_AMAOUNT = SRS.SalarySheet.DR_Likmes.URN;


            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsc = LinkedSCI[i];
                lsc.FillRowFromParentB();
            }


            // Rebuild the average-pay base totals from the positions (they changed during the calculation).
            TotalSI._FORAVPAYCALC_BRUTO = 0.0M;
            TotalSI._FORAVPAYCALC_PAYOUT = 0.0M;

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var si = LinkedSCI[i].SI;
                TotalSI._FORAVPAYCALC_BRUTO += si._FORAVPAYCALC_BRUTO;
                TotalSI._FORAVPAYCALC_PAYOUT += si._FORAVPAYCALC_PAYOUT;
            }


            return err_list;
        }

        /// <summary>Average-pay-priced amounts per position (free days, work days, holidays, overtime).</summary>
        private decimal[] GetAvPay()
        {
            decimal[] ret = new decimal[LinkedSCI.Length];
            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lscsi = LinkedSCI[i].SI;
                ret[i] =
                    lscsi._SALARY_AVPAY_FREE_DAYS +
                    lscsi._SALARY_AVPAY_WORK_DAYS +
                    lscsi._SALARY_AVPAY_WORK_DAYS_OVERTIME +
                    lscsi._SALARY_AVPAY_HOLIDAYS +
                    lscsi._SALARY_AVPAY_HOLIDAYS_OVERTIME;
            }
            return ret;
        }

        /// <summary>
        /// Divides each of the person's six relief kinds over the positions so that every position's total equals its
        /// used relief from PFxB and every relief kind adds up to the person's amount (PayFxA.MakeExactSplit), then
        /// refreshes each position's CalcRInfo relief state for the report.
        /// </summary>
        public void MakeExactIINExSplit()
        {
            var dd1 = new[]{
                TotalSI._IIN_EXEMPT_UNTAXED_MINIMUM,
                TotalSI._IIN_EXEMPT_DEPENDANTS,
                TotalSI._IIN_EXEMPT_INVALIDITY,
                TotalSI._IIN_EXEMPT_NATIONAL_MOVEMENT,
                TotalSI._IIN_EXEMPT_RETALIATION,
                TotalSI._IIN_EXEMPT_EXPENSES};

            var dd2 = PFxB.Parts.Select(d => d.UsedIinEx).ToArray();

            var dd = PayFxA.MakeExactSplit(dd1, dd2);

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsc = LinkedSCI[i];
                var si = lsc.SI;
                si._IIN_EXEMPT_UNTAXED_MINIMUM = dd[0, i];
                si._IIN_EXEMPT_DEPENDANTS = dd[1, i];
                si._IIN_EXEMPT_INVALIDITY = dd[2, i];
                si._IIN_EXEMPT_NATIONAL_MOVEMENT = dd[3, i];
                si._IIN_EXEMPT_RETALIATION = dd[4, i];
                si._IIN_EXEMPT_EXPENSES = dd[5, i];

                si._IIN_EXEMPT_2 =
                    si._IIN_EXEMPT_INVALIDITY +
                    si._IIN_EXEMPT_NATIONAL_MOVEMENT +
                    si._IIN_EXEMPT_RETALIATION;

                lsc.CalcR.ExDivided.SetFrom(si);
                lsc.CalcR.ExCorrect.SetFrom(lsc.CalcR.ExDivided);
                lsc.CalcR.SaveStateForFinal(CalcR.ExCorrect);
                lsc.CalcR.AddToListT();
                lsc.CalcR.PrepareList();
            }

        }

        /// <summary>Sums the additions from the positions into the total. Not called any more: BonusCalc keeps the
        /// totals itself (see the commented calls in FillRow).</summary>
        public void Summ1()
        {
            TotalSI._PLUS_TAXED = 0.0M;
            TotalSI._PLUS_NOTTAXED = 0.0M;
            TotalSI._PLUS_NOSAI = 0.0M;
            TotalSI._PLUS_AUTHORS_FEES = 0.0M;
            TotalSI._MINUS_BEFORE_IIN = 0.0M;
            TotalSI._MINUS_AFTER_IIN = 0.0M;

            TotalSI._PLUS_PF_NOTTAXED = 0.0M;
            TotalSI._PLUS_PF_TAXED = 0.0M;
            TotalSI._PLUS_LI_NOTTAXED = 0.0M;
            TotalSI._PLUS_LI_TAXED = 0.0M;
            TotalSI._PLUS_HI_NOTTAXED = 0.0M;
            TotalSI._PLUS_HI_TAXED = 0.0M;

            TotalSI._ADVANCE = 0.0M;

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var si = LinkedSCI[i].SI;

                TotalSI._PLUS_TAXED += si._PLUS_TAXED;
                TotalSI._PLUS_NOTTAXED += si._PLUS_NOTTAXED;
                TotalSI._PLUS_NOSAI += si._PLUS_NOSAI;
                TotalSI._PLUS_AUTHORS_FEES += si._PLUS_AUTHORS_FEES;
                TotalSI._MINUS_BEFORE_IIN += si._MINUS_BEFORE_IIN;
                TotalSI._MINUS_AFTER_IIN += si._MINUS_AFTER_IIN;

                TotalSI._PLUS_PF_NOTTAXED += si._PLUS_PF_NOTTAXED;
                TotalSI._PLUS_PF_TAXED += si._PLUS_PF_TAXED;
                TotalSI._PLUS_LI_NOTTAXED += si._PLUS_LI_NOTTAXED;
                TotalSI._PLUS_LI_TAXED += si._PLUS_LI_TAXED;
                TotalSI._PLUS_HI_NOTTAXED += si._PLUS_HI_NOTTAXED;
                TotalSI._PLUS_HI_TAXED += si._PLUS_HI_TAXED;

                TotalSI._ADVANCE += si._ADVANCE;
            }
        }

        /// <summary>Sums the positions' average-pay base. Not called any more.</summary>
        public void SummForAvPayCalcBruto()
        {
            TotalSI._FORAVPAYCALC_BRUTO = 0.0M;

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var si = LinkedSCI[i].SI;
                TotalSI._FORAVPAYCALC_BRUTO += si._FORAVPAYCALC_BRUTO;
            }
        }

        /// <summary>
        /// Rough gross for the net-agreed additions. Not called anywhere. It would also be wrong as written: CalcR
        /// rates are percentages but are used here as fractions, and only the single-rate formula is applied.
        /// </summary>
        public void CheckPlusFromEnd(out decimal bruto, out decimal pay)
        {
            decimal d = 0.0M;
            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var sc = LinkedSCI[i];
                d += sc.BonusCalc.PlusFromEnd;
            }

            decimal extotal = CalcR.ExMax2.SumIINExemptsAll();
            decimal exused = CalcR.ExCorrect.SumIINExemptsAll();
            decimal exusable = extotal - exused;

            decimal v = Math.Min(d, exusable);
            decimal v1 = v / (1.0M - CalcR.RateDNSN);
            decimal v2 = (d - v1) / (1.0M - CalcR.RateIIN) / (1.0M - CalcR.RateDNSN);
            v = KlonsData.RoundA(v1 + v2, 2);

            bruto = v;
            pay = d;
        }

        /// <summary>
        /// Average-pay days, then sick pay, then vacation pay. Then, if there is no calendar-day average rate, the
        /// work-pay average-pay calculation's rates are offered; they are taken only if no rates were set yet
        /// (SetAvPayFrom ignores later calls).
        /// </summary>
        public ErrorList FillRowVcSdc()
        {
            var err_list = new ErrorList();

            err_list = MakeWorkTime2(out AvPayCalcInfo avpaycalc);
            if (err_list.HasErrors) return err_list;

            err_list = CalcSickDays();
            if (err_list.HasErrors) return err_list;

            err_list = CalcVacationDays();
            if (err_list.HasErrors) return err_list;

            if ((AvPayCalc == null || AvPayCalc.RateCalendarDay == 0.0M) &&
                avpaycalc != null &&
                avpaycalc.RateCalendarDay > 0.0M)
            {
                avpaycalc.SetAvPayTo(this);
            }

            return err_list;
        }

        /// <summary>
        /// Report only: puts the vacation IIN and cash computed by PFxB onto the vacation calculator's rows. PFx_vacation
        /// covers B + D (_VACATION_PAY_CURRENT), so it is split by pay as in SalaryCalcInfo.CorrectVacCash: D gets
        /// D / (B + D), B the rest.
        /// </summary>
        public void CorrectVacCash()
        {
            if (PFxB.PFx_vacation_prev != null)
            {
                VacationCalc.VcrPrevCurrent.IINEX = PFxB.PFx_vacation_prev.UsedIinEx;
                VacationCalc.VcrPrevCurrent.IIN = PFxB.PFx_vacation_prev.IIN;
                VacationCalc.VcrPrevCurrent.Cash = PFxB.PFx_vacation_prev.Cash;
                TotalSI._VACATION_IIN_PREV = PFxB.PFx_vacation_prev.IIN;  // WriteTo ran before this IIN existed
                for (int i = 0; i < LinkedSCI.Length; i++)
                {
                    var ppv = PFxB.Parts[i].PFx_vacation_prev;
                    if (ppv != null) LinkedSCI[i].SI._VACATION_IIN_PREV = ppv.IIN;
                }
            }
            if (PFxB.PFx_vacation != null)
            {
                var vb = VacationCalc.VcrCurrent;
                var vd = VacationCalc.VcrCompensation;
                var pv = PFxB.PFx_vacation;
                if (vd.Pay != 0.0M && vb.Pay == 0.0M)
                {
                    vd.IINEX = pv.UsedIinEx;
                    vd.IIN = pv.IIN;
                    vd.Cash = pv.Cash;
                }
                else if (vd.Pay == 0.0M && vb.Pay != 0.0M)
                {
                    vb.IINEX = pv.UsedIinEx;
                    vb.IIN = pv.IIN;
                    vb.Cash = pv.Cash;
                }
                else if (vd.Pay != 0.0M && vb.Pay != 0.0M)
                {
                    decimal r = vd.Pay / (vb.Pay + vd.Pay);
                    vd.IINEX = KlonsData.RoundA(pv.UsedIinEx * r, 2);
                    vd.IIN = KlonsData.RoundA(pv.IIN * r, 2);
                    vb.IINEX = pv.UsedIinEx - vd.IINEX;
                    vb.IIN = pv.IIN - vd.IIN;
                    vd.Cash = vd.Pay - vd.DNS - vd.IIN;
                    vb.Cash = vb.Pay - vb.DNS - vb.IIN;
                }
            }
        }

        /// <summary>
        /// Social insurance on the person total: base = salary + average-pay days + sick pay + vacation pay (B + D)
        /// + taxed additions; employee (DNS) and employer (DDS) parts rounded separately. Each position computes its
        /// own, and the cents are then forced to add up to the total.
        /// </summary>
        public void CalcSAI()
        {
            var SI = TotalSI;

            decimal pay1 =
                SI._SALARY +
                SI._SALARY_AVPAY_FREE_DAYS +
                SI._SICKDAYS_PAY +
                SI._VACATION_PAY_CURRENT +
                SI._PLUS_TAXED;

            SI._AMOUNT_BEFORE_SN = pay1;

            SI._DNSN_AMOUNT = KlonsData.RoundA(SI._AMOUNT_BEFORE_SN * SI._RATE_DNSN / 100.0M, 2);
            SI._DDSN_AMOUNT = KlonsData.RoundA(SI._AMOUNT_BEFORE_SN * SI._RATE_DDSN / 100.0M, 2);
            SI._SN_AMOUNT = SI._DDSN_AMOUNT + SI._DNSN_AMOUNT;

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsc = LinkedSCI[i];
                lsc.CalcSAI();
            }

            Utils.MakeExactSum(SI._DNSN_AMOUNT, LinkedSCI, 
                d => d.SI._DNSN_AMOUNT, 
                (d, val) => d.SI._DNSN_AMOUNT = val);

            Utils.MakeExactSum(SI._DDSN_AMOUNT, LinkedSCI,
                d => d.SI._DDSN_AMOUNT,
                (d, val) => d.SI._DDSN_AMOUNT = val);

            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsc = LinkedSCI[i];
                lsc.SI._SN_AMOUNT = lsc.SI._DNSN_AMOUNT + lsc.SI._DDSN_AMOUNT;
            }

        }

        /// <summary>
        /// <para>IIN on the person total. The rules are those of <see cref="PayFx.CalcIINAndRound"/>, but this code also
        /// deducts <c>_MINUS_BEFORE_IIN</c>, compares <c>pay1</c> with the threshold (ISSUES.md #A-11), has the
        /// version &lt; 2 no-relief branch and rounds at different points:</para>
        /// <list type="bullet">
        /// <item>single rate: (income after DNS and deductions − reliefs) × rate;</item>
        /// <item>2018–2024 with tax book: up to the threshold as single rate; above it, the threshold less DNS,
        /// deductions and reliefs at the basic rate plus the excess at the higher rate; excess reliefs given back;</item>
        /// <item>2018–2024 without tax book: whole income at the higher rate, DNS credited at the basic rate;
        /// reliefs ignored before calculation version 2 (ISSUES.md #A-1).</item>
        /// </list>
        /// <para>The used reliefs are then fixed in CalcR (<c>CorrectIINExempts</c>) and written to TotalSI.</para>
        /// </summary>
        public void CalcIIN()
        {
            var SI = TotalSI;

            // see ISSUES.md #A-11 – pay1 is the income compared with the threshold; NoSAI income should be added,
            // not subtracted (it isn't in _AMOUNT_BEFORE_SN).
            decimal pay1 =
                SI._AMOUNT_BEFORE_SN -
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES;

            decimal payAfterSAI =
                SI._AMOUNT_BEFORE_SN -
                SI._DNSN_AMOUNT +
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES -
                SI._MINUS_BEFORE_IIN;

            decimal iinexempts = SI.SumIINExemptsAll();

            if (!CalcR.UseProgresiveIINRate)
            {
                iinexempts = Math.Min(iinexempts, payAfterSAI);
                SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;
                SI._IIN_AMOUNT = KlonsData.RoundA(SI._AMOUNT_BEFORE_IIN * SI._RATE_IIN / 100.0M, 2);
            }
            else if (CalcR.HasTaxDoc)
            {
                if (pay1 <= CalcR.IINMargin)
                {
                    iinexempts = Math.Min(iinexempts, payAfterSAI);
                    SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;
                    SI._IIN_AMOUNT = KlonsData.RoundA(SI._AMOUNT_BEFORE_IIN * SI._RATE_IIN / 100.0M, 2);
                }
                else
                {
                    // Above the threshold: the lower band is the threshold less ALL of DNS, deductions and
                    // reliefs (they are all charged to the lower band, as in PayFx.CalcIIN); the excess over
                    // the threshold is taxed at the higher rate.
                    decimal amountbeforeiin =
                        CalcR.IINMargin -
                        SI._DNSN_AMOUNT -
                        SI._MINUS_BEFORE_IIN -
                        iinexempts;

                    decimal iin = amountbeforeiin * SI._RATE_IIN / 100.0M;

                    decimal amountbeforeiin2 =
                        pay1 -
                        CalcR.IINMargin;

                    iin += amountbeforeiin2 * SI._RATE_IIN2 / 100.0M;

                    if (iin < 0.0M)
                    {
                        // Negative: reliefs exceed what the lower band can absorb. IIN is 0 and the reliefs
                        // are reduced by the unused part (IIN / basic rate), so only the used reliefs are recorded.
                        iinexempts += KlonsData.RoundA(iin / (SI._RATE_IIN / 100.0M), 2);
                        iin = 0.0M;
                    }

                    SI._IIN_AMOUNT = KlonsData.RoundA(iin, 2);
                }
            }
            else
            {
                // No tax book: before version 2 reliefs were not applied at all, from version 2 they are.
                if (SI._CALC_VER < KlonsData.VersionRef(2))
                {
                    iinexempts = 0.0M;
                    SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;
                    decimal iin =
                        (SI._AMOUNT_BEFORE_IIN + SI._DNSN_AMOUNT) * SI._RATE_IIN2 / 100.0M -
                        SI._DNSN_AMOUNT * SI._RATE_IIN / 100.0M;
                    SI._IIN_AMOUNT = KlonsData.RoundA(iin, 2);
                }
                else
                {
                    SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;
                    decimal iin =
                        (SI._AMOUNT_BEFORE_IIN + SI._DNSN_AMOUNT) * SI._RATE_IIN2 / 100.0M -
                        SI._DNSN_AMOUNT * SI._RATE_IIN / 100.0M;
                    if (iin < 0.0M)
                    {
                        iin = 0.0M;
                        iinexempts = payAfterSAI + SI._DNSN_AMOUNT - SI._DNSN_AMOUNT * SI._RATE_IIN / SI._RATE_IIN2;  // relief at which IIN would just be 0
                        iinexempts = KlonsData.RoundA(iinexempts, 2);
                    }
                    SI._IIN_AMOUNT = KlonsData.RoundA(iin, 2);
                }
            }

            SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;


            CalcR.ExDivided.ApplyTo0(TotalSI);
            CalcR.CorrectIINExempts(iinexempts);
            CalcR.ExCorrect.ApplyTo(TotalSI);
            CalcR.SaveStateForFinal(CalcR.ExCorrect);
            CalcR.AddToListT();
            CalcR.PrepareList();

        }


        /// <summary>
        /// Same as SalaryCalcInfo.CalcPay0 (see there, ISSUES.md #A-19) but without the negative-advance term and
        /// capped at <c>_PAYT</c> instead of <c>_PAY</c>.
        /// </summary>
        public decimal CalcPay0()
        {
            var SI = TotalSI;

            decimal totalpay1 =
                SI._PLUS_NP_NOTTAXED +
                SI._PLUS_NP_NOSAI +
                SI._PLUS_NP_TAXED;

            decimal sai = KlonsData.RoundA(SI._PLUS_NP_TAXED * SI._RATE_DNSN / 100.0M, 2);
            decimal beforeiinex =
                SI._PLUS_NP_NOSAI +
                SI._PLUS_NP_TAXED -
                sai;

            decimal totaliinex = SI.SumIINExemptsAll();
            decimal iinex = Math.Min(totaliinex, beforeiinex);
            decimal iin = 0.0M;
            if (CalcR.UseProgresiveIINRate)
            {
                iin = (Math.Min(SI._PLUS_NP_TAXED + SI._PLUS_NP_NOSAI, CalcR.IINMargin) - sai - iinex) * SI._RATE_IIN / 100.0M;
                iin += Math.Max(SI._PLUS_NP_TAXED + SI._PLUS_NP_NOSAI - CalcR.IINMargin, 0.0M) * SI._RATE_IIN2 / 100.0M;
                iin = KlonsData.RoundA(Math.Max(iin, 0.0M), 2);
            }
            else
                iin = KlonsData.RoundA((beforeiinex - iinex) * SI._RATE_IIN / 100.0M, 2);

            decimal pay0 = totalpay1 - sai - iin + SI._MINUS_AFTER_IIN;
            pay0 = Math.Min(pay0, SI._PAYT);

            return pay0;
        }


        /// <summary>Writes every position row; the total row is written only for several positions (for one position
        /// the position row is the person's row).</summary>
        public void WriteData()
        {
            for (int i = 0; i < LinkedSCI.Length; i++)
            {
                var lsci = LinkedSCI[i];
                lsci.WriteData();
            }
            if (LinkedSCI.Length < 2) return;
            SRS.TotalPersonPay = TotalSI;
            SRS.TotalRow.TotalPositionPay = TotalSI;
            TotalSI.WriteToRow(SRS.DrTotalRow);
        }

        /// <summary>Old proportional split of reliefs to a position. Not called anywhere (replaced by
        /// <see cref="MakeExactIINExSplit"/>); would divide by zero for a zero total.</summary>
        /// <remarks>The commented-out block at the end has a copy-paste slip, should it be re-enabled: the LI and HI
        /// fields are filled from the PF fields.</remarks>
        public void FillLinkedRow(SalaryInfo target)
        {
            decimal ratio = target._AMOUNT_BEFORE_IIN / TotalSI._AMOUNT_BEFORE_IIN;

            target._IIN_EXEMPT_UNTAXED_MINIMUM = KlonsData.RoundA(TotalSI._IIN_EXEMPT_UNTAXED_MINIMUM * ratio, 2);
            target._IIN_EXEMPT_DEPENDANTS = KlonsData.RoundA(TotalSI._IIN_EXEMPT_DEPENDANTS * ratio, 2);
            target._IIN_EXEMPT_INVALIDITY = KlonsData.RoundA(TotalSI._IIN_EXEMPT_INVALIDITY * ratio, 2);
            target._IIN_EXEMPT_NATIONAL_MOVEMENT = KlonsData.RoundA(TotalSI._IIN_EXEMPT_NATIONAL_MOVEMENT * ratio, 2);
            target._IIN_EXEMPT_RETALIATION = KlonsData.RoundA(TotalSI._IIN_EXEMPT_RETALIATION * ratio, 2);
            /*
            target._PLUS_PF_NOTTAXED = Math.Round(total._PLUS_PF_NOTTAXED * ratio, 2);
            target._PLUS_PF_TAXED = Math.Round(total._PLUS_PF_TAXED * ratio, 2);
            target._PLUS_LI_NOTTAXED = Math.Round(total._PLUS_PF_NOTTAXED * ratio, 2);
            target._PLUS_LI_TAXED = Math.Round(total._PLUS_PF_TAXED * ratio, 2);
            target._PLUS_HI_NOTTAXED = Math.Round(total._PLUS_PF_NOTTAXED * ratio, 2);
            target._PLUS_HI_TAXED = Math.Round(total._PLUS_PF_TAXED * ratio, 2);
            */
        }

        /// <summary>Person-wide rates and reliefs for the period; the maximum reliefs (ExMax2) are written to TotalSI
        /// as the starting point, CalcIIN later reduces them to what is used.</summary>
        public void CalcRf(DateTime dt1, DateTime dt2, int calcver)
        {
            CalcR = new CalcRInfo(PreparingReport, calcver);
            CalcR.CalcR(SRS.TotalRow, dt1, dt2);
            CalcR.ExMax2.ApplyTo0(TotalSI);
            CalcR.ExMax2.ApplyTo(TotalSI);
            TotalSI._RATE_DDSN = CalcR.RateDDSN;
            TotalSI._RATE_DNSN = CalcR.RateDNSN;
            TotalSI._RATE_IIN = CalcR.RateIIN;
            TotalSI._RATE_IIN2 = CalcR.RateIIN2;
        }

        /// <summary>Pushes the person's average-pay rates into a position.</summary>
        public void SetAvPayTo(SalaryCalcInfo sc)
        {
            sc.SetAvPayFrom(AvPayCalc, AvPayRateHour, AvPayRateDay, AvPayRateCalendarDay);
        }

        /// <summary>Takes average-pay rates from a position (first supplier wins).</summary>
        public void SetAvPayFrom(SalaryCalcInfo sc)
        {
            SetAvPayFrom(sc.AvPayCalc, sc.AvPayRateHour, sc.AvPayRateDay, sc.AvPayRateCalendarDay);
        }

        /// <summary>
        /// Sets the person's average-pay rates once (first supplier wins), records them on TotalSI and passes them on
        /// to the positions.
        /// </summary>
        public void SetAvPayFrom(AvPayCalcInfo ap, decimal aphour, decimal apday, decimal apcalday)
        {
            if (IsAvPayCalcDone) return;
            AvPayCalc = ap;
            AvPayRateHour = aphour;
            AvPayRateDay = apday;
            AvPayRateCalendarDay = apcalday;
            IsAvPayCalcDone = true;
            TotalSI._AVPAYCALC_HOUR = AvPayRateHour;
            TotalSI._AVPAYCALC_DAY = AvPayRateDay;
            TotalSI._AVPAYCALC_CALDAY = AvPayRateCalendarDay;
            foreach (var lsc in LinkedSCI)
                lsc.SetAvPayFrom(ap, aphour, apday, apcalday);
        }


        /// <summary>Average-pay rates for the person. Not called anywhere; note the first line lacks a
        /// <c>return</c>, so it would recalculate even when the rates are already known.</summary>
        public ErrorList CalcAvPay()
        {
            if (IsAvPayCalcDone) new ErrorList();
            AvPayCalc = new AvPayCalcInfo(PreparingReport);
            var err = AvPayCalc.CalcAvPay(SRS, TotalSI);
            if (err.HasErrors) return err;
            AvPayCalc.SetAvPayTo(this);
            return new ErrorList();
        }

        /// <summary>Sick pay for the person (SickDayCalcInfo.CalcSickDaysT) into TotalSI; shares the average-pay rates.</summary>
        public ErrorList CalcSickDays()
        {
            TotalSI._SICKDAYS = 0;
            TotalSI._SICKDAYS_PAY = 0.0M;

            var sc = new SickDayCalcInfo(PreparingReport, TotalSI._CALC_VER);

            sc.SetAvPayFrom(this);

            var err = sc.CalcSickDaysT(this);
            if (err.HasErrors) return err;

            sc.SetAvPayTo(this);

            if (sc.TotalRow.DaysCount == 0) return err;

            TotalSI._SICKDAYS = sc.TotalRow.DaysCount;
            TotalSI._SICKDAYS_PAY = sc.TotalRow.SickDayPay;

            if (PreparingReport) SickDayCalc = sc;

            return new ErrorList();
        }

        /// <summary>Vacation pay for the person and its positions (VacationCalcInfo.CalcVacationDaysT).</summary>
        public ErrorList CalcVacationDays()
        {
            VacationCalc = new VacationCalcInfo(PreparingReport, TotalSI._CALC_VER);
            VacationCalc.SetAvPayFrom(this);
            var err = VacationCalc.CalcVacationDaysT(this);
            if (err.HasErrors) return err;
            VacationCalc.SetAvPayTo(this);
            VacationCalc.WriteTo(SRS.TotalPersonPay);
            return new ErrorList();
        }

        /// <summary>Work time and time/piece pay for all positions and the total (WorkPayCalcTInfo).</summary>
        public void MakeWorkTime()
        {
            WorkPayCalc = new WorkPayCalcTInfo(PreparingReport);
            WorkPayCalc.CalcWorkPayT(this);
        }

        /// <summary>Average-pay-priced days (free days, holidays, ...) and the average-pay calculation they used,
        /// returned so FillRowVcSdc can fall back on its rates.</summary>
        public ErrorList MakeWorkTime2(out AvPayCalcInfo avpaycalc)
        {
            avpaycalc = null;
            var err = WorkPayCalc.CalcWorkPayTAvPay(this);
            if (WorkPayCalc.AvPayCalc != null && WorkPayCalc.AvPayCalc.RateCalendarDay > 0.0M)
            {
                avpaycalc = WorkPayCalc.AvPayCalc;
            }
            if (err.HasErrors) return err;
            if (!PreparingReport) WorkPayCalc = null;
            return new ErrorList();
        }

        /// <summary>Creates empty report-mode calculators where none were kept (a normal calculation drops them),
        /// so the report can rely on them instead of showing empty columns.</summary>
        public void CheckBeforeReport()
        {
            if (AvPayCalc == null) AvPayCalc = new AvPayCalcInfo(true);
            if (SickDayCalc == null) SickDayCalc = new SickDayCalcInfo(true, TotalSI._CALC_VER);
            if (VacationCalc == null) VacationCalc = new VacationCalcInfo(true, TotalSI._CALC_VER);
            if (WorkPayCalc == null) WorkPayCalc = new WorkPayCalcTInfo(true);
            if (CalcR == null) CalcR = new CalcRInfo(true, TotalSI._CALC_VER);
            if (BonusCalc == null) BonusCalc = new BonusCalcInfo(CalcR, (KlonsADataSet.SALARY_PLUSMINUSRow[])null, true);
        }

        /// <summary>Calculation report: one column for a single position; total + one column per position for up to
        /// four positions; more than four are listed one after another in a single column.</summary>
        public Report_SalaryCalc1 MakeReport1()
        {
            var rep = new Report_SalaryCalc1();
            if (SRS.IsSingleRow())
            {
                var lsc = LinkedSCI[0];
                rep.MakeReport1(lsc.SI);
                rep.Titles[0] = lsc.SR.GetPositionTitle();
                return rep;
            }

            var ct = LinkedSCI.Length;
            if (ct > 4)
            {
                rep.Titles[0] = "";
                rep.addc("Kopā amati");
                rep.MakeReport1(TotalSI);
                for (int i = 0; i < ct; i++)
                {
                    var lsc = LinkedSCI[i];
                    rep.addc("");
                    var c = lsc.SR.GetPositionTitle();
                    rep.addc(c);
                    rep.MakeReport1(lsc.SI);
                }
                return rep;
            }

            rep.DoFullList = true;
            rep.MakeReport1(TotalSI);
            rep.Titles[0] = "Kopā";
            for (int i = 0; i < ct; i++)
            {
                var lsc = LinkedSCI[i];
                rep.Cursor = 0;
                rep.ValueNr = i + 1;
                rep.Titles[i + 1] = lsc.SR.GetPositionTitle();
                rep.MakeReport1(lsc.SI);
            }
            return rep;
        }

    }
}
