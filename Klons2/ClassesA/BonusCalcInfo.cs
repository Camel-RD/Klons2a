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
    /// Additions and deductions (piemaksas / atvilkumi) of a salary row: fixed amounts or rates of a chosen base
    /// (A_PLUSMINUS_FROM), taxable or not, included or not in average pay, possibly agreed as a net amount.
    /// </summary>
    public class BonusCalcInfo
    {
        /// <summary>
        /// The additions/deductions handled by this calculator (a person's, or one position's filtered copy).
        /// </summary>
        public KlonsADataSet.SALARY_PLUSMINUSRow[] DataRows = null;
        /// <summary>
        /// Rows in the order they were applied (report).
        /// </summary>
        public List<KlonsADataSet.SALARY_PLUSMINUSRow> OrderedDataRows = new List<KlonsADataSet.SALARY_PLUSMINUSRow>();

        /// <summary>
        /// One tax component per row, parallel to DataRows.
        /// </summary>
        public PayFx2[] BonusPfx = null;

        private CalcRInfo CalcR = null;

        public bool PreparingReport = false;
        public List<BonusCalcRow> ReportRows = null;
        /// <summary>
        /// Sum of additions marked to count in the average-pay base (IS_INAVPAY).
        /// </summary>
        public decimal ForAvpayCalc = 0.0M;
        /// <summary>
        /// Sum of the wanted net amounts of net-agreed additions (ReverseCalc); the gross is found in CalcFromEndC.
        /// </summary>
        public decimal PlusFromEnd = 0.0M;

        /// <summary>
        /// Not-paid (NP) totals by tax treatment, see AddRow. NotPaidFromEnd/Cash: net-agreed additions not paid out.
        /// </summary>
        public decimal NotPaidTaxed = 0.0M;
        public decimal NotPaidNotTaxed = 0.0M;
        public decimal NotPaidNoSAI = 0.0M;
        public decimal NotPaidFromEnd = 0.0M;
        public decimal NotPaidFromEndCash = 0.0M;

        /// <summary>
        /// This calculator (the first position) takes the cent left over when an amount is divided by positions.
        /// </summary>
        public bool TakeRoundingError = false;

        /// <summary>
        /// Calculator over the given rows with the period's rates.
        /// </summary>
        public BonusCalcInfo(CalcRInfo cri, KlonsADataSet.SALARY_PLUSMINUSRow[] rows, bool fillist = false)
        {
            CalcR = cri;
            DataRows = rows;
            MakePfx();
            PreparingReport = fillist;
            if (PreparingReport) ReportRows = new List<BonusCalcRow>();
        }

        /// <summary>
        /// Calculator over all rows of a sheet row, without rates (no BonusPfx): for listing only.
        /// </summary>
        public BonusCalcInfo(SalarySheetRowInfo shr, bool fillist = false)
        {
            DataRows = shr.GetAlgasAllPSRows();
            PreparingReport = fillist;
            if (PreparingReport) ReportRows = new List<BonusCalcRow>();
        }

        /// <summary>
        /// The cent remainder of dividing amount by divby, but only for the calculator that takes it.
        /// </summary>
        private decimal GetRoundingError(decimal amount, int divby)
        {
            if (!TakeRoundingError) return 0.0M;
            return GetRoundingErrorA(amount, divby);
        }

        /// <summary>
        /// amount − (amount / divby rounded) × divby.
        /// </summary>
        private decimal GetRoundingErrorA(decimal amount, int divby)
        {
            if (divby == 1) return 0.0M;
            amount = KlonsData.RoundA(amount, 2);
            return amount - KlonsData.RoundA(amount / (decimal)divby, 2) * (decimal)divby;
        }

        /// <summary>
        /// One tax component per row, with the full reliefs as IinEx.
        /// </summary>
        private void MakePfx()
        {
            BonusPfx = new PayFx2[DataRows.Length];
            for (int i = 0; i < DataRows.Length; i++)
            {
                var p1 = new PayFx2(CalcR);
                p1.IinEx = CalcR.ExMax2.SumIINExemptsAll();
                p1.Caption = DataRows[i].DESCR;
                if (string.IsNullOrEmpty(p1.Caption)) p1.Caption = "Piemaksa";
                BonusPfx[i] = p1;
            }
        }

        /// <summary>
        /// A calculator over a subset of the rows (a position's share of the person's rows).
        /// </summary>
        public BonusCalcInfo Filter(Func<KlonsADataSet.SALARY_PLUSMINUSRow, bool> f)
        {
            var list = DataRows.WhereX(d => f(d)).ToArray();
            return new BonusCalcInfo(CalcR, list, PreparingReport);
        }

        /// <summary>
        /// <para>Applies one addition/deduction of <paramref name="addamount"/> to the salary row <paramref name="si"/> and to
        /// the row's tax component, by type: taxed → _PLUS_TAXED, untaxed → _PLUS_NOTTAXED, after-tax deduction →
        /// _MINUS_AFTER_IIN, pension fund / life insurance parts → their own columns plus taxed or untaxed.</para>
        /// <para>Types NoSAI, author's fees and deduction before IIN are retired: the type lists offer only types with
        /// TP3 = 1 (A_PLUSMINUS_TYPES), and old rows of these types are ignored here (early return), so _PLUS_NOSAI,
        /// _PLUS_AUTHORS_FEES and _MINUS_BEFORE_IIN stay 0.</para>
        /// <para>Not-paid (NP) part: pension fund and life insurance parts always; other rows when not payable
        /// (IS_PAID = 0, e.g. gifts); for a position of a multi-position person, its share.</para>
        /// </summary>
        public PayFx2 AddRow(SalaryInfo si, KlonsADataSet.SALARY_PLUSMINUSRow dr, 
            decimal dfrom, decimal addamount, int divby)
        {
            OrderedDataRows.Add(dr);
            int ind_dr = DataRows.IndexOf(dr);
            var pfx = BonusPfx[ind_dr];

            switch (dr.XBonusType)
            {
                case EBonusType.NoSAI:
                case EBonusType.AuthorsFees:
                case EBonusType.MinusBeforeIIN:
                    //if(dr.AMOUNT != 0.0M) dr.AMOUNT = 0.0M;  // retired types (TP3 = 0): ignored
                    pfx.IinEx = 0.0M;
                    pfx.UsedIinEx = 0.0M;
                    return pfx;
            }

            switch (dr.XBonusType)
            {
                case EBonusType.Taxed:
                    si._PLUS_TAXED += addamount;
                    pfx.Pay += addamount;
                    break;
                case EBonusType.NoSAI:
                    si._PLUS_NOSAI += addamount;
                    pfx.PayNs += addamount;
                    break;
                case EBonusType.AuthorsFees:
                    si._PLUS_AUTHORS_FEES += addamount;
                    pfx.PayNs += addamount;
                    break;
                case EBonusType.NotTaxed:
                    si._PLUS_NOTTAXED += addamount;
                    pfx.PayNt += addamount;
                    break;
                case EBonusType.MinusBeforeIIN:
                    si._MINUS_BEFORE_IIN += addamount;
                    break;
                case EBonusType.MinusAfterIIN:
                    si._MINUS_AFTER_IIN += addamount;
                    pfx.Cash -= addamount;
                    break;
                case EBonusType.PfNotTaxed:
                    si._PLUS_PF_NOTTAXED += addamount;
                    si._PLUS_NOTTAXED += addamount;
                    pfx.PayNt += addamount;
                    break;
                case EBonusType.PfTaxed:
                    si._PLUS_PF_TAXED += addamount;
                    si._PLUS_TAXED += addamount;
                    pfx.Pay += addamount;
                    break;
                case EBonusType.LiNotTaxed:
                    si._PLUS_LI_NOTTAXED += addamount;
                    si._PLUS_NOTTAXED += addamount;
                    pfx.PayNt += addamount;
                    break;
                case EBonusType.LiTaxed:
                    si._PLUS_LI_TAXED += addamount;
                    si._PLUS_TAXED += addamount;
                    pfx.Pay += addamount;
                    break;
                case EBonusType.HiNotTaxed:
                    si._PLUS_HI_NOTTAXED += addamount;
                    si._PLUS_NOTTAXED += addamount;
                    pfx.PayNt += addamount;
                    break;
                case EBonusType.HiTaxed:
                    si._PLUS_HI_TAXED += addamount;
                    si._PLUS_TAXED += addamount;
                    pfx.Pay += addamount;
                    break;
                case EBonusType.ReverseCalc:
                    si._PLUS_TAXED += addamount;
                    pfx.Pay += addamount;
                    break;
            }

            if (dr.IS_INAVPAY == 1 && dr.XBonusType != EBonusType.MinusAfterIIN)
                ForAvpayCalc += addamount;


            switch (dr.XBonusType)
            {
                case EBonusType.PfTaxed:
                case EBonusType.LiTaxed:
                case EBonusType.HiTaxed:
                    NotPaidTaxed += addamount;
                    si._PLUS_NP_TAXED += addamount;
                    break;
                case EBonusType.PfNotTaxed:
                case EBonusType.LiNotTaxed:
                case EBonusType.HiNotTaxed:
                    NotPaidNotTaxed += addamount;
                    si._PLUS_NP_NOTTAXED += addamount;
                    break;
            }

            if (dr.IS_PAID == 0)
            {
                switch (dr.XBonusType)
                {
                    case EBonusType.Taxed:
                        NotPaidTaxed += addamount;
                        si._PLUS_NP_TAXED += addamount;
                        break;
                    case EBonusType.ReverseCalc:
                        NotPaidFromEnd += addamount;
                        NotPaidFromEndCash += dr.RATE / (decimal)divby + GetRoundingError(dr.RATE, divby);
                        si._PLUS_NP_TAXED += addamount;
                        break;
                    case EBonusType.NoSAI:
                    case EBonusType.AuthorsFees:
                        NotPaidNoSAI += addamount;
                        si._PLUS_NP_NOSAI += addamount;
                        break;
                    case EBonusType.NotTaxed:
                        NotPaidNotTaxed += addamount;
                        si._PLUS_NP_NOTTAXED += addamount;
                        break;
                }
            }

            if (PreparingReport)
            {
                var br = new BonusCalcRow();
                br.Caption = dr.DESCR;
                br.AddTo = SomeDataDefs.GetEBonusText(dr.XBonusType);
                br.CalcFrom = SomeDataDefs.GetEBonusFromString(dr.XBonusFrom);
                br.BonusType = dr.XBonusType;
                br.Rate = dr.RATE;
                if (divby > 1)
                    br.RateType = "1/" + divby;
                else
                    br.RateType = dr.XRateType == EBonusRateType.Money ? "€" : "%";
                br.CalcBase = dfrom;
                br.Pay = dr.AMOUNT;
                br.InAvPay = dr.IS_INAVPAY == 1;
                br.IsPaid = dr.IS_PAID == 1;
                if(br.BonusType == EBonusType.ReverseCalc)
                    br.Cash = dr.RATE / (decimal)divby + GetRoundingError(dr.RATE, divby);
                ReportRows.Add(br);
            }

            return pfx;
        }

        /// <summary>
        /// Percentage rows with this base: amount = base × rate %, rounded; applied to the row. <paramref name="ftype"/>
        /// optionally limits the bonus types taken.
        /// </summary>
        public List<PayFx2> CalcProc(SalaryInfo si, EBonusFrom efrom, decimal dfrom, Func<EBonusType, bool> ftype = null)
        {
            var ret = new List<PayFx2>();
            foreach (var dr in DataRows)
            {
                if (dr.XRateType != EBonusRateType.Percent ||
                    dr.XBonusType == EBonusType.ReverseCalc) continue;
                if (dr.XBonusFrom != efrom) continue;
                if (ftype != null && !ftype(dr.XBonusType)) continue;

                decimal v = KlonsData.RoundA(dfrom * dr.RATE / 100.0M, 2);
                if(dr.AMOUNT != v) dr.AMOUNT = v;
                var pfx = AddRow(si, dr, dfrom, dr.AMOUNT, 1);
                ret.Add(pfx);
            }
            return ret;
        }

        //part = 0 - skip MinusAfterIIN
        //part = 1 - only MinusAfterIIN
        /// <summary>
        /// Fixed-amount rows (not net-agreed). part 0: all but after-tax deductions; part 1: only those. A row not
        /// tied to a position is divided by divby (the first calculator takes the leftover cent).
        /// </summary>
        public List<PayFx2> CalcNotProc(SalaryInfo si, int part, int divby = 1)
        {
            var ret = new List<PayFx2>();
            foreach (var dr in DataRows)
            {
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType == EBonusType.ReverseCalc) continue;

                if (part == 0 && dr.XBonusType == EBonusType.MinusAfterIIN) continue;
                if (part == 1 && dr.XBonusType != EBonusType.MinusAfterIIN) continue;

                decimal v = 0.0M;
                if (dr.IsIDANull())
                {
                    v = KlonsData.RoundA(dr.RATE / (decimal)divby, 2);
                    if(dr.AMOUNT != v) dr.AMOUNT = v;
                    v += GetRoundingError(dr.RATE, divby);
                }
                else
                {
                    v = dr.RATE;
                    if (dr.AMOUNT != v) dr.AMOUNT = v;
                }
                var pfx = AddRow(si, dr, dr.RATE, v, divby);
                ret.Add(pfx);
            }
            return ret;
        }


        /// <summary>
        /// A person-level component and its per-position shares (null where a position has none).
        /// </summary>
        public class CalcRet
        {
            public PayFx2 PfxT = null;
            public PayFx2[] Pfxs = null;
            /// <summary>Result with <paramref name="ct"/> position slots.</summary>
            public CalcRet(int ct)
            {
                Pfxs = new PayFx2[ct];
            }
        }

        /// <summary>
        /// Index of the position in LinkedSCI, or −1.
        /// </summary>
        private int FindAM(SalaryCalcTInfo scti, int idam)
        {
            for (int i = 0; i < scti.LinkedSCI.Length; i++)
                if (scti.LinkedSCI[i].SR.Row.IDAM == idam) return i;
            return -1;
        }

        /// <summary>
        /// Percentage rows for a person with several positions: the person row gets rate × the person's base; a row
        /// not tied to a position gives each position rate × its own base, and the last position takes the difference to
        /// the person amount; a row tied to a position goes to that position only. <paramref name="ftype"/> optionally
        /// limits the bonus types taken.
        /// </summary>
        public List<CalcRet> CalcProcT(SalaryCalcTInfo scti, EBonusFrom efrom, 
            Func<SalaryInfo, decimal> fdfrom, Func<EBonusType, bool> ftype = null)
        {
            var ret = new List<CalcRet>();
            int divby = scti.LinkedSCI.Length;

            foreach (var dr in DataRows)
            {
                if (dr.XRateType != EBonusRateType.Percent ||
                    dr.XBonusType == EBonusType.ReverseCalc) continue;
                if (dr.XBonusFrom != efrom) continue;
                if (ftype != null && !ftype(dr.XBonusType)) continue;

                var ret1 = new CalcRet(divby);

                if (dr.IsIDANull())
                {
                    decimal dfrom = fdfrom(scti.TotalSI);
                    decimal v = KlonsData.RoundA(dfrom * dr.RATE / 100.0M, 2);
                    decimal vs = v;
                    if (dr.AMOUNT != v) dr.AMOUNT = v;
                    var pfx = AddRow(scti.TotalSI, dr, dfrom, v, 1);
                    ret1.PfxT = pfx;

                    for (int i = 0; i < divby; i++)
                    {
                        var sci = scti.LinkedSCI[i];
                        dfrom = fdfrom(sci.SI);
                        v = KlonsData.RoundA(dfrom * dr.RATE / 100.0M, 2);
                        vs -= v;
                        if (i == divby - 1) v += vs;
                        ret1.Pfxs[i] = sci.BonusCalc.AddRow(sci.SI, dr, dfrom, v, divby);
                    }
                }
                else
                {
                    int i = FindAM(scti, dr.IDA);
                    var sci = scti.LinkedSCI[i];
                    decimal dfrom = fdfrom(sci.SI);
                    decimal v = KlonsData.RoundA(dfrom * dr.RATE / 100.0M, 2);
                    if (dr.AMOUNT != v) dr.AMOUNT = v;
                    var pfx = AddRow(scti.TotalSI, dr, dfrom, v, 1);
                    ret1.PfxT = pfx;
                    ret1.Pfxs[i] = sci.BonusCalc.AddRow(sci.SI, dr, dfrom, v, 1);
                }
                ret.Add(ret1);
            }
            return ret;
        }

        /// <summary>
        /// Fixed-amount rows for several positions: whole amount on the person row, equal shares per position (first
        /// position takes the leftover cent) or all to the row's position.
        /// </summary>
        public List<CalcRet> CalcNotProcT(SalaryCalcTInfo scti, int part)
        {
            var ret = new List<CalcRet>();
            int divby = scti.LinkedSCI.Length;

            foreach (var dr in DataRows)
            {
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType == EBonusType.ReverseCalc) continue;

                if (part == 0 && dr.XBonusType == EBonusType.MinusAfterIIN) continue;
                if (part == 1 && dr.XBonusType != EBonusType.MinusAfterIIN) continue;

                var ret1 = new CalcRet(divby);

                decimal v = dr.RATE;
                if (dr.AMOUNT != v) dr.AMOUNT = v;
                var pfx = AddRow(scti.TotalSI, dr, dr.RATE, v, 1);
                ret1.PfxT = pfx;

                if (dr.IsIDANull())
                {
                    v = KlonsData.RoundA(v / (decimal)divby, 2);
                    for(int i = 0; i < divby; i++)
                    {
                        var sci = scti.LinkedSCI[i];
                        decimal v1 = v;
                        if(i == 0) v1 += GetRoundingErrorA(dr.RATE, divby);
                        ret1.Pfxs[i] = sci.BonusCalc.AddRow(sci.SI, dr, dr.RATE, v1, divby);
                    }
                }
                else
                {
                    int i = FindAM(scti, dr.IDA);
                    var sci = scti.LinkedSCI[i];
                    ret1.Pfxs[i] = sci.BonusCalc.AddRow(sci.SI, dr, dr.RATE, v, 1);
                }
                ret.Add(ret1);
            }
            return ret;
        }

        /// <summary>
        /// Adds up the wanted net amounts of net-agreed rows into PlusFromEnd (divided by positions if shared).
        /// </summary>
        public void CalcFromEndA(int divby)
        {
            for (int i = 0; i < DataRows.Length; i++)
            {
                var dr = DataRows[i];
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType != EBonusType.ReverseCalc) continue;

                decimal v = dr.RATE;
                //if (dr.AMOUNT != v) dr.AMOUNT = v;
                if (dr.IsIDANull())
                {
                    v = v / (decimal)divby;
                    v += GetRoundingError(dr.RATE, divby);
                }
                PlusFromEnd += v;
            }
        }

        /// <summary>
        /// CalcFromEndA for the person and for each position.
        /// </summary>
        public void CalcFromEndAT(SalaryCalcTInfo scti)
        {
            int divby = scti.LinkedSCI.Length;
            CalcFromEndA(1);
            for (int i = 0; i < divby; i++)
            {
                var sci = scti.LinkedSCI[i];
                sci.BonusCalc.CalcFromEndA(divby);
            }
        }


        /// <summary>
        /// Tax components of the net-agreed rows.
        /// </summary>
        public List<PayFx2> GetForReverseCalc()
        {
            var ret = new List<PayFx2>();
            for (int i = 0; i < DataRows.Length; i++)
            {
                var dr = DataRows[i];
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType != EBonusType.ReverseCalc) continue;
                ret.Add(BonusPfx[i]);
            }
            return ret;
        }


        /// <summary>
        /// <para>Net-agreed additions: for each row, the gross that raises net pay by the row's RATE is found with
        /// PayFx.GetPayByIncCash, starting from the current gross, and added as a taxed addition. Rows are stacked: each
        /// starts from the previous result. Returns the total gross added.</para>
        /// <para>The starting point is <paramref name="curbruto"/> as insured pay; it has _MINUS_BEFORE_IIN subtracted (0 now,
        /// the type is retired) and see ISSUES.md #A-11 for the known error.</para>
        /// </summary>
        public decimal CalcFromEndC(SalaryInfo si,
            decimal totalinex,
            decimal curbruto, decimal brutonosai, 
            decimal brutomargin, 
            bool useprogressiveiin, bool hastaxdoc,
            decimal iinrate1, decimal iinrate2, decimal dnsrate, int divby, 
            out List<PayFx2> rpfx)
        {
            rpfx = new List<PayFx2>();
            decimal ret = 0.0M;
            if (PlusFromEnd <= 0.0M) return ret;

            decimal calcbruto = curbruto;

            var p1 = new PayFx(useprogressiveiin);
            p1.Ir = iinrate1 / 100.0M;
            p1.Ir2 = iinrate2 / 100.0M;
            p1.Sr = dnsrate / 100.0M;
            p1.IM = brutomargin;
            p1.HasTaxDoc = hastaxdoc;
            p1.Pay = curbruto;
            p1.PayNs = brutonosai;
            p1.IinEx = totalinex;

            for (int i = 0; i < DataRows.Length; i++)
            {
                var dr = DataRows[i];
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType != EBonusType.ReverseCalc) continue;

                decimal v = dr.RATE;

                calcbruto = p1.GetPayByIncCash(v);  // v <= 0: the current gross, nothing added
                calcbruto = KlonsData.RoundA(calcbruto, 2);
                v = calcbruto - curbruto;
                p1.Pay = calcbruto;
                curbruto = calcbruto;
                if (dr.AMOUNT != v) dr.AMOUNT = v;
                var rpfx1 = AddRow(si, dr, dr.RATE, v, 1);
                rpfx.Add(rpfx1);
                ret += v;
            }

            return ret;
        }


        /// <summary>
        /// Several positions: gross for the person (CalcFromEndC on the person row), then shares per position as in
        /// CalcNotProcT (a row tied to a position goes to that position's slot).
        /// </summary>
        public decimal CalcFromEndCT(SalaryCalcTInfo sct,
            decimal totalinex,
            decimal curbruto, decimal brutonosai, 
            decimal brutomargin,
            bool useprogressiveiin, bool hastaxdoc,
            decimal iinrate1, decimal iinrate2, decimal dnsrate, int divby,
            out List<CalcRet> rpfx)
        {

            rpfx = new List<CalcRet>();
            decimal ret = 0.0M;
            if (PlusFromEnd <= 0.0M) return ret;

            List<PayFx2> rpfxt = null;

            decimal calcbruto = CalcFromEndC(sct.TotalSI, 
                totalinex,
                curbruto, brutonosai, 
                brutomargin,
                useprogressiveiin, hastaxdoc,
                iinrate1, iinrate2, dnsrate, divby, out rpfxt);

            for (int i = 0; i < DataRows.Length; i++)
            {
                var dr = DataRows[i];
                if (dr.XRateType != EBonusRateType.Money ||
                    dr.XBonusType != EBonusType.ReverseCalc) continue;

                var pfx = BonusPfx[i];
                var ret1 = new CalcRet(divby);
                ret1.PfxT = pfx;
                decimal v = dr.AMOUNT;

                if (dr.IsIDANull())
                {
                    v = KlonsData.RoundA(v / (decimal)divby, 2);
                    for (int j = 0; j < divby; j++)
                    {
                        var sci = sct.LinkedSCI[j];
                        decimal v1 = v;
                        if (j == 0) v1 += GetRoundingErrorA(dr.AMOUNT, divby);
                        ret1.Pfxs[j] = sci.BonusCalc.AddRow(sci.SI, dr, dr.RATE, v1, divby);
                    }
                }
                else
                {
                    int ind = FindAM(sct, dr.IDA);
                    var sci = sct.LinkedSCI[ind];
                    ret1.Pfxs[ind] = sci.BonusCalc.AddRow(sci.SI, dr, dr.RATE, v, 1);
                }

                rpfx.Add(ret1);
                ret += pfx.Pay;
            }

            return ret;
        }


        /// <summary>
        /// Net value of the not-paid additions, with IIN taken proportionally from the row's IIN. The result is
        /// not used by the callers (they use the NP columns instead). Note the rates are passed as percentages but
        /// used as fractions here, so the value would be wrong anyway.
        /// </summary>
        public decimal CalcCashNotPaid(SalaryInfo si, decimal iinrate, decimal dnsrate)
        {
            decimal sai = NotPaidTaxed * dnsrate;
            decimal aftersai = NotPaidTaxed - sai;
            decimal beforeIIN = aftersai + NotPaidNoSAI;

            decimal totalbeforeiin =
                si._AMOUNT_BEFORE_SN +
                si._PLUS_NOSAI +
                si._PLUS_AUTHORS_FEES -
                si._DNSN_AMOUNT;

            decimal iin = 0.0M;
            if(totalbeforeiin != 0.0M)
                iin = si._IIN_AMOUNT * beforeIIN / totalbeforeiin;

            decimal notPaiTotal = NotPaidNotTaxed + NotPaidTaxed + NotPaidNoSAI + 
                NotPaidFromEndCash - sai - iin;
            notPaiTotal = KlonsData.RoundA(notPaiTotal, 2);

            return notPaiTotal;
        }

        /// <summary>
        /// Report: copies each row's net cash from its tax component.
        /// </summary>
        public void CalcCash()
        {
            if (!PreparingReport) return;
            for (int i = 0; i < DataRows.Length; i++)
            {
                var br = ReportRows[i];
                var pfx = BonusPfx[i];
                br.Cash = pfx.Cash;
            }
        }

        /// <summary>
        /// Report: CalcCash for the person and each position.
        /// </summary>
        public void CalcCashT(SalaryCalcTInfo scti)
        {
            if (!PreparingReport) return;
            CalcCash();
            for (int i = 0; i < scti.LinkedSCI.Length; i++)
            {
                var sci = scti.LinkedSCI[i];
                sci.BonusCalc.CalcCash();
            }
        }

    }

    /// <summary>
    /// One addition/deduction line of the calculation report.
    /// </summary>
    public class BonusCalcRow
    {
        public bool IsTotal = false;
        public string Caption { get; set; } = "";
        public string AddTo { get; set; } = "";
        public EBonusType BonusType { get; set; } = EBonusType.None;
        public string CalcFrom { get; set; } = "";
        public decimal Rate { get; set; } = 0.0M;
        public string RateType { get; set; } = "";
        public decimal CalcBase { get; set; } = 0.0M;
        public decimal Pay { get; set; } = 0.0M;
        public decimal Cash { get; set; } = 0.0M;
        public decimal CashNotPaid { get; set; } = 0.0M;
        public bool InAvPay { get; set; } = true;
        public bool IsPaid { get; set; } = true;
    }
}
