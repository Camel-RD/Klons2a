using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KlonsLIB.Misc
{
    /// <summary>
    /// Latvian text helpers: amount in words in euros (CikEiro) for invoices and cash orders, and the full date
    /// "2026. gada 18. decembris".
    /// </summary>
    public class LatText
    {
        public static string[] Cik_Nums = new string[]
        {
            "nulle","viens","divi","trīs","četri","pieci",
            "seši","septiņi","astoņi","deviņi","desmit"
        };
        public static string[] Cik_Nums1 = new string[]
        {
            "nulle","vien","div","trīs","četr","piec",
            "seš","septiņ","astoņ","deviņ","desmit"
        };

        private static string Cik_GetD(decimal d)
        {
            int k = (int)((d - Math.Truncate(d)) * 100.0M);
            if (k == 0) return "00";
            if (k < 10) return "0" + k;
            return k.ToString();
        }

        // Number in words, 0..999 999 999 999; the callers pass the absolute value.
        private static string Cik_GetV(decimal d)
        {
            int n1 = (int)(Math.Truncate(d) % 100M);
            if (n1 == 0) return "";
            if (n1 >= 1 && n1 <= 10) return Cik_Nums[n1];
            if (n1 >= 11 && n1 <= 19) return Cik_Nums1[n1 - 10] + "padsmit";
            int n2 = n1 / 10;
            int n3 = n1 % 10;
            if (n3 == 0) return Cik_Nums1[n2] + "desmit";
            return Cik_Nums1[n2] + "desmit " + Cik_Nums[n3];
        }
        private static string Cik_GetS(decimal d)
        {
            int n1 = (int)(Math.Truncate(d) % 1000M) / 100;
            string simti = "";
            if (n1 > 0)
            {
                if (n1 == 1) simti = Cik_Nums[n1] + " simts";
                else simti = Cik_Nums[n1] + " simti";
            }
            string vieni = Cik_GetV(d);

            if (simti != "" && vieni != "") return simti + " " + vieni;
            return simti + vieni;
        }
        // Singular form after a number ending in 1 but not in 11 (21 tūkstotis, 11 tūkstoši).
        private static bool Cik_IsSingular(long n)
        {
            return n % 10 == 1 && n % 100 != 11;
        }
        private static string Cik_Group(long n, string singular, string plural)
        {
            if (n == 0) return "";
            return Cik_GetS(n) + " " + (Cik_IsSingular(n) ? singular : plural);
        }
        private static string Cik_GetT(decimal d)
        {
            long k = (long)Math.Truncate(d);
            var parts = new string[]
            {
                Cik_Group((k / 1000000000L) % 1000L, "miljards", "miljardi"),
                Cik_Group((k / 1000000L) % 1000L, "miljons", "miljoni"),
                Cik_Group((k / 1000L) % 1000L, "tūkstotis", "tūkstoši"),
                Cik_GetS(k % 1000L)
            };
            return string.Join(" ", Array.FindAll(parts, x => x != ""));
        }

        public static string CikEiro(decimal d)
        {
            bool isnegative = d < 0M;
            d = Math.Abs(d);
            string tukst = Cik_GetT(d);
            string centi = Cik_GetD(d);
            if (tukst == "") tukst = "Nulle";
            tukst += " eiro";
            string summa = tukst + " " + centi + " centi";
            summa = summa.Substring(0, 1).ToUpper() + summa.Substring(1);
            if (isnegative)
                summa = "- " + summa;
            return summa;
        }

        public static string[] MonthNames = new string[]
        {
            "janvāris", "februāris", "marts", "aprīlis", "maijs", "jūnijs",
            "jūlijs", "augusts", "septembris", "oktobris", "novembris", "decembris"
        };

        public static string[] MonthNamesAccus = new string[]
        {
            "janvāri", "februāri", "martu", "aprīli", "maiju", "jūniju",
            "jūliju", "augustu", "septembri", "oktobri", "novembri", "decembri"
        };

        public static string FullDateStr(object o)
        {
            if (o == null || o == DBNull.Value || !(o is DateTime)) return "";
            DateTime dt = (DateTime) o;
            return string.Format("{0}. gada {1}. {2}", dt.Year, dt.Day, MonthNames[dt.Month - 1]);
        }
    }
}
