using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

// Enums of the fixed-assets module (KlonsP). They live in the data-set assembly because the typed rows use them
// (KlonsPDataSet.cs: ITEMS_EVENTSRow.XEvent, ITEMSRow.XState/XTState, ITEMS_EVENTSRow.XChColSet). An older copy
// in Klons2/ClassesP/SomeDataDefs.cs is commented out.
namespace KlonsP.Classes
{
    /// <summary>
    /// Kind of an asset event, stored in P_ITEMS_EVENTS.EVENT; the values are the IDs of the P_EVENTS catalogue (seeded
    /// with the same codes). An asset is never edited directly: its state at any date is rebuilt by replaying its events
    /// (ItemInfo.FullCalc). Allowed order (ItemInfo.CheckItem): the first event is pienuzsk, iegeks, ieg or izv; ieg/izv
    /// must be followed by eks (izv may repeat); after that vieta, parvert, rekat, kapit, nelieto/lieto; likvid ends
    /// the asset. Which value fields the user may edit per kind: SomeDataDefs.GetEditableFields.
    /// </summary>
    public enum EEvent
    {
        error = -1,  // not a stored kind
        nenoteikts = 0,  // "not set"; also the kind of the split markers Report_Movement.MakeGroupReport adds (XEvent left at 0)
        pienuzsk = 1,  // "taken into the register": an asset that already existed, entered with its value and accumulated depreciation (VALUE_0, DEPREC_0, TAX_VAL...); see ISSUES.md #P-2
        iegeks = 2,  // acquired and put into use on the same day (what "new asset" creates); depreciation starts the next month
        ieg = 3,  // acquired, not yet in use (no depreciation until eks)
        izv = 4,  // built / created (construction in progress, may repeat), not yet in use
        eks = 5,  // put into use after ieg/izv; depreciation starts the next month
        vieta = 10,  // moved: new location and/or department
        parvert = 20,  // revaluation: VALUE_C / DEPREC_C change value and accumulated depreciation
        rekat = 21,  // re-categorised: new category, depreciation category and/or tax category
        kapit = 22,  // capital expenditure (also "replace a part", FormP_Items.ReplacePart): VALUE_C adds to the depreciable value
        nelieto = 30,  // use suspended: no depreciation from the next month
        lieto = 31,  // use resumed: depreciation again from the next month
        likvid = 40,  // disposed (sold, scrapped); must be the last event. VALUE_C / DEPREC_C are entered by the user and should remove the value and the accumulated depreciation
        noliet = 50,  // depreciation row: virtual, only in the yearly per-asset statement (ItemInfo.MakeReport_YR2); never stored
        apr = 100  // calculation point: virtual (report date, month or year end), not stored; FullCalc writes the asset's state at that date into it
    }

    /// <summary>
    /// State of an asset at a date: ITEMS.TSTATE (at the date chosen in the asset list) and EventInfo.State. STATE
    /// (full state) is written only by ItemInfo.UpdateRow0, which nothing calls.
    /// </summary>
    public enum EState
    {
        OK = 0,  // in use
        Liquidated = 1,  // disposed (likvid)
        NotUsed = 2,  // acquired or built but not yet in use (ieg/izv), or use suspended (nelieto)
        OldDate = 3,  // calculation point before the asset's first event (FullCalc skips it)
        Error = 4  // the event sequence failed ItemInfo.CheckItem; T* values are zeroed and ITEMS.TERROR holds the message
    }

    /// <summary>
    /// Bit flags, one per editable value column of an event row (P_ITEMS_EVENTS). Used as "which columns may be edited
    /// for this event kind" (SomeDataDefs.GetEditableFields, checked by the asset form's grid and data panel, and by
    /// ItemInfo.FullCalc: a column the event kind doesn't own is overwritten with the asset's current value). The column
    /// CHCOLSET (ITEMS_EVENTSRow.XChColSet) was meant to store the changed columns, but its only writer
    /// (FormP_Items.CheckChangedColumns) is not called.
    /// </summary>
    public enum EChColInd
    {
        none = 0,
        cat1 = 1,  // CAT1: accounting category (P_CAT1)
        catd = 2,  // CATD: depreciation category (P_CATD, annual rate in %)
        catt = 1 << 2,  // CATT: tax depreciation category (P_CATT)
        place = 1 << 3,  // PLACE: location
        department = 1 << 4,  // DEPARTMENT: structural unit
        value0 = 1 << 5,  // VALUE_0: acquisition value before the event (entered only for pienuzsk)
        deprec0 = 1 << 6,  // DEPREC_0: accumulated depreciation before the event (entered only for pienuzsk)
        valuec = 1 << 7,  // VALUE_C: change of acquisition value by this event
        deprecc = 1 << 8,  // DEPREC_C: change of accumulated depreciation by this event
        sellvalue = 1 << 9,  // SELL_VALUE: "Pārd.v.", the value not depreciated (residual value); see ISSUES.md #P-3
        taxvalue = 1 << 10,  // TAX_VAL: value for tax depreciation
        taxvaluec = 1 << 11,  // TAX_VAL_C: change of the tax value (recalculated by FullCalc for most kinds)
        taxvalueleft = 1 << 12,  // TAX_VAL_LEFT: remaining value for tax depreciation
        mttotal = 1 << 13,  // MT_TOTAL: useful life in months (recalculated by EventInfo.RecalcA)
        mtused = 1 << 14  // MT_USED: months depreciated so far
    }

}

