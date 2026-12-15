using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsA.Classes
{

    /// <summary>
    /// Contract (pay) type of a position (POSITIONS_R.RATE_TYPE). See docs/modules/salary.md "Salary types".
    /// </summary>
    public enum ESalaryType
    {
        Month,  // fixed monthly pay; day rate = monthly rate / the month's planned days
        Day,  // day rate × days worked
        Hour,  // hour rate × hours worked
        Aggregated,  // summētais darba laiks: hours worked; days without work at the calendar-day average rate
        Piece  // gabaldarbs / akorda darbs: piecework entries (A_PIECEWORK)
    }

    /// <summary>
    /// How an addition/deduction is given: a fixed amount or a percentage of a base (EBonusFrom).
    /// </summary>
    public enum EBonusRateType
    {
        Money = 0,
        Percent = 1
    }

    /// <summary>
    /// Base of a percentage addition, i.e. the point of the calculation where it is applied (A_PLUSMINUS_FROM).
    /// </summary>
    public enum EBonusFrom
    {
        None = 0,
        FromMonthSalary = 1,  // the monthly rate of the position (only for monthly pay)
        FromPay = 2,  // work pay (_SALARY)
        FromPayAndVacSick = 3,  // work pay + average-pay days + sick pay + vacation pay
        FromPayBeforeSAI = 4,  // the social insurance base (incl. taxed additions)
        FromPayAfterSAI = 5,  // the social insurance base minus employee DNS
        FromPayBeforeIIN = 6,  // offered for NotTaxed/MinusAfterIIN but never applied, ISSUES.md #A-38
        FromPayAfterIIN = 7  // net pay (_PAY)
    }

    /// <summary>
    /// Kind of addition/deduction (A_PLUSMINUS_TYPES.ID): its tax treatment. Types 2, 3 and 5 are retired (TP3 = 0) and
    /// ignored by BonusCalcInfo.AddRow.
    /// </summary>
    public enum EBonusType
    {
        None = 0,
        Taxed = 1,  // taxed and insured
        NoSAI = 2,  // retired: taxed, not insured
        AuthorsFees = 3,  // retired: author's fees
        NotTaxed = 4,  // neither taxed nor insured
        MinusBeforeIIN = 5,  // retired: deduction before IIN
        MinusAfterIIN = 6,  // deduction after tax (ieturējums)
        ReverseCalc = 51,  // agreed as a net amount; the gross is calculated
        PfNotTaxed = 101,  // pension fund contribution, untaxed part (always not paid out)
        PfTaxed = 102,  // pension fund contribution, taxed part
        LiNotTaxed = 201,  // life insurance with savings, untaxed part
        LiTaxed = 202,  // life insurance with savings, taxed part
        HiNotTaxed = 203,  // life insurance without savings, untaxed part
        HiTaxed = 204  // life insurance without savings, taxed part
    }

    /// <summary>
    /// Work-time plan of a timesheet row: the group plan as is, or an individual copy the user may change.
    /// </summary>
    public enum EPlanType : short
    {
        Fixed = 0,
        Individual = 1
    }
    /// <summary>
    /// Role of a sheet row in the person's row set (SalarySheetRowSetInfo.CheckLinkedRows).
    /// </summary>
    public enum ESalarySheetRowType : short
    {
        OnlyOne = 0,  // the person's only position row; it is also the person's row
        OneOfMany = 1,  // a position row of a person with several; linked to the KOPĀ row by IDSX
        Total = 2  // the KOPĀ row in the period's totals sheet
    }
    /// <summary>
    /// Kind of salary sheet: an ordinary sheet of position rows, or the totals sheet holding the KOPĀ rows of a period.
    /// </summary>
    public enum ESalarySheetKind : short
    {
        Normal = 0,
        Total = 1
    }

    /// <summary>
    /// Which special IIN relief is used (only one of them may be): disability, repressed person, national resistance
    /// participant (pensioner variants for the last two).
    /// </summary>
    public enum EIINExempt2Kind : short
    {
        None = 0,
        Invalid = 1,
        RetaliatedPensioner = 2,
        Retaliated = 3,
        NationalMovementPensioner = 4,
        NationalMovement = 5
    }

    /// <summary>
    /// Kind of a TIMESHEET row: plan rows (group = shared by a work-time plan, IDP = plan ID; individual = a
    /// position's own copy) and fact rows (worked time, overtime, night).
    /// </summary>
    public enum EKind1 : short
    {
        PlanGroupDay = 0,
        PlanGroupaNight = 1,
        PlanIndividualDay = 2,
        PlanIndividualNight = 3,
        Fact = 4,
        FactOvertime = 5,
        FactNight = 6
    }

    /// <summary>
    /// Event type (A_EVENTS.IDN): 1–6 employment and contracts, 100–199 vacations, 200–299 sick leave, 300+ other
    /// absences. The ranges are used by EventsInfo.
    /// </summary>
    public enum EEventId : int
    {
        None = 0,
        Pieņemts = 1,
        Atlaists = 2,
        Piešķirts_amats = 3,
        Atbrīvots_no_amata = 4,
        Noslēgts_uzņēmuma_līgums = 5,
        Izbeigts_uzņēmuma_līgums = 6,
        Atvaļinājums = 101,
        Bezalgas_atvaļinājums = 102,
        Apmaksāts_mācību_atvaļinājums = 103,
        Bezalgas_mācību_atvaļinājums = 104,
        Grūtniecības_un_dzemdību_atvaļinājums = 105,
        Bērna_kopšanas_atvaļinājums = 106,
        Paternitātes_atvaļinājums = 107,
        Slimības_lapa_A = 201,  // sick sheet A: days 2–10 paid by the employer
        Slimības_lapa_B = 202,  // sick sheet B: paid by the state (VSAA); no reliefs for these days
        Negadījums_darba_vietā = 203,
        Neattaisnots_kavējums = 301,
        Komandējums = 302,
        Vidējās_izpeļņas_dienas = 303,  // days off with justified reason, paid at average earnings
        Profesijas_maiņa = 304,
        Cits = 305
    }

    /// <summary>
    /// What a day is for a person or position (EventsInfo.MarkDays).
    /// </summary>
    public enum EPeriodId : int
    {
        None = 100,
        Nav_pieņets = 101,
        Ir_pieņemts = 102,
        Atvaļinājums = 200,
        Slimo = 300,
        Vidējās_izpeļņas_dienas = 400,
        Komandējums = 401
    }

    /// <summary>
    /// Plan day code (TIMESHEET.D1..D31 of plan rows).
    /// </summary>
    public enum EDayPlanId : short
    {
        None = -1,
        DD = 0,  // work day
        BD = 1,  // day off
        SD = 2,  // public holiday on a day off
        DDSD = 3,  // work planned on a public holiday (fact DS)
        SDDD = 4,  // public holiday on a weekday (fact S, paid at average earnings by its planned hours)
        Error = 99
    }

    /// <summary>
    /// Fact day code (TIMESHEET.D1..D31 of fact rows); set from the plan and the events, changeable by the user
    /// where allowed (SomeDataDefs.CanChangeDayId).
    /// </summary>
    public enum EDayFactId : short
    {
        None = -1,
        X = 0,  //nav darba attiecībās / amatā
        D = 1,  //darba diena
        B = 2,  //brīvdiena
        K = 3,  //komandējums
        S = 4,  //svētku diena ar vid.izp.
        V = 5,  //vid.izp. diena - nestrādā ar attaisnojošo iemeslu
        N = 6,  //kavējums
        DP = 7, //saīsināta pirmssvētku diena
        DS = 8, //darba diena svētku dienā ar piemaksu
        KS = 9,  //komandējums svētku dienā ar piemaksu

        SA = 20,  //slimības lapa A
        SB = 21,  //slimības lapa B
        SN = 22,  //negadijums darba vietā
        A = 23,   //atvaļinājums
        AM = 24, //apmaksāts mācību atvaļinājums
        AC = 25, //neapmaksāts mācību atvaļinājums
        AN = 26, //neapmaksāts atvaļinājums
        AD = 27, //dzemdību atvaļinājums
        AP = 28, //paternitātes atvaļinājums
        AB = 29, //bērnu kopšanas atvaļinājums

        Error = 99
    }

    /// <summary>
    /// How a pay-list row is paid.
    /// </summary>
    public enum EPaylistPaymentType : int
    {
        Bank = 0,
        Cash = 1,
        Other = 3
    }
}
