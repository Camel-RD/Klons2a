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
    /// Tax situation of one person for a calculation period: statutory rates valid in the period (A_RATES:
    /// social insurance employer/employee, IIN rates, threshold), pensioner/tax-book status and IIN reliefs
    /// (untaxed minimum, dependants, disability, repressed persons, national resistance participants …) from the
    /// person's time-versioned tax data (A_PERSONS_R, A_UNTAXED_MIN). When these change inside the month the
    /// period is split into sub-periods (CalcRRow) and reliefs are divided between them (ExDivided).
    /// </summary>
    public class CalcRInfo
    {
        public static KlonsData MyData => KlonsData.St;

        /// <summary>
        /// Report mode: fill the per-relief rows (Cr*) and ReportRows for the calculation report.
        /// </summary>
        public bool PreparingReport = false;
        /// <summary>
        /// Calculation version; version 0 takes the untaxed minimum on the first day, later versions average it over the days.
        /// </summary>
        public int CalcVer = 0;
        public List<CalcRRow> ReportRows = null;
        /// <summary>
        /// Report rows, one per relief kind (filled only in report mode).
        /// </summary>
        public CalcRRow CrUntaxedMinimum = null;
        public CalcRRow CrDependants = null;
        public CalcRRow CrInvalidity = null;
        public CalcRRow CrRetaliation = null;
        public CalcRRow CrNationalMovement = null;
        public CalcRRow CrExpenses = null;

        /// <summary>
        /// Reliefs for a full month: the largest monthly amount of each kind over the sub-periods (report only).
        /// </summary>
        public CalcRRow2 ExFull = new CalcRRow2();
        /// <summary>
        /// Reliefs scaled to the days: monthly amount × calendar days of the sub-period / days in month, summed.
        /// </summary>
        public CalcRRow2 ExForDays = new CalcRRow2();
        /// <summary>
        /// ExForDays with only the largest of the three special reliefs kept (see FindMax): the maximum the row
        /// may use; written to the salary row as the starting point.
        /// </summary>
        public CalcRRow2 ExMax2 = new CalcRRow2();
        /// <summary>
        /// Reliefs for this row; equal to ExMax2 unless divided (ApplyRatio, unused) or set from a position's share
        /// (SalaryCalcTInfo.MakeExactIINExSplit).
        /// </summary>
        public CalcRRow2 ExDivided = new CalcRRow2();
        /// <summary>
        /// Reliefs actually used: ExDivided reduced to what the income could absorb (CorrectIINExempts).
        /// </summary>
        public CalcRRow2 ExCorrect = new CalcRRow2();

        /// <summary>
        /// Days in the calculation month.
        /// </summary>
        public int DaysInMonth = 0;
        /// <summary>
        /// Calendar days of employment in the period, without days of state-paid sick leave (B sheet).
        /// </summary>
        public int CalendarDays = 0;
        /// <summary>
        /// Employee social insurance rate, % (depends on pensioner / service pensioner / prisoner status).
        /// </summary>
        public decimal RateDNSN = 0.0M;
        /// <summary>
        /// Employer social insurance rate, %.
        /// </summary>
        public decimal RateDDSN = 0.0M;
        /// <summary>
        /// Basic IIN rate, %. In 2018–2024 equal to RateIIN2 when the person's VID record says "full rate" (IIN_RATE_TYPE = 1).
        /// </summary>
        public decimal RateIIN = 0.0M;
        /// <summary>
        /// Higher IIN rate, % (2018–2024); equal to RateIIN in other years.
        /// </summary>
        public decimal RateIIN2 = 0.0M;
        /// <summary>
        /// Monthly threshold for the higher rate (A_RATES IIN_SLIEKSNIS_1).
        /// </summary>
        public decimal IINMargin = 1667.0M;
        /// <summary>
        /// The person is an old-age pensioner (PERSONS_R.PENSIONER) at the start of the period.
        /// </summary>
        public bool IsPensioner = false;
        /// <summary>
        /// The person has given this employer the tax book (TAXDOC_NO filled); reliefs apply only then.
        /// </summary>
        public bool HasTaxDoc = false;
        /// <summary>
        /// The period lies inside 2018–2024 (two-rate withholding).
        /// </summary>
        public bool UseProgresiveIINRate = false;
        /// <summary>
        /// Which special relief is used: disability, repressed person or national resistance participant (only one).
        /// </summary>
        public EIINExempt2Kind IINEx2Tp = EIINExempt2Kind.None;

        /// <summary>
        /// New calculator; in report mode the report rows are created.
        /// </summary>
        public CalcRInfo(bool fillist, int calcver)
        {
            PreparingReport = fillist;
            CalcVer = calcver;
            if (fillist)
            {
                ReportRows = new List<CalcRRow>();
                CrUntaxedMinimum = new CalcRRow("neapliekamais minimums");
                CrDependants = new CalcRRow("par apgādajamajiem");
                CrInvalidity = new CalcRRow("par invaliditāti");
                CrRetaliation = new CalcRRow("rehabilitētā persona");
                CrNationalMovement = new CalcRRow("nac.pret.kust. dalībnieks");
                CrExpenses = new CalcRRow("izmaksas");
            }
        }

        public static DateTime ProgressiveIINStartDate { get; } = new DateTime(2018, 1, 1);
        public static DateTime ProgressiveIINEndDate { get; } = new DateTime(2024, 12, 31);

        /// <summary>
        /// <para>Works out rates and reliefs for a row and period (dates within one month):</para>
        /// <list type="number">
        /// <item>Rates (A_RATES row of the sheet's month, else the one in force on the 1st) and status from the person's
        /// data at the start of the first employment period; status changes later in the month don't change the rates.</item>
        /// <item>Employment days are split into sub-periods where the person's data (PERSONS_R) changes; days of
        /// state-paid sick leave (B sheet, paid by VSAA) are left out.</item>
        /// <item>For each sub-period the monthly reliefs are scaled by its calendar days / days in month and added up
        /// (ExForDays), so a part month gets part reliefs. The legal basis of this pro-rating was not checked here.</item>
        /// <item>Only the largest special relief is kept (FindMax), or the person-level choice for a position row (SetMax).</item>
        /// </list>
        /// <para>Result: ExMax2 = ExDivided = ExCorrect; the IIN step later reduces ExCorrect to what is used. Throws if the
        /// person has no employment in the period (LinkedPeriods[0]).</para>
        /// </summary>
        public void CalcR(SalarySheetRowInfo sr, DateTime dt1, DateTime dt2)
        {
            if (dt1 > dt2 || dt1.Month != dt2.Month)
                throw new ArgumentException("Bad call.");

            IINMargin = PayFx.GetIINMargin(dt1);

            var fPersonR = sr.PersonR.FilterListWithDates(dt1, dt2);
            var fHireFire = sr.Events.HireFire.FilterListWithDates(dt1, dt2);
            var sickleaveb = sr.Events.SickDays.LinkedPeriods
                .Where(d => d.EEventId == EEventId.Slimības_lapa_B)
                .ToArray();

            fPersonR = fPersonR.FilterWithList(fHireFire);

            DaysInMonth = dt1.DaysInMonth();
            CalendarDays = 0;

            var dr_likmes = dt1.Month == sr.SalarySheet.MT ?
                sr.SalarySheet.DR_Likmes : null;
            if (dr_likmes == null)
                dr_likmes = DataTasks.GetRates(dt1.FirstDayOfMonth());

            var wt1 = new CalcRRow2();
            var pr1 = fPersonR.LinkedPeriods[0].Item1 as KlonsADataSet.PERSONS_RRow;
            IsPensioner = pr1.PENSIONER == 1;
            HasTaxDoc = !string.IsNullOrEmpty(pr1.TAXDOC_NO);
            UseProgresiveIINRate = (dt1 >= ProgressiveIINStartDate && dt2 <= ProgressiveIINEndDate);

            GetRatesForPerson(wt1, pr1, dr_likmes, dt1);

            RateDDSN = wt1.RateDDSN;
            RateDNSN = wt1.RateDNSN;
            RateIIN = wt1.RateIIN;
            RateIIN2 = wt1.RateIIN2;
            IINMargin = wt1.IINMargin;
            HasTaxDoc = wt1.HasTaxDoc;
            UseProgresiveIINRate = wt1.UseProgresiveIINRate;

            fPersonR = fPersonR.SubtractList(sickleaveb);  // no reliefs for days on state-paid sick leave (B sheet)

            if (fPersonR.LinkedPeriods.Count == 0) return;

            for (int i = 0; i < fPersonR.LinkedPeriods.Count; i++)
            {
                var pri = fPersonR.LinkedPeriods[i];
                var dt1x = pri.DateFirst;
                var dt2x = pri.DateLast;
                int caldays = dt2x.Subtract(dt1x).Days + 1;
                CalendarDays += caldays;

                GetIINDeductionsForPerson(wt1, pri.Item1 as KlonsADataSet.PERSONS_RRow, dr_likmes, dt1x, dt2x, CalcVer);

                ExFull.AddForExFull(wt1);

                if (PreparingReport)
                {
                    SaveStateForMonth(wt1);
                    SaveStateDays(caldays);
                }

                decimal rt = (decimal)caldays / (decimal)DaysInMonth;  // part of the month covered by this sub-period

                wt1.Multiply(rt);

                ExForDays.Add(wt1);

                if (PreparingReport)
                {
                    SaveStateForDays(wt1);
                    AddToList(dt1x, dt2x);
                }

            }

            ExFull.Round();
            ExForDays.Round();
            ExMax2.SetFrom(ExForDays);

            if (!sr.IsSingleRow() && sr.TotalPositionPay.IINExempt2Kind != EIINExempt2Kind.None &&
                sr.SalarySheet.MT == dt1.Month)
            {
                SetMax(sr.TotalPositionPay.IINExempt2Kind);
            }
            else
            {
                FindMax();
            }

            ExDivided.SetFrom(ExMax2);
            ExCorrect.SetFrom(ExMax2);

            if (PreparingReport)
            {
                SaveStateForMonth(ExFull);
                SaveStateForDays(ExForDays);
                SaveStateForMax(ExMax2);
            }
        }

        /// <summary>
        /// Rates for a person on a date: IIN rate(s) and threshold, and social insurance by status (old-age pensioner,
        /// service pensioner, prisoner, or the basic rate). In 2018–2024 a person whose untaxed-minimum record (from VID)
        /// says "full rate" gets the higher rate as the basic one.
        /// </summary>
        public static void GetRatesForPerson(CalcRRow2 wt, KlonsADataSet.PERSONS_RRow drpr, KlonsADataSet.RATESRow drl, DateTime dt)
        {
            wt.UseProgresiveIINRate = dt >= ProgressiveIINStartDate && dt <= ProgressiveIINEndDate;
            wt.HasTaxDoc = !string.IsNullOrEmpty(drpr.TAXDOC_NO);
            if (dt < ProgressiveIINStartDate || dt > ProgressiveIINEndDate)
            {
                wt.RateIIN = drl.IIN_LIKME;
                wt.RateIIN2 = drl.IIN_LIKME;
            }
            else
            {
                wt.RateIIN = drl.IIN_LIKME;
                wt.RateIIN2 = drl.IIN_LIKME_2;
                int iin_rate_type = GetIINRateType(drpr.PERSONSRow, dt.FirstDayOfMonth());
                if (iin_rate_type == 1)
                    wt.RateIIN = wt.RateIIN2;
            }
            wt.IINMargin = drl.IIN_SLIEKSNIS_1;

            if (drpr.PENSIONER == 1)
            {
                if (drpr.PRISONER == 1)
                {
                    wt.RateDNSN = drl.SIDN_IESLODZ_PENS;
                    wt.RateDDSN = drl.SIDD_IESLODZ_PENS;
                }
                else
                {
                    wt.RateDNSN = drl.SIDN_PENS;
                    wt.RateDDSN = drl.SIDD_PENS;
                }
            }
            else if(drpr.PENSIONER_SP == 1)
            {
                wt.RateDNSN = drl.SIDN_IZDPENS;
                wt.RateDDSN = drl.SIDD_IZDPENS;
            }
            else
            {
                if (drpr.PRISONER == 1)
                {
                    wt.RateDNSN = drl.SIDN_IESLODZ;
                    wt.RateDDSN = drl.SIDD_IESLODZ;
                }
                else
                {
                    wt.RateDNSN = drl.SIDN_PAMATLIKME;
                    wt.RateDDSN = drl.SIDD_PAMATLIKME;
                }
            }

        }

        /// <summary>
        /// Monthly reliefs on one date. Used only by the person-data report; the calculation uses the period overload.
        /// </summary>
        public static void GetIINDeductionsForPerson(CalcRRow2 wt, KlonsADataSet.PERSONS_RRow drpr,
            KlonsADataSet.RATESRow drl, DateTime dt)
        {
            wt.ExUntaxedMinimum = 0.0M;
            wt.ExDependants = 0.0M;
            wt.ExInvalidity = 0.0M;
            wt.ExRetaliation = 0.0M;
            wt.ExNationalMovements = 0.0M;

            if (!string.IsNullOrEmpty(drpr.TAXDOC_NO))
            {
                wt.ExDependants = drl.APGAD * (decimal)drpr.APGAD_SK;

                if (drpr.INVALID == 1 || drpr.INVALID == 2)
                    wt.ExInvalidity = drl.INVALID_12;
                else if (drpr.INVALID == 3)
                    wt.ExInvalidity = drl.INVALID_3;

                if (drpr.PRET == 1)
                    wt.ExNationalMovements = drl.PRET;

                if (drpr.REPRES == 1)
                    wt.ExRetaliation = drl.REPR;

                if (drpr.PENSIONER == 1 || drpr.PENSIONER_SP == 1)
                {
                    wt.ExUntaxedMinimum = 0.0M;
                }
                else
                {
                    if (dt < ProgressiveIINStartDate || dt > ProgressiveIINEndDate)
                    {
                        wt.ExUntaxedMinimum = drl.NEPLIEK_MIN;
                    }
                    else
                    {
                        wt.ExUntaxedMinimum = GetIINUntaxedMinimum(drpr.PERSONSRow, dt);
                    }
                }
            }

        }

        /// <summary>
        /// <para>Monthly reliefs for a sub-period, only if the person has given the tax book to this employer:</para>
        /// <list type="bullet">
        /// <item>dependants: rate × number of dependants;</item>
        /// <item>disability: group 1–2 or group 3 rate;</item>
        /// <item>national resistance participant, repressed person: fixed rates;</item>
        /// <item>untaxed minimum: none for pensioners (they get it with the pension); before 2018 and from 2025 the
        /// A_RATES amount; 2018–2024 the person's differentiated minimum from VID (A_UNTAXED_MIN), averaged over the
        /// days from version 1.</item>
        /// </list>
        /// </summary>
        public static void GetIINDeductionsForPerson(CalcRRow2 wt, KlonsADataSet.PERSONS_RRow drpr, 
            KlonsADataSet.RATESRow drl, DateTime dt1, DateTime dt2, int calcver)
        {
            wt.ExUntaxedMinimum = 0.0M;
            wt.ExDependants = 0.0M;
            wt.ExInvalidity = 0.0M;
            wt.ExRetaliation = 0.0M;
            wt.ExNationalMovements = 0.0M;

            if (!string.IsNullOrEmpty(drpr.TAXDOC_NO))
            {
                wt.ExDependants = drl.APGAD * (decimal)drpr.APGAD_SK;

                if (drpr.INVALID == 1 || drpr.INVALID == 2)
                    wt.ExInvalidity = drl.INVALID_12;
                else if (drpr.INVALID == 3)
                    wt.ExInvalidity = drl.INVALID_3;

                if (drpr.PRET == 1)
                    wt.ExNationalMovements = drl.PRET;

                if (drpr.REPRES == 1)
                    wt.ExRetaliation = drl.REPR;

                if (drpr.PENSIONER == 1 || drpr.PENSIONER_SP == 1)
                {
                    wt.ExUntaxedMinimum = 0.0M;
                }
                else
                {
                    if (dt1 < ProgressiveIINStartDate || dt1 > ProgressiveIINEndDate)
                    {
                        wt.ExUntaxedMinimum = drl.NEPLIEK_MIN;
                    }
                    else
                    {
                        if(calcver == KlonsData.VersionRef(0))
                        {
                            wt.ExUntaxedMinimum = GetIINUntaxedMinimum(drpr.PERSONSRow, dt1);
                        }
                        else
                        {
                            wt.ExUntaxedMinimum = GetIINUntaxedMinimum2(drpr.PERSONSRow, dt1, dt2);
                        }
                    }
                }
            }

        }

        /// <summary>
        /// Differentiated untaxed minimum in force on the date (latest A_UNTAXED_MIN record not after it), or 0.
        /// </summary>
        public static decimal GetIINUntaxedMinimum(KlonsADataSet.PERSONSRow drpr, DateTime dt)
        {
            var dr_um = drpr.GetUNTAXED_MINRows()
                .WhereX(d => d.ONDATE <= dt)
                .OrderBy(d => d.ONDATE)
                .LastOrDefault();
            if (dr_um == null) return 0.0M;
            return dr_um.UNTAXED_MIN;
        }

        /// <summary>
        /// Differentiated untaxed minimum for [dt1, dt2] as a monthly amount: the day-weighted average of the records
        /// in force on those days. The caller then scales it to the days.
        /// </summary>
        public static decimal GetIINUntaxedMinimum2(KlonsADataSet.PERSONSRow drpr, 
            DateTime dt1, DateTime dt2)
        {
            var pi = new PeriodInfo();
            pi.DateFirst = dt1;
            pi.DateLast = dt2;
            var drs = drpr.GetUNTAXED_MINRows()
                .OrderBy(d => d.ONDATE)
                .ToArray();
            if (drs.Length == 0) return 0.0M;
            var rt = pi.ReadDateListFilter(drs, d => d.ONDATE);
            if (rt != PeriodInfo.ERetReadStartEndList.OK ||
                pi.LinkedPeriods.Count == 0) return 0.0M;

            decimal daysinmonth = dt1.DaysInMonth();

            decimal sum = 0.0M;
            decimal daysct = 0.0M;
            foreach (var pi2 in pi.LinkedPeriods)
            {
                daysct = (decimal)((pi2.DateLast - pi2.DateFirst).TotalDays + 1);
                decimal rate = (pi2.Item1 as KlonsADataSet.UNTAXED_MINRow).UNTAXED_MIN;
                sum += rate * daysct / daysinmonth;
            }
            daysct = (decimal)((dt2 - dt1).TotalDays + 1);
            sum = sum / daysct * daysinmonth;
            return sum;
        }

        /// <summary>IIN rate type from the person's VID record (A_UNTAXED_MIN, imported from the e-tax book):
        /// 1 = the whole income at the higher rate (2018–2024).</summary>
        // returns -1 if no data; 0 - reduced rate; 1 - full rate
        public static int GetIINRateType(KlonsADataSet.PERSONSRow drpr, DateTime dt)
        {
            var dr_um = drpr.GetUNTAXED_MINRows()
                .WhereX(d => d.ONDATE <= dt)
                .OrderBy(d => d.ONDATE)
                .LastOrDefault();
            if (dr_um == null) return -1;
            return dr_um.IIN_RATE_TYPE;
        }


        /// <summary>
        /// Divides the maximum reliefs by a ratio into ExDivided. Not called anywhere.
        /// </summary>
        public void ApplyRatio(decimal r, SalaryInfo si)
        {
            ExDivided.SetFrom(ExMax2);
            ExDivided.ApplyRatio(r);
            if (si != null)
            {
                ExDivided.ApplyTo(si);
            }
        }

        /// <summary>
        /// Keeps only the given special relief (the kind chosen for the person) and zeroes the other two.
        /// </summary>
        public void SetMax(EIINExempt2Kind tp)
        {
            IINEx2Tp = tp;
            ExMax2.Ex2Tp = IINEx2Tp;
            switch (IINEx2Tp)
            {
                case EIINExempt2Kind.Invalid:
                    ExMax2.ExRetaliation = 0.0M;
                    ExMax2.ExNationalMovements = 0.0M;
                    break;
                case EIINExempt2Kind.Retaliated:
                case EIINExempt2Kind.RetaliatedPensioner:
                    ExMax2.ExInvalidity = 0.0M;
                    ExMax2.ExNationalMovements = 0.0M;
                    break;
                case EIINExempt2Kind.NationalMovement:
                case EIINExempt2Kind.NationalMovementPensioner:
                    ExMax2.ExInvalidity = 0.0M;
                    ExMax2.ExRetaliation = 0.0M;
                    break;
            }
        }

        /// <summary>
        /// Only one special relief may be used: keeps the largest of disability, repressed person and national
        /// resistance participant (ties: in that order) and records which kind it is (pensioner variants for the last two).
        /// </summary>
        public void FindMax()
        {
            var max = Math.Max(ExMax2.ExInvalidity, ExMax2.ExRetaliation);
            max = Math.Max(max, ExMax2.ExNationalMovements);
            if(max == 0.0M)
            {
                IINEx2Tp = EIINExempt2Kind.None;
            }
            else if (ExMax2.ExInvalidity == max)
            {
                IINEx2Tp = EIINExempt2Kind.Invalid;
                ExMax2.ExRetaliation = 0.0M;
                ExMax2.ExNationalMovements = 0.0M;
            }
            else if (ExMax2.ExRetaliation == max)
            {
                IINEx2Tp = IsPensioner ? EIINExempt2Kind.RetaliatedPensioner : EIINExempt2Kind.Retaliated;
                ExMax2.ExInvalidity = 0.0M;
                ExMax2.ExNationalMovements = 0.0M;
            }
            else if (ExMax2.ExNationalMovements == max)
            {
                IINEx2Tp = IsPensioner ? EIINExempt2Kind.NationalMovementPensioner : EIINExempt2Kind.NationalMovement;
                ExMax2.ExInvalidity = 0.0M;
                ExMax2.ExRetaliation = 0.0M;
            }
            ExMax2.Ex2Tp = IINEx2Tp;
        }

        /// <summary>
        /// Sets ExCorrect = ExDivided capped at the given amount. The callers pass the reliefs actually used by the
        /// IIN step (not, as the name says, the income), so ExCorrect becomes the used reliefs by kind.
        /// </summary>
        public void CorrectIINExempts(decimal amounbeforeiinex)
        {
            ExCorrect.SetFrom(ExDivided);
            ExCorrect.CorrectIINExempts(amounbeforeiinex);
        }


        /// <summary>
        /// Report: days of the current sub-period on every relief row.
        /// </summary>
        public void SaveStateDays(int days)
        {
            if (!PreparingReport) return;
            CrUntaxedMinimum.Days = days;
            CrDependants.Days = days;
            CrInvalidity.Days = days;
            CrRetaliation.Days = days;
            CrNationalMovement.Days = days;
            CrExpenses.Days = days;
        }

        /// <summary>
        /// Report: monthly amounts.
        /// </summary>
        public void SaveStateForMonth(CalcRRow2 cr)
        {
            if (!PreparingReport) return;
            CrUntaxedMinimum.RateForMonth = cr.ExUntaxedMinimum;
            CrDependants.RateForMonth = cr.ExDependants;
            CrInvalidity.RateForMonth = cr.ExInvalidity;
            CrRetaliation.RateForMonth = cr.ExRetaliation;
            CrNationalMovement.RateForMonth = cr.ExNationalMovements;
            CrExpenses.RateForMonth = cr.ExExpenses;
        }

        /// <summary>
        /// Report: amounts scaled to the days.
        /// </summary>
        public void SaveStateForDays(CalcRRow2 cr)
        {
            if (!PreparingReport) return;
            CrUntaxedMinimum.RateForDays = cr.ExUntaxedMinimum;
            CrDependants.RateForDays = cr.ExDependants;
            CrInvalidity.RateForDays = cr.ExInvalidity;
            CrRetaliation.RateForDays = cr.ExRetaliation;
            CrNationalMovement.RateForDays = cr.ExNationalMovements;
            CrExpenses.RateForDays = cr.ExExpenses;
        }

        /// <summary>
        /// Report: special reliefs after keeping the largest.
        /// </summary>
        public void SaveStateForMax(CalcRRow2 cr)
        {
            if (!PreparingReport) return;
            CrInvalidity.RateMax = cr.ExInvalidity;
            CrRetaliation.RateMax = cr.ExRetaliation;
            CrNationalMovement.RateMax = cr.ExNationalMovements;
        }

        /// <summary>
        /// Report: divided amounts. Not called anywhere.
        /// </summary>
        public void SaveStateForDivided(CalcRRow2 cr)
        {
            if (!PreparingReport) return;
            CrUntaxedMinimum.RateDivided = cr.ExUntaxedMinimum;
            CrDependants.RateDivided = cr.ExDependants;
            CrInvalidity.RateDivided = cr.ExInvalidity;
            CrRetaliation.RateDivided = cr.ExRetaliation;
            CrNationalMovement.RateDivided = cr.ExNationalMovements;
            CrExpenses.RateDivided = cr.ExExpenses;
        }

        /// <summary>
        /// Report: amounts finally used.
        /// </summary>
        public void SaveStateForFinal(CalcRRow2 cr)
        {
            if (!PreparingReport) return;
            CrUntaxedMinimum.Rate = cr.ExUntaxedMinimum;
            CrDependants.Rate = cr.ExDependants;
            CrInvalidity.Rate = cr.ExInvalidity;
            CrRetaliation.Rate = cr.ExRetaliation;
            CrNationalMovement.Rate = cr.ExNationalMovements;
            CrExpenses.Rate = cr.ExExpenses;
        }

        /// <summary>
        /// Report: adds the relief rows that have data for a sub-period.
        /// </summary>
        public void AddToList(DateTime dt1, DateTime dt2)
        {
            if (!PreparingReport) return;
            if (CrUntaxedMinimum.HasData()) AddToList(CrUntaxedMinimum, dt1, dt2);
            if (CrDependants.HasData()) AddToList(CrDependants, dt1, dt2);
            if (CrInvalidity.HasData()) AddToList(CrInvalidity, dt1, dt2);
            if (CrRetaliation.HasData()) AddToList(CrRetaliation, dt1, dt2);
            if (CrNationalMovement.HasData()) AddToList(CrNationalMovement, dt1, dt2);
        }

        /// <summary>
        /// Report: adds the final (total) relief rows.
        /// </summary>
        public void AddToListT()
        {
            if (!PreparingReport) return;
            if (CrUntaxedMinimum.HasData()) AddToListT(CrUntaxedMinimum);
            if (CrDependants.HasData()) AddToListT(CrDependants);
            if (CrInvalidity.HasData()) AddToListT(CrInvalidity);
            if (CrRetaliation.HasData()) AddToListT(CrRetaliation);
            if (CrNationalMovement.HasData()) AddToListT(CrNationalMovement);
            if (CrExpenses.HasData()) AddToListT(CrExpenses);
        }

        /// <summary>
        /// Report: a copy of one relief row for a sub-period.
        /// </summary>
        public void AddToList(CalcRRow cr, DateTime dt1, DateTime dt2)
        {
            var cr1 = new CalcRRow();
            cr1.SetFrom(cr);
            cr1.Date1 = dt1;
            cr1.Date2 = dt2;
            ReportRows.Add(cr1);
        }

        /// <summary>
        /// Report: a copy of one relief row as a total.
        /// </summary>
        public void AddToListT(CalcRRow cr)
        {
            var cr1 = new CalcRRow();
            cr1.SetFrom(cr);
            cr1.IsTotals = true;
            ReportRows.Add(cr1);
        }

        /// <summary>
        /// Report: inserts a date heading before each sub-period and a "kopsumma" heading before the totals.
        /// </summary>
        public void PrepareList()
        {
            if (!PreparingReport) return;
            var list = new List<CalcRRow>();
            DateTime dt1 = DateTime.MinValue;
            bool totalsdone = false;
            foreach (var r in ReportRows)
            {
                if (r.Date1 != dt1 && !r.IsTotals)
                {
                    var c1 = new CalcRRow();
                    c1.IsTitle = true;
                    c1.Caption = string.Format("{0:dd.MM.yyyy}-{1:dd.MM.yyyy}", r.Date1, r.Date2);
                    list.Add(c1);
                    dt1 = r.Date1;
                }
                if (!totalsdone && r.IsTotals)
                {
                    var c1 = new CalcRRow() { IsTitle = true, Caption = "kopsumma" };
                    list.Add(c1);
                    totalsdone = true;
                }
                list.Add(r);
            }
            ReportRows = list;
        }

        /// <summary>
        /// Report for several positions: person rows, then each position's rows. Not called anywhere.
        /// </summary>
        public void PrepareReportT(SalaryCalcTInfo sct)
        {
            if (!PreparingReport) return;
            var list = new List<CalcRRow>();
            var c1 = new CalcRRow() { IsTitle = true, Caption = "Kopā amati" };
            list.Add(c1);
            list.AddRange(ReportRows);
            var ce = new CalcRRow() { IsTitle = true };
            foreach (var sc in sct.LinkedSCI)
            {
                list.Add(ce);
                c1 = new CalcRRow() { IsTitle = true, Caption = sc.SR.GetPositionTitle() };
                list.Add(c1);
                list.AddRange(sc.CalcR.ReportRows);
            }
            ReportRows = list;
        }
    }


    /// <summary>
    /// One relief line of the calculation report: monthly amount, amount for the days, after keeping the largest,
    /// divided, and used.
    /// </summary>
    public class CalcRRow
    {
        public bool IsTitle { get; set; } = false;
        public bool IsTotals { get; set; } = false;
        public DateTime Date1 { get; set; } = DateTime.MinValue;
        public DateTime Date2 { get; set; } = DateTime.MinValue;
        public string Caption { get; set; } = "";
        public int Days { get; set; } = 0;
        public decimal RateForMonth { get; set; } = 0.0M;
        public decimal RateForDays { get; set; } = 0.0M;
        public decimal RateMax { get; set; } = 0.0M;
        public decimal RateDivided { get; set; } = 0.0M;
        public decimal Rate { get; set; } = 0.0M;

        /// <summary>
        /// Report line with its caption.
        /// </summary>
        public CalcRRow(string caption = "")
        {
            Caption = caption;
        }

        /// <summary>
        /// Clears the amounts and days.
        /// </summary>
        public void Clear()
        {
            Rate = 0.0M;
            RateForMonth = 0.0M;
            RateForDays = 0.0M;
            RateMax = 0.0M;
            RateDivided = 0.0M;
            Days = 0;
        }

        /// <summary>
        /// Copies the caption, amounts and days (not dates or flags).
        /// </summary>
        public void SetFrom(CalcRRow cr)
        {
            Caption = cr.Caption;
            Rate = cr.Rate;
            RateForDays = cr.RateForDays;
            RateForMonth = cr.RateForMonth;
            RateMax = cr.RateMax;
            RateDivided = cr.RateDivided;
            Days = cr.Days;
        }

        /// <summary>
        /// True if any amount is positive.
        /// </summary>
        public bool HasData()
        {
            return RateForMonth > 0.0M || RateForDays > 0.0M || Rate > 0.0M;
        }
    }

    /// <summary>
    /// A set of rates and IIN reliefs by kind (amounts per month or per period, in EUR).
    /// </summary>
    public class CalcRRow2
    {
        public int CalendarDays = 0;
        public decimal ExUntaxedMinimum = 0.0M;
        public decimal ExDependants = 0.0M;
        public decimal ExRetaliation = 0.0M;
        public decimal ExInvalidity = 0.0M;
        public decimal ExNationalMovements = 0.0M;
        public decimal ExExpenses = 0.0M;
        public decimal RateDNSN = 0.0M;
        public decimal RateDDSN = 0.0M;
        public decimal RateIIN = 0.0M;
        public decimal RateIIN2 = 0.0M;
        public decimal IINMargin = 0.0M;
        public bool HasTaxDoc = false;
        public bool UseProgresiveIINRate = false;
        public EIINExempt2Kind Ex2Tp = EIINExempt2Kind.None;

        /// <summary>
        /// Clears all reliefs and rates.
        /// </summary>
        public void Clear()
        {
            ExDependants = 0.0M;
            ExInvalidity = 0.0M;
            ExNationalMovements = 0.0M;
            ExRetaliation = 0.0M;
            ExUntaxedMinimum = 0.0M;
            Ex2Tp = EIINExempt2Kind.None;
            ExExpenses = 0.0M;
            RateDDSN = 0.0M;
            RateDNSN = 0.0M;
            RateIIN = 0.0M;
            RateIIN2 = 0.0M;
            IINMargin = 0.0M;
            HasTaxDoc = false;
            UseProgresiveIINRate = false;
        }

        /// <summary>
        /// True if reliefs, rates and flags are equal (UseProgresiveIINRate not compared).
        /// </summary>
        public bool Equals(CalcRRow2 cr)
        {
            if (ExDependants != cr.ExDependants) return false;
            if (ExInvalidity != cr.ExInvalidity) return false;
            if (ExNationalMovements != cr.ExNationalMovements) return false;
            if (ExRetaliation != cr.ExRetaliation) return false;
            if (ExUntaxedMinimum != cr.ExUntaxedMinimum) return false;
            if (Ex2Tp != cr.Ex2Tp) return false;
            if (ExExpenses != cr.ExExpenses) return false;
            if (RateDDSN != cr.RateDDSN) return false;
            if (RateDNSN != cr.RateDNSN) return false;
            if (RateIIN != cr.RateIIN) return false;
            if (RateIIN2 != cr.RateIIN2) return false;
            if (IINMargin != cr.IINMargin) return false;
            if (HasTaxDoc != cr.HasTaxDoc) return false;
            return true;
        }

        /// <summary>
        /// Copies reliefs, rates and flags.
        /// </summary>
        public void SetFrom(CalcRRow2 cr)
        {
            ExDependants = cr.ExDependants;
            ExInvalidity = cr.ExInvalidity;
            ExNationalMovements = cr.ExNationalMovements;
            ExRetaliation = cr.ExRetaliation;
            ExUntaxedMinimum = cr.ExUntaxedMinimum;
            Ex2Tp = cr.Ex2Tp;
            ExExpenses = cr.ExExpenses;
            RateDDSN = cr.RateDDSN;
            RateDNSN = cr.RateDNSN;
            RateIIN = cr.RateIIN;
            RateIIN2 = cr.RateIIN2;
            IINMargin = cr.IINMargin;
            HasTaxDoc = cr.HasTaxDoc;
            UseProgresiveIINRate = cr.UseProgresiveIINRate;
        }

        /// <summary>
        /// Scales the reliefs (not expenses) by r, unrounded.
        /// </summary>
        public void Multiply(decimal r)
        {
            ExDependants *= r;
            ExInvalidity *= r;
            ExNationalMovements *= r;
            ExRetaliation *= r;
            ExUntaxedMinimum *= r;
        }

        /// <summary>
        /// Adds the reliefs (not expenses).
        /// </summary>
        public void Add(CalcRRow2 cr)
        {
            ExDependants += cr.ExDependants;
            ExInvalidity += cr.ExInvalidity;
            ExNationalMovements += cr.ExNationalMovements;
            ExRetaliation += cr.ExRetaliation;
            ExUntaxedMinimum += cr.ExUntaxedMinimum;
        }

        /// <summary>
        /// Keeps the larger amount of each relief (for the full-month figure).
        /// </summary>
        public void AddForExFull(CalcRRow2 cr)
        {
            ExDependants = Math.Max(ExDependants, cr.ExDependants);
            ExInvalidity = Math.Max(ExInvalidity, cr.ExInvalidity);
            ExNationalMovements = Math.Max(ExNationalMovements, cr.ExNationalMovements);
            ExRetaliation = Math.Max(ExRetaliation, cr.ExRetaliation);
            ExUntaxedMinimum = Math.Max(ExUntaxedMinimum, cr.ExUntaxedMinimum);
        }

        /// <summary>
        /// Rounds the reliefs to cents.
        /// </summary>
        public void Round()
        {
            ExDependants = KlonsData.RoundA(ExDependants, 2);
            ExInvalidity = KlonsData.RoundA(ExInvalidity, 2);
            ExNationalMovements = KlonsData.RoundA(ExNationalMovements, 2);
            ExRetaliation = KlonsData.RoundA(ExRetaliation, 2);
            ExUntaxedMinimum = KlonsData.RoundA(ExUntaxedMinimum, 2);
        }

        /// <summary>
        /// Writes the reliefs to the salary row's "available" columns (*0).
        /// </summary>
        public void ApplyTo0(SalaryInfo si)
        {
            si._IIN_EXEMPT_UNTAXED_MINIMUM0 = ExUntaxedMinimum;
            si._IIN_EXEMPT_DEPENDANTS0 = ExDependants;
            si._IIN_EXEMPT_INVALIDITY0 = ExInvalidity;
            si._IIN_EXEMPT_RETALIATION0 = ExRetaliation;
            si._IIN_EXEMPT_NATIONAL_MOVEMENT0 = ExNationalMovements;
            si._IIN_EXEMPT_20 = ExInvalidity + ExRetaliation + ExNationalMovements;
        }

        /// <summary>
        /// Writes the reliefs to the salary row's "used" columns and the special-relief kind.
        /// </summary>
        public void ApplyTo(SalaryInfo si)
        {
            si._IIN_EXEMPT_UNTAXED_MINIMUM = ExUntaxedMinimum;
            si._IIN_EXEMPT_DEPENDANTS = ExDependants;
            si._IIN_EXEMPT_INVALIDITY = ExInvalidity;
            si._IIN_EXEMPT_RETALIATION = ExRetaliation;
            si._IIN_EXEMPT_NATIONAL_MOVEMENT = ExNationalMovements;
            si._IIN_EXEMPT_EXPENSES = ExExpenses;
            si._IIN_EXEMPT_2 = ExInvalidity + ExRetaliation + ExNationalMovements;
            si.IINExempt2Kind = Ex2Tp;
        }

        /// <summary>
        /// Reads the used reliefs back from a salary row.
        /// </summary>
        public void SetFrom(SalaryInfo si)
        {
            ExUntaxedMinimum = si._IIN_EXEMPT_UNTAXED_MINIMUM;
            ExDependants = si._IIN_EXEMPT_DEPENDANTS;
            ExInvalidity = si._IIN_EXEMPT_INVALIDITY;
            ExRetaliation = si._IIN_EXEMPT_RETALIATION;
            ExNationalMovements = si._IIN_EXEMPT_NATIONAL_MOVEMENT;
            ExExpenses = si._IIN_EXEMPT_EXPENSES;
            Ex2Tp = si.IINExempt2Kind;
        }


        /// <summary>
        /// Sum of the reliefs without expenses.
        /// </summary>
        public decimal SumIINExempts()
        {
            return ExDependants +
                ExInvalidity +
                ExNationalMovements +
                ExRetaliation +
                ExUntaxedMinimum;
        }

        /// <summary>
        /// Sum of the reliefs including expenses (never set in this class).
        /// </summary>
        public decimal SumIINExemptsAll()
        {
            return SumIINExempts() + ExExpenses;
        }

        /// <summary>
        /// Takes d (the reliefs the income can't use) off the reliefs in the reverse of the order they are applied: VID
        /// applies the untaxed minimum first, then dependants, then the additional reliefs, so the unused part comes off
        /// expenses, the additional reliefs (repressed, national resistance, disability), dependants, and the untaxed
        /// minimum last. The tax is not affected; the used amounts by kind (stored and sent in the monthly IIN report) are.
        /// </summary>
        private void MinusIINExempts(decimal d)
        {
            decimal d1;

            d1 = Math.Min(d, ExExpenses);
            ExExpenses -= d1;
            d -= d1;
            if (d == 0.0M) return;

            d1 = Math.Min(d, ExRetaliation);
            ExRetaliation -= d1;
            d -= d1;
            if (d == 0.0M) return;

            d1 = Math.Min(d, ExNationalMovements);
            ExNationalMovements -= d1;
            d -= d1;
            if (d == 0.0M) return;

            d1 = Math.Min(d, ExInvalidity);
            ExInvalidity -= d1;
            d -= d1;
            if (d == 0.0M) return;

            d1 = Math.Min(d, ExDependants);
            ExDependants -= d1;
            d -= d1;
            if (d == 0.0M) return;

            d1 = Math.Min(d, ExUntaxedMinimum);
            ExUntaxedMinimum -= d1;
            d -= d1;
            if (d == 0.0M) return;
        }

        /// <summary>
        /// Caps the sum of the reliefs at the given amount (see MinusIINExempts for which kind is reduced); clears
        /// the special-relief kind if none is left.
        /// </summary>
        public void CorrectIINExempts(decimal amounbeforeiinex)
        {
            var d = SumIINExemptsAll();
            if (d > amounbeforeiinex)
                MinusIINExempts(d - amounbeforeiinex);
            if (ExInvalidity + ExNationalMovements + ExRetaliation == 0.0M)
                Ex2Tp = EIINExempt2Kind.None;
        }

        /// <summary>
        /// Scales and rounds the reliefs by r.
        /// </summary>
        public void ApplyRatio(decimal r)
        {
            ExDependants = KlonsData.RoundA(r * ExDependants, 2);
            ExInvalidity = KlonsData.RoundA(r * ExInvalidity, 2);
            ExNationalMovements = KlonsData.RoundA(r * ExNationalMovements, 2);
            ExRetaliation = KlonsData.RoundA(r * ExRetaliation, 2);
            ExUntaxedMinimum = KlonsData.RoundA(r * ExUntaxedMinimum, 2);
        }

    }
}
