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

        public string Version = "051";
        public string VersionStr = "2026.12.#1";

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
        public float SalaryCalcHistoryInterval = 1.0f;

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

        public void GectSomeDbSysData(MasterEntry me, string username, string userpsw,
            out string usertp, out string dbver)
        {
            var constr = GetConnectionString(me, username, userpsw);
            var csb = new FbConnectionStringBuilder(constr);
            csb.Pooling = false;
            constr = csb.ToString();
            userpsw = userpsw.IsNOE() ? "null" : $"'{userpsw}'";
            using (var con = new FbConnection(constr))
            {
                con.Open();
                using (var cm = new FbCommand())
                {
                    cm.Connection = con;
                    cm.CommandText = $"execute procedure SP_SYS_CHECK_USER '{username}', {userpsw}";
                    var ret = cm.ExecuteScalar();
                    usertp = ret == DBNull.Value ? null : (string)ret;
                    cm.CommandText = $"select pvalue from params where pname = 'version' and usr = 'SYSTEM'";
                    ret = cm.ExecuteScalar();
                    dbver = ret == DBNull.Value ? null : (string)ret;
                }
                con.Close();
            }
        }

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

        private void Connection_StateChange(object sender, StateChangeEventArgs e)
        {
            //Debug.Print("Connection_StateChange to:" + e.CurrentState);
            if (e.CurrentState == ConnectionState.Open)
            {
                if (KlonsFQueriesTableAdapter != null)
                    KlonsFQueriesTableAdapter.SP_SET_USERNAME(CurrentUserName);
            }
        }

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

        public static void ResetInstance()
        {
            if (_KlonsData == null)
            {
                _KlonsData.Dispose();
                _KlonsData = null;
            }
            _KlonsData = new KlonsData();
            _KlonsDataModule = _KlonsData;
        }


        public klonsDataSet DataSetKlonsF => _klonsFDataSetHelper.DataSet as klonsDataSet;
        public klonsRepDataSet DataSetKlonsFRep => _klonsFRepDataSetHelper.DataSet as klonsRepDataSet;
        public KlonsMDataSet DataSetKlonsM => _klonsMDataSetHelper.DataSet as KlonsMDataSet;
        public KlonsMRepDataSet DataSetKlonsMRep => _klonsMRepDataSetHelper.DataSet as KlonsMRepDataSet;
        public KlonsPDataSet DataSetKlonsP => _klonsPDataSetHelper.DataSet as KlonsPDataSet;
        public KlonsPRepDataSet DataSetKlonsPRep => _klonsPRepDataSetHelper.DataSet as KlonsPRepDataSet;
        public KlonsADataSet DataSetKlonsA => _klonsADataSetHelper.DataSet as KlonsADataSet;
        public KlonsARepDataSet DataSetKlonsARep => _klonsARepDataSetHelper.DataSet as KlonsARepDataSet;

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

        public void SetCurrentUserName(string username)
        {
            _currentUserName = username;
        }

        public bool TestUserPassword(string username, string password)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return false;
            if (string.IsNullOrEmpty(r.psw)) return true;
            if (password == null) return false;
            return r.psw == password;
        }
        public bool ChangeUserPassword(string username, string password)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return false;
            r.psw = password;
            KlonsFTableAdapterManager.TUsersTableAdapter.Update(r);
            return true;
        }
        public string GetUserGroup(string username)
        {
            klonsDataSet.TUsersRow r = DataSetKlonsF.TUsers.FindBynm(username);
            if (r == null) return null;
            if (string.IsNullOrEmpty(r.tp)) return null;
            return r.tp;
        }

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

        public void SetUpTableManagerForUsersTable()
        {
            _klonsFDataSetHelper.CreateAdapterForTable("TUsers");
            KlonsFTableAdapterManager.TUsersTableAdapter.Fill(DataSetKlonsF.TUsers);
        }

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

        public void FillParamsForUser(string username)
        {
            Params.FillForUser(username);
        }

        public void FillBaseTables()
        {
            ClassesF.DataLoader.LoadSomeData();
        }

        public int FillKlonsFTable(string tablename)
        {
            return _klonsFDataSetHelper.FillTable(tablename);
        }

        public static string GetBasePath()
        {
            var s = Utils.GetMyFolderX();
            return s;
        }

        public string GetBaseDBPath()
        {
            return Path.Combine(GetBasePath(), Settings.BaseDBPathX);
        }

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

        public void Dispose()
        {
            if (KlonsFTableAdapterManager?.TUsersTableAdapter?.Connection != null)
                KlonsFTableAdapterManager.TUsersTableAdapter.Connection.StateChange -= Connection_StateChange;
            _KlonsData = null;
            IsDisposed = true;
        }
    }

}
