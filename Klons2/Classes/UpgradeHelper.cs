using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.IO;
using FirebirdSql.Data.FirebirdClient;
using FirebirdSql.Data.Isql;
using KlonsF.DataSets;
using KlonsF.Forms;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB;

namespace KlonsF.Classes
{
    /// <summary>
    /// Database schema upgrades. Each entry in <see cref="dbversions"/> has an embedded script
    /// SQL/SQLVnnn.txt that changes the schema and finally sets PARAMS.version to nnn. At login, when the
    /// database version is older than <see cref="KlonsData.Version"/>, all scripts newer than the DB version
    /// are run in order. Versions are compared as strings, so they must stay three digits, zero-padded.
    /// </summary>
    public class UpgradeHelper
    {
        /// <summary>A database is usable if it is not newer than the program (a newer DB needs a newer Klons2).</summary>
        public static bool CanUseVeriom(string db_ver, string app_ver)
        {
            return string.Compare(db_ver, app_ver) <= 0 &&
                   string.Compare(db_ver, "000") >= 0;
        }

        private static string[] dbversions =
            new string[] { "003", "012", "023", "024", "027", "035", "042", "044", "045", "046", "050",
                "051", "052", "053", "054", "058", "060"};

        // Upgrades the author considers safe to run without asking the user.
        // If every pending upgrade is in this list the confirmation dialog is skipped.
        private static string[] dbversions_silentupgrade =
            new string[] { "046", "051", "053", "054" };

        /// <summary>True if at least one upgrade script is newer than the database version.</summary>
        public static bool HasUpgrade(string db_ver, string app_ver)
        {
            if (!CanUseVeriom(db_ver, app_ver)) return false;
            if (db_ver == app_ver) return false;
            foreach (var s in dbversions)
            {
                if (string.Compare(s, db_ver) > 0) return true;
            }
            return false;
        }
        
        /// <summary>
        /// True when every script between the two versions is in the silent list.
        /// </summary>
        public static bool IsSilentUpgrade(string from_ver, string to_ver)
        {
            foreach (var s in dbversions)
            {
                if (string.Compare(s, from_ver) <= 0) continue;
                if (string.Compare(s, to_ver) > 0) break;
                if (!dbversions_silentupgrade.Contains(s)) return false;
            }
            return true;
        }

        public static void ShowError(Exception e)
        {
            Form_Error.ShowException(Form_Main.MyInstance, e
                , "Datu bāzes aktualizācija neizdevās.");
        }


        /// <summary>
        /// Text of an embedded upgrade script (resource KlonsF.SQL.&lt;name&gt;.txt).
        /// </summary>
        public static string GetSQL(string sqlfilename)
        {
            Assembly _assembly;
            StreamReader _textStreamReader;

            string resname = "KlonsF.SQL." + sqlfilename + ".txt";

            _assembly = Assembly.GetExecutingAssembly();
            _textStreamReader = new StreamReader(
                _assembly.GetManifestResourceStream(resname));

            string sql = _textStreamReader.ReadToEnd();
            return sql;
        }


        /// <summary>Runs every upgrade script with from_ver &lt; version &lt;= to_ver, oldest first; stops at the first failure.</summary>
        public static bool UpgradeThis(string from_ver, string to_ver)
        {
            try
            {
                foreach (var s in dbversions)
                {
                    if (string.Compare(s, from_ver) <= 0) continue;
                    if (string.Compare(s, to_ver) > 0) break;

                    if (!UpgradeThisA(s))
                    {
                        ShowError(null);
                        return false;
                    }
                }
                return true;
            }
            catch (Exception e)
            {
                ShowError(e);
                return false;
            }
        }

        public static bool UpgradeThisA(string to_ver)
        {
            return UpgradeThis("SQLV" + to_ver);
        }

        /// <summary>
        /// Executes one embedded script statement by statement over the finance Params adapter's connection.
        /// FbScript handles SET TERM blocks; statements are executed and committed one by one, so a failure in the middle
        /// leaves the earlier statements applied and the version unchanged (see ISSUES.md #SYS-5).
        /// </summary>
        public static bool UpgradeThis(string sqlfilename)
        {
            string sql = GetSQL(sqlfilename);

            FbConnection conn = DataSetHelper.GetFbConnection(KlonsData.St.KlonsFTableAdapterManager.ParamsTableAdapter);
            if (conn == null) return false;

            FbScript script = new FbScript(sql);
            script.Parse();

            FbBatchExecution fbe = new FbBatchExecution(conn);

            foreach (var cmd in script.Results) 
            {
                fbe.Statements.Add(cmd);
            }

            fbe.Execute();

            return true;
        }

    }
}
