using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Xml.Serialization;
using KlonsF.DataSets;
using KlonsF.DataSets.klonsDataSetTableAdapters;
using KlonsLIB.Misc;

namespace KlonsF.Classes
{
    /// <summary>
    /// Typed access to the PARAMS table: string key/value pairs with an owner (USR column). Keys seeded for the
    /// user "SYSTEM" (company details and some defaults, 35 in the template) are shared by all users; any other key
    /// is added for the user who first sets it, so report periods, filters and UI choices are per user.
    /// <para>
    /// The table holds the SYSTEM rows and the current user's rows (<see cref="FillForUser"/>, SP_PARAMS), and
    /// lookups match by key alone, so a key should exist for only one of the two. Values are written to the in-memory row and persisted by <see cref="Save"/> (on close or DB
    /// switch). Booleans are stored as "true"/"false", dates via Utils.DateToString, missing keys read as "".
    /// </para>
    /// Key families: Comp* company details for reports; O* posting-filter defaults (Form_OpsFilter);
    /// UPR* automatic posting-correction rules (Form_OpsRules); R* report parameters; M* warehouse UI;
    /// EI* e-invoice mail settings; Pmt* payment-order numbering; SalAkts* balance-confirmation letters.
    /// </summary>
    public class KlonsParams
    {

        private klonsDataSet.ParamsDataTable GetTable()
        {
            return KlonsData.St.DataSetKlonsF.Params;
        }

        /// <summary>
        /// Loads the rows of SP_PARAMS: those of the user "SYSTEM" (shared) and those of this user.
        /// </summary>
        public void FillForUser(string username)
        {
            KlonsData.St.DataSetKlonsF.Params.Clear();
            KlonsData.St.KlonsFTableAdapterManager.ParamsTableAdapter.FillByUserName(KlonsData.St.DataSetKlonsF.Params, username);
        }

        /// <summary>
        /// Writes changed and added parameters back to PARAMS.
        /// </summary>
        public void Save()
        {
            if (KlonsData.St.KlonsFTableAdapterManager.ParamsTableAdapter == null) return;
            KlonsData.St.KlonsFTableAdapterManager.ParamsTableAdapter.Update(KlonsData.St.DataSetKlonsF.Params);
        }

        public int ValueMaxLength
        {
            get { return KlonsData.St.DataSetKlonsF.Params.PValueColumn.MaxLength; }
        }


        /// <summary>
        /// Which optional posting dimensions are shown in the journal grids ("Kā strādāsim?" settings):
        /// one '0'/'1' character each for cash-flow account, IIN code, product/sector, VAT code – in that order.
        /// </summary>
        public string CHCOL
        {
            get
            {
                // Always 4 characters: a short or damaged value is padded with '1' (shown), a long one cut.
                string s = GetParamStr("CHCOL");
                if (string.IsNullOrEmpty(s)) return "1111";
                if (s.Length < 4) s = s.PadRight(4, '1');
                return s.Substring(0, 4);
            }
            set { SetParamStr("CHCOL", value); }
        }

        public bool CHCOL2 { get { return CHCOL[0] == '1'; } }
        public bool CHCOL3 { get { return CHCOL[1] == '1'; } }
        public bool CHCOL4 { get { return CHCOL[2] == '1'; } }
        public bool CHCOL5 { get { return CHCOL[3] == '1'; } }
        
        public bool CHCOLCURR
        {
            get { return GetParamBool("CHCOLCURR").GetValueOrDefault(); }
            set { SetParamBool("CHCOLCURR", value); }
        }

        public string CompNameX
        {
            get { return CompName + " " + CompRegNr; }
        }

        public string CompName
        {
            get { return GetParamStr("CompName"); }
            set { SetParamStr("CompName", value); }
        }
        public string CompRegNr
        {
            get { return GetParamStr("CompRegNr"); }
            set { SetParamStr("CompRegNr", value); }
        }
        public string CompMName
        {
            get { return GetParamStr("CompMName"); }
            set { SetParamStr("CompMName", value); }
        }
        public string CompMpk
        {
            get { return GetParamStr("CompMpk"); }
            set { SetParamStr("CompMpk", value); }
        }
        public string CompPhone
        {
            get { return GetParamStr("CompPhone"); }
            set { SetParamStr("CompPhone", value); }
        }
        public string CompAccName
        {
            get { return GetParamStr("CompAccName"); }
            set { SetParamStr("CompAccName", value); }
        }
        public string CompAccPh
        {
            get { return GetParamStr("CompAccPh"); }
            set { SetParamStr("CompAccPh", value); }
        }
        public string CompVID
        {
            get { return GetParamStr("CompVID"); }
            set { SetParamStr("CompVID", value); }
        }
        public string CompAddr
        {
            get { return GetParamStr("CompAddr"); }
            set { SetParamStr("CompAddr", value); }
        }
        public string CompAddrG
        {
            get { return GetParamStr("CompAddrG"); }
            set { SetParamStr("CompAddrG", value); }
        }
        public string CompAddrInd
        {
            get { return GetParamStr("CompAddrInd"); }
            set { SetParamStr("CompAddrInd", value); }
        }
        public string CompAddr1
        {
            get { return GetParamStr("CompAddr1"); }
            set { SetParamStr("CompAddr1", value); }
        }
        public string CompAddr2
        {
            get { return GetParamStr("CompAddr2"); }
            set { SetParamStr("CompAddr2", value); }
        }
        public string CompAddr3
        {
            get { return GetParamStr("CompAddr3"); }
            set { SetParamStr("CompAddr3", value); }
        }
        public string CompAddr4
        {
            get { return GetParamStr("CompAddr4"); }
            set { SetParamStr("CompAddr4", value); }
        }
        public string CompEMail
        {
            get { return GetParamStr("CompEMail"); }
            set { SetParamStr("CompEMail", value); }
        }
        public string CompRegNrPVN
        {
            get { return GetParamStr("CompRegNrPVN"); }
            set { SetParamStr("CompRegNrPVN", value); }
        }
        /// <summary>VAT registration number padded to 11 characters for fixed-width report fields.</summary>
        public string CompRegNrPVNa
        {
            get
            {
                var s = CompRegNrPVN;
                if (s.Length < 11)
                    s += "           ".Substring(s.Length);
                return s;
            }
        }
        /// <summary>VAT number without the 2-letter country prefix ("LV40003…" → "40003…"), as EDS forms expect.</summary>
        public string CompRegNrPVNx
        {
            get
            {
                string rn = CompRegNrPVN;
                if (rn.Length < 3) return "";
                return rn.Substring(2);
            }
        }
        public string BankId
        {
            get { return GetParamStr("BankId"); }
            set { SetParamStr("BankId", value); }
        }
        public string BankName
        {
            get { return GetParamStr("BankName"); }
            set { SetParamStr("BankName", value); }
        }
        public string BankAcc
        {
            get { return GetParamStr("BankAcc"); }
            set { SetParamStr("BankAcc", value); }
        }

        // ---- O*: last used posting-filter values (Form_OpsFilter, also applied when Form_Docs loads) ----
        // OSD/OED period, OCL partner, OAC11..OAC25 the ten posting dimensions, ODOCGR document group,
        // OOR: true = conditions are OR-ed ("vai"), false = AND-ed ("un").
        public string OSD
        {
            get { return GetParamStr("OSD"); }
            set { SetParamStr("OSD", value); }
        }
        public string OCL
        {
            get { return GetParamStr("OCL"); }
            set { SetParamStr("OCL", value); }
        }
        public string OED
        {
            get { return GetParamStr("OED"); }
            set { SetParamStr("OED", value); }
        }
        public string OAC11
        {
            get { return GetParamStr("OAC11"); }
            set { SetParamStr("OAC11", value); }
        }
        public string OAC12
        {
            get { return GetParamStr("OAC12"); }
            set { SetParamStr("OAC12", value); }
        }
        public string OAC13
        {
            get { return GetParamStr("OAC13"); }
            set { SetParamStr("OAC13", value); }
        }
        public string OAC14
        {
            get { return GetParamStr("OAC14"); }
            set { SetParamStr("OAC14", value); }
        }
        public string OAC15
        {
            get { return GetParamStr("OAC15"); }
            set { SetParamStr("OAC15", value); }
        }

        public string OAC21
        {
            get { return GetParamStr("OAC21"); }
            set { SetParamStr("OAC21", value); }
        }
        public string OAC22
        {
            get { return GetParamStr("OAC22"); }
            set { SetParamStr("OAC22", value); }
        }
        public string OAC23
        {
            get { return GetParamStr("OAC23"); }
            set { SetParamStr("OAC23", value); }
        }
        public string OAC24
        {
            get { return GetParamStr("OAC24"); }
            set { SetParamStr("OAC24", value); }
        }
        public string OAC25
        {
            get { return GetParamStr("OAC25"); }
            set { SetParamStr("OAC25", value); }
        }
        public string ODOCGR
        {
            get { return GetParamStr("ODOCGR"); }
            set { SetParamStr("ODOCGR", value); }
        }
        public bool OOR
        {
            get { return GetParamBool("OOR").GetValueOrDefault(true); }
            set { SetParamBool("OOR", value); }
        }


        // ---- UPR*: automatic posting-correction rules (Reģistri → Grāmatojumu korekcijas, Form_OpsRules) ----
        // Applied in Form_Docs while a posting is typed. Each bool switches a rule on; the matching *V string is
        // the code the rule fills in.
        //  UPRNP        cash-flow account = balance account when the balance account is a money account
        //  UPRIIN       IIN code taken from the chart (KA/BA/CN) for money accounts
        //  UPRIINIEN(V) default IIN income code (LIE/NIE) for income postings
        //  UPRIINIZD(V) default IIN expense code (LIZ/NIZ/PIZ) for expense postings
        //  UPRPVNDEB(V) debit VAT code (usually 305) when the debit account is the VAT account 5731
        //  UPRPVNKRED(V) credit VAT code (usually 204) when the credit account is 5731
        //  UPRPVNIEN(V) VAT code (usually 104) on the side whose balance account is income (6*)
        //  UPRPVNIZD(V) VAT code (usually 401) on the side whose balance account is an expense (7*)
        //  UPRPVN5(V)   auxiliary 5xx VAT code on a side whose cash-flow account is 5731 but balance account is not
        //               (debtor/creditor payments split into net and VAT parts for cash-flow reporting)
        //  UPRPVNREQPVN 5731 must not carry an income VAT code;  UPRPVNREQIEN income accounts must carry one
        public bool UPRNP
        {
            get { return GetParamBool("UPRNP").GetValueOrDefault(false); }
            set { SetParamBool("UPRNP", value); }
        }

        public bool UPRIIN
        {
            get { return GetParamBool("UPRIIN").GetValueOrDefault(false); }
            set { SetParamBool("UPRIIN", value); }
        }
        public bool UPRIINIEN
        {
            get { return GetParamBool("UPRIINIEN").GetValueOrDefault(false); }
            set { SetParamBool("UPRIINIEN", value); }
        }
        public bool UPRIINIZD
        {
            get { return GetParamBool("UPRIINIZD").GetValueOrDefault(false); }
            set { SetParamBool("UPRIINIZD", value); }
        }
        public bool UPRPVN
        {
            get { return GetParamBool("UPRPVN").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVN", value); }
        }
        public bool UPRPVNIEN
        {
            get { return GetParamBool("UPRPVNIEN").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNIEN", value); }
        }
        public bool UPRPVNIZD
        {
            get { return GetParamBool("UPRPVNIZD").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNIZD", value); }
        }
        public bool UPRPVNDEB
        {
            get { return GetParamBool("UPRPVNDEB").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNDEB", value); }
        }
        public bool UPRPVNKRED
        {
            get { return GetParamBool("UPRPVNKRED").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNKRED", value); }
        }
        public bool UPRPVN5
        {
            get { return GetParamBool("UPRPVN5").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVN5", value); }
        }
        public bool UPRPVNREQPVN
        {
            get { return GetParamBool("UPRPVNREQPVN").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNREQPVN", value); }
        }
        public bool UPRPVNREQIEN
        {
            get { return GetParamBool("UPRPVNREQIEN").GetValueOrDefault(false); }
            set { SetParamBool("UPRPVNREQIEN", value); }
        }

        public string UPRIINIENV
        {
            get { return GetParamStr("UPRIINIENV"); }
            set { SetParamStr("UPRIINIENV", value); }
        }
        public string UPRIINIZDV
        {
            get { return GetParamStr("UPRIINIZDV"); }
            set { SetParamStr("UPRIINIZDV", value); }
        }
        public string UPRPVNIENV
        {
            get { return GetParamStr("UPRPVNIENV"); }
            set { SetParamStr("UPRPVNIENV", value); }
        }
        public string UPRPVNIZDV
        {
            get { return GetParamStr("UPRPVNIZDV"); }
            set { SetParamStr("UPRPVNIZDV", value); }
        }
        public string UPRPVNDEBV
        {
            get { return GetParamStr("UPRPVNDEBV"); }
            set { SetParamStr("UPRPVNDEBV", value); }
        }
        public string UPRPVNKREDV
        {
            get { return GetParamStr("UPRPVNKREDV"); }
            set { SetParamStr("UPRPVNKREDV", value); }
        }
        public string UPRPVN5V
        {
            get { return GetParamStr("UPRPVN5V"); }
            set { SetParamStr("UPRPVN5V", value); }
        }
        public bool AskBeforeDelete
        {
            get { return GetParamBool("MSGONDEL").GetValueOrDefault(true); }
            set { SetParamBool("MSGONDEL", value); }
        }
        // ---- R*: report parameters remembered per user (period RSD/RED/RYR, account RAC…, RAP1..6 settings,
        // signatory names Rpv*, cash book, unpaid invoices, PZPARV …). Stored as entered (strings).
        public string RSD
        {
            get { return Utils.ReformatDateString(GetParamStr("RSD")); }
            set { SetParamStr("RSD", value); }
        }
        public string RED
        {
            get { return Utils.ReformatDateString(GetParamStr("RED")); }
            set { SetParamStr("RED", value); }
        }
        public string RYR
        {
            get { return GetParamStr("RYR"); }
            set { SetParamStr("RYR", value); }
        }
        public string RAC
        {
            get { return GetParamStr("RAC"); }
            set { SetParamStr("RAC", value); }
        }
        public string RACX
        {
            get { return GetParamStr("RACX"); }
            set { SetParamStr("RACX", value); }
        }
        public string RACNM
        {
            get { return GetParamStr("RACNM"); }
            set { SetParamStr("RACNM", value); }
        }
        public string RPER
        {
            get { return GetParamStr("RPER"); }
            set { SetParamStr("RPER", value); }
        }
        public string AVRAC
        {
            get { return GetParamStr("AVRAC"); }
            set { SetParamStr("AVRAC", value); }
        }
        public string AVNorSD
        {
            get { return GetParamStr("AVNorSD"); }
            set { SetParamStr("AVNorSD", value); }
        }
        public string AVNorED
        {
            get { return GetParamStr("AVNorED"); }
            set { SetParamStr("AVNorED", value); }
        }
        public string NorPers
        {
            get { return GetParamStr("NorPers"); }
            set { SetParamStr("NorPers", value); }
        }
        public string AVNorNR
        {
            get { return GetParamStr("AVNorNR"); }
            set { SetParamStr("AVNorNR", value); }
        }
        public string RAP1
        {
            get { return GetParamStr("RAP1"); }
            set { SetParamStr("RAP1", value); }
        }
        public string RAP2
        {
            get { return GetParamStr("RAP2"); }
            set { SetParamStr("RAP2", value); }
        }
        public string RAP3
        {
            get { return GetParamStr("RAP3"); }
            set { SetParamStr("RAP3", value); }
        }
        public string RAP4
        {
            get { return GetParamStr("RAP4"); }
            set { SetParamStr("RAP4", value); }
        }
        public string RAP5
        {
            get { return GetParamStr("RAP5"); }
            set { SetParamStr("RAP5", value); }
        }
        public string RAP6
        {
            get { return GetParamStr("RAP6"); }
            set { SetParamStr("RAP6", value); }
        }
        public string RCURR
        {
            get { return GetParamStr("RCURR"); }
            set { SetParamStr("RCURR", value); }
        }
        public string RpvAmats
        {
            get { return GetParamStr("RpvAmats"); }
            set { SetParamStr("RpvAmats", value); }
        }
        public string RpvVards
        {
            get { return GetParamStr("RpvVards"); }
            set { SetParamStr("RpvVards", value); }
        }
        public string RpvUzvards
        {
            get { return GetParamStr("RpvUzvards"); }
            set { SetParamStr("RpvUzvards", value); }
        }
        public string RpvnRG1
        {
            get { return GetParamStr("RpvnRG1"); }
            set { SetParamStr("RpvnRG1", value); }
        }
        public string RpvnCHRG1
        {
            get { return GetParamStr("RpvnCHRG1"); }
            set { SetParamStr("RpvnCHRG1", value); }
        }
        public string RpvnCHLik
        {
            get { return GetParamStr("RpvnCHLik"); }
            set { SetParamStr("RpvnCHLik", value); }
        }
        public string LinkDocsYR
        {
            get { return GetParamStr("LinkDocsYR"); }
            set { SetParamStr("LinkDocsYR", value); }
        }
        public string RekinaIzr
        {
            get { return GetParamStr("RekinaIzr"); }
            set { SetParamStr("RekinaIzr", value); }
        }
        public string RSKAIDRA1
        {
            get { return GetParamStr("RSKAIDRA1"); }
            set { SetParamStr("RSKAIDRA1", value); }
        }
        public string RSKAIDRA2
        {
            get { return GetParamStr("RSKAIDRA2"); }
            set { SetParamStr("RSKAIDRA2", value); }
        }
        public string PZPARV
        {
            get { return GetParamStr("PZPARV"); }
            set { SetParamStr("PZPARV", value); }
        }
        /// <summary>
        /// Database schema version (PARAMS row 'version'). Written by the SQLVnnn upgrade scripts with
        /// USR='SYSTEM'; readable here because SP_PARAMS returns the SYSTEM rows together with the user's own.
        /// </summary>
        public string Version
        {
            get { return GetParamStr("version"); }
            set { SetParamStr("version", value); }
        }

        // KlonsA
        // ---- Salary module: how much history to load and UI options ----
        public int LoadMonths
        {
            get { return GetParamInt("LoadMts").GetValueOrDefault(15); }
            set { SetParamInt("LoadMts", value); }
        }
        public bool HideTotalSheets
        {
            get { return GetParamBool("HideTotelSSH").GetValueOrDefault(false); }
            set { SetParamBool("HideTotelSSH", value); }
        }
        public bool IINSimple
        {
            get { return GetParamBool("IINSimple").GetValueOrDefault(false); }
            set { SetParamBool("IINSimple", value); }
        }
        public bool HideBonusList
        {
            get { return GetParamBool("HideBonusList").GetValueOrDefault(false); }
            set { SetParamBool("HideBonusList", value); }
        }
        public bool SalarySheetShowPositionTitle
        {
            get { return GetParamBool("SHPosTitle").GetValueOrDefault(false); }
            set { SetParamBool("SHPosTitle", value); }
        }
        public bool SalarySheetHideDetailPanel
        {
            get { return GetParamBool("SHHideDetails").GetValueOrDefault(false); }
            set { SetParamBool("SHHideDetails", value); }
        }

        public int LoadYR1
        {
            get { return GetParamInt("LoadYR1").GetValueOrDefault(); }
            set { SetParamInt("LoadYR1", value); }
        }
        public int LoadYR2
        {
            get { return GetParamInt("LoadYR2").GetValueOrDefault(); }
            set { SetParamInt("LoadYR2", value); }
        }
        public int LoadMT1
        {
            get { return GetParamInt("LoadMT1").GetValueOrDefault(); }
            set { SetParamInt("LoadMT1", value); }
        }
        public int LoadMT2
        {
            get { return GetParamInt("LoadMT2").GetValueOrDefault(); }
            set { SetParamInt("LoadMT2", value); }
        }

        public bool ShortPayCalcRep
        {
            get { return GetParamBool("ShortPayCalcRep").GetValueOrDefault(false); }
            set { SetParamBool("ShortPayCalcRep", value); }
        }
        public bool PersListOnlyUsed
        {
            get { return GetParamBool("PersListOnlyUsed").GetValueOrDefault(false); }
            set { SetParamBool("PersListOnlyUsed", value); }
        }
        public bool PersDataOnlyUsed
        {
            get { return GetParamBool("PersDataOnlyUsed").GetValueOrDefault(false); }
            set { SetParamBool("PersDataOnlyUsed", value); }
        }
        public string SalPDFFolder
        {
            get { return GetParamStr("SalPDFFolder"); }
            set { SetParamStr("SalPDFFolder", value); }
        }
        public string REPDT
        {
            get { return GetParamStr("REPDT"); }
            set { SetParamStr("REPDT", value); }
        }
        public string RVARDS
        {
            get { return GetParamStr("RVARDS"); }
            set { SetParamStr("RVARDS", value); }
        }
        public string RAMATS
        {
            get { return GetParamStr("RAMATS"); }
            set { SetParamStr("RAMATS", value); }
        }
        public string RTELEFONS
        {
            get { return GetParamStr("RTELEFONS"); }
            set { SetParamStr("RTELEFONS", value); }
        }
        public string RPAYDAY
        {
            get { return GetParamStr("RPAYDAY"); }
            set { SetParamStr("RPAYDAY", value); }
        }
        public string RepFolder
        {
            get { return GetParamStr("RepFolder"); }
            set { SetParamStr("RepFolder", value); }
        }


        // KlonsM
        // ---- Warehouse module: document-list filter state, main store, price precision ----
        public DateTime? MFILTERDOCSDT1
        {
            get { return GetParamDate("MFILTERDOCSDT1"); }
            set { SetParamDate("MFILTERDOCSDT1", value); }
        }
        public DateTime? MFILTERDOCSDT2
        {
            get { return GetParamDate("MFILTERDOCSDT2"); }
            set { SetParamDate("MFILTERDOCSDT2", value); }
        }
        public int? MFILTERDOCSTP
        {
            get { return GetParamInt("MFILTERDOCSTP"); }
            set { SetParamInt("MFILTERDOCSTP", value); }
        }
        public int? MFILTERDOCSSTATE
        {
            get { return GetParamInt("MFILTERDOCSSTATE"); }
            set { SetParamInt("MFILTERDOCSSTATE", value); }
        }
        public int? MFILTERDOCSOUT
        {
            get { return GetParamInt("MFILTERDOCSOUT"); }
            set { SetParamInt("MFILTERDOCSOUT", value); }
        }
        public int? MFILTERDOCSIN
        {
            get { return GetParamInt("MFILTERDOCSIN"); }
            set { SetParamInt("MFILTERDOCSIN", value); }
        }
        public int? MFILTERDOCSINOROUT
        {
            get { return GetParamInt("MFILTERDOCSINOROUT"); }
            set { SetParamInt("MFILTERDOCSINOROUT", value); }
        }
        public string MAINSTORE
        {
            get { return GetParamStr("MAINSTORE"); }
            set { SetParamStr("MAINSTORE", value); }
        }
        public int DECIMALSINPRICES
        {
            get { return GetParamInt("DECIMALSINPRICES") ?? 2; }
            set { SetParamInt("DECIMALSINPRICES", value); }
        }
        public int CHECKISGONE
        {
            get { return GetParamInt("CHECKISGONE") ?? 0; }
            set { SetParamInt("CHECKISGONE", value); }
        }

        // KlonsP
        public bool ShowItemDataPanel
        {
            get { return GetParamBool("ShowItemDataPanel").GetValueOrDefault(true); }
            set { SetParamBool("ShowItemDataPanel", value); }
        }
        public bool ShowItemsFilterPanel
        {
            get { return GetParamBool("ShowItemsFilterPanel").GetValueOrDefault(true); }
            set { SetParamBool("ShowItemsFilterPanel", value); }
        }
        public DateTime ActiveDate
        {
            get { return GetParamDate("ActiveDate").GetValueOrDefault(DateTime.Today); }
            set { SetParamDate("ActiveDate", value); }
        }


        // KlonsM - eInvoice
        public string EInvoiceFolder
        {
            get { return GetParamStr("EINVOICEFOLDER"); }
            set { SetParamStr("EINVOICEFOLDER", value); }
        }

        public string EInvoiceSenderEmail
        {
            get { return GetParamStr("EIEMAIL"); }
            set { SetParamStr("EIEMAIL", value); }
        }

        /// <summary>SMTP password for sending e-invoices, stored encrypted (see PasswordCrypt, Argon2 + AES-GCM).</summary>
        public string EInvoiceSenderEmailPassword
        {
            get { return GetParamStr("EIEMAILPSW"); }
            set { SetParamStr("EIEMAILPSW", value); }
        }

        public string EInvoiceSenderEmailServer
        {
            get { return GetParamStr("EIEMAILSERVER"); }
            set { SetParamStr("EIEMAILSERVER", value); }
        }

        public int EInvoiceSenderEmailServerPort
        {
            get { return GetParamInt("EIEMAILSERVERPORT") ?? 0; }
            set { SetParamInt("EIEMAILSERVERPORT", value); }
        }

        // Running numbers for payment-order files (F_PMT_MSG) and transfers; formatted with Pmt*Fmt.
        public int PmtLastMsgId
        {
            get { return GetParamInt("PmtLastMsgId") ?? 0; }
            set { SetParamInt("PmtLastMsgId", value); }
        }

        public int PmtLastTrxId
        {
            get { return GetParamInt("PmtLastTrxId") ?? 0; }
            set { SetParamInt("PmtLastTrxId", value); }
        }

        public string PmtMsgIdFmt
        {
            get { return GetParamStr("PmtMsgIdFmt"); }
            set { SetParamStr("PmtMsgIdFmt", value); }
        }

        public string PmtTrxIdFmt
        {
            get { return GetParamStr("PmtTrxIdFmt"); }
            set { SetParamStr("PmtTrxIdFmt", value); }
        }

        public string SalAktsSignature
        {
            get { return GetParamStr("SalAktsSignature"); }
            set { SetParamStr("SalAktsSignature", value); }
        }

        public string SalAktsPhone
        {
            get { return GetParamStr("SalAktsPhone"); }
            set { SetParamStr("SalAktsPhone", value); }
        }

        public string SalAktsEmail
        {
            get { return GetParamStr("SalAktsEmail"); }
            set { SetParamStr("SalAktsEmail", value); }
        }

        public int SalAktsWaitDays
        {
            get { return GetParamInt("SalAktsWaitDays")??15; }
            set { SetParamInt("SalAktsWaitDays", value); }
        }


        private bool roundupset = false;
        private bool roundup = false;

        /// <summary>
        /// Legacy rounding switch, cached after first read. RoundA now always rounds half away from zero, so
        /// this flag no longer changes calculations.
        /// </summary>
        public bool RoundUp
        {
            get
            {
                if (roundupset) return roundup;
                roundup = GetParamBool("roundup").GetValueOrDefault(false);
                roundupset = true;
                return roundup;
            }
            set
            {
                SetParamBool("roundup", value);
                roundup = value;
                roundupset = true;
            }
        }

        /// <summary>
        /// Value of the first loaded row with the key (case-insensitive); "" when missing.
        /// </summary>
        public string GetParamStr(string paramkey)
        {
            string username = KlonsData.St.CurrentUserName;
            klonsDataSet.ParamsDataTable table = GetTable();
            if (table == null)
            {
                throw new Exception("Params table is null.");
            }
            foreach (klonsDataSet.ParamsRow r in table.Rows)
            {
                if (string.Compare(r.PName, paramkey, true) != 0) continue;
                if (r.IsPValueNull()) return "";
                return r.PValue;
            }
            return "";
        }

        /// <summary>
        /// Sets a parameter for the current user; key match is case-insensitive. Values are truncated to the
        /// PVALUE column length. A new key adds a row owned by the current user, so a user must be logged in.
        /// </summary>
        public void SetParamStr(string paramkey, string paramvalue)
        {
            string username = KlonsData.St.CurrentUserName;
            if (string.IsNullOrEmpty(username))
            {
                throw new Exception("Username not set.");
            }
            klonsDataSet.ParamsDataTable table = GetTable();
            if (table == null)
            {
                throw new Exception("Params table is null.");
            }
            if (paramvalue == null) paramvalue = "";
            paramvalue = paramvalue.LeftMax(ValueMaxLength);
            foreach (klonsDataSet.ParamsRow r in table.Rows)
            {
                if (string.Compare(r.PName, paramkey, true) != 0) continue;
                if (r.PValue != paramvalue)
                    r.PValue = paramvalue;
                return;
            }
            table.AddParamsRow(paramkey, paramvalue, username);
        }

        public DateTime? GetParamDate(string paramkey)
        {
            string val = GetParamStr(paramkey);
            if (val == "") return null;
            DateTime dt;
            if (!Utils.StringToDate(val, out dt))
                return null;
            return dt;
        }

        public void SetParamDate(string paramkey, DateTime? paramvalue)
        {
            string val = paramvalue.HasValue ?
                Utils.DateToString(paramvalue.Value) :
                string.Empty;
            SetParamStr(paramkey, val);
        }

        public void SetParamDate(string paramkey, DateTime paramvalue)
        {
            string val = Utils.DateToString(paramvalue);
            SetParamStr(paramkey, val);
        }

        public int? GetParamInt(string paramkey)
        {
            string val = GetParamStr(paramkey);
            if (val == "") return null;
            int m;
            if (!int.TryParse(val, out m))
                return null;
            return m;
        }

        public void SetParamInt(string paramkey, int? paramvalue)
        {
            string val = paramvalue.HasValue ? paramvalue.Value.ToString() : string.Empty;
            SetParamStr(paramkey, val);
        }

        public void SetParamInt(string paramkey, int paramvalue)
        {
            string val = paramvalue.ToString();
            SetParamStr(paramkey, val);
        }

        /// <summary>
        /// "true" is true, any other non-empty text false, missing null.
        /// </summary>
        public bool? GetParamBool(string paramkey)
        {
            string val = GetParamStr(paramkey);
            if (val == "") return null;
            return val == "true";
        }

        public void SetParamBool(string paramkey, bool? paramvalue)
        {
            string val = null;
            if(paramvalue.HasValue)
                val = paramvalue.Value ? "true" : "false";
            SetParamStr(paramkey, val);
        }

    }
}
