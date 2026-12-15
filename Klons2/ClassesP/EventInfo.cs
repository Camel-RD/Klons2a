using System;
using KlonsF.DataSets;
using KlonsF.Classes;

namespace KlonsP.Classes
{
    /// <summary>
    /// The values of one asset event or calculation point, and the base of ItemInfo (the asset's running state during
    /// ItemInfo.FullCalc). Naming: *0 = before the event (after depreciation has been accrued up to its month), *1 = after
    /// it, *C = the change the event makes, ValueLeft = value − accumulated depreciation (net book value). The
    /// period fields (ValueNew ... ValueExclude, DeprecCalc, Tax*Calc) are accumulated by FullCalc and written into each
    /// "apr" calculation point as the movement since the previous one; Report_Movement and the per-asset statements
    /// read them. Money is EUR, decimal; rates are float.
    /// </summary>
    public class EventInfo0
    {
        protected static KlonsData MyData => KlonsData.St;

        public int Id { get; set; } = 0;  // P_ITEMS_EVENTS.ID (ItemInfo: the asset ID)
        public int IdIt { get; set; } = 0;  // P_ITEMS.ID of the asset

        public int SNR { get; set; } = 0;  // order number; ItemInfo.SetFromRow renumbers 1.. in replay order and UpdateRowFull stores it
        public int Event { get; set; } = 0;  // event kind (EEvent as int)

        public DateTime ItemDate1 { get; set; } = DateTime.MinValue;  // not used
        public DateTime ItemDate2 { get; set; } = DateTime.MinValue;  // not used

        public EEvent XEvent
        {
            get { return (EEvent)Event; }
            set { Event = (int)value; } 
        }

        public DateTime Dt { get; set; } = DateTime.MinValue;  // event date; for a calculation point the date it is calculated for
        public DateTime DtReg { get; set; } = DateTime.MinValue;  // registration date (informative, not used in calculations)
        public int Year => Dt.Year;
        public int Month => Dt.Month;
        public string Descr { get; set; } = "";
        public string Docnr { get; set; } = "";  // document number
        public int Cat1 { get; set; } = 0;  // P_CAT1: accounting category
        public int CatD { get; set; } = 0;  // P_CATD: depreciation category (annual rate)
        public int CatT { get; set; } = 0;  // P_CATT: tax depreciation category (rate, pool or per asset)
        public int Place { get; set; } = 0;  // P_PLACES: location
        public int Department { get; set; } = 0;  // P_DEPARTMENTS: structural unit

        public decimal Value0 { get; set; } = 0.0M;  // acquisition value before the event (pienuzsk: the entered opening value)
        public decimal Deprec0 { get; set; } = 0.0M;  // accumulated depreciation before the event (pienuzsk: entered)
        public decimal ValueC { get; set; } = 0.0M;  // change of acquisition value (entered: VALUE_C)
        public decimal DeprecC { get; set; } = 0.0M;  // change of accumulated depreciation (entered: DEPREC_C)
        public decimal Value1 { get; set; } = 0.0M;  // acquisition value after the event
        public decimal Deprec1 { get; set; } = 0.0M;  // accumulated depreciation after the event
        public decimal ValueLeft0 { get; set; } = 0.0M;  // net value before (Value0 − Deprec0)
        public decimal ValueLeft1 { get; set; } = 0.0M;  // net value after (Value1 − Deprec1)

        // Movements by kind. On a real event: that event's own change. On an "apr" point: the sum since the previous  // from ieg, izv, eks, iegeks
        // "apr" point (FullCalc resets the running sums there).
        public decimal ValueNew { get; set; } = 0.0M;
        public decimal DeprecNew { get; set; } = 0.0M;

        public decimal ValueAdd { get; set; } = 0.0M;  // from kapit (capital expenditure)
        public decimal DeprecAdd { get; set; } = 0.0M;

        public decimal ValueRevalue { get; set; } = 0.0M;  // from parvert
        public decimal DeprecRevalue { get; set; } = 0.0M;

        public decimal ValueRecat { get; set; } = 0.0M;  // transfer between report groups; set only by Report_Movement.MakeGroupReport
        public decimal DeprecRecat { get; set; } = 0.0M;

        public decimal ValueExclude { get; set; } = 0.0M;  // from likvid (negative: the entered VALUE_C)
        public decimal DeprecExclude { get; set; } = 0.0M;

        public decimal SellValue { get; set; } = 0.0M;  // SELL_VALUE "Pārd.v.": part of the value not depreciated (residual); see ISSUES.md #P-3

        public decimal DeprecCalc { get; set; } = 0.0M;  // depreciation accrued since the previous "apr" point (on a real event: running, not reset)
        public decimal DeprecCalcThisMt { get; set; } = 0.0M;  // depreciation accrued at this step, i.e. for the months since the previous event or point

        public float RateD { get; set; } = 0.0f;  // annual depreciation rate as a fraction (RecalcA: P_CATD.RATE / 100; SetFromRow loads it in %); stored in RATE_D
        public decimal RateDMt { get; set; } = 0.0M;  // monthly depreciation amount in EUR (RATE_D_MT)
        public decimal ChangeRateDMt { get; set; } = 0.0M;  // not used

        public int MtTotal { get; set; } = 0;  // useful life in months (RecalcA: months used + months needed for the rest)
        public int MtUsed { get; set; } = 0;  // months depreciated so far
        public decimal TaxVal { get; set; } = 0.0M;  // value for tax depreciation: sum of TaxValC (pienuzsk: entered)
        public decimal TaxValLeft0 { get; set; } = 0.0M;  // remaining tax value before (at a year-end point: before that year's tax depreciation)
        public decimal TaxValLeft1 { get; set; } = 0.0M;  // remaining tax value after (TAX_VAL_LEFT)
        public decimal TaxValC { get; set; } = 0.0M;  // change of the tax value; FullCalc sets it to ValueC − DeprecC for ieg, izv, eks, iegeks, kapit, likvid and to 0 for other kinds except pienuzsk
        public float TaxRate { get; set; } = 0.0f;  // annual tax depreciation rate as a fraction (P_CATT.RATE / 100); RecalcA sets it
        public decimal TaxDeprec { get; set; } = 0.0M;  // accumulated tax depreciation
        public decimal TaxDeprecCalc { get; set; } = 0.0M;  // tax depreciation since the previous "apr" point

        public decimal TaxValNewCalc { get; set; } = 0.0M;  // tax value movements by kind, as the Value* movements above: new
        public decimal TaxValAddCalc { get; set; } = 0.0M;  // capital expenditure
        public decimal TaxValRecatCalc { get; set; } = 0.0M;  // group transfer (Report_Movement only)
        public decimal TaxValExcludeCalc { get; set; } = 0.0M;  // disposal, as a positive amount (−TaxValC of likvid)

        public decimal TaxValLeftAtEnd { get; set; } = 0.0M;  // remaining tax value at disposal, before the write-off
        public decimal TaxValLeftAtEndCalc { get; set; } = 0.0M;  // the same, per period (reset at "apr" points)
        public int TaxEach { get; set; } = 0;  // TAX_EACH: 1 = tax depreciation per asset (remainder ≤ 71.14 and remainder at disposal written off); 0 = left to the category pool (FormP_TaxDeprecYR)
        public DateTime? ZDt { get; set; } = null;  // last change time / user: not loaded (SetFromRow) or written here
        public string ZU { get; set; } = null;

        // Only for calculation points (Events2): true = after all events of the same day, false = before them (FullCalc merge).
        public bool LastInDay = false;

        public EState State = EState.OK;  // asset state after this event / at this point


        /// <summary>Clears all fields. Not called by the module.</summary>
        public virtual void Reset()
        {
            State = EState.OK;
            Id = 0;
            IdIt = 0;
            SNR = 0;
            Event = 0;
            Dt = DateTime.MinValue;
            DtReg = DateTime.MinValue;
            ItemDate1 = DateTime.MinValue;
            ItemDate2 = DateTime.MinValue;
            Descr = null;
            Docnr = null;
            Cat1 = 0;
            CatD = 0;
            CatT = 0;
            Department = 0;
            Place = 0;
            Value0 = 0.0M;
            Deprec0 = 0.0M;
            ValueLeft0 = 0.0M;
            ValueLeft1 = 0.0M;
            ValueC = 0.0M;
            DeprecC = 0.0M;
            Value1 = 0.0M;
            Deprec1 = 0.0M;
            MtTotal = 0;
            MtUsed = 0;
            SellValue = 0.0M;
            RateD = 0.0f;
            RateDMt = 0.0M;
            DeprecCalc = 0.0M;
            DeprecCalcThisMt = 0.0M;
            ValueNew = 0.0M;
            DeprecNew = 0.0M;
            ValueAdd = 0.0M;
            DeprecAdd = 0.0M;
            ValueRevalue = 0.0M;
            DeprecRevalue = 0.0M;
            ValueRecat = 0.0M;
            DeprecRecat = 0.0M;
            ValueExclude = 0.0M;
            DeprecExclude = 0.0M;
            TaxVal = 0.0M;
            TaxValC = 0.0M;
            TaxValLeft0 = 0.0M;
            TaxValLeft1 = 0.0M;
            TaxDeprec = 0.0M;
            TaxDeprecCalc = 0.0M;
            TaxRate = 0.0f;
            TaxValNewCalc = 0.0M;
            TaxValAddCalc = 0.0M;
            TaxValRecatCalc = 0.0M;
            TaxValExcludeCalc = 0.0M;
            TaxValLeftAtEnd = 0.0M;
            TaxValLeftAtEndCalc = 0.0M;
            TaxEach = 0;
            LastInDay = false;
            ZDt = null;
            ZU = null;
        }

        /// <summary>
        /// Adds another row's amounts to this one: used to sum report rows into groups and totals (Report_Movement).
        /// The categories, dates and month counts are not added.
        /// </summary>
        public virtual void Add(EventInfo0 ev)
        {
            Value0 += ev.Value0;
            Deprec0 += ev.Deprec0;
            ValueLeft0 += ev.ValueLeft0;
            ValueLeft1 += ev.ValueLeft1;
            ValueC += ev.ValueC;
            DeprecC += ev.DeprecC;
            SellValue += ev.SellValue;
            DeprecCalc += ev.DeprecCalc;
            DeprecCalcThisMt += ev.DeprecCalcThisMt;
            Value1 += ev.Value1;
            Deprec1 += ev.Deprec1;

            ValueNew += ev.ValueNew;
            DeprecNew += ev.DeprecNew;
            ValueAdd += ev.ValueAdd;
            DeprecAdd += ev.DeprecAdd;
            ValueRevalue += ev.ValueRevalue;
            DeprecRevalue += ev.DeprecRevalue;
            ValueRecat += ev.ValueRecat;
            DeprecRecat += ev.DeprecRecat;
            ValueExclude += ev.ValueExclude;
            DeprecExclude += ev.DeprecExclude;

            TaxVal += ev.TaxVal;
            TaxValC += ev.TaxValC;
            TaxValLeft0 += ev.TaxValLeft0;
            TaxValLeft1 += ev.TaxValLeft1;
            TaxDeprec += ev.TaxDeprec;
            TaxDeprecCalc += ev.TaxDeprecCalc;
            TaxRate += ev.TaxRate;  // sums rates (meaningless in a total; not shown by the movement reports)

            TaxValNewCalc += ev.TaxValNewCalc;
            TaxValAddCalc += ev.TaxValAddCalc;
            TaxValRecatCalc += ev.TaxValRecatCalc;
            TaxValExcludeCalc += ev.TaxValExcludeCalc;
            TaxValLeftAtEnd += ev.TaxValLeftAtEnd;
            TaxValLeftAtEndCalc += ev.TaxValLeftAtEndCalc;
        }

    }


    /// <summary>
    /// One stored asset event (a P_ITEMS_EVENTS row, DR) or a calculation point (DR = null). ItemInfo.FullCalc
    /// replays the events and writes the resulting snapshot back into the rows (UpdateRowFull). EventRepInfo adds the
    /// report fields.
    /// </summary>
    public class EventInfo : EventInfo0
    {
        public KlonsPDataSet.ITEMS_EVENTSRow DR = null;  // the row; null for calculation points
        // Set for an event just added from the asset form (ItemInfo.SetEventToInit): FullCalc then fills all its fields
        // (categories, place, sale value, values, tax values) from the asset's state at that date, also those its kind
        // may edit. Used once; later recalculations keep what the user entered.
        public bool InitFields = false;

        public static EventInfo Zero = new EventInfo();  // all zeros: the "previous" of the first row in ItemInfo.MakeDataRelative

        /// <summary>
        /// Loads the stored event. The rates come from the current category rows (P_CATD / P_CATT, in %), not from the
        /// stored RATE_D / TAX_RATE; RecalcA converts them to fractions. VALUE_0/DEPREC_0/TAX_VAL/TAX_VAL_LEFT are loaded
        /// but are overwritten by FullCalc for every kind except pienuzsk.
        /// </summary>
        public void SetFromRow(KlonsPDataSet.ITEMS_EVENTSRow dr)
        {
            DR = dr;
            Id = dr.ID;
            IdIt = dr.IDIT;
            SNR = dr.SNR;
            Event = dr.EVENT;
            Dt = dr.DT;
            DtReg = dr.DTREG;
            Descr = dr.DESCR;
            Docnr = dr.DOCNR;
            Cat1 = dr.CAT1;
            CatD = dr.CATD;
            CatT = dr.CATT;
            Place = dr.PLACE;
            Department = dr.DEPARTMENT;

            Value0 = dr.VALUE_0;
            Deprec0 = dr.DEPREC_0;
            ValueC = dr.VALUE_C;
            DeprecC = dr.DEPREC_C;
            SellValue = dr.SELL_VALUE;
            RateD = dr.CATDRow.RATE;
            //RateD = dr.RATE_D;
            RateDMt = dr.RATE_D_MT;
            MtTotal = dr.MT_TOTAL;
            MtUsed = dr.MT_USED;

            TaxVal = dr.TAX_VAL;
            TaxValLeft1 = dr.TAX_VAL_LEFT;
            TaxValC = dr.TAX_VAL_C;
            //TaxRate = dr.TAX_RATE;
            TaxRate = dr.CATTRow.RATE;
            TaxEach = dr.TAX_EACH;

        }
        /// <summary>Clears all fields. Not called by the module.</summary>
        public override void Reset()
        {
            base.Reset();
            InitFields = false;
        }

        /// <summary>Writes the four snapshot values into the row. Not used (ItemInfo.UpdateRowEvents has no caller).</summary>
        public void UpdateRow()
        {
            if (DR == null)
                throw new Exception("DR is null.");
            DR.BeginEdit();
            DR.VALUE_0 = Value0;
            DR.DEPREC_0 = Deprec0;
            DR.TAX_VAL = TaxVal;
            DR.MT_USED = MtUsed;
            DR.EndEdit();
        }

        /// <summary>
        /// Writes the recalculated event back into its row: order number, kind, dates, categories, values, rates (as
        /// fractions), useful life and tax values. Only changed columns are assigned, so an unchanged row stays
        /// unmodified. Called for every event after a successful recalculation (ItemInfo.UpdateItemToDate).
        /// </summary>
        public void UpdateRowFull(bool dobeginend = true)
        {
            if (DR == null)
                throw new Exception("DR is null.");
            if(dobeginend) DR.BeginEdit();

            if (SNR != DR.SNR) DR.SNR = SNR;
            if (Event != DR.EVENT) DR.EVENT = Event;
            if (Dt != DR.DT) DR.DT = Dt;
            if (DtReg != DR.DTREG) DR.DTREG = DtReg;
            if (Descr != DR.DESCR) DR.DESCR = Descr;
            if (Docnr != DR.DOCNR) DR.DOCNR = Docnr;
            if (Cat1 != DR.CAT1) DR.CAT1 = Cat1;
            if (CatD != DR.CATD) DR.CATD = CatD;
            if (CatT != DR.CATT) DR.CATT = CatT;
            if (Place != DR.PLACE) DR.PLACE = Place;
            if (Department != DR.DEPARTMENT) DR.DEPARTMENT = Department;

            if (Value0 != DR.VALUE_0) DR.VALUE_0 = Value0;
            if (Deprec0 != DR.DEPREC_0) DR.DEPREC_0 = Deprec0;
            if (ValueC != DR.VALUE_C) DR.VALUE_C = ValueC;
            if (DeprecC != DR.DEPREC_C) DR.DEPREC_C = DeprecC;
            if (SellValue != DR.SELL_VALUE) DR.SELL_VALUE = SellValue;
            if (RateD != DR.RATE_D) DR.RATE_D = RateD;
            if (RateDMt != DR.RATE_D_MT) DR.RATE_D_MT = RateDMt;
            if (MtTotal != DR.MT_TOTAL) DR.MT_TOTAL = MtTotal;
            if (MtUsed != DR.MT_USED) DR.MT_USED = MtUsed;

            if (TaxValLeft1 != DR.TAX_VAL_LEFT) DR.TAX_VAL_LEFT = TaxValLeft1;
            if (TaxVal != DR.TAX_VAL) DR.TAX_VAL = TaxVal;
            if (TaxValC != DR.TAX_VAL_C) DR.TAX_VAL_C = TaxValC;
            if (TaxRate != DR.TAX_RATE) DR.TAX_RATE = TaxRate;
            if (TaxEach != DR.TAX_EACH) DR.TAX_EACH = TaxEach;

            if (dobeginend) DR.EndEditX();
        }

        /// <summary>
        /// Straight-line depreciation plan from this event on, called by ItemInfo.FullCalc for every real event after
        /// its values are known. Monthly amount = depreciable value × annual rate / 12, rounded to cents, where the
        /// depreciable value is the acquisition value after the event (Value0 + ValueC) minus the sale value. The amount
        /// is computed from the whole value, not from what is left, so a revaluation or capital expenditure changes the
        /// monthly amount and the remaining months follow from it. Useful life MtTotal = months used so far + months
        /// needed for the rest (rounded up). An asset with nothing left to depreciate, or a rate of 0, gets 0 / 0.
        /// Also refreshes the annual rates (as fractions) from the event's current categories.
        /// </summary>
        // see ISSUES.md #P-3 (by design, owner) – the sale value only lowers the monthly amount; FullCalc depreciates down to 0 unless a
        // later event runs RecalcA after the rest is used up (amount 0: depreciation stops just below the sale value).
        public void RecalcA()
        {
            var dr_catd = MyData.DataSetKlonsP.CATD.FindByID(CatD);
            RateD = dr_catd.RATE / 100.0f;
            TaxRate = MyData.DataSetKlonsP.CATT.FindByID(CatT).RATE / 100.0f;
            var valuetodeprec = Value0 + ValueC - SellValue;          // depreciable value after the event
            var valuetodeprecleft = valuetodeprec - Deprec0 - DeprecC;  // of it, not yet depreciated
            if (valuetodeprec > 0.0M && valuetodeprecleft > 0.0M && RateD > 0)
            {
                // rate / 12 in decimal: the float percent converts to the entered value (ISSUES.md #DB-4); banker's rounding
                RateDMt = Math.Round(valuetodeprec * ((decimal)dr_catd.RATE / 100M / 12M), 2);
                // a very small value whose monthly amount rounds to 0.00 is depreciated in one month
                if (RateDMt == 0.0M)
                    RateDMt = valuetodeprecleft;
                // a taken-over asset (pienuzsk): months used follow from the entered accumulated depreciation, rounded down
                // so that used + left = the whole plan (owner)
                if (XEvent == EEvent.pienuzsk && RateDMt > 0.0M)
                    MtUsed = (int)Math.Floor((Deprec0 + DeprecC) / RateDMt);
                int mtleft = (int)Math.Ceiling(valuetodeprecleft / RateDMt);
                MtTotal = MtUsed + mtleft;
            }
            else
            {

                RateDMt = 0.0M;
                MtTotal = 0;
            }
        }

    }



}
