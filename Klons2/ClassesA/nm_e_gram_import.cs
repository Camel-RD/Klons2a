using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using KlonsF.Classes;
using KlonsF.DataSets;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB.Misc;

namespace KlonsA.Classes
{
    /// <summary>
    /// Imports tax-book data from EDS: matches employees, and proposes updates to the differentiated untaxed
    /// minimum (A_UNTAXED_MIN) and to the time-versioned tax data (A_PERSONS_R: dependants, reliefs) where they
    /// differ from what is stored.
    /// </summary>
    public class EGrmUntMinImporter
    {
        KlonsData MyData => KlonsData.St;

        /// <summary>
        /// The last file read (XML model in nm_e_gramatinas.cs).
        /// </summary>
        public nm_e_gramatinas EGramatinas = null;
        /// <summary>
        /// Untaxed-minimum changes from the last GetUntMinResult.
        /// </summary>
        public List<UntMinImportData> UntMinChanges = null;

        private T DeserializeA<T>(string serializedResults)
        {
            var serializer = new XmlSerializer(typeof(T));
            using (var stringReader = new StringReader(serializedResults))
                return (T)serializer.Deserialize(stringReader);
        }

        /// <summary>
        /// Reads the EDS XML; null if it doesn't parse.
        /// </summary>
        public nm_e_gramatinas Deserialize(string xmltext)
        {
            try
            {
                return DeserializeA<nm_e_gramatinas>(xmltext);
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        /// <summary>
        /// The one person with this personal code, or, among persons without a code, with this name (case-insensitive);
        /// null if none or several.
        /// </summary>
        public KlonsADataSet.PERSONSRow FindPerson(string name, string personscode)
        {
            name = name.ToLower();
            var table = MyData.DataSetKlonsA.PERSONS;
            var drs = table
                .WhereX(x =>
                    x.PK == personscode ||
                    (string.IsNullOrEmpty(x.PK) && (x.YNAME.ToLower() == name)))
                .ToList();
            if (drs.Count != 1) return null;
            return drs[0];
        }

        /// <summary>
        /// Finds the person for each tax-book entry (gigv). The code is an XML number, so a leading zero is restored and
        /// the dash inserted (DDMMYY-NNNNN). Unmatched names go to <paramref name="missingnames"/>.
        /// </summary>
        public void MatchPersonLists(nm_e_gramatinas egrm,
            out Dictionary<nm_e_gramatinasGigv, KlonsADataSet.PERSONSRow> dict,
            out List<string> missingnames)
        {
            dict = new Dictionary<nm_e_gramatinasGigv, KlonsADataSet.PERSONSRow>();
            missingnames = new List<string>();
            foreach (var grm in egrm.gigv)
            {
                var pk = grm.pers_kods.ToString();
                if (pk.Length == 10) pk = "0" + pk;
                if (pk.Length == 11) pk = pk.Insert(6, "-");
                var drpr = FindPerson(grm.vards_uzvards, pk);
                if (drpr == null)
                {
                    missingnames.Add(grm.vards_uzvards);
                }
                else
                {
                    dict[grm] = drpr;
                }
            }
        }

        /// <summary>
        /// Stored untaxed minimum and IIN-rate type (A_UNTAXED_MIN) as periods covering dt1..dt2; one zero period if
        /// nothing is stored.
        /// </summary>
        private List<UntMinData> GetUntMinFromDB(KlonsADataSet.PERSONSRow drpr, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData>();
            var um0 = new UntMinData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(um0);

            var pi = new PeriodInfo();
            pi.DateFirst = dt1;
            pi.DateLast = dt2;
            var drs = drpr.GetUNTAXED_MINRows()
                .OrderBy(x => x.ONDATE)
                .ToArray();
            if (drs.Length == 0) return ret;
            var rt = pi.ReadDateListFilter(drs, x => x.ONDATE);
            if (rt != PeriodInfo.ERetReadStartEndList.OK ||
                pi.LinkedPeriods.Count == 0) return ret;

            ret.Clear();
            foreach (var pi2 in pi.LinkedPeriods)
            {
                var dr_untmin = (pi2.Item1 as KlonsADataSet.UNTAXED_MINRow);
                var um1 = new UntMinData()
                {
                    Dt1 = pi2.DateFirst,
                    Dt2 = pi2.DateLast,
                    UntMin = dr_untmin.UNTAXED_MIN,
                    IINRateType = dr_untmin.IIN_RATE_TYPE
                };
                ret.Add(um1);
            }
            return ret;
        }

        /// <summary>
        /// Stored tax-book data (A_PERSONS_R versions) as periods: tax book (TAXDOC_NO filled), dependants, extra relief and
        /// pension type, mapped to the EDS texts. Disability group 3 wins over repressed person / resistance member.
        /// </summary>
        private List<EgrData> GetEgrDataFromDB(KlonsADataSet.PERSONSRow drpr, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            var pi = new PeriodInfo()
            {
                DateFirst = dt1,
                DateLast = dt2
            };
            var drs = drpr.GetPERSONS_RRows()
                .OrderBy(x => x.EDIT_DATE)
                .ToArray();
            if (drs.Length == 0) return ret;
            var rt = pi.ReadDateListFilter(drs, x => x.EDIT_DATE);
            if (rt != PeriodInfo.ERetReadStartEndList.OK ||
                pi.LinkedPeriods.Count == 0) return ret;

            ret.Clear();
            foreach (var pi2 in pi.LinkedPeriods)
            {
                var dr_data = (pi2.Item1 as KlonsADataSet.PERSONS_RRow);
                var data1 = new EgrData()
                {
                    Dt1 = pi2.DateFirst,
                    Dt2 = pi2.DateLast,
                    HasIt = !dr_data.TAXDOC_NO.IsNOE(),
                    ApgadajamoSkaits = dr_data.APGAD_SK
                };

                if (dr_data.INVALID == 1 || dr_data.INVALID == 2)
                    data1.PapilduAtvieglojumaVeids = $"{dr_data.INVALID}. grupas invalīds";
                else if (dr_data.REPRES > 0)
                    data1.PapilduAtvieglojumaVeids = "Represēta persona";
                else if (dr_data.PRET > 0)
                    data1.PapilduAtvieglojumaVeids = "Pretošanās kustības dalībnieks";
                if (dr_data.INVALID == 3)
                    data1.PapilduAtvieglojumaVeids = $"{dr_data.INVALID}. grupas invalīds";

                if (dr_data.PENSIONER == 1)
                    data1.PensijasVeids = "Vecuma pensija";
                else if (dr_data.PENSIONER_SP == 1)
                    data1.PensijasVeids = "Izdienas pensija";

                ret.Add(data1);
            }
            return ret;
        }

        /// <summary>
        /// Forecast untaxed minimum (prognozētais MNM) from one tax-book entry, clipped to dt1..dt2; one zero period if none.
        /// </summary>
        private List<UntMinData> GetUntMinFromEgrm(nm_e_gramatinasGigv egrm, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData>();
            var um0 = new UntMinData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(um0);

            if (egrm.prognozetie_mnm == null || egrm.prognozetie_mnm.Length == 0) return ret;

            var ums1 = egrm.prognozetie_mnm
                .OrderBy(x => x.datums_no)
                .Where(x => x.datums_no <= dt2)
                .Select(x =>
                {
                    var rt = new UntMinData()
                    {
                        Dt1 = x.datums_no,
                        Dt2 = x.datums_lidzSpecified && x.datums_lidz != null ? x.datums_lidz.Value : dt2,
                        UntMin = (decimal)x.summa
                    };
                    if (rt.Dt1 < dt1) rt.Dt1 = dt1;
                    if (rt.Dt2 > dt2) rt.Dt2 = dt2;
                    return rt;
                })
                .Where(x => x.Dt2 >= x.Dt1 && x.Dt2 >= dt1)
                .ToList();

            if (ums1.Count == 0) return ret;
            return ums1;
        }

        /// <summary>
        /// Mark for the higher progressive IIN rate (IINRateType = 1) from one entry; only one mark is read.
        /// </summary>
        private List<UntMinData> GetIINRateFromEgrm(nm_e_gramatinasGigv egrm, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData>();
            var um0 = new UntMinData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(um0);

            var egrm_iinlikme = egrm?.pazime_progr_iin_likmes?.pazime_progr_iin_likme;
            if (egrm_iinlikme == null) return ret;
            var um1 = new UntMinData()
            {
                Dt1 = egrm_iinlikme.datums_no,
                Dt2 = egrm_iinlikme.datums_lidzSpecified && egrm_iinlikme.datums_lidz != null ? egrm_iinlikme.datums_lidz.Value : dt2,
                IINRateType = 1
            };
            if (um1.Dt1 < dt1) um1.Dt1 = dt1;
            if (um1.Dt2 > dt2) um1.Dt2 = dt2;
            if (um1.Dt1 > dt2 || um1.Dt2 < dt1 || um1.Dt2 < um1.Dt1) return ret;
            ret = new List<UntMinData>() { um1 };
            return ret;
        }

        /// <summary>
        /// Periods in which the person has a tax book with this employer (the entries' own dates).
        /// </summary>
        private List<EgrData> GetHasItFromEgrm(nm_e_gramatinasGigv[] egrms, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            if (egrms == null || egrms.Length == 0) return ret;

            var data1 = egrms
                .OrderBy(x => x.datums_no)
                .Where(x => x.datums_no <= dt2)
                .Select(x =>
                {
                    var rt = new EgrData()
                    {
                        Dt1 = x.datums_no,
                        Dt2 = x.datums_lidzSpecified && x.datums_lidz != null ? x.datums_lidz.Value : dt2,
                        HasIt = true
                    };
                    if (rt.Dt1 < dt1) rt.Dt1 = dt1;
                    if (rt.Dt2 > dt2) rt.Dt2 = dt2;
                    return rt;
                })
                .Where(x => x.Dt2 >= x.Dt1 && x.Dt2 >= dt1)
                .ToList();

            return data1;
        }

        /// <summary>
        /// Number of dependants per period: the dependants' date ranges are cut into periods and counted. Periods with
        /// none are left out (filled as 0 when merged).
        /// </summary>
        private List<EgrData> GetApgSkFromEgrm(nm_e_gramatinasGigv[] egrms, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            if (egrms == null || egrms.Length == 0) return ret;

            var data1 = egrms
                .Where(x => x.datums_no <= dt2 && x.apgadajamie != null)
                .SelectMany(x => x.apgadajamie)
                .OrderBy(x => x.datums_no)
                .Select(x =>
                {
                    var rt = new EgrData()
                    {
                        Dt1 = x.datums_no,
                        Dt2 = x.datums_lidzSpecified && x.datums_lidz != null ? x.datums_lidz.Value : dt2
                    };
                    if (rt.Dt1 < dt1) rt.Dt1 = dt1;
                    if (rt.Dt2 > dt2) rt.Dt2 = dt2;
                    return rt;
                })
                .Where(x => x.Dt2 >= x.Dt1 && x.Dt2 >= dt1)
                .ToList();

            if (data1.Count == 0) return ret;

            var merged_date_list = new List<DateTime>();  // not used
            merged_date_list.Add(dt1);
            merged_date_list.Add(dt2);
            var dts1 = data1.Select(x => x.Dt1);
            var dts2 = data1.Select(x => x.Dt2.AddDays(1));
            var dts = dts1
                .Union(dts2)
                .OrderBy(x => x)
                .ToList();

            if (dts.Count < 2) return ret;

            ret.Clear();

            for (int i = 0; i <= dts.Count - 2; i++)
            {
                var adt1 = dts[i];
                var adt2 = dts[i + 1].AddDays(-1);

                var ct1 = data1
                    .Where(x => x.Dt1 <= adt2 && x.Dt2 >= adt1)
                    .Count();

                if (ct1 == 0) continue;

                var data2 = new EgrData()
                {
                    Dt1 = adt1,
                    Dt2 = adt2,
                    ApgadajamoSkaits = ct1
                };

                ret.Add(data2);
            }

            return ret;
        }

        /// <summary>
        /// Extra reliefs (disability, repressed person ...) with their periods.
        /// </summary>
        private List<EgrData> GetPapAtvFromEgrm(nm_e_gramatinasGigv[] egrms, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            if (egrms == null || egrms.Length == 0) return ret;

            var data1 = egrms
                .Where(x => x.datums_no <= dt2 && x.papildu_atvieglojumi != null)
                .SelectMany(x => x.papildu_atvieglojumi)
                .OrderBy(x => x.datums_no)
                .Select(x =>
                {
                    var rt = new EgrData()
                    {
                        Dt1 = x.datums_no,
                        Dt2 = x.datums_lidzSpecified && x.datums_lidz != null ? x.datums_lidz.Value : dt2,
                        PapilduAtvieglojumaVeids = x.veids
                    };
                    if (rt.Dt1 < dt1) rt.Dt1 = dt1;
                    if (rt.Dt2 > dt2) rt.Dt2 = dt2;
                    return rt;
                })
                .Where(x => x.Dt2 >= x.Dt1 && x.Dt2 >= dt1)
                .ToList();

            if (data1.Count == 0) return ret;
            return data1;
        }

        /// <summary>
        /// Pension type with its period (one pension per entry).
        /// </summary>
        private List<EgrData> GetPensijasVeidsFromEgrm(nm_e_gramatinasGigv[] egrms, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            if (egrms == null || egrms.Length == 0) return ret;

            var data1 = egrms
                .Select(x => x.pensijas?.pensija)
                .Where(x => x != null && x.datums_no <= dt2)
                .OrderBy(x => x.datums_no)
                .Select(x =>
                {
                    var rt = new EgrData()
                    {
                        Dt1 = x.datums_no,
                        Dt2 = x.datums_lidzSpecified && x.datums_lidz != null ? x.datums_lidz.Value : dt2,
                        PensijasVeids = x.veids
                    };
                    if (rt.Dt1 < dt1) rt.Dt1 = dt1;
                    if (rt.Dt2 > dt2) rt.Dt2 = dt2;
                    return rt;
                })
                .Where(x => x.Dt2 >= x.Dt1 && x.Dt2 >= dt1)
                .ToList();

            if (data1.Count == 0) return ret;
            return data1;
        }

        /// <summary>
        /// Combines the four EDS lists into periods covering dt1..dt2, each period taking the first matching item of
        /// each list (one extra relief per period).
        /// </summary>
        private List<EgrData> MergeEgrData(List<EgrData> hasit, List<EgrData> apgsk,
            List<EgrData> papatv, List<EgrData> pensijas, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData>();
            var data0 = new EgrData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(data0);

            var datelists = new[] { ret, hasit, apgsk, papatv, pensijas };
            var dts1 = datelists.SelectMany(x => x.Select(y => y.Dt1));
            var dts2 = datelists.SelectMany(x => x.Select(y => y.Dt2.AddDays(1)));
            var dates1 = dts1
                .Union(dts2)
                .OrderBy(x => x)
                .ToList();
            
            ret.Clear();

            void ActOnFirst(List<EgrData> list, DateTime pdt1, DateTime pdt2, Action<EgrData> act)
            {
                var egr = list
                    .Where(x => x.Dt1 <= pdt2 && x.Dt2 >= pdt1)
                    .FirstOrDefault();
                if (egr == null) return;
                act(egr);
            }

            for (int i = 0; i <= dates1.Count - 2; i++)
            {
                var adt1 = dates1[i];
                var adt2 = dates1[i + 1].AddDays(-1);

                var data1 = new EgrData()
                {
                    Dt1 = adt1,
                    Dt2 = adt2
                };

                ActOnFirst(hasit, adt1, adt2, x => data1.HasIt = x.HasIt);
                ActOnFirst(apgsk, adt1, adt2, x => data1.ApgadajamoSkaits = x.ApgadajamoSkaits);
                ActOnFirst(papatv, adt1, adt2, x => data1.PapilduAtvieglojumaVeids = x.PapilduAtvieglojumaVeids);
                ActOnFirst(pensijas, adt1, adt2, x => data1.PensijasVeids = x.PensijasVeids);

                ret.Add(data1);
            }

            return ret;
        }

        /// <summary>
        /// Combines the untaxed minimum and the IIN-rate mark into common periods.
        /// </summary>
        private List<UntMinData> MergeUntMinAndIINRateData(List<UntMinData> pi_untmin, 
            List<UntMinData> pi_iinrate, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData>();
            var um0 = new UntMinData()
            {
                Dt1 = dt1,
                Dt2 = dt2
            };
            ret.Add(um0);

            var dts1 = pi_untmin.Select(x => x.Dt1);
            var dts2 = pi_untmin.Select(x => x.Dt2.AddDays(1));
            var dts3 = pi_iinrate.Select(x => x.Dt1);
            var dts4 = pi_iinrate.Select(x => x.Dt2.AddDays(1));
            var dts = dts1
                .Union(dts2)
                .Union(dts3)
                .Union(dts4)
                .OrderBy(x => x)
                .ToList();

            if (dts.Count < 2) return ret;

            ret.Clear();

            void ActOnFirst(List<UntMinData> list, DateTime pdt1, DateTime pdt2, Action<UntMinData> act)
            {
                var egr = list
                    .Where(x => x.Dt1 <= pdt2 && x.Dt2 >= pdt1)
                    .FirstOrDefault();
                if (egr == null) return;
                act(egr);
            }

            for (int i = 0; i <= dts.Count - 2; i++)
            {
                var adt1 = dts[i];
                var adt2 = dts[i + 1].AddDays(-1);

                var um1 = new UntMinData()
                {
                    Dt1 = adt1,
                    Dt2 = adt2
                };
                ActOnFirst(pi_untmin, adt1, adt2, x => um1.UntMin = x.UntMin);
                ActOnFirst(pi_iinrate, adt1, adt2, x => um1.IINRateType = x.IINRateType);

                ret.Add(um1);
            }

            return ret;
        }

        /// <summary>
        /// Fills gaps between periods with copies of <paramref name="um0"/>. Not called anywhere.
        /// </summary>
        private List<UntMinData> FillGaps(List<UntMinData> data_um, UntMinData um0)
        {
            var ret = new List<UntMinData>();
            foreach(var um1 in data_um)
            {
                var um_prev = ret.LastOrDefault();
                if (um_prev != null && um1.Dt1 > um_prev.Dt2.AddDays(1))
                {
                    var um2 = um0.Copy();
                    um2.Dt1 = um_prev.Dt2.AddDays(1);
                    um2.Dt2 = um1.Dt1.AddDays(-1);
                    ret.Add(um2);
                }
                ret.Add(um1);
            }
            return ret;
        }

        /// <summary>
        /// As FillGaps, also before the first and after the last period up to dt1..dt2. Not called anywhere.
        /// </summary>
        private List<UntMinData> FillGaps2(List<UntMinData> data_um,
            UntMinData um0, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData>();
            if (data_um.Count == 0)
            {
                var um1 = um0.Copy();
                um1.Dt1 = dt1;
                um1.Dt2 = dt2;
                ret.Add(um1);
                return ret;
            }
            foreach (var um1 in data_um)
            {
                var um_prev = ret.LastOrDefault();
                if (um_prev == null && um1.Dt1 > dt1)
                {
                    var um2 = um0.Copy();
                    um2.Dt1 = dt1;
                    um2.Dt2 = um1.Dt1.AddDays(-1);
                    ret.Add(um2);
                }
                if (um_prev != null && um1.Dt1 > um_prev.Dt2.AddDays(1))
                {
                    var um2 = um0.Copy();
                    um2.Dt1 = um_prev.Dt2.AddDays(1);
                    um2.Dt2 = um1.Dt1.AddDays(-1);
                    ret.Add(um2);
                }
                ret.Add(um1);
            }
            var um_last = ret.LastOrDefault();
            if (um_last != null && um_last.Dt2 < dt2)
            {
                var um1 = um0.Copy();
                um1.Dt1 = um_last.Dt2.AddDays(1);
                um1.Dt2 = dt2;
                ret.Add(um1);
            }
            return ret;
        }

        /// <summary>
        /// Stored and EDS values side by side, in periods cut at every date of either list.
        /// </summary>
        private List<UntMinData2> MergeUntMinData(List<UntMinData> data_db,
            List<UntMinData> data_eds, DateTime dt1, DateTime dt2)
        {
            var ret = new List<UntMinData2>();
            var um0 = new UntMinData2(dt1, dt2);
            ret.Add(um0);

            var dts1 = data_db.Select(x => x.Dt1);
            var dts2 = data_db.Select(x => x.Dt2.AddDays(1));
            var dts3 = data_eds.Select(x => x.Dt1);
            var dts4 = data_eds.Select(x => x.Dt2.AddDays(1));
            var dts = dts1
                .Union(dts2)
                .Union(dts3)
                .Union(dts4)
                .OrderBy(d => d)
                .ToList();

            if (dts.Count < 2) return ret;

            ret.Clear();

            UntMinData FindFirst(List<UntMinData> list, DateTime pdt1, DateTime pdt2)
            {
                return list
                    .Where(x => x.Dt1 <= pdt2 && x.Dt2 >= pdt1)
                    .FirstOrDefault();
            }


            for (int i = 0; i <= dts.Count - 2; i++)
            {
                var adt1 = dts[i];
                var adt2 = dts[i + 1].AddDays(-1);
                var data_out = new UntMinData2(adt1, adt2);
                var f_db = FindFirst(data_db, adt1, adt2);
                var f_eds = FindFirst(data_eds, adt1, adt2);

                if (f_db != null)
                {
                    data_out.DbData.UntMin = f_db.UntMin;
                    data_out.DbData.IINRateType = f_db.IINRateType;
                }
                if (f_eds != null)
                {
                    data_out.EdsData.UntMin = f_eds.UntMin;
                    data_out.EdsData.IINRateType = f_eds.IINRateType;
                }

                ret.Add(data_out);
            }

            return ret;
        }

        /// <summary>
        /// Stored and EDS tax-book data side by side, in periods cut at every date of either list.
        /// </summary>
        private List<EgrData2> MergeEgrData(List<EgrData> data_db, 
            List<EgrData> data_eds, DateTime dt1, DateTime dt2)
        {
            var ret = new List<EgrData2>();
            var data0 = new EgrData2(dt1, dt2);
            ret.Add(data0);

            var dts1 = data_db.Select(x => x.Dt1);
            var dts2 = data_db.Select(x => x.Dt2.AddDays(1));
            var dts3 = data_eds.Select(x => x.Dt1);
            var dts4 = data_eds.Select(x => x.Dt2.AddDays(1));
            var dts = dts1
                .Union(dts2)
                .Union(dts3)
                .Union(dts4)
                .OrderBy(d => d)
                .ToList();

            if (dts.Count < 2) return ret;

            ret.Clear();

            EgrData FindFirst(List<EgrData> list, DateTime pdt1, DateTime pdt2)
            {
                return list
                    .Where(x => x.Dt1 <= pdt2 && x.Dt2 >= pdt1)
                    .FirstOrDefault();
            }

            for (int i = 0; i <= dts.Count - 2; i++)
            {
                var adt1 = dts[i];
                var adt2 = dts[i + 1].AddDays(-1);
                var data_out = new EgrData2(adt1, adt2);
                var f_db = FindFirst(data_db, adt1, adt2);
                var f_eds = FindFirst(data_eds, adt1, adt2);


                if (f_db != null)
                {
                    data_out.DbData.HasIt = f_db.HasIt;
                    data_out.DbData.ApgadajamoSkaits = f_db.ApgadajamoSkaits;
                    data_out.DbData.PapilduAtvieglojumaVeids = f_db.PapilduAtvieglojumaVeids;
                    data_out.DbData.PensijasVeids = f_db.PensijasVeids;
                }
                if (f_eds != null)
                {
                    data_out.EdsData.HasIt = f_eds.HasIt;
                    data_out.EdsData.ApgadajamoSkaits = f_eds.ApgadajamoSkaits;
                    data_out.EdsData.PapilduAtvieglojumaVeids = f_eds.PapilduAtvieglojumaVeids;
                    data_out.EdsData.PensijasVeids = f_eds.PensijasVeids;
                }

                ret.Add(data_out);
            }

            return ret;
        }

        /// <summary>
        /// Changes to write: for each period where the EDS value differs, a new value from the period's start. A copy of the
        /// stored values is updated after each change (to the end of that stored period), so a later period is compared with
        /// what the database will hold then, and a return to the old value gets its own change.
        /// </summary>
        private List<UntMinData> GetUntMinChanges(List<UntMinData2> data_merged,
            List<UntMinData> data_db)
        {
            var ret = new List<UntMinData>();
            var list_merged_var = data_merged
                .Select(x => x.DbData.Copy())
                .ToList();
            
            void add_update(UntMinData update)
            {
                var f_db = data_db
                    .Where(x => x.Dt1 <= update.Dt1 && x.Dt2 >= update.Dt1)
                    .FirstOrDefault();
                if (f_db == null) return;
                list_merged_var
                    .Where(x => 
                        x.Dt1 > update.Dt2 && 
                        x.Dt1 >= f_db.Dt1 && 
                        x.Dt2 <= f_db.Dt2)
                    .ForEach(x =>
                    {
                        x.UntMin = update.UntMin;
                        x.IINRateType = update.IINRateType;
                    });
            };

            for (int i = 0; i < data_merged.Count; i++)
            {
                var data2 = data_merged[i];
                var um_dbvar = list_merged_var[i];
                var um_db = data2.DbData;
                var um_egrm = data2.EdsData;
                //if (um1.UntMin == um2.UntMin && um1.IINRateType == um2.IINRateType) continue;
                if (um_dbvar.UntMin == um_egrm.UntMin && 
                    um_dbvar.IINRateType == um_egrm.IINRateType) continue;
                var umrt = new UntMinData()
                {
                    Dt1 = um_db.Dt1,
                    Dt2 = um_db.Dt2,
                    UntMin = um_egrm.UntMin,
                    IINRateType = um_egrm.IINRateType
                };
                ret.Add(umrt);
                add_update(umrt);
            }
            return ret;
        }

        /// <summary>
        /// Periods where stored and EDS tax-book data differ, for display (FormA_Persons_Egr only shows them; nothing is
        /// written). Each period is compared with the stored data as it is, which is right for a comparison; the updated
        /// copy (list_merged_var, add_update) built as in GetUntMinChanges is not used.
        /// </summary>
        private List<EgrData2> GetEgrChanges(List<EgrData2> data_merged, List<EgrData> data_db)
        {
            var ret = new List<EgrData2>();
            var list_merged_var = data_merged
                .Select(x => x.DbData.Copy())
                .ToList();

            void add_update(EgrData update)
            {
                var f_db = data_db
                    .Where(x => x.Dt1 <= update.Dt1 && x.Dt2 >= update.Dt1)
                    .FirstOrDefault();
                if (f_db == null) return;
                list_merged_var
                    .Where(x =>
                        x.Dt1 > update.Dt2 &&
                        x.Dt1 >= f_db.Dt1 &&
                        x.Dt2 <= f_db.Dt2)
                    .ForEach(x =>
                    {
                        x.SetDataFrom(update);
                    });
            };

            for (int i = 0; i < data_merged.Count; i++)
            {
                var egr2 = data_merged[i];
                var data_dbvar = list_merged_var[i];
                var egr_db = egr2.DbData;
                var egr_eds = egr2.EdsData;
                if (egr_db.SameData(egr_eds)) continue;
                var update = new EgrData()
                {
                    Dt1 = egr_db.Dt1,
                    Dt2 = egr_db.Dt2
                };
                update.SetDataFrom(egr_eds);
                var egr_change = egr2.Copy();
                egr_change.Dt1 = egr_db.Dt1;
                egr_change.Dt2 = egr_db.Dt1;  // Dt2 = Dt1, but only Dt1 is used

                ret.Add(egr_change);
                add_update(update);
            }
            return ret;
        }

        /// <summary>
        /// <para>Untaxed-minimum import (FormA_UntaxedMinimumImport): reads the file, checks that its period covers
        /// dt1..dt2, and lists for each matched person the changes to A_UNTAXED_MIN (value and IIN-rate type from a date).
        /// The form writes them in list order, a later change for the same person and date overwriting an earlier one.</para>
        /// <para>Each tax-book entry (gigv) is compared on its own. The files have one entry per person, which holds all
        /// of that person's changes (owner), so this is per person; GetEgrResult groups by person anyway.</para>
        /// </summary>
        public string GetUntMinResult(string filename,
            DateTime dt1,
            DateTime dt2,
            out List<string> missingnames,
            out List<UntMinImportData> changes)
        {
            missingnames = new List<string>();
            changes = new List<UntMinImportData>();
            string xml = File.ReadAllText(filename);
            var egrms = Deserialize(xml);
            EGramatinas = egrms;
            UntMinChanges = changes;
            if (egrms == null) return "Neizdevās nolasīt pārskata xml failu";
            var edt1 = Utils.StringToDate(egrms.pamatdati.periods_no);
            var edt2 = Utils.StringToDate(egrms.pamatdati.periods_lidz);
            if (edt1 > dt1 || edt2 < dt2) return "EDS pārskata periods neatbilst pieprasītajam.";
            MatchPersonLists(egrms, out var dict_pr, out missingnames);
            foreach (var egrm in egrms.gigv)  // one entry per person (owner)
            {
                if (!dict_pr.TryGetValue(egrm, out var drpr)) continue;
                var data_db = GetUntMinFromDB(drpr, dt1, dt2);
                var data_egrm_untmin = GetUntMinFromEgrm(egrm, dt1, dt2);
                var data_egrm_iinrate = GetIINRateFromEgrm(egrm, dt1, dt2);
                var data_merged_iinrate = MergeUntMinAndIINRateData(data_egrm_untmin, data_egrm_iinrate, dt1, dt2);
                var data_merged_untmin = MergeUntMinData(data_db, data_merged_iinrate, dt1, dt2);
                var changes_pr = GetUntMinChanges(data_merged_untmin, data_db);
                var changes_pr2 = changes_pr
                    .Select(x => new UntMinImportData()
                    {
                        IDP = drpr.ID,
                        Name = drpr.YNAME,
                        PersonsCode = drpr.PK,
                        Dt = x.Dt1,
                        UntMin = x.UntMin,
                        IINRateType = x.IINRateType
                    });
                changes.AddRange(changes_pr2);
            }
            return "OK";
        }

        /// <summary>
        /// Tax-book comparison (FormA_Persons_Egr): for each matched person (all their entries together), the periods where
        /// the stored tax book, dependants, extra relief or pension differ from EDS. Display only: the user enters the
        /// changes in the persons' tax data (A_PERSONS_R) by hand (intended).
        /// </summary>
        public string GetEgrResult(string filename,
            DateTime dt1,
            DateTime dt2,
            out List<string> missingnames,
            out List<EgrImportData> changes)
        {
            missingnames = new List<string>();
            changes = new List<EgrImportData>();
            string xml = File.ReadAllText(filename);
            var egrms = Deserialize(xml);
            EGramatinas = egrms;
            if (egrms == null) return "Neizdevās nolasīt pārskata xml failu";
            var edt1 = Utils.StringToDate(egrms.pamatdati.periods_no);
            var edt2 = Utils.StringToDate(egrms.pamatdati.periods_lidz);
            if (edt1 > dt1 || edt2 < dt2) return "EDS pārskata periods neatbilst pieprasītajam.";
            MatchPersonLists(egrms, out var dict_pr, out missingnames);
            var gr_egr = dict_pr
                .GroupBy(x => x.Value);
            foreach (var person_egrm in gr_egr)
            {
                var drpr = person_egrm.Key;
                if (drpr == null) continue;
                var arr_egrm = person_egrm
                    .Select(x => x.Key)
                    .OrderBy(x => x.datums_no)
                    .ToArray();
                var data_db = GetEgrDataFromDB(drpr, dt1, dt2);
                var data_egrm_hasit = GetHasItFromEgrm(arr_egrm, dt1, dt2);
                var data_egrm_apgsk = GetApgSkFromEgrm(arr_egrm, dt1, dt2);
                var data_egrm_papatv = GetPapAtvFromEgrm(arr_egrm, dt1, dt2);
                var data_egrm_pensijas = GetPensijasVeidsFromEgrm(arr_egrm, dt1, dt2);
                var data_merged_eds = MergeEgrData(data_egrm_hasit, data_egrm_apgsk, 
                    data_egrm_papatv, data_egrm_pensijas, dt1, dt2);
                var data_merged = MergeEgrData(data_db, data_merged_eds, dt1, dt2);
                var changes_pr = GetEgrChanges(data_merged, data_db);
                var changes_pr2 = changes_pr
                    .Select(x => new EgrImportData()
                    {
                        IDP = drpr.ID,
                        Name = drpr.YNAME,
                        PersonsCode = drpr.PK,
                        Dt = x.Dt1,
                        DB_HasIt = x.DbData.HasIt,
                        DB_ApgadajamoSkaits = x.DbData.ApgadajamoSkaits,
                        DB_PapilduAtvieglojumaVeids = x.DbData.PapilduAtvieglojumaVeids,
                        DB_PensijasVeids = x.DbData.PensijasVeids,
                        EDS_HasIt = x.EdsData.HasIt,
                        EDS_ApgadajamoSkaits = x.EdsData.ApgadajamoSkaits,
                        EDS_PapilduAtvieglojumaVeids = x.EdsData.PapilduAtvieglojumaVeids,
                        EDS_PensijasVeids = x.EdsData.PensijasVeids
                    });
                changes.AddRange(changes_pr2);
            }
            return "OK";
        }
    }

    /// <summary>
    /// Untaxed minimum and IIN-rate type (1 = higher progressive rate) for a period.
    /// </summary>
    public class UntMinData
    {
        public DateTime Dt1 { get; set; } = DateTime.MinValue;
        public DateTime Dt2 { get; set; } = DateTime.MinValue;
        public decimal UntMin { get; set; } = 0.00M;
        public int IINRateType { get; set; } = 0;

        public UntMinData Copy()
        {
            return new UntMinData()
            {
                Dt1 = this.Dt1,
                Dt2 = this.Dt2,
                UntMin = this.UntMin,
                IINRateType = this.IINRateType
            };
        }
    }

    /// <summary>
    /// A period with stored (DbData) and EDS values.
    /// </summary>
    public class UntMinData2
    {
        public DateTime Dt1 { get; set; } = DateTime.MinValue;
        public DateTime Dt2 { get; set; } = DateTime.MinValue;
        public UntMinData DbData { get; set; } = new UntMinData();
        public UntMinData EdsData { get; set; } = new UntMinData();

        public UntMinData2() { }
        public UntMinData2(DateTime dt1, DateTime dt2)
        {
            Dt1 = dt1;
            Dt2 = dt2;
            DbData.Dt1 = dt1;
            DbData.Dt2 = dt2;
            EdsData.Dt1 = dt1;
            EdsData.Dt2 = dt2;
        }
    }

    /// <summary>
    /// A proposed A_UNTAXED_MIN row: person, from date, value, IIN-rate type.
    /// </summary>
    public class UntMinImportData
    {
        public int IDP { get; set; } = -1;
        public string Name { get; set; } = null;
        public string PersonsCode { get; set; } = null;
        public DateTime Dt { get; set; } = DateTime.MinValue;
        public decimal UntMin { get; set; } = 0.00M;
        public int IINRateType { get; set; } = 0;
    }

    /// <summary>
    /// Tax-book data for a period: tax book with this employer, dependants, extra relief and pension type (EDS texts).
    /// </summary>
    public class EgrData
    {
        public DateTime Dt1 { get; set; } = DateTime.MinValue;
        public DateTime Dt2 { get; set; } = DateTime.MinValue;
        public bool HasIt { get; set; } = false;
        public int ApgadajamoSkaits { get; set; } = 0;
        public string PapilduAtvieglojumaVeids { get; set; } = null;
        public string PensijasVeids { get; set; } = null;

        public EgrData Copy()
        {
            return new EgrData()
            {
                Dt1 = this.Dt1,
                Dt2 = this.Dt2,
                ApgadajamoSkaits = this.ApgadajamoSkaits,
                HasIt = this.HasIt,
                PapilduAtvieglojumaVeids = this.PapilduAtvieglojumaVeids,
                PensijasVeids = this.PensijasVeids
            };
        }

        /// <summary>
        /// Same data; an EDS disability pension counts as no pension (not stored).
        /// </summary>
        public bool SameData(EgrData egr)
        {
            var pensijasveids = egr.PensijasVeids;
            if (pensijasveids == "Invaliditātes pensija")
                pensijasveids = null;
            return HasIt == egr.HasIt &&
                ApgadajamoSkaits == egr.ApgadajamoSkaits &&
                PapilduAtvieglojumaVeids == egr.PapilduAtvieglojumaVeids &&
                PensijasVeids == pensijasveids;
        }

        public void SetDataFrom(EgrData egr)
        {
            HasIt = egr.HasIt;
            ApgadajamoSkaits = egr.ApgadajamoSkaits;
            PapilduAtvieglojumaVeids = egr.PapilduAtvieglojumaVeids;
            PensijasVeids = egr.PensijasVeids;
        }
    }

    /// <summary>
    /// A period with stored and EDS tax-book data.
    /// </summary>
    public class EgrData2
    {
        public DateTime Dt1 { get; set; } = DateTime.MinValue;
        public DateTime Dt2 { get; set; } = DateTime.MinValue;
        public EgrData DbData { get; set; } = new EgrData();
        public EgrData EdsData { get; set; } = new EgrData();

        public EgrData2() { }
        public EgrData2(DateTime dt1, DateTime dt2) 
        {
            Dt1 = dt1;
            Dt2 = dt2;
            DbData.Dt1 = dt1;
            DbData.Dt2 = dt2;
            EdsData.Dt1 = dt1;
            EdsData.Dt2 = dt2;
        }

        public EgrData2 Copy()
        {
            return new EgrData2()
            {
                Dt1 = Dt1,
                Dt2 = Dt2,
                DbData = DbData.Copy(),
                EdsData = EdsData.Copy()
            };
        }
    }

    /// <summary>
    /// A row of the tax-book comparison.
    /// </summary>
    public class EgrImportData
    {
        public int IDP { get; set; } = -1;
        public string Name { get; set; } = null;
        public string PersonsCode { get; set; } = null;
        public DateTime Dt { get; set; } = DateTime.MinValue;
        public bool DB_HasIt { get; set; } = false;
        public int DB_ApgadajamoSkaits { get; set; } = 0;
        public string DB_PapilduAtvieglojumaVeids { get; set; } = null;
        public string DB_PensijasVeids { get; set; } = null;
        public bool EDS_HasIt { get; set; } = false;
        public int EDS_ApgadajamoSkaits { get; set; } = 0;
        public string EDS_PapilduAtvieglojumaVeids { get; set; } = null;
        public string EDS_PensijasVeids { get; set; } = null;
    }

}

