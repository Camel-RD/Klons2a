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
    /// Calculation of one position row of a salary sheet: pay for worked time (WorkPayCalcInfo), average pay
    /// (AvPayCalcInfo) for vacation (VacationCalcInfo) and employer-paid sick days (SickDayCalcInfo), additions and
    /// deductions (BonusCalcInfo), then social insurance and IIN for that row. Rows of persons with several
    /// positions are completed by SalaryCalcTInfo, which taxes the person's total.
    /// </summary>
    public class SalaryCalcInfo
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// Report mode: the calculation runs again, the sub-calculators are kept for printing and the stored
        /// calculation version is used.
        /// </summary>
        public bool PreparingReport = false;
        /// <summary>
        /// The position row being calculated (one A_SALARY_SHEETS_R row).
        /// </summary>
        public SalarySheetRowInfo SR = null;
        /// <summary>
        /// The position's results; written to the row by <see cref="WriteData"/>.
        /// </summary>
        public SalaryInfo SI = null;
        public string PositionTitle = null;

        public AvPayCalcInfo AvPayCalc = null;
        public SickDayCalcInfo SickDayCalc = null;
        public VacationCalcInfo VacationCalc = null;
        public WorkPayCalcInfo WorkPayCalc = null;
        public BonusCalcInfo BonusCalc = null;
        /// <summary>
        /// Rates and reliefs for this position's employment days in the period (<see cref="CalcRR"/>).
        /// </summary>
        public CalcRInfo CalcR = null;

        /// <summary>
        /// Average-pay rates are set; first supplier wins (<see cref="SetAvPayFrom"/>).
        /// </summary>
        public bool IsAvPayCalcDone = false;
        public decimal AvPayRateHour = 0.0M;
        public decimal AvPayRateDay = 0.0M;
        public decimal AvPayRateCalendarDay = 0.0M;

        /// <summary>
        /// Calculator for one position row.
        /// </summary>
        public SalaryCalcInfo(SalarySheetRowInfo sr, SalaryInfo si, bool filllist)
        {
            SR = sr;
            SI = si;
            PositionTitle = sr.GetPositionTitle();
            PreparingReport = filllist;
            if (PreparingReport)
            {

            }
        }

        /// <summary>
        /// Calculates the whole person this row belongs to (all their positions), which is the only correct
        /// way to recalculate one row: taxes are per person.
        /// </summary>
        public ErrorList FillRowX()
        {
            var err = SR.CheckLinkedRows(SR.Row.IDP);
            if (err.HasErrors) return err;
            err = SR.SalarySheetRowSet.FillRow();
            return err;
        }

        /// <summary>
        /// Writes the results to the sheet row.
        /// </summary>
        public void WriteData()
        {
            SR.TotalPositionPay = SI;
            SI.WriteToRow(SR.Row);
        }

        /// <summary>
        /// Splits this row's IIN, reliefs and cash over its pay components (salary, bonuses, sick pay, vacation).
        /// </summary>
        public PayFxA PFxA = null;

        /// <summary>
        /// <para>Complete calculation of a person with a single position (<see cref="SalaryCalcTInfo"/> calls it in that
        /// case; a KOPĀ row is passed on to the person calculation). Same order as SalaryCalcTInfo.FillRow, on one row:</para>
        /// <list type="number">
        /// <item>work pay; rates and reliefs; fixed bonuses, net-from-the-end bonuses, % of planned pay and of salary;</item>
        /// <item>average-pay days, sick pay, vacation (<see cref="FillRowVcSdc"/>);</item>
        /// <item>% bonuses on pay incl. vacation and sick pay and on pay before social insurance; social insurance;
        /// % bonuses on pay after it;</item>
        /// <item>net-agreed bonuses (may change gross → social insurance again); IIN;</item>
        /// <item>post-IIN bonuses; PFxA splits the tax over the components; advances, payable amount, risk duty.</item>
        /// </list>
        /// <para>A (re)calculation uses the current version (KlonsData.CalcVersion); report mode the row's stored one.</para>
        /// </summary>
        public ErrorList FillRow()
        {
            if (SR.Row.XType == ESalarySheetRowType.Total)
                return SR.FillRowX();

            if (PreparingReport)
                SI._CALC_VER = SR.Row.CALC_VER;
            else
                SI._CALC_VER = KlonsData.CalcVersion;

            var dt1 = SR.SalarySheet.DT1;
            var dt2 = SR.SalarySheet.DT2;

            var err_list = new ErrorList();

            SR.CheckAlgasPS();

            MakeWorkTime();
            CalcRR(dt1, dt2, SI._CALC_VER);

            if (SR.IsSingleRow())
                BonusCalc = new BonusCalcInfo(CalcR, SR.GetAlgasAllPSRows(), PreparingReport);
            else
                BonusCalc = new BonusCalcInfo(CalcR, SR.GetAlgasPSRowsX(SR.Row.IDAM), PreparingReport);  // not reached: FillRow is only called for single-position persons

            PFxA = new PayFxA();
            PFxA.Position = PositionTitle;
            PFxA.SetFrom(CalcR);

            var pfxs1 = BonusCalc.CalcNotProc(SI, 0, 1);
            BonusCalc.CalcFromEndA(1);

            var pfxs2 = BonusCalc.CalcProc(SI, EBonusFrom.FromMonthSalary, SI.PlanedWorkPay);
            var pfxs3 = BonusCalc.CalcProc(SI, EBonusFrom.FromPay, SI._SALARY);

            SI._FORAVPAYCALC_BRUTO += BonusCalc.ForAvpayCalc;

            PFxA.TempRows0.AddRange(pfxs1);
            PFxA.TempRows0.AddRange(pfxs2);
            PFxA.TempRows0.AddRange(pfxs3);

            // avpay1/avpay2 were meant for PFxA.DoPayFxA_AvPay (commented out below); now unused.
            decimal avpay1 =
                SI._SALARY_AVPAY_FREE_DAYS +
                SI._SALARY_AVPAY_WORK_DAYS +
                SI._SALARY_AVPAY_WORK_DAYS_OVERTIME +
                SI._SALARY_AVPAY_HOLIDAYS +
                SI._SALARY_AVPAY_HOLIDAYS_OVERTIME;

            //vid.izpeïòas dienas, slimîbas, atvaïinājuma nauda
            var err = FillRowVcSdc();
            if (err.HasErrors) return err;

            decimal avpay2 = 
                SI._SALARY_AVPAY_FREE_DAYS +
                SI._SALARY_AVPAY_WORK_DAYS +
                SI._SALARY_AVPAY_WORK_DAYS_OVERTIME +
                SI._SALARY_AVPAY_HOLIDAYS +
                SI._SALARY_AVPAY_HOLIDAYS_OVERTIME;

            //PFxA.DoPayFxA_AvPay(avpay2 - avpay1);

            decimal pay1 = 
                SI._SALARY +
                SI._SALARY_AVPAY_FREE_DAYS +
                SI._SICKDAYS_PAY +
                SI._VACATION_PAY_CURRENT;

            pfxs1 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayAndVacSick, pay1);

            decimal payBeforeSAI = 
                pay1 +
                SI._PLUS_TAXED;

            SI._AMOUNT_BEFORE_SN = payBeforeSAI;

            pfxs2 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayBeforeSAI, payBeforeSAI);

            PFxA.TempRows1.AddRange(pfxs1);
            PFxA.TempRows1.AddRange(pfxs2);

            CalcSAI();

            decimal payAfterSAI = 
                SI._AMOUNT_BEFORE_SN - 
                SI._DNSN_AMOUNT;

            pfxs3 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayAfterSAI, payAfterSAI);
            PFxA.TempRows1.AddRange(pfxs3);

            payAfterSAI = 
                payAfterSAI +
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES -
                SI._MINUS_BEFORE_IIN;

            SI._AMOUNT_BEFORE_IIN = payAfterSAI; // pay before iin exempts


            //neto bonus -> bruto
            decimal curbruto =  // see ISSUES.md #A-11 – NoSAI must not be subtracted
                SI._AMOUNT_BEFORE_SN -
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES -
                SI._MINUS_BEFORE_IIN;

            decimal iinexempts1 = SI.SumIINExemptsAll();
            decimal payBeforeIIN = payAfterSAI - iinexempts1;

            SI._AMOUNT_BEFORE_IIN = payBeforeIIN;

            decimal iinexempts1a = iinexempts1;  // unused, as is iinexempts1b

            decimal iinexempts1b = iinexempts1;

            List<PayFx2> rpfx = null;
            var plusfromendbruto = BonusCalc.CalcFromEndC(si: SI,
                totalinex: iinexempts1,
                curbruto: curbruto,
                brutonosai: SI._PLUS_NOSAI,
                brutomargin: CalcR.IINMargin,
                useprogressiveiin: CalcR.UseProgresiveIINRate,
                hastaxdoc: CalcR.HasTaxDoc,
                iinrate1: SI._RATE_IIN,
                iinrate2: SI._RATE_IIN2,
                dnsrate: SI._RATE_DNSN,
                divby: SR.GetLinkedRowsCount(),
                rpfx: out rpfx);

            PFxA.TempRows1.AddRange(rpfx);

            if (plusfromendbruto != 0.0M)
            {
                CalcSAI();

                // recomputed but not used: CalcIIN computes its own
                payAfterSAI =
                    SI._AMOUNT_BEFORE_SN -
                    SI._DNSN_AMOUNT +
                    SI._PLUS_NOSAI +
                    SI._PLUS_AUTHORS_FEES -
                    SI._MINUS_BEFORE_IIN;
            }

            CalcIIN();

            // % rows with the base "no summas IIN aprēķinam": the IIN base after the reliefs used (_AMOUNT_BEFORE_IIN,
            // final only after CalcIIN). Only untaxed additions and after-tax deductions can have this base, so the taxes
            // don't change: untaxed additions go with the components (before the totals below), deductions after IIN.
            pfxs1 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayBeforeIIN, SI._AMOUNT_BEFORE_IIN,
                t => t != EBonusType.MinusAfterIIN);
            PFxA.TempRows1.AddRange(pfxs1);
            pfxs1 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayBeforeIIN, SI._AMOUNT_BEFORE_IIN,
                t => t == EBonusType.MinusAfterIIN);
            PFxA.TempRows2.AddRange(pfxs1);

            SI._TOTAL_BEFORE_TAXES =
                SI._AMOUNT_BEFORE_SN +
                SI._PLUS_NOTTAXED +
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES;

            SI._PAY =
                SI._TOTAL_BEFORE_TAXES -
                SI._DNSN_AMOUNT -
                SI._IIN_AMOUNT;

            pfxs1 = BonusCalc.CalcNotProc(SI, 1, 1);
            pfxs2 = BonusCalc.CalcProc(SI, EBonusFrom.FromPayAfterIIN, SI._PAY);

            PFxA.TempRows2.AddRange(pfxs1);
            PFxA.TempRows2.AddRange(pfxs2);


            PFxA.IinEx = SI.SumIINExemptsAll();

            PFxA.DoPayFxA_Salary(SI._SALARY);
            PFxA.DoPayFxA_Bonus(PFxA.TempRows0);
            PFxA.DoPayFxA_AvPay(SI._SALARY_AVPAY_FREE_DAYS);
            PFxA.DoPayFxA_SickPay(SI._SICKDAYS_PAY);
            PFxA.DoPayFxA_Vacation(SI._VACATION_PAY_CURRENT, SI._VACATION_PAY_PREV);
            CorrectVacCash();
            PFxA.DoPayFxA_Bonus(PFxA.TempRows1);
            PFxA.DoPayFxA_BonusSimpleAdd(PFxA.TempRows2);

            var cashNotPaid = BonusCalc.CalcCashNotPaid(SI, SI._RATE_IIN, SI._RATE_DNSN);  // unused (see the commented alternative below)
            BonusCalc.CalcCash();


            //viens no diviem variantiem
            // NP additions are taxed but not paid out in cash (employer-paid pension fund and life insurance, and
            // additions marked not payable, IS_PAID = 0, e.g. gifts), so their gross is deducted again after IIN.
            //SI._MINUS_AFTER_IIN += cashNotPaid;
            SI._MINUS_AFTER_IIN +=
                SI._PLUS_NP_TAXED +
                SI._PLUS_NP_NOTTAXED +
                SI._PLUS_NP_NOSAI;

            //---Negatîva izmaksājamā summa ir OK
            // Last period's vacation advance is netted off; the net advance paid now (_VACATION_CASH_NEXT) is
            // carried to the next period as _VACATION_ADVANCE_NEXT. A negative payable amount is allowed.
            SI._VACATION_ADVANCE_CURRENT = -SI._VACATION_ADVANCE_PREV;

            SI._VACATION_ADVANCE_NEXT =
                SI._VACATION_ADVANCE_PREV +
                SI._VACATION_ADVANCE_CURRENT +
                SI._VACATION_CASH_NEXT;

            SI._ADVANCE = SI._VACATION_CASH_NEXT + SI._VACATION_ADVANCE_CURRENT;

            SI._PAYT =
                SI._PAY +
                SI._ADVANCE -
                SI._MINUS_AFTER_IIN;

            SI._FORAVPAYCALC_PAYOUT = SI._PAY;

            SI._PAY0 = CalcPay0();

            SI._URVN_AMAOUNT = CalcURVN();


            return err_list;
        }


        /// <summary>
        /// Average-pay days, then sick pay, then vacation pay. Then, if there is no calendar-day average rate, the
        /// work-pay average-pay calculation's rates are offered; they are taken only if no rates were set yet
        /// (SetAvPayFrom ignores later calls), so a rate set earlier as 0 stays 0.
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
        /// Report rows only: puts the IIN, used reliefs and cash that PFxA computed for vacation pay onto the vacation
        /// calculator's rows. PFx_vacation covers B + D, so it is split by pay: D gets D / (B + D), B the rest.
        /// </summary>
        public void CorrectVacCash()
        {
            if (PFxA.PFx_vacation_prev != null)
            {
                VacationCalc.VcrPrevCurrent.IINEX = PFxA.PFx_vacation_prev.UsedIinEx;
                VacationCalc.VcrPrevCurrent.IIN = PFxA.PFx_vacation_prev.IIN;
                VacationCalc.VcrPrevCurrent.Cash = PFxA.PFx_vacation_prev.Cash;
                SI._VACATION_IIN_PREV = PFxA.PFx_vacation_prev.IIN;  // WriteTo ran before this IIN existed
            }
            if (PFxA.PFx_vacation != null)
            {
                if (VacationCalc.VcrCompensation.Pay != 0.0M && VacationCalc.VcrCurrent.Pay == 0.0M)
                {
                    VacationCalc.VcrCompensation.IINEX = PFxA.PFx_vacation.UsedIinEx;
                    VacationCalc.VcrCompensation.IIN = PFxA.PFx_vacation.IIN;
                    VacationCalc.VcrCompensation.Cash = PFxA.PFx_vacation.Cash;
                }
                else if (VacationCalc.VcrCompensation.Pay == 0.0M && VacationCalc.VcrCurrent.Pay != 0.0M)
                {
                    VacationCalc.VcrCurrent.IINEX = PFxA.PFx_vacation.UsedIinEx;
                    VacationCalc.VcrCurrent.IIN = PFxA.PFx_vacation.IIN;
                    VacationCalc.VcrCurrent.Cash = PFxA.PFx_vacation.Cash;
                }
                else if (VacationCalc.VcrCompensation.Pay != 0.0M && VacationCalc.VcrCurrent.Pay != 0.0M)
                {
                    decimal r =
                        VacationCalc.VcrCompensation.Pay /
                        (VacationCalc.VcrCurrent.Pay + VacationCalc.VcrCompensation.Pay);

                    VacationCalc.VcrCompensation.IINEX = PFxA.PFx_vacation.UsedIinEx * r;
                    VacationCalc.VcrCompensation.IIN = PFxA.PFx_vacation.IIN * r;

                    VacationCalc.VcrCompensation.IINEX = KlonsData.RoundA(VacationCalc.VcrCompensation.IINEX, 2);
                    VacationCalc.VcrCompensation.IIN = KlonsData.RoundA(VacationCalc.VcrCompensation.IIN, 2);

                    VacationCalc.VcrCurrent.IINEX = PFxA.PFx_vacation.UsedIinEx - VacationCalc.VcrCompensation.IINEX;
                    VacationCalc.VcrCurrent.IIN = PFxA.PFx_vacation.IIN - VacationCalc.VcrCompensation.IIN;

                    VacationCalc.VcrCompensation.Cash =
                        VacationCalc.VcrCompensation.Pay -
                        VacationCalc.VcrCompensation.DNS -
                        VacationCalc.VcrCompensation.IIN;

                    VacationCalc.VcrCurrent.Cash =
                        VacationCalc.VcrCurrent.Pay -
                        VacationCalc.VcrCurrent.DNS -
                        VacationCalc.VcrCurrent.IIN;
                }
            }
        }

        /// <summary>
        /// Multi-position person, after the person's IIN was split: sets this position's IIN share and recomputes
        /// its taxable base (with its share of reliefs from MakeExactIINExSplit), gross total and net pay.
        /// </summary>
        public void FillRowFromParentA(decimal iin)
        {
            decimal payAfterSAI =
                SI._AMOUNT_BEFORE_SN -
                SI._DNSN_AMOUNT +
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES -
                SI._MINUS_BEFORE_IIN;

            decimal iinexempts = SI.SumIINExemptsAll();
            decimal payBeforeIIN = payAfterSAI - Math.Min(iinexempts, payAfterSAI);

            SI._AMOUNT_BEFORE_IIN = payBeforeIIN;

            SI._IIN_AMOUNT = iin;

            SI._TOTAL_BEFORE_TAXES =
                SI._AMOUNT_BEFORE_SN +
                SI._PLUS_NOTTAXED +
                SI._PLUS_NOSAI +
                SI._PLUS_AUTHORS_FEES;

            SI._PAY =
                SI._TOTAL_BEFORE_TAXES -
                SI._DNSN_AMOUNT -
                SI._IIN_AMOUNT;
        }

        /// <summary>
        /// Multi-position person, last step per position: NP additions, vacation advance netting, payable amount
        /// (_PAYT), PAY0 and the position's share of the risk duty.
        /// </summary>
        public void FillRowFromParentB()
        {
            SI._MINUS_AFTER_IIN +=
                SI._PLUS_NP_TAXED +
                SI._PLUS_NP_NOTTAXED +
                SI._PLUS_NP_NOSAI;

            SI._VACATION_ADVANCE_CURRENT = -SI._VACATION_ADVANCE_PREV;

            SI._VACATION_ADVANCE_NEXT =
                SI._VACATION_ADVANCE_PREV +
                SI._VACATION_ADVANCE_CURRENT +
                SI._VACATION_CASH_NEXT;

            SI._ADVANCE = SI._VACATION_CASH_NEXT + SI._VACATION_ADVANCE_CURRENT;

            SI._PAYT =
                SI._PAY +
                SI._ADVANCE -
                SI._MINUS_AFTER_IIN;

            SI._FORAVPAYCALC_PAYOUT = SI._PAY;

            SI._PAY0 = CalcPay0();

            SI._URVN_AMAOUNT = CalcURVN();

        }

        /// <summary>
        /// Social insurance of this row: base = salary + average-pay days + sick pay + vacation pay (B + D) + taxed
        /// additions; employee (DNS) and employer (DDS) parts rounded separately. NoSAI additions are not in the base.
        /// </summary>
        public void CalcSAI()
        {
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
        }

        /// <summary>
        /// IIN of this row, same rules and code as <see cref="SalaryCalcTInfo.CalcIIN"/> (single rate; 2018–2024 with
        /// tax book, two bands; without tax book, all at the higher rate with DNS credited at the basic rate,
        /// reliefs from version 2). Then the used reliefs are fixed in CalcR and written to SI.
        /// </summary>
        public void CalcIIN()
        {
            decimal pay1 =  // see ISSUES.md #A-11 – threshold income: NoSAI should be added, not subtracted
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
            else if(CalcR.HasTaxDoc)
            {
                if(pay1 <= CalcR.IINMargin)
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
                    if(iin < 0.0M)
                    {
                        iin = 0.0M;
                        iinexempts = payAfterSAI + SI._DNSN_AMOUNT - SI._DNSN_AMOUNT * SI._RATE_IIN / SI._RATE_IIN2;
                        iinexempts = KlonsData.RoundA(iinexempts, 2);
                    }
                    SI._IIN_AMOUNT = KlonsData.RoundA(iin, 2);
                }
            }

            SI._AMOUNT_BEFORE_IIN = payAfterSAI - iinexempts;

            CalcR.ExDivided.ApplyTo0(SI);
            CalcR.CorrectIINExempts(iinexempts);
            CalcR.ExCorrect.ApplyTo(SI);
            CalcR.SaveStateForFinal(CalcR.ExCorrect);
            CalcR.AddToListT();
            CalcR.PrepareList();

        }

        /// <summary>
        /// Business risk duty (uzņēmējdarbības riska valsts nodeva, URN in the rates) per position: the monthly
        /// amount divided equally by the person's positions, each share rounded, so the shares can differ from the
        /// total by a cent.
        /// </summary>
        public decimal CalcURVN()
        {
            decimal r = 0.0M;
            if (SR?.SalarySheet?.DR_Likmes != null)
                r = SR.SalarySheet.DR_Likmes.URN /
                    (decimal)SR.GetLinkedRowsCount();
            r = KlonsData.RoundA(r, 2);
            return r;
        }

        /// <summary>
        /// <para>PAY0 = net value of the NP additions (gross − DNS − IIN on them, taxed on their own) + <c>_MINUS_AFTER_IIN</c>
        /// − <c>_ADVANCE</c> when that is negative, capped at <c>_PAY</c>. NP additions are income (taxed or not) not paid out in cash
        /// (employer-paid pension fund and life insurance, not-payable additions such as gifts, IS_PAID = 0).</para>
        /// <para>By the time this runs, <c>_MINUS_AFTER_IIN</c> already contains all after-tax deductions <i>and</i> the NP
        /// gross, so the NP amount is counted twice unless PAY0 is meant to be something else (ISSUES.md #A-19, not
        /// confirmed what PAY0 should hold). The person-level copy (SalaryCalcTInfo.CalcPay0) has no advance term and
        /// caps at <c>_PAYT</c>. The progressive branch uses the with-tax-book formula even without a tax book.</para>
        /// </summary>
        public decimal CalcPay0()
        {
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
            if (SI._ADVANCE < 0.0M)
                pay0 += -SI._ADVANCE;
            pay0 = Math.Min(pay0, SI._PAY);

            return pay0;
        }

        /// <summary>
        /// Rates and reliefs for this position over the period; the maximum reliefs (ExMax2) are written to SI as
        /// the starting point and CalcIIN reduces them to what is used.
        /// </summary>
        public void CalcRR(DateTime dt1, DateTime dt2, int calcver)
        {
            CalcR = new CalcRInfo(PreparingReport, calcver);
            CalcR.CalcR(SR, dt1, dt2);
            CalcR.ExMax2.ApplyTo0(SI);
            CalcR.ExMax2.ApplyTo(SI);
            SI._RATE_DDSN = CalcR.RateDDSN;
            SI._RATE_DNSN = CalcR.RateDNSN;
            SI._RATE_IIN = CalcR.RateIIN;
            SI._RATE_IIN2 = CalcR.RateIIN2;
        }

        /// <summary>
        /// Average-pay rates for this position from the person's history. Not called anywhere.
        /// </summary>
        public ErrorList CalcAvPay()
        {
            if (SR.SalarySheetRowSet == null)
                throw new Exception("Bad Init.");

            var err_list = new ErrorList();
            if (IsAvPayCalcDone) return err_list;

            AvPayCalc = new AvPayCalcInfo(PreparingReport);
            err_list = AvPayCalc.CalcAvPay(SR.SalarySheetRowSet, SI);
            if (err_list.HasErrors) return err_list;
            AvPayCalc.SetAvPayTo(this);
            return err_list;
        }

        /// <summary>
        /// Sets the average-pay rates once (first supplier wins) and records them on SI.
        /// </summary>
        public void SetAvPayFrom(AvPayCalcInfo ap, decimal aphour, decimal apday, decimal apcalday)
        {
            if (IsAvPayCalcDone) return;
            AvPayCalc = ap;
            AvPayRateHour = aphour;
            AvPayRateDay = apday;
            AvPayRateCalendarDay = apcalday;
            IsAvPayCalcDone = true;
            SI._AVPAYCALC_HOUR = AvPayRateHour;
            SI._AVPAYCALC_DAY = AvPayRateDay;
            SI._AVPAYCALC_CALDAY = AvPayRateCalendarDay;
        }

        /// <summary>
        /// Employer-paid sick days (SickDayCalcInfo).
        /// </summary>
        public ErrorList CalcSickDays()
        {
            var sc = new SickDayCalcInfo(PreparingReport, SI._CALC_VER);

            var err = sc.CalcSickDays(this);
            if (err.HasErrors) return err;

            if (PreparingReport) SickDayCalc = sc;
            return err;
        }

        /// <summary>
        /// Vacation pay (VacationCalcInfo.CalcVacationDays).
        /// </summary>
        public ErrorList CalcVacationDays()
        {
            VacationCalc = new VacationCalcInfo(PreparingReport, SI._CALC_VER);

            var err = VacationCalc.CalcVacationDays(this);
            if (err.HasErrors) return err;

            return new ErrorList();
        }

        /// <summary>
        /// Work time and time/piece pay of this row (WorkPayCalcInfo). Not for a KOPĀ row.
        /// </summary>
        public void MakeWorkTime()
        {
            if (SR.Row.XType == ESalarySheetRowType.Total)
                throw new Exception("Bad idea.");

            WorkPayCalc = new WorkPayCalcInfo(PreparingReport);
            WorkPayCalc.CalcWorkPay(SR, SI);
        }

        /// <summary>
        /// Average-pay-priced days (free days, holidays, ...). Returns the average-pay calculation used, so
        /// FillRowVcSdc can fall back on its rates.
        /// </summary>
        public ErrorList MakeWorkTime2(out AvPayCalcInfo avpaycalc)
        {
            avpaycalc = null;
            var err = WorkPayCalc.CalcPayWithAvPay(SR, null);
            if (err.HasErrors) return err;
            if (WorkPayCalc.AvPayCalc != null && WorkPayCalc.AvPayCalc.RateCalendarDay > 0.0M)
            {
                avpaycalc = WorkPayCalc.AvPayCalc;
            }
            if (!PreparingReport) WorkPayCalc = null;
            return new ErrorList();
        }

        /// <summary>
        /// Creates empty sub-calculators where none were kept, so the report can rely on them.
        /// </summary>
        public void CheckBeforeReport()
        {
            if (AvPayCalc == null) AvPayCalc = new AvPayCalcInfo(true);
            if (SickDayCalc == null) SickDayCalc = new SickDayCalcInfo(true, SI._CALC_VER);
            if (VacationCalc == null) VacationCalc = new VacationCalcInfo(true, SI._CALC_VER);
            if (WorkPayCalc == null) WorkPayCalc = new WorkPayCalcInfo(true);
            if (CalcR == null) CalcR = new CalcRInfo(true, SI._CALC_VER);
            if (BonusCalc == null) BonusCalc = new BonusCalcInfo(CalcR, (KlonsADataSet.SALARY_PLUSMINUSRow[])null, true);
        }

        /// <summary>
        /// Calculation report rows for this position.
        /// </summary>
        public List<SalaryCalcRow> MakeReport1()
        {
            var rep = new Report_SalaryCalc1();
            rep.Titles[0] = SR.GetPositionTitle();
            rep.MakeReport1(SI);
            return rep.Rows;
        }

    }



}
