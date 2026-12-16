using System;
using System.Data;
using System.Data.Common;
using System.IO;
using KlonsF.DataSets;
using KlonsFAdapters = KlonsF.DataSets.klonsDataSetTableAdapters;
using KlonsFRepAdapters = KlonsF.DataSets.klonsRepDataSetTableAdapters;
using KlonsMAdapters = KlonsF.DataSets.KlonsMDataSetTableAdapters;
using KlonsMRepAdapters = KlonsF.DataSets.KlonsMRepDataSetTableAdapters;
using KlonsPAdapters = KlonsF.DataSets.KlonsPDataSetTableAdapters;
using KlonsPRepAdapters = KlonsF.DataSets.KlonsPRepDataSetTableAdapters;
using KlonsAAdapters = KlonsF.DataSets.KlonsADataSetTableAdapters;
using KlonsARepAdapters = KlonsF.DataSets.KlonsARepDataSetTableAdapters;
using KlonsLIB.Data;
using KlonsLIB.Forms;
using KlonsLIB.Misc;
using FirebirdSql.Data.FirebirdClient;
using System.Collections.Generic;
using KlonsF.ClassesChat;

namespace KlonsF.Classes
{
    /// <summary>
    /// Process-wide application context (singleton, <see cref="St"/>) and the single gateway to the database.
    /// <para>
    /// Owns one <see cref="DataSetHelper"/> per typed DataSet – finance (klonsDataSet), salary (KlonsA),
    /// fixed assets (KlonsP), warehouse (KlonsM) and a report DataSet for each (…Rep). All of them share one
    /// Firebird connection string, built from a <see cref="MasterList"/> template when the user picks a
    /// company database at start-up (<see cref="ConnectTo"/>).
    /// </para>
    /// <para>
    /// Also holds local <see cref="Settings"/> (Config/Settings.xml), per-user <see cref="Params"/> (PARAMS
    /// table), report helpers and the support-chat client. Module data is loaded lazily by each module's
    /// DataLoader; finance code lists are loaded right after login (<see cref="FillBaseTables"/>).
    /// </para>
    /// </summary>
    public class KlonsData: KlonsDataModule, IDisposable
    {
        private static KlonsData _KlonsData = null;

        private DataSetHelper _klonsFDataSetHelper = null;
        private DataSetHelper _klonsFRepDataSetHelper = null;
        private DataSetHelper _klonsMDataSetHelper = null;
        private DataSetHelper _klonsMRepDataSetHelper = null;
        private DataSetHelper _klonsPDataSetHelper = null;
        private DataSetHelper _klonsPRepDataSetHelper = null;
        private DataSetHelper _klonsADataSetHelper = null;
        private DataSetHelper _klonsARepDataSetHelper = null;

        // Version is the *database schema* version this build expects; it is compared as a string with
        // PARAMS.version (USR='SYSTEM') by UpgradeHelper, so it must stay three digits, zero-padded.
        // VersionStr is the user-visible release name.
        public string Version = "055";
        public string VersionStr = "2026.12.#3";

        public readonly string SettingsFileName = GetBasePath() + "\\Config\\Settings.xml";
        public readonly string MasterListFileName = GetBasePath() + "\\Config\\MasterList.xml";
        public readonly string EInvoiceManagerConfigFileName = GetBasePath() + "\\Config\\EInvoiceManagerConfig.xml";
        public readonly string FolderForXMLReports = GetBasePath() + "\\XMLReports";
        private readonly string FolderForDBBackUp = GetBasePath() + "\\DB-backup";
        public readonly string FolderForFbEmbed25 = GetBasePath() + "\\FbEmbed25" + (Environment.Is64BitProcess ? "x64" : "");
        public readonly string FolderForFbEmbed4 = GetBasePath() + "\\FbEmbed4" + (Environment.Is64BitProcess ? "x64" : "");
        public readonly string ChatDataFileName = GetBasePath() + "\\Config\\Chat.xml";

        public KlonsSettings Settings = new KlonsSettings();
        public MasterList MasterList { get; private set; }
        public MasterEntry CurrentDBTag { get; private set;}

        private KlonsParams _Params = null;
        public ReportHelperF ReportHelperF { get; private set; }
        public ReportHelperA ReportHelperA { get; private set; }
        public ChatApi ChatApi { get; private set; }

        private string _currentUserName = "";
        public Form_Main MyMainForm { get { return Form_Main.MyInstance as Form_Main; } }

        public KlonsParams Params => _Params;
        public static int VersionRef(int ver) => ver;
        /// <summary>
        /// <para>Current salary calculation version (A_SALARY_SHEETS_R.CALC_VER). New sheet rows get it, and so does every
        /// (re)calculation (owner: a changed result can be restored from the row history); report mode uses the row's
        /// stored version, so a report of an older row shows its own rules. Code that depends on the version marks it with
        /// VersionRef(n), so it can be found from VersionRef's callers. Code that has no salary row to read the version
        /// from uses this one.</para>
        /// <para>3: sick pay (weekday holidays don't count; a leave from the previous month continues from its work days);
        /// a weekday holiday in sick leave A keeps the holiday code in the timesheet.</para>
        /// </summary>
        public const int CalcVersion = 3;
        public float SalaryCalcHistoryInterval = 1.0f;  // days: minimum age of the last A_SALARY_SHEETS_R_HIST snapshot before a recalculated salary row is snapshotted again

        public ErrorList ErrorInfoList { get; } = new ErrorList();

        private KlonsData()
        {
            _KlonsData = this;
            CurrentDBTag = null;

            LoadSettings();
            LoadMasterList();

            if (Settings.MasterEntry.Name != "")
            {
                var me = MasterList.GetMasterEntryByName(Settings.MasterEntry.Name);
                if (me != null)
                {
                    Settings.MasterEntry.CopyFrom(me);
                }
            }

            _Params = new KlonsParams();
            
            ReportHelperF = new ReportHelperF();
            ReportHelperA = new ReportHelperA();

            ChatApi = new ChatApi();

            MakeDataSetHelpwers();
        }

        /// <summary>
        /// Creates (or re-creates, on every reconnect) the eight DataSet helpers. The helper instantiates the
        /// generated TableAdapterManager and QueriesTableAdapter by reflection; "ConnectionString1" is the
        /// design-time connection name in the .xsd files and is overridden in <see cref="ConnectTo"/>.
        /// Report DataSets have no QueriesTableAdapter when all their queries live on table adapters.
        /// </summary>
        private void MakeDataSetHelpwers()
        {
            var setting = Klons2.GetSettings.Settings;

            _klonsFDataSetHelper = new DataSetHelper(
                typeof(klonsDataSet),
                typeof(KlonsFAdapters.TableAdapterManager),
                typeof(KlonsFAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsData"] = _klonsFDataSetHelper;

            _klonsFRepDataSetHelper = new DataSetHelper(
                typeof(klonsRepDataSet),
                typeof(KlonsFRepAdapters.TableAdapterManager),
                null,
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsRep"] = _klonsFRepDataSetHelper;


            _klonsMDataSetHelper = new DataSetHelper(
                typeof(KlonsMDataSet),
                typeof(KlonsMAdapters.TableAdapterManager),
                typeof(KlonsMAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsMData"] = _klonsMDataSetHelper;

            _klonsMRepDataSetHelper = new DataSetHelper(
                typeof(KlonsMRepDataSet),
                typeof(KlonsMRepAdapters.TableAdapterManager),
                typeof(KlonsMRepAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsMRep"] = _klonsMRepDataSetHelper;


            _klonsPDataSetHelper = new DataSetHelper(
                typeof(KlonsPDataSet),
                typeof(KlonsPAdapters.TableAdapterManager),
                typeof(KlonsPAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsPData"] = _klonsPDataSetHelper;

            _klonsPRepDataSetHelper = new DataSetHelper(
                typeof(KlonsPRepDataSet),
                typeof(KlonsPRepAdapters.TableAdapterManager),
                null,
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsPRep"] = _klonsPRepDataSetHelper;


            _klonsADataSetHelper = new DataSetHelper(
                typeof(KlonsADataSet),
                typeof(KlonsAAdapters.TableAdapterManager),
                typeof(KlonsAAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsAData"] = _klonsADataSetHelper;

            _klonsARepDataSetHelper = new DataSetHelper(
                typeof(KlonsARepDataSet),
                typeof(KlonsARepAdapters.TableAdapterManager),
                typeof(KlonsARepAdapters.QueriesTableAdapter),
                "ConnectionString1",
                setting);

            _dataSetHelpers["KlonsARep"] = _klonsARepDataSetHelper;
        }

        /// <summary>
        /// Opens the company database described by <paramref name="me"/> for all modules.
        /// <para>
        /// The connection string comes from the MasterList template named in <c>me.ConnStr</c>; placeholders are
        /// {0} = database file path, {1} = user, {2} = password. An embedded server (fbembed/fbclient) needs the
        /// file to exist locally. Every DataSet helper is pointed at the same string and the finance Users adapter
        /// connection is opened first – its StateChange handler pushes the application user name into the
        /// Firebird session context, which the audit-log procedures read.
        /// </para>
        /// <para>Before switching away from an already open database the current user's parameters are saved.</para>
        /// </summary>
        /// <exception cref="Exception">Invalid connection data or missing database file.</exception>
        public bool ConnectTo(MasterEntry me, string username, string userpsw)
        {
            string filename = GetFileName(me);

            if (CurrentDBTag != null)
            {
                try
                {
                    Params.Save();
                    if (KlonsFTableAdapterManager?.TUsersTableAdapter?.Connection != null)
                        KlonsFTableAdapterManager.TUsersTableAdapter.Connection.StateChange -= Connection_StateChange;
                }
                catch (Exception) { }
            }

            MakeDataSetHelpwers();

            string newconnstr = MasterList.GetTemplateByName(me.ConnStr);
            // No template with that name: fall back to a local-server connection string.
            // see ISSUES.md #SYS-3 – hard-coded developer credentials, and the typed user/password are ignored here.
            if (string.IsNullOrEmpty(newconnstr))
            {
                newconnstr = "character set=UTF8;" +
                    "data source=localhost;" +
                    @"initial catalog={0};" +
                    "user id=aivars;" +
                    "password=parole";
            }

            if (userpsw.IsNOE()) userpsw = "null";
            newconnstr = string.Format(newconnstr, filename, username, userpsw);
            var s1 = CheckConnectionString(newconnstr);
            if (s1 == null)
                throw new Exception($"Nekorekti pieslēguma dati:\n{newconnstr}");
            newconnstr = s1;

            var csb = new FbConnectionStringBuilder(newconnstr);
            if (csb.ServerType == FbServerType.Embedded && !File.Exists(filename))
            {
                throw new Exception($"Nav faila: [{filename}]");
            }

            _currentUserName = username;

            _klonsFDataSetHelper.ConnectTo(newconnstr);
            _klonsFRepDataSetHelper.ConnectTo(newconnstr);
            _klonsMDataSetHelper.ConnectTo(newconnstr);
            _klonsMRepDataSetHelper.ConnectTo(newconnstr);
            _klonsPDataSetHelper.ConnectTo(newconnstr);
            _klonsPRepDataSetHelper.ConnectTo(newconnstr);
            _klonsADataSetHelper.ConnectTo(newconnstr);
            _klonsARepDataSetHelper.ConnectTo(newconnstr);

            KlonsFTableAdapterManager.TUsersTableAdapter.Connection.StateChange += Connection_StateChange;
            KlonsFTableAdapterManager.TUsersTableAdapter.Connection.Open();

            CurrentDBTag = new MasterEntry(me);

            KlonsA.Classes.DataLoader.ResetState();

            return true;
        }

        /// <summary>
        /// Same connection-string construction as <see cref="ConnectTo"/> but without connecting and without a
        /// fallback template. Used by the login pre-check (GectSomeDbSysData).
        /// </summary>
        public string GetConnectionString(MasterEntry me, string username, string userpsw)
        {
            if (username.IsNOE())
                throw new Exception($"Nav norādīts lietotāja vārds.");
            string filename = GetFileName(me);

            string newconnstr = MasterList.GetTemplateByName(me.ConnStr);
            if (string.IsNullOrEmpty(newconnstr))
            {
                throw new Exception($"Nav atrasti pieslēguma parametri: [{me.ConnStr}]");
            }

            if (userpsw.IsNOE()) userpsw = "null";
            newconnstr = string.Format(newconnstr, filename, username, userpsw);
            var s1 = CheckConnectionString(newconnstr);
            if (s1 == null)
                throw new Exception($"Nekorekti pieslēguma dati:\n{newconnstr}");
            newconnstr = s1;

            var csb = new FbConnectionStringBuilder(newconnstr);
            if (csb.ServerType == FbServerType.Embedded && !File.Exists(filename))
            {
                throw new Exception($"Nav faila: [{filename}]");
            }

            return newconnstr;
        }

        /// <summary>
        /// Login pre-check on a separate, non-pooled connection, done <i>before</i> the DataSets are connected:
        /// returns the user's type from SP_SYS_CHECK_USER ('X' = unknown user or wrong password) and the database
        /// schema version from PARAMS. The caller uses the version to decide whether to back up the file before
        /// an upgrade runs.
        /// </summary>
        public void GectSomeDbSysData(MasterEntry me, string username, string userpsw,
            out string usertp, out string dbver)
        {
            var constr = GetConnectionString(me, username, userpsw);
            var csb = new FbConnectionStringBuilder(constr);
            csb.Pooling = false;
            constr = csb.ToString();
            using (var con = new FbConnection(constr))
            {
                con.Open();
                using (var cm = new FbCommand())
                {
                    cm.Connection = con;
                    // Parameters, not interpolation: a quote in the name or password must not break or alter the SQL.
                    // An empty password is passed as NULL (the procedure matches it against USERS.PSW IS NULL).
                    cm.CommandText = "execute procedure SP_SYS_CHECK_USER @usr, @psw";
                    cm.Parameters.AddWithValue("@usr", username);
                    cm.Parameters.AddWithValue("@psw", userpsw.IsNOE() ? (object)DBNull.Value : userpsw);
                    var ret = cm.ExecuteScalar();
                    usertp = ret == DBNull.Value ? null : (string)ret;
                    cm.Parameters.Clear();
                    cm.CommandText = $"select pvalue from params where pname = 'version' and usr = 'SYSTEM'";
                    ret = cm.ExecuteScalar();
                    dbver = ret == DBNull.Value ? null : (string)ret;
                }
                con.Close();
            }
        }

        /// <summary>
        /// Full path of the company database file. An empty <c>me.Path</c> means the default DB folder; '@' in a
        /// path is a placeholder for that default folder, so MasterList entries stay valid when the program
        /// folder moves.
        /// </summary>
        public string GetFileName(MasterEntry me)
        {
            string filename;
            if (string.IsNullOrEmpty(me.Path))
            {
                filename = GetBaseDBPath();
            }
            else
            {
                filename = me.Path;
                filename = filename.Replace("@", GetBaseDBPath());
            }
            filename = Path.Combine(filename, me.FileName);
            return filename;
        }

        /// <summary>
        /// Validates a connection string and redirects a bare client library name to the Firebird build shipped
        /// with the program: fbembed.dll → FbEmbed25[x64] (Firebird 2.5 embedded, used for old databases),
        /// fbclient.dll → FbEmbed4[x64] (Firebird 4). Returns null if the string cannot be parsed.
        /// </summary>
        public string CheckConnectionString(string constr)
        {
            try
            {
                var csb = new FbConnectionStringBuilder(constr);
                if (csb.ClientLibrary == "fbembed.dll")
                {
                    csb.ClientLibrary = $"{FolderForFbEmbed25}\\fbembed.dll";
                }
                else if(csb.ClientLibrary == "fbclient.dll")
                {
                    csb.ClientLibrary = $"{FolderForFbEmbed4}\\fbclient.dll";
                }
                return csb.ToString();
            }
            catch (Exception ex)
            {
                return null;
            }
        }

        // Firebird session context is per attachment, so the application user name must be set again every
        // time the (pooled) connection is physically opened. SP_F_SET_USERNAME stores it under
        // USER_SESSION.UserName; the *_LOG procedures use it as the author of logged changes.
        private void Connection_StateChange(object sender, StateChangeEventArgs e)
        {
            //Debug.Print("Connection_StateChange to:" + e.CurrentState);
            if (e.CurrentState == ConnectionState.Open)
            {
                if (KlonsFQueriesTableAdapter != null)
                    KlonsFQueriesTableAdapter.SP_SET_USERNAME(CurrentUserName);
            }
        }

        /// <summary>The single instance, created on first use (loads settings and the MasterList).</summary>
        public new static KlonsData St
        {
            get
            {
                if (_KlonsData == null)
                {
                    _KlonsData = new KlonsData();
                    _KlonsDataModule = _KlonsData;
                }
                return _KlonsData;
            }
        }

        // Disposes the current instance (if any) and creates a fresh one. Currently not called.
        public static void ResetInstance()
        {
            if (_KlonsData != null)
            {
                _KlonsData.Dispose();
                _KlonsData = null;
            }
            _KlonsData = new KlonsData();
            _KlonsDataModule = _KlonsData;
        }


        // Typed DataSets per module (F finance, M warehouse, P fixed assets, A salary; …Rep = report results). The
        // helpers are re-created on every ConnectTo, so do not keep references to these across a database switch.
        public klonsDataSet DataSetKlonsF => _klonsFDataSetHelper.DataSet as klonsDataSet;
        public klonsRepDataSet DataSetKlonsFRep => _klonsFRepDataSetHelper.DataSet as klonsRepDataSet;
        public KlonsMDataSet DataSetKlonsM => _klonsMDataSetHelper.DataSet as KlonsMDataSet;
        public KlonsMRepDataSet DataSetKlonsMRep => _klonsMRepDataSetHelper.DataSet as KlonsMRepDataSet;
        public KlonsPDataSet DataSetKlonsP => _klonsPDataSetHelper.DataSet as KlonsPDataSet;
        public KlonsPRepDataSet DataSetKlonsPRep => _klonsPRepDataSetHelper.DataSet as KlonsPRepDataSet;
        public KlonsADataSet DataSetKlonsA => _klonsADataSetHelper.DataSet as KlonsADataSet;
        public KlonsARepDataSet DataSetKlonsARep => _klonsARepDataSetHelper.DataSet as KlonsARepDataSet;

        // Generated adapter managers (UpdateAll over a DataSet) and Queries adapters (stored procedures, generators).
        public KlonsFAdapters.TableAdapterManager KlonsFTableAdapterManager
            => _klonsFDataSetHelper.TableAdapterManager as KlonsFAdapters.TableAdapterManager;
        public KlonsFAdapters.QueriesTableAdapter KlonsFQueriesTableAdapter
            => _klonsFDataSetHelper.QueriesTableAdapter as KlonsFAdapters.QueriesTableAdapter; 
        public KlonsFRepAdapters.TableAdapterManager KlonsFRepTableAdapterManager
            => _klonsFRepDataSetHelper.TableAdapterManager as KlonsFRepAdapters.TableAdapterManager; 
        
        public KlonsMAdapters.TableAdapterManager KlonsMTableAdapterManager
            => _klonsMDataSetHelper.TableAdapterManager as KlonsMAdapters.TableAdapterManager; 
        public KlonsMAdapters.QueriesTableAdapter KlonsMQueriesTableAdapter
            => _klonsMDataSetHelper.QueriesTableAdapter as KlonsMAdapters.QueriesTableAdapter;
        public KlonsMRepAdapters.TableAdapterManager KlonsMRepTableAdapterManager
            => _klonsMRepDataSetHelper.TableAdapterManager as KlonsMRepAdapters.TableAdapterManager; 
        public KlonsMRepAdapters.QueriesTableAdapter KlonsMRepQueriesTableAdapter
            => _klonsMRepDataSetHelper.QueriesTableAdapter as KlonsMRepAdapters.QueriesTableAdapter;

        public KlonsPAdapters.TableAdapterManager KlonsPTableAdapterManager
            => _klonsPDataSetHelper.TableAdapterManager as KlonsPAdapters.TableAdapterManager;
        public KlonsPAdapters.QueriesTableAdapter KlonsPQueriesTableAdapter
            => _klonsPDataSetHelper.QueriesTableAdapter as KlonsPAdapters.QueriesTableAdapter;

        public KlonsAAdapters.TableAdapterManager KlonsATableAdapterManager
            => _klonsADataSetHelper.TableAdapterManager as KlonsAAdapters.TableAdapterManager;
        public KlonsAAdapters.QueriesTableAdapter KlonsAQueriesTableAdapter
            => _klonsADataSetHelper.QueriesTableAdapter as KlonsAAdapters.QueriesTableAdapter;
        public KlonsARepAdapters.TableAdapterManager KlonsARepTableAdapterManager
            => _klonsARepDataSetHelper.TableAdapterManager as KlonsARepAdapters.TableAdapterManager;
        public KlonsARepAdapters.QueriesTableAdapter KlonsARepQueriesTableAdapter
            => _klonsARepDataSetHelper.QueriesTableAdapter as KlonsARepAdapters.QueriesTableAdapter;

        public string CurrentUserName => _currentUserName;

        /// <summary>Application user shown in ZU columns and pushed into the session context for the audit log.</summary>
        public void SetCurrentUserName(string username)
        {
            _currentUserName = username;
        }

        /// <summary>
        /// True if the entry's connection template uses the embedded server. Then the USERS password is the only
        /// login check (the data itself is protected only by access to the files, owner). With a server connection
        /// the Firebird login (template placeholders {1}/{2}) authenticates the user, and USERS only gives the type.
        /// A missing or unparsable template counts as a server connection.
        /// </summary>
        public bool IsEmbeddedServer(MasterEntry me)
        {
            string template = MasterList.GetTemplateByName(me.ConnStr);
            if (string.IsNullOrEmpty(template)) return false;
            try
            {
                var csb = new FbConnectionStringBuilder(string.Format(template, "x", "x", "x"));
                return csb.ServerType == FbServerType.Embedded;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>True if the user has a USERS row (server connections: the password was checked by Firebird).</summary>
        public bool UserExists(string username)
        {
            return DataSetKlonsF.TUsers.FindBynm(username) != null;
        }

        /// <summary>
        /// Application-level password check against the USERS row (loaded into <c>TUsers</c>). A user without
        /// a stored password accepts any input. Passwords are stored in plain text: not a security measure with the
        /// embedded server, by design (ISSUES.md #SYS-4). Used for embedded connections only (Form_StartUp).
        /// </summary>
        public bool TestUserPassword(string username, string password)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return false;
            if (string.IsNullOrEmpty(r.psw)) return true;
            if (password == null) return false;
            return r.psw == password;
        }
        /// <summary>Writes a new (plain-text, see #SYS-4) password to USERS at once.</summary>
        public bool ChangeUserPassword(string username, string password)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return false;
            r.psw = password;
            KlonsFTableAdapterManager.TUsersTableAdapter.Update(r);
            return true;
        }
        /// <summary>User type code from USERS.TP; null if not set.</summary>
        public string GetUserGroup(string username)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return null;
            if (string.IsNullOrEmpty(r.tp)) return null;
            return r.tp;
        }

        // Adapter look-ups by DataSet table name (null if the table has no adapter); callers cast to the generated type.
        public DbDataAdapter GetKlonsFSqlDataAdapter(string tablename)
        {
            return _klonsFDataSetHelper.GetSqlDataAdapter(tablename);
        }

        public object GetKlonsFAdapter(string tablename)
        {
            return _klonsFDataSetHelper.GetDataAdapter(tablename);
        }

        public object GetKlonsFRepAdapter(string tablename)
        {
            return _klonsFRepDataSetHelper.GetDataAdapter(tablename);
        }

        public object GetKlonsMAdapter(string tablename)
        {
            return _klonsMDataSetHelper.GetDataAdapter(tablename);
        }
        public object GetKlonsMRepAdapter(string tablename)
        {
            return _klonsMRepDataSetHelper.GetDataAdapter(tablename);
        }


        public object GetKlonsAAdapter(string tablename)
        {
            return _klonsADataSetHelper.GetDataAdapter(tablename);
        }
        public object GetKlonsAAdapter(DataTable table)
        {
            return _klonsADataSetHelper.GetDataAdapter(table.TableName);
        }

        public object GetKlonsARepAdapter(string tablename)
        {
            return _klonsARepDataSetHelper.GetDataAdapter(tablename);
        }
        public object GetKlonsARepAdapter(DataTable table)
        {
            return _klonsARepDataSetHelper.GetDataAdapter(table.TableName);
        }

        /// <summary>Minimal set-up used during login: only the USERS table is needed to verify the password.</summary>
        public void SetUpTableManagerForUsersTable()
        {
            _klonsFDataSetHelper.CreateAdapterForTable("TUsers");
            KlonsFTableAdapterManager.TUsersTableAdapter.Fill(DataSetKlonsF.TUsers);
        }

        /// <summary>
        /// Creates all table adapters after login. Master-data tables keep ClearBeforeFill = false so several
        /// partial fills can be merged into one DataTable; report tables always clear. Finance documents and
        /// postings (OPSd/OPS) are replaced on every fill because the journal is loaded by filter, not as a whole.
        /// </summary>
        public void SetUpTableManager()
        {
            _klonsFDataSetHelper.SetUpTableManager();
            _klonsFDataSetHelper.SetClearBeforeFillForAll(false);
            _klonsFRepDataSetHelper.SetClearBeforeFillForAll(true);

            _klonsMDataSetHelper.SetUpTableManager();
            _klonsMDataSetHelper.SetClearBeforeFillForAll(false);
            _klonsMRepDataSetHelper.SetClearBeforeFillForAll(true);

            _klonsPDataSetHelper.SetUpTableManager();
            _klonsPDataSetHelper.SetClearBeforeFillForAll(false);
            _klonsPRepDataSetHelper.SetClearBeforeFillForAll(true);

            _klonsADataSetHelper.SetUpTableManager();
            _klonsADataSetHelper.SetClearBeforeFillForAll(false);
            _klonsARepDataSetHelper.SetClearBeforeFillForAll(true);

            KlonsFTableAdapterManager.OPSTableAdapter.ClearBeforeFill = true;
            KlonsFTableAdapterManager.OPSdTableAdapter.ClearBeforeFill = true;
        }

        /// <summary>Loads the user's PARAMS rows (filters, report parameters, correction rules).</summary>
        public void FillParamsForUser(string username)
        {
            Params.FillForUser(username);
        }

        /// <summary>
        /// Loads the finance master data (chart of accounts, posting dimensions, VAT codes, partners, document
        /// types, opening balances, …) right after login, on every database open. Other modules load lazily.
        /// </summary>
        public void FillBaseTables()
        {
            ClassesF.DataLoader.LoadSomeData();
        }

        /// <summary>Fills one finance table with its default query; returns the row count.</summary>
        public int FillKlonsFTable(string tablename)
        {
            return _klonsFDataSetHelper.FillTable(tablename);
        }

        /// <summary>Program folder; Config, DB, XMLReports and the Firebird runtimes are below it.</summary>
        public static string GetBasePath()
        {
            var s = Utils.GetMyFolderX();
            return s;
        }

        /// <summary>Default database folder (Settings.BaseDBPathX, relative to the program folder).</summary>
        public string GetBaseDBPath()
        {
            return Path.Combine(GetBasePath(), Settings.BaseDBPathX);
        }

        /// <summary>Backup folder from the settings; empty or "DB-backup" means the DB-backup folder under the program.</summary>
        public string GetBackUpFolder()
        {
            string backupfolder = Settings.BackUpFolder;
            if (backupfolder.IsNOE() || backupfolder == "DB-backup")
                backupfolder = FolderForDBBackUp;
            return backupfolder;
        }

        public string GetManualsPath()
        {
            return Path.Combine(GetBasePath(), "Apraksts");
        }

        /// <summary>New company database with the next free klons_NN.fdb name and the default connection template.</summary>
        public void CreateNewDB(string name, string descr)
        {
            MasterEntry me = new MasterEntry();
            me.Name = name;
            me.Descr = descr;
            me.ConnStr = Settings.BaseConnStr;
            string path = GetBaseDBPath();
            me.FileName = Utils.GetNextFile(path, "klons_", "fdb");
            me.FileName = Utils.GetFileNameFromURL(me.FileName);
            CreateNewDB(me);
        }
        /// <summary>
        /// Creates a company database by copying the empty template DB/base/Klons_00.fdb (schema + seed code
        /// lists) to a new klons_NN.fdb and registers it in the MasterList (caller saves the list).
        /// </summary>
        public void CreateNewDB(MasterEntry me)
        {
            MasterList.ConnectionList.Add(me);
            string path = GetBaseDBPath();
            string fnmbase = path + "\\base\\Klons_00.fdb";
            string fnmnew = path + "\\" + me.FileName;
            if (!File.Exists(fnmbase))
            {
                throw new Exception("Fails [" + fnmbase + "] netika atrasts.");
            }
            File.Copy(fnmbase, fnmnew);
            return;
        }


        /// <summary>True if any editable salary table has unsaved changes (used before reload/close prompts).</summary>
        public bool KlonsDataHasChangesA()
        {
            var ds = DataSetKlonsA;
            return DataSetHelper.HasChanges(new DataTable[] {
                ds.SALARY_SHEETS,
                ds.SALARY_SHEETS_R,
                ds.TIMESHEET,
                ds.TIMESHEET_LISTS,
                ds.TIMESHEET_LISTS_R,
                ds.PERSONS,
                ds.PERSONS_R,
                ds.PERSONS_FIZ,
                ds.PAYLISTS,
                ds.PAYLISTS_R,
                ds.FP_PAYLISTS,
                ds.FP_PAYLISTS_R,
                ds.EVENTS,
                ds.POSITIONS,
                ds.POSITIONS_R});
        }

        /// <summary>
        /// Commercial rounding (half away from zero: 0.005 → 0.01), the convention for money in Latvian
        /// accounting and tax forms; .NET's default would be banker's rounding. Prefer the decimal overload for
        /// amounts – on double, values such as 2.675 are not exactly representable and may round down.
        /// </summary>
        public static double RoundA(double d, int k)
        {
            return Math.Round(d, k, MidpointRounding.AwayFromZero);
        }

        public static decimal RoundA(decimal d, int k)
        {
            return Math.Round(d, k, MidpointRounding.AwayFromZero);
            /*
                if (KlonsData.St.Params.RoundUp)
                    return Math.Round(d, k, MidpointRounding.AwayFromZero);
                else
                    return Math.Round(d, k);
            */
        }

        /// <summary>Reads Config/Settings.xml and applies the colour theme.</summary>
        public void LoadSettings()
        {
            Settings = KlonsSettings.LoadSettings(SettingsFileName);
            KlonsLIB.MyData.Settings = Settings;
            ColorThemeHelper.MyToolStripRenderer.SetColorTheme(Settings.ColorTheme);
        }

        public void SaveSettings()
        {
            Settings.SaveSettings(SettingsFileName);
        }

        public void LoadMasterList()
        {
            MasterList = Classes.MasterList.LoadList(MasterListFileName);
        }

        public void SaveMasterList()
        {
            MasterList.SaveList(MasterListFileName);
        }

        private bool IsDisposed = false; // To detect redundant calls

        /// <summary>Detaches the session-context handler and forgets the singleton (connections are not closed here).</summary>
        public void Dispose()
        {
            if (KlonsFTableAdapterManager?.TUsersTableAdapter?.Connection != null)
                KlonsFTableAdapterManager.TUsersTableAdapter.Connection.StateChange -= Connection_StateChange;
            _KlonsData = null;
            IsDisposed = true;
        }
    }

}
