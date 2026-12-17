using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Management;
using System.Diagnostics;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Storage.Streams;
using System.Reflection;
using System.Threading;
using Microsoft.Win32;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using AutoUpdaterDotNET;
using System.Runtime.Serialization;
using System.Timers;
using System.ServiceProcess;
using File = System.IO.File;
using MethodInvoker = System.Windows.Forms.MethodInvoker;
using System.Text;
using Microsoft.Toolkit.Uwp.Notifications;
using System.IO.Packaging;
using System.Globalization;

namespace BSManager
{
    public enum MsgSeverity
    {
        INFO,
        WARNING,
        ERROR
    }

    public partial class Form1 : Form

    {
        readonly ComponentResourceManager resources = new ComponentResourceManager(typeof(Form1));

        static int bsCount = 0;

        static List<string> bsSerials = new List<string>();
        static List<string> sbsSerials = new List<string>();
        static List<string> pbsSerials = new List<string>();

        static IEnumerable<JToken> bsTokens;

        // Current data format
        static DataFormat _dataFormat = DataFormat.Hex;

        static string _versionInfo;

        static TimeSpan _timeout = TimeSpan.FromSeconds(5);

        static string steamvr_lhjson;
        static string pimax_lhjson;

        static bool slhfound = false;
        static bool plhfound = false;

        private HashSet<Lighthouse> _lighthouses = new HashSet<Lighthouse>();
        private BluetoothLEAdvertisementWatcher watcher;
        private ManagementEventWatcher insertWatcher;
        private ManagementEventWatcher removeWatcher;

        private int _delayCmd = 500;

        private const string v2_ON = "01";
        private const string v2_OFF = "00";

        private readonly Guid v2_powerGuid = Guid.Parse("00001523-1212-efde-1523-785feabcd124");
        private readonly Guid v2_powerCharacteristic = Guid.Parse("00001525-1212-efde-1523-785feabcd124");

        private const string v1_ON = "12 00 00 28 FF FF FF FF 00 00 00 00 00 00 00 00 00 00 00 00";
        private const string v1_OFF = "12 01 00 28 FF FF FF FF 00 00 00 00 00 00 00 00 00 00 00 00";

        private readonly Guid v1_powerGuid = Guid.Parse("0000cb00-0000-1000-8000-00805f9b34fb");
        private readonly Guid v1_powerCharacteristic = Guid.Parse("0000cb01-0000-1000-8000-00805f9b34fb");

        private int _V2DoubleCheckMin = 5;
        private bool V2BaseStations = false;
        private bool V2BaseStationsVive = false;

        public bool HeadSetState = false;

        // Manual control: when not following the HMD the Base Stations are kept in ManualState
        private static bool AutoControl = true;
        private static bool ManualState = false;
        private bool StationsWanted => AutoControl ? HeadSetState : ManualState;

        private static int processingCmdSync = 0;
        private static int processingLHSync = 0;

        private int ProcessLHtimerCycle = 1000;

        public Thread thrUSBDiscovery;
        public Thread thrProcessLH;

        private DateTime LastCmdStamp;
        private LastCmd LastCmdSent;

        System.Timers.Timer ProcessLHtimer = new System.Timers.Timer();

        // Logs go to %LOCALAPPDATA%\BSManager: a relative path resolved to the process working
        // directory, which for an install in Program Files is not writable by a normal user,
        // so no log was ever written there.
        public static readonly string LogDir = GetLogDir();
        private static TextWriterTraceListener traceEx = new TextWriterTraceListener(Path.Combine(LogDir, "BSManager_exceptions.log"), "BSManagerEx");
        private static TextWriterTraceListener traceDbg = new TextWriterTraceListener(Path.Combine(LogDir, "BSManager.log"), "BSManagerDbg");

        private static string GetLogDir()
        {
            foreach (string _dir in new[] {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BSManager"),
                Path.Combine(Path.GetTempPath(), "BSManager") })
            {
                try
                {
                    Directory.CreateDirectory(_dir);
                    return _dir;
                }
                catch (Exception ex)
                {
                    Trace.WriteLine($"[BSMANAGER] Cannot create log folder {_dir}: {ex.Message}");
                }
            }
            return Path.GetTempPath();
        }

        // One bitmap for the "powered on" menu icon: a new one on every status change leaked GDI handles
        private static readonly System.Drawing.Bitmap bsOnBitmap = BSManagerRes.bsmanager_on.ToBitmap();

        private readonly string fnKillList = "BSManager.kill.txt";
        private readonly string fnGraceList = "BSManager.grace.txt";

        private string[] kill_list = new string[] { };
        private string[] graceful_list = new string[] { "vrmonitor", "vrdashboard", "ReviveOverlay", "vrmonitor" };
        private string[] cleanup_pilist = new string[] { "pi_server", "piservice", "pitool" };

        private static bool debugLog = false;
        private static bool ManageRuntime = false;
        private static bool OpenXRSwitch = false;
        private static string RuntimePath = "";
        private static bool LastManage = false;
        private static bool ShowProgressToast = true;
        private static bool SetProgressToast = true;

        protected List<Windows.UI.Notifications.ToastNotification> ptoastNotificationList = new List<Windows.UI.Notifications.ToastNotification>();

        [System.Runtime.InteropServices.DllImportAttribute("user32.dll")]
        public static extern bool PostMessage(IntPtr handleWnd, UInt32 Msg, Int32 wParam, UInt32 lParam);

        const int WM_QUERYENDSESSION = 0x0011,
                  WM_ENDSESSION = 0x0016,
                  WM_TRUE = 0x1,
                  WM_FALSE = 0x0;


        [System.Runtime.InteropServices.DllImportAttribute("user32.dll", EntryPoint = "FindWindowEx")]
        public static extern int FindWindowEx(int hwndParent, int hwndEnfant, int lpClasse, string lpTitre);

        [System.Runtime.InteropServices.DllImportAttribute("user32.dll")]
        static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

        [System.Runtime.InteropServices.DllImportAttribute("user32.dll")]
        public static extern IntPtr FindWindowEx(IntPtr parentWindow, IntPtr previousChildWindow, string windowClass, string windowTitle);

        public Form1()
        {
            LogLine($"[BSMANAGER] FORM INIT ");

            InitializeComponent();

            Application.ApplicationExit += delegate { notifyIcon1.Dispose(); };
        }

        private void Form1_Load(object sender, EventArgs e)
        {

            try
            {
                Trace.AutoFlush = true;

                this.Hide();

                var name = Assembly.GetExecutingAssembly().GetName();
                _versionInfo = string.Format($"{name.Version.Major:0}.{name.Version.Minor:0}.{name.Version.Build:0}");

                LogLine($"[BSMANAGER] STARTED ");
                // CI stamps dev builds with an informational version such as 2.5.4-dev.61; the SDK
                // may append "+<commit>", which is dropped. The numeric _versionInfo stays for the auto-updater.
                string _versionLabel = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? _versionInfo;
                _versionLabel = _versionLabel.Split('+')[0];
                LogLine($"[BSMANAGER] Version: {_versionLabel}");
                OpenXRRuntime.Log = LogLine;

                FindRuntime();

                using (RegistryKey registrySettingsCheck = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {

                    RegistryKey registrySettings;

                    if (registrySettingsCheck == null)
                    {
                        registrySettings = Registry.CurrentUser.CreateSubKey
                            ("SOFTWARE\\ManniX\\BSManager");
                    }

                    registrySettings = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true);

                    if (registrySettings.GetValue("DebugLog") == null)
                    {
                        toolStripDebugLog.Checked = false;
                        debugLog = false;
                        LogLine($"[BSMANAGER] Debug Log disabled");
                    }
                    else
                    {
                        toolStripDebugLog.Checked = true;
                        debugLog = true;
                        LogLine($"[BSMANAGER] Debug Log enabled, log folder: {LogDir}");
                    }

                    if (registrySettings.GetValue("ManageRuntime") == null)
                    {
                        RuntimeToolStripMenuItem.Checked = false;
                        ManageRuntime = false;
                        LogLine($"[BSMANAGER] Manage Runtime disabled");
                    }
                    else
                    {
                        RuntimeToolStripMenuItem.Checked = true;
                        ManageRuntime = true;
                        LogLine($"[BSMANAGER] Manage Runtime enabled");
                    }

                    object manualControl = registrySettings.GetValue("ManualControl");
                    if (manualControl == null)
                    {
                        AutoControl = true;
                        LogLine($"[BSMANAGER] Base Stations follow the HMD");
                    }
                    else
                    {
                        AutoControl = false;
                        ManualState = manualControl.ToString() == "ON";
                        AutoControlToolStripMenuItem.Checked = false;
                        WakeUpNowToolStripMenuItem.Checked = ManualState;
                        StandbyNowToolStripMenuItem.Checked = !ManualState;
                        LogLine($"[BSMANAGER] Base Stations manual control, kept {(ManualState ? "ON" : "OFF")}");
                    }

                    if (registrySettings.GetValue("OpenXRSwitch") == null)
                    {
                        OpenXRToolStripMenuItem.Checked = false;
                        OpenXRSwitch = false;
                        LogLine($"[BSMANAGER] OpenXR runtime switch disabled");
                    }
                    else
                    {
                        OpenXRToolStripMenuItem.Checked = true;
                        OpenXRSwitch = true;
                        LogLine($"[BSMANAGER] OpenXR runtime switch enabled");
                    }

                    if (registrySettings.GetValue("ShowProgressToast") == null)
                    {
                        disableProgressToastToolStripMenuItem.Checked = true;
                        SetProgressToast = false;
                        ShowProgressToast = false;
                        LogLine($"[BSMANAGER] Progress Toast disabled");
                    }
                    else
                    {
                        disableProgressToastToolStripMenuItem.Checked = false;
                        SetProgressToast = true;
                        ShowProgressToast = true;
                        LogLine($"[BSMANAGER] Progress Toast enabled");
                    }
                }

                AutoUpdater.ReportErrors = false;
                AutoUpdater.InstalledVersion = new Version(_versionInfo);
                // Download into %TEMP%: the install folder may not be writable (an "all users" install
                // lives under Program Files), and a failed write there surfaces as
                // "WebException: An exception occurred during a WebClient request".
                // Elevate the zip extractor only when the install folder needs it.
                AutoUpdater.RunUpdateAsAdmin = !IsDirectoryWritable(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName));
                LogLine($"[BSMANAGER] Auto-updater: update runs as admin = {AutoUpdater.RunUpdateAsAdmin}");
                AutoUpdater.Synchronous = true;
                AutoUpdater.ParseUpdateInfoEvent += AutoUpdaterOnParseUpdateInfoEvent;
                AutoUpdater.Start("https://raw.githubusercontent.com/mann1x/BSManager/master/BSManager/AutoUpdaterBSManager.json");

                bSManagerVersionToolStripMenuItem.Text = "BSManager Version " + _versionLabel;

                using (RegistryKey registryStart = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
                {
                    string _curpath = registryStart?.GetValue("BSManager")?.ToString();
                    if (_curpath == null)
                    {
                        toolStripRunAtStartup.Checked = false;
                    }
                    else
                    {
                        if (_curpath != MyExecutableWithPath) registryStart.SetValue("BSManager", MyExecutableWithPath);
                        toolStripRunAtStartup.Checked = true;
                    }
                }

                string [] _glist = null;
                string [] _klist = null;

                _glist = ProcListLoad(fnGraceList, "graceful");
                _klist = ProcListLoad(fnKillList, "immediate");

                if (_glist != null) graceful_list = _glist;
                if (_klist != null) kill_list = _klist;

                _glist = null; _klist = null;

                slhfound = Read_SteamVR_config();
                if (!slhfound)
                {
                    SteamVR_DB_ToolStripMenuItem.Text = "SteamVR DB not found in registry";
                }
                else
                {
                    slhfound = Load_LH_DB("SteamVR" );
                    if (!slhfound) { SteamVR_DB_ToolStripMenuItem.Text = "SteamVR DB file parse error"; }
                    else
                    {
                        SteamVR_DB_ToolStripMenuItem.Text = "Serials:";
                        foreach (string bs in sbsSerials)
                        {
                            SteamVR_LH_ToolStripMenuItem.DropDownItems.Add(bs);
                        }
                    }
                }

                plhfound = Read_Pimax_config();
                if (!plhfound)
                {
                    Pimax_DB_ToolStripMenuItem.Text = "Pimax DB not found";
                }
                else
                {
                    plhfound = Load_LH_DB("Pimax");
                    if (!plhfound) { Pimax_DB_ToolStripMenuItem.Text = "Pimax DB file parse error"; }
                    else
                    {
                        Pimax_DB_ToolStripMenuItem.Text = "Serials:";
                        foreach (string bs in pbsSerials)
                        {
                            Pimax_LH_ToolStripMenuItem.DropDownItems.Add(bs);
                        }
                    }
                }

                WqlEventQuery insertQuery = new WqlEventQuery("SELECT * FROM __InstanceCreationEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_USBHub'");

                insertWatcher = new ManagementEventWatcher(insertQuery);
                insertWatcher.EventArrived += new EventArrivedEventHandler(DeviceInsertedEvent);
                insertWatcher.Start();

                WqlEventQuery removeQuery = new WqlEventQuery("SELECT * FROM __InstanceDeletionEvent WITHIN 2 WHERE TargetInstance ISA 'Win32_USBHub'");
                removeWatcher = new ManagementEventWatcher(removeQuery);
                removeWatcher.EventArrived += new EventArrivedEventHandler(DeviceRemovedEvent);
                removeWatcher.Start();

                watcher = new BluetoothLEAdvertisementWatcher();
                watcher.Received += AdvertisementWatcher_Received;

                thrUSBDiscovery = new Thread(RunUSBDiscovery);
                thrUSBDiscovery.Start();

                thrProcessLH = new Thread(RunProcessLH);

                while (true)
                {
                    if (!thrUSBDiscovery.IsAlive)
                    {
                        LogLine("[LightHouse] Starting LightHouse Thread");
                        thrProcessLH.Start();
                        break;
                    }
                }

                const string scheme = "pack";
                if (!UriParser.IsKnownScheme(scheme))
                {
                    // Reading UriSchemePack registers the pack:// scheme
                    _ = PackUriHelper.UriSchemePack;
                }

                // Listen to notification activation
                ToastNotificationManagerCompat.OnActivated += toastArgs =>
                {
                    // Obtain the arguments from the notification
                    ToastArguments args = ToastArguments.Parse(toastArgs.Argument);
                    // Clear the Toast Progress List
                    if (args["conversationId"] == "9113") ptoastNotificationList.Clear();
                };

            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }

        }

        private void HandleEx(Exception ex)
        {
            try {
                string _msg = ex.Message;
                if (ex.Source != string.Empty && ex.Source != null) _msg = $"{_msg} Source: {ex.Source}";
                new ToastContentBuilder()
                    .AddHeader("6789", "Exception raised", "")
                    .AddText(_msg)
                    .AddText(ex.StackTrace)
                    .Show(toast =>
                    {
                        toast.ExpirationTime = DateTime.Now.AddSeconds(360);
                    });
                LogLine($"{ex}");
                traceEx.WriteLine($"[{DateTime.Now}] {ex}");
                traceEx.Flush();
            }
            catch (Exception e)
            {
                LogLine($"[HANDLEEX] Exception: {e}");
            }

        }
        public static void LogLine(string msg)
        {
            Trace.WriteLine($"{msg}");
            if (debugLog) {
                traceDbg.WriteLine($"[{DateTime.Now}] {msg}");
                traceDbg.Flush();
            }
        }

        public void BalloonMsg(string msg, string header = "BSManager")
        {
            try
            {
                new ToastContentBuilder()
                    .AddText(header)
                    .AddText(msg)
                    .Show(toast =>
                    {
                        toast.ExpirationTime = DateTime.Now.AddSeconds(120);
                    });
                Trace.WriteLine($"{msg}");
                if (debugLog)
                {
                    traceDbg.WriteLine($"[{DateTime.Now}] {msg}");
                    traceDbg.Flush();
                }
            }
            catch (Exception e)
            {
                LogLine($"[BALLOONMSG] Exception: {e}");
            }
        }

        private void timerManageRuntime()
        {
            Task.Delay(TimeSpan.FromMilliseconds(15000))
                .ContinueWith(task => doManageRuntime());
        }

        private IntPtr[] GetProcessWindows(int process)
        {
            IntPtr[] apRet = (new IntPtr[256]);
            int iCount = 0;
            IntPtr pLast = IntPtr.Zero;
            do
            {
                pLast = FindWindowEx(IntPtr.Zero, pLast, null, null);
                int iProcess_;
                GetWindowThreadProcessId(pLast, out iProcess_);
                if (iProcess_ == process) apRet[iCount++] = pLast;
            } while (pLast != IntPtr.Zero);
            System.Array.Resize(ref apRet, iCount);
            return apRet;
        }


        private void doManageRuntime()
        {
            try
            {

                void _pKill(Process _p2kill)
                {
                    try
                    {
                        _p2kill.Kill();
                    }
                    catch (InvalidOperationException)
                    {
                        LogLine($"[Manage Runtime] {_p2kill.ProcessName} has probably already exited");
                    }
                    catch (AggregateException)
                    {
                        LogLine($"[Manage Runtime] {_p2kill.ProcessName} can't be killed: not all processes in the tree can be killed");
                    }
                    catch (NotSupportedException)
                    {
                        LogLine($"[Manage Runtime] {_p2kill.ProcessName} can't be killed: operation not supported");
                    }
                    catch (Win32Exception)
                    {
                        LogLine($"[Manage Runtime] {_p2kill.ProcessName} can't be killed: not enogh privileges or already exiting");
                    }
                }

                void _pClose(Process _p2close)
                {
                    try
                    {
                        _p2close.CloseMainWindow();
                    }
                    catch (InvalidOperationException)
                    {
                        string ProcessName = _p2close.ProcessName;
                        LogLine($"[Manage Runtime] {ProcessName} has probably already exited");
                    }
                }


                void loopKill(string[] procnames, bool graceful)
                {
                    foreach (string procname in procnames)
                    {
                        Process[] ProcsArray = Process.GetProcessesByName(procname);
                        if (ProcsArray.Count() > 0)
                        {
                            foreach (Process Proc2Kill in ProcsArray)
                            {
                                string ProcessName = Proc2Kill.ProcessName;
                                LogLine($"[Manage Runtime] Closing {ProcessName} with PID={Proc2Kill.Id}");
                                if (graceful)
                                {
                                    _pClose(Proc2Kill);
                                }
                                else
                                {
                                    _pKill(Proc2Kill);
                                }
                                for (int i = 0; i < 20; i++)
                                {
                                    if (!Proc2Kill.HasExited)
                                    {
                                        Thread.Sleep(250);
                                        Proc2Kill.Refresh();
                                        Thread.Sleep(250);
                                    }
                                    else
                                    {
                                        break;
                                    }
                                }
                                if (!Proc2Kill.HasExited)
                                {
                                    _pKill(Proc2Kill);
                                    Thread.Sleep(250);
                                    Proc2Kill.Refresh();
                                    Thread.Sleep(250);
                                    if (!Proc2Kill.HasExited)
                                    {
                                        IntPtr[] wnd = GetProcessWindows(Int32.Parse((Proc2Kill.Id).ToString()));
                                        var wm_ret = PostMessage(wnd[0], WM_ENDSESSION, WM_TRUE, 0x80000000);
                                        Thread.Sleep(1000);
                                        if (!Proc2Kill.HasExited)
                                        {
                                            LogLine($"[Manage Runtime] {ProcessName} can't be killed, still running");
                                        }
                                    }
                                    else
                                    {
                                        LogLine($"[Manage Runtime] {ProcessName} killed");
                                        Proc2Kill.Close();
                                        Proc2Kill.Dispose();
                                    }
                                }
                                else
                                {
                                    LogLine($"[Manage Runtime] {ProcessName} killed");
                                    Proc2Kill.Close();
                                    Proc2Kill.Dispose();
                                }
                            }
                        }
                        else
                        {
                            LogLine($"[Manage Runtime] {procname} can't be killed: not found");
                        }
                        ProcsArray = null;
                    }
                }


                if (ManageRuntime) {
                    if (!HeadSetState && LastManage) {

#if DEBUG
                        
                        Process[] localAll = Process.GetProcesses();
                        foreach (Process processo in localAll)
                        {
                            LogLine($"[PROCESSES] Active: {processo.ProcessName} PID={processo.Id}");
                        }
                        
#endif
                        ServiceController sc = new ServiceController("PiServiceLauncher");
                        LogLine($"[Manage Runtime] PiService is currently: {sc.Status}");

                        if ((sc.Status.Equals(ServiceControllerStatus.Running)) ||
                             (sc.Status.Equals(ServiceControllerStatus.StartPending)))
                        {
                            LogLine($"[Manage Runtime] Stopping PiService");
                            sc.Stop();
                            sc.Refresh();
                            LogLine($"[Manage Runtime] PiService is now: {sc.Status}");
                        }

                        loopKill(cleanup_pilist, false);

                        if (graceful_list.Length > 0)
                            loopKill(graceful_list, true);

                        if (kill_list.Length > 0)
                            loopKill(kill_list, false);

                        LastManage = false;

                    }
                    else if (HeadSetState && !LastManage)
                    {
                        Process[] PiToolArray = Process.GetProcessesByName("Pitool");
                        LogLine($"[Manage Runtime] Found {PiToolArray.Count()} PiTool running");

                        if (PiToolArray.Count() == 0)
                        {
                            ProcessStartInfo startInfo = new ProcessStartInfo(RuntimePath + "\\Pitool.exe", "hide");
                            startInfo.WindowStyle = ProcessWindowStyle.Minimized;
                            Process PiTool = Process.Start(startInfo);
                            LogLine($"[Manage Runtime] Started PiTool ({RuntimePath + "\\Pitool.exe"}) with PID={PiTool.Id}");
                        }

                        LastManage = true;
                    }
                }
            }
            catch (Exception e) when (e is Win32Exception || e is FileNotFoundException)
            {
                LogLine($"[Manage Runtime] The following exception was raised: {e}");
            }
        }

        private void USBDiscovery()
        {
            try
            {
                ManagementObjectCollection collection;
                using (var searcher = new ManagementObjectSearcher(@"Select * From Win32_USBHub"))
                    collection = searcher.Get();

                foreach (var device in collection)
                {
                    string did = (string)device.GetPropertyValue("DeviceID");

                    LogLine($"[USB Discovery] DID={did}");

                    CheckHMDOn(did);

                }

                collection.Dispose();

                return;
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        // USB device IDs of the supported headsets; one list for both power on and power off
        private static readonly (string Id, string Name)[] HmdDevices =
        {
            ("VID_0483&PID_0101", "PIMAX HMD"),
            ("VID_2996&PID_0309", "VIVE PRO HMD"),
            ("VID_0BB4&PID_0313", "VIVE COSMOS HMD"),
            ("VID_17E9&PID_6101", "VIVE WIRELESS ADAPTER"),
            // IDs from Monado (vive_common.h, vp2_hid.h) and Valve's steam-devices udev rules
            ("VID_0BB4&PID_2C87", "VIVE HMD"),
            ("VID_0BB4&PID_0342", "VIVE PRO 2 HMD"),
            ("VID_35BD&PID_0101", "BIGSCREEN BEYOND HMD"),
        };

        private static string HmdName(string did)
        {
            foreach (var (id, name) in HmdDevices)
            {
                if (did.Contains(id)) return name;
            }
            return "";
        }

        private void CheckHMDOn(string did)
        {
            try
            {
                string action = "ON";
                string _hmd = HmdName(did);

                if (_hmd.Length > 0)
                {
                    if (SetProgressToast) ShowProgressToast = true;
                    LogLine($"[HMD] ## {_hmd} {action} ");
                    ChangeHMDStrip($" {_hmd} {action} ", true);
                    this.notifyIcon1.Icon = BSManagerRes.bsmanager_on;
                    HeadSetState = true;
                    if (OpenXRSwitch) OpenXRRuntime.SwitchToSteamVR();
                    Task.Delay(TimeSpan.FromMilliseconds(5000))
                        .ContinueWith(task => checkLHState(lh => !lh.PoweredOn, true));
                    LogLine($"[HMD] Runtime {action}: ManageRuntime is {ManageRuntime}");
                    timerManageRuntime();
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void checkLHState(Func<Lighthouse, bool> lighthousePredicate, bool hs_state)
        {
            if (StationsWanted == hs_state) {
                var results = _lighthouses.Where(lighthousePredicate);
                if (results.Any())
                {
                    foreach (Lighthouse lh in _lighthouses)
                    {
                        lh.ResetFailures();
                        lh.ProcessDone = false;
                    }
                }
            }
        }


        private void CheckHMDOff(string did)
        {
            try
            {
                string action = "OFF";
                string _hmd = HmdName(did);

                if (_hmd.Length > 0)
                {
                    if (SetProgressToast) ShowProgressToast = true;
                    LogLine($"[HMD] ## {_hmd} {action} ");
                    ChangeHMDStrip($" {_hmd} {action} ", false);
                    this.notifyIcon1.Icon = BSManagerRes.bsmanager_off;
                    HeadSetState = false;
                    if (OpenXRSwitch) OpenXRRuntime.Restore();
                    Task.Delay(TimeSpan.FromMilliseconds(5000))
                        .ContinueWith(task => checkLHState(lh => lh.PoweredOn, false));
                    LogLine($"[HMD] Runtime {action}: ManageRuntime is {ManageRuntime}");
                    timerManageRuntime();
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }

        }


        private void DeviceInsertedEvent(object sender, EventArrivedEventArgs e)
        {
            try
            {
                ManagementBaseObject instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];

                foreach (var property in instance.Properties)
                {
                    if (property.Name == "PNPDeviceID")
                    {
                        CheckHMDOn(property.Value.ToString());
                    }
                    //LogLine($" INSERTED " + property.Name + " = " + property.Value);
                }
                e.NewEvent.Dispose();
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void DeviceRemovedEvent(object sender, EventArrivedEventArgs e)
        {
            try {
                ManagementBaseObject instance = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                foreach (var property in instance.Properties)
                {
                    if (property.Name == "PNPDeviceID")
                    {
                        CheckHMDOff(property.Value.ToString());
                    }
                    //LogLine($" REMOVED " + property.Name + " = " + property.Value);
                }
                e.NewEvent.Dispose();
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void ProcessLH_ElapsedEventHandler(object sender, ElapsedEventArgs e)
        {
            int sync = Interlocked.CompareExchange(ref processingLHSync, 1, 0);
            if (sync == 0)
            {
                OnProcessLH(sender, e);
                processingLHSync = 0;
            }
        }

        public void ProcessWatcher(bool start)
        {
            if (start)
            {
                if (watcher.Status == BluetoothLEAdvertisementWatcherStatus.Stopped || watcher.Status == BluetoothLEAdvertisementWatcherStatus.Created)
                {
                    ptoastNotificationList.Clear();
                    LogLine($"[LightHouse] Starting BLE Watcher Status: {watcher.Status}");
                    watcher.Start();
                    Thread.Sleep(250);
                    LogLine($"[LightHouse] Started BLE Watcher Status: {watcher.Status}");
                }
            }
            else
            {
                if (watcher.Status == BluetoothLEAdvertisementWatcherStatus.Started && watcher.Status != BluetoothLEAdvertisementWatcherStatus.Stopping)
                {
                    LogLine($"[LightHouse] Stopping BLE Watcher Status: {watcher.Status}");
                    watcher.Stop();
                    Thread.Sleep(250);
                    LogLine($"[LightHouse] Stopped BLE Watcher Status: {watcher.Status}");
                    RemoveProgressToast();
                }
            }
        }

        public void OnProcessLH(object sender, ElapsedEventArgs args)
        {
            try
            {
                bool _done = true;

                if (V2BaseStationsVive  && LastCmdSent == LastCmd.SLEEP && !StationsWanted)
                {
                    TimeSpan _delta = DateTime.Now - LastCmdStamp;

                    //LogLine($"LastCmdSent {LastCmdSent} _delta {_delta}");

                    if (_delta.Minutes >= _V2DoubleCheckMin)
                    {
                        ShowProgressToast = false;
                        foreach (Lighthouse lh in _lighthouses)
                        {
                            lh.ProcessDone = false;
                        }
                    }
                }

                foreach (Lighthouse _lh in _lighthouses)
                {
                    if (_lh.ProcessDone == false) _done = false;
                }

                if (_lighthouses.Count == 0 || _lighthouses.Count < bsCount)
                {
                    ProcessWatcher(true);
                }
                else if (_done)
                {
                    ProcessWatcher(false);
                }
                else
                {
                    ProcessWatcher(true);
                }
                Thread.Sleep(ProcessLHtimerCycle);
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }


        void RunUSBDiscovery()
        {
            USBDiscovery();
        }

        void RunProcessLH()
        {
            ProcessLHtimer.Interval = ProcessLHtimerCycle;
            ProcessLHtimer.Elapsed += new ElapsedEventHandler(ProcessLH_ElapsedEventHandler);
            ProcessLHtimer.Start();
        }

        private static bool IsDirectoryWritable(string dir)
        {
            try
            {
                string probe = Path.Combine(dir, $".bsm-write-test-{Guid.NewGuid():N}.tmp");
                using (new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose)) { }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private void AutoUpdaterOnParseUpdateInfoEvent(ParseUpdateInfoEventArgs args)
        {
            dynamic json = JsonConvert.DeserializeObject(args.RemoteData);
            args.UpdateInfo = new UpdateInfoEventArgs
            {
                CurrentVersion = json.version,
                ChangelogURL = json.changelog,
                DownloadURL = json.url,
                Mandatory = new Mandatory
                {
                    Value = json.mandatory.value,
                    UpdateMode = json.mandatory.mode,
                    MinimumVersion = json.mandatory.minVersion
                },
                CheckSum = new CheckSum
                {
                    Value = json.checksum.value,
                    HashingAlgorithm = json.checksum.hashingAlgorithm
                }
            };
        }
        private void ChangeHMDStrip(string label, bool _checked)
        {
            try
            {
                BeginInvoke((MethodInvoker)delegate {
                    ToolStripMenuItemHmd.Text = label;
                    ToolStripMenuItemHmd.Checked = _checked;
                });
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void ChangeDiscoMsg(string count, string nameBS)
        {
            try
            {
                BeginInvoke((MethodInvoker)delegate {
                    ToolStripMenuItemDisco.Text = $"Discovered: {count}/{bsCount}";
                    toolStripMenuItemBS.DropDownItems.Add(nameBS);
                });



            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }
        private void ChangeBSMsg(string _name, bool _poweredOn, LastCmd _lastCmd, Action _action)
        {
            try
            {
                string _cmdStatus = "";
                string _actionStatus = "";
                switch (_lastCmd)
                {
                    case LastCmd.ERROR:
                        _cmdStatus = "[ERROR] ";
                        break;
                    default:
                        _cmdStatus = "";
                        break;
                }
                switch (_action)
                {
                    case Action.WAKEUP:
                        _actionStatus = " - Going to Wakeup";
                        break;
                    case Action.SLEEP:
                        _actionStatus = " - Going to Standby";
                        break;
                    default:
                        _actionStatus = "";
                        break;
                }

                BeginInvoke((MethodInvoker)delegate {
                    foreach (ToolStripMenuItem item in toolStripMenuItemBS.DropDownItems.OfType<ToolStripMenuItem>())
                    {
                        if (item.Text.StartsWith(_name))
                        {
                            if (_poweredOn) item.Image = bsOnBitmap;
                            if (!_poweredOn) item.Image = null;
                            item.Text = $"{_name} {_cmdStatus}{_actionStatus}";
                        }
                    }

                });



            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private bool Read_SteamVR_config()
        {
            try
            {
                steamvr_lhjson = string.Empty;
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey("Software\\WOW6432Node\\Valve\\Steam"))
                {
                    if (key != null)
                    {
                        Object o = key.GetValue("InstallPath");
                        if (o != null)
                        {

                            steamvr_lhjson = o.ToString() + "\\config\\lighthouse\\lighthousedb.json";
                            if (File.Exists(steamvr_lhjson))
                            {
                                LogLine($"[CONFIG] Found SteamVR LH DB at Path={steamvr_lhjson}");
                                return true;
                            }
                            else
                            {
                                LogLine($"[CONFIG] Not found SteamVR LH DB at Path={steamvr_lhjson}");
                                return false;
                            }
                        }
                    }
                    return false;
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
                return false;
            }
        }

        private bool Read_Pimax_config()
        {
            try
            {
                pimax_lhjson = string.Empty;
                string ProgramDataFolder = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                pimax_lhjson = ProgramDataFolder + "\\pimax\\runtime\\config\\lighthouse\\lighthousedb.json";
                if (File.Exists(pimax_lhjson))
                {
                    LogLine($"[CONFIG] Found Pimax LH DB at Path={pimax_lhjson}");
                    return true;
                }
                else
                {
                    LogLine($"[CONFIG] Not found Pimax LH DB at Path={pimax_lhjson}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
                return false;
            }
        }

        private bool Load_LH_DB(string db_name)
        {
            try
            {
                string _lhjson = string.Empty;
                if (db_name == "Pimax")
                {
                    _lhjson = pimax_lhjson;
                }
                else
                {
                    _lhjson = steamvr_lhjson;
                }
                using (StreamReader r = new StreamReader(_lhjson))
                {
                    string json = r.ReadToEnd();
                    LogLine($"[CONFIG] SteamDB JSON Length={json.Length}");
                    JObject o = JObject.Parse(json);
                    LogLine($"[CONFIG] SteamDB JSON Parsed");

                    bsTokens = o.SelectTokens("$..base_serial_number");

                    int _maxbs = 6;
                    int _curbs = 1;
                    int _bsCount = 0;

                    foreach (JToken bsitem in bsTokens)
                    {
                        if (!bsSerials.Contains(bsitem.ToString())) bsSerials.Add(bsitem.ToString());
                        if (db_name == "Pimax")
                        {
                            if (!pbsSerials.Contains(bsitem.ToString())) pbsSerials.Add(bsitem.ToString());
                            _bsCount = pbsSerials.Count;
                        }
                        else
                        {
                            if (!sbsSerials.Contains(bsitem.ToString())) sbsSerials.Add(bsitem.ToString());
                            _bsCount = sbsSerials.Count;
                        }

                        LogLine($"[CONFIG] {db_name} DB Base Station Serial={bsitem}");
                        _curbs++;
                        if (_curbs > _maxbs) break;
                    }

                    LogLine($"[CONFIG] {db_name} DB Base Stations List=" + string.Join(", ", bsSerials));

                    bsCount = bsSerials.Count();

                    LogLine($"[CONFIG] {db_name} DB Base Stations count: {_bsCount}");

                    return true;

                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
                return false;
            }
        }

        private void AdvertisementWatcher_Received(BluetoothLEAdvertisementWatcher sender, BluetoothLEAdvertisementReceivedEventArgs args)
        {
            try {

                //Trace.WriteLine($"Advertisment: {args.Advertisement.LocalName}");

                if (!args.Advertisement.LocalName.StartsWith("LHB-") && !args.Advertisement.LocalName.StartsWith("HTC BS "))
                {
                    return;
                }

                //Trace.WriteLine($"Advertisment: {args.Advertisement.LocalName}");

                var existing = _lighthouses.SingleOrDefault(lh => lh.Address == args.BluetoothAddress);
                if (existing != null) existing.Rssi = args.RawSignalStrengthInDBm;

                if (existing == null)
                {
                    LogLine($"[LightHouse] Found lighthouse {args.Advertisement.LocalName}");

                    existing = new Lighthouse(args.Advertisement.LocalName, args.BluetoothAddress);
                    existing.Rssi = args.RawSignalStrengthInDBm;
                    _lighthouses.Add(existing);
                    ChangeDiscoMsg(_lighthouses.Count.ToString(), existing.Name);
                }

                int intpstate = 0;

                if (args.Advertisement.LocalName.StartsWith("LHB-"))
                {
                    var valveData = args.Advertisement.GetManufacturerDataByCompanyId(0x055D);
                    var htcData = args.Advertisement.GetManufacturerDataByCompanyId(0x02ED);

                    if (valveData.Count > 0) {

                        existing.Manufacturer = BSManufacturer.VIVE;

                        var valveDataSingle = valveData.Single();
                        var data = new byte[valveDataSingle.Data.Length];

                        using (var reader = DataReader.FromBuffer(valveDataSingle.Data))
                        {
                            reader.ReadBytes(data);
                        }

                        if (!string.IsNullOrEmpty(data[4].ToString()))
                        {
                            intpstate = Int32.Parse(data[4].ToString());
                            existing.V2PoweredOn = intpstate > 0;

                            //existing.PoweredOn = data[4] == 0x03;
                            //LogLine($"{existing.Name} power status {intpstate} last {existing.lastPowerState} PoweredOn={existing.PoweredOn}");
                        }

                        V2BaseStationsVive = true;
                    }
                    else if (htcData.Count > 0)
                    {
                        var htcDataSingle = htcData.Single();
                        var data = new byte[htcDataSingle.Data.Length];


                        using (var reader = DataReader.FromBuffer(htcDataSingle.Data))
                        {
                            reader.ReadBytes(data);
                        }


                        if (!string.IsNullOrEmpty(data[4].ToString()))
                        {

                            intpstate = Int32.Parse(data[4].ToString());
                            existing.V2PoweredOn = intpstate > 0;

                            //existing.PoweredOn = data[4] == 0x03;
                            //LogLine($"{existing.Name} power status {intpstate} last {existing.lastPowerState} PoweredOn={existing.PoweredOn}");
                        }
                    }

                    V2BaseStations = true;
                    existing.V2 = true;

                    if (existing.V2PoweredOn && existing.LastCmd == LastCmd.SLEEP && !StationsWanted && existing.Manufacturer == BSManufacturer.VIVE)
                    {
                        TimeSpan _delta = DateTime.Now - existing.LastCmdStamp;
                        if (_delta.Minutes >= _V2DoubleCheckMin)
                        {
                            if (existing.CanAttempt("SLEEP") && 0 == Interlocked.Exchange(ref processingCmdSync, 1))
                            {
                                ShowProgressToast = false;
                                LogLine($"[LightHouse] Processing SLEEP check {_V2DoubleCheckMin} minutes still ON for: {existing.Name}");
                                ProcessLighthouseAsync(existing, "SLEEP");
                                existing.ProcessDone = true;
                            }
                        }
                        else
                        {
                            existing.ProcessDone = true;
                        }
                    }

                }
                else
                {
                    existing.V2 = false;
                }


                if (StationsWanted)
                {
                    if (existing.V2 && (existing.LastCmd == LastCmd.NONE) && existing.PoweredOn)
                    {
                        ChangeBSMsg(existing.Name, true, LastCmd.WAKEUP, Action.NONE);
                        return;
                    }
                    if (existing.LastCmd != LastCmd.WAKEUP && existing.CanAttempt("WAKEUP"))
                    {
                        if (0 == Interlocked.Exchange(ref processingCmdSync, 1))
                        {
                            ProcessLighthouseAsync(existing, "WAKEUP");
                        }
                    }
                }
                else
                {
                    if (existing.V2 && (existing.LastCmd == LastCmd.NONE) && !existing.PoweredOn)
                    {
                        ChangeBSMsg(existing.Name, false, LastCmd.SLEEP, Action.NONE);
                        return;
                    }
                    if (existing.LastCmd != LastCmd.SLEEP && existing.CanAttempt("SLEEP"))
                    {
                        if (0 == Interlocked.Exchange(ref processingCmdSync, 1))
                        {
                            ProcessLighthouseAsync(existing, "SLEEP");
                        }
                    }
                }

                Thread.Sleep(100);
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }

        }

        private void ProcessLighthouseAsync(Lighthouse lh, string command)
        {
            try
            {
                void exitProcess(string msg)
                {
                    throw new ProcessError($"{msg}");
                }

                var progressdec = CultureInfo.InvariantCulture.Clone() as CultureInfo;
                progressdec.NumberFormat.NumberDecimalSeparator = ".";
                string _toastAction = (command == "WAKEUP") ? "Waking up" : "Set to sleep";
                uint pidx = 1;
                string ptag = "LHProcess";
                string pgroup = "LHProcess";
                
                // The total is the number of Base Stations actually discovered, not bsCount:
                // bsCount comes from the SteamVR/Pimax lighthousedb.json, which keeps every
                // station ever paired (old or replaced ones too), so it can be larger.
                int _totalCount = Math.Max(_lighthouses.Count, 1);
                int _leftDone = 0;
                foreach (Lighthouse lhDone in _lighthouses) {
                    if (lhDone.ProcessDone && lhDone != lh) _leftDone++;
                }

                lh.OpsTotal++;
                lh.CmdAttempts++;

                int _doneCount = Math.Min(_leftDone + 1, _totalCount);

                var pcontent = new ToastContentBuilder()
                    .AddArgument("action", "viewConversation")
                    .AddArgument("conversationId", 9113)
                    .AddText("Commandeering the Base Stations...")
                    .AddAudio(null,null,true)
                    .AddVisualChild(new AdaptiveProgressBar()
                    {
                        Title = new BindableString("title"),
                        Value = new BindableProgressBarValue("progressValue"),
                        ValueStringOverride = new BindableString("pregressCount"),
                        Status = new BindableString("progressStatus")
                    }).GetToastContent();

                // Show how many tries this command needed (failed BLE connections are retried
                // on the next advertisement) instead of a lifetime error rate, which read as
                // "[Errors 50%]" after a single failed try followed by a successful one.
                int _attempt = lh.ConsecutiveFailures + 1;
                string bsmanuf = "";
                if (V2BaseStations)
                    bsmanuf = (lh.Manufacturer == BSManufacturer.HTC) ? " (by HTC)" : " (by VIVE)";

                var ptoast = new Windows.UI.Notifications.ToastNotification(pcontent.GetXml());

                if (ptoastNotificationList.Count == 0)
                {
                    ptoast.Tag = ptag;
                    ptoast.Group = pgroup;
                    ptoast.Data = new Windows.UI.Notifications.NotificationData();
                    ptoast.Data.Values["title"] = $"BS {lh.Name}{bsmanuf}";
                    ptoast.Data.Values["progressValue"] = "0";
                    ptoast.Data.Values["pregressCount"] = $"{_doneCount}/{_totalCount}";
                    ptoast.Data.Values["progressStatus"] = $"{_toastAction}... (0%)";
                    ptoast.Data.SequenceNumber = pidx;
                    ptoast.ExpirationTime = DateTime.Now.AddSeconds(120);
                    ptoast.ExpiresOnReboot = true;

                    ptoastNotificationList.Add(ptoast);
                    if (ShowProgressToast) ToastNotificationManagerCompat.CreateToastNotifier().Show(ptoast);
                } 
                else
                {
                    ptoast = ptoastNotificationList[0];
                    var initdata = new Windows.UI.Notifications.NotificationData
                    {
                        SequenceNumber = pidx++
                    };
                    initdata.Values["title"] = $"BS {lh.Name}{bsmanuf}";
                    initdata.Values["progressValue"] = $"0";
                    initdata.Values["pregressCount"] = $"{_doneCount}/{_totalCount}";
                    initdata.Values["progressStatus"] = $"{_toastAction}... (0%)";
                    if (ShowProgressToast) ToastNotificationManagerCompat.CreateToastNotifier().Update(initdata, ptag, pgroup);
                }
                if (_attempt > 1) LogLine($"[{lh.Name}] Attempt {_attempt}/{Lighthouse.MaxAttempts} for command {command} (lifetime errors {lh.ErrorTotal}/{lh.OpsTotal - 1})");

                void updateProgress(double percentage, string _msg = "Commandeering")
                {
                    string _ptag = "LHProcess";
                    string _pgroup = "LHProcess";
                    var data = new Windows.UI.Notifications.NotificationData
                    {
                        SequenceNumber = pidx++
                    };
                    double _p = percentage / 100;
                    string _status = $"{_toastAction}... ({percentage}%)";
                    if (_attempt > 1) _status += $" [Attempt {_attempt}/{Lighthouse.MaxAttempts}]";
                    data.Values["title"] = $"BS {lh.Name}{bsmanuf}";
                    data.Values["progressValue"] = $"{_p.ToString(progressdec)}";
                    data.Values["pregressCount"] = $"{_doneCount}/{_totalCount}";
                    data.Values["progressStatus"] = _status;
                    if (ShowProgressToast) ToastNotificationManagerCompat.CreateToastNotifier().Update(data, _ptag, _pgroup);
                }


                LogLine($"[{lh.Name}] START Processing command: {command} (signal {lh.Rssi} dBm)");

                lh.Action = (command == "WAKEUP") ? Action.WAKEUP : Action.SLEEP;

                ChangeBSMsg(lh.Name, lh.PoweredOn, lh.LastCmd, lh.Action);

                Guid _powerServGuid = v1_powerGuid;
                Guid _powerCharGuid = v1_powerCharacteristic;

                if (lh.V2)
                {
                    _powerServGuid = v2_powerGuid;
                    _powerCharGuid = v2_powerCharacteristic;
                }
                // After two failures in a row remove the station's pairing (and the GATT cache
                // that goes with it) and pair it again, once per failure streak.
                if (lh.ConsecutiveFailures >= 2 && !lh.RecoveryTried) RepairLighthouse(lh);

                //https://docs.microsoft.com/en-us/windows/uwp/devices-sensors/gatt-client
                var potentialLighthouseTask = BluetoothLEDevice.FromBluetoothAddressAsync(lh.Address).AsTask();
                WaitBle(potentialLighthouseTask, "connecting");

                if (ShowProgressToast) updateProgress(10);

                Thread.Sleep(_delayCmd);

                if (!potentialLighthouseTask.IsCompletedSuccessfully || potentialLighthouseTask.Result == null) exitProcess($"Could not connect to lighthouse");

                using var btDevice = potentialLighthouseTask.Result;

                // Ask Windows to open and hold the GATT connection before discovery: without it
                // an uncached discovery on a station that is not connected yet often ends with
                // "Unreachable", and a cached one hands back services that then can't be read.
                using var gattSession = OpenGattSession(lh, btDevice);

                if (ShowProgressToast) updateProgress(20);

                Thread.Sleep(_delayCmd);

                var gattServicesTask = btDevice.GetGattServicesAsync(BluetoothCacheMode.Uncached).AsTask();
                WaitBle(gattServicesTask, "getting services");

                if (gattServicesTask.Result.Status != GattCommunicationStatus.Success)
                {
                    // Uncached failed (often Unreachable): try once more with the cached GATT database
                    LogLine($"[{lh.Name}] Uncached services failed: {GattStatusText(gattServicesTask.Result.Status, gattServicesTask.Result.ProtocolError)}, connection {btDevice.ConnectionStatus}; trying cached");
                    Thread.Sleep(_delayCmd);
                    gattServicesTask = btDevice.GetGattServicesAsync(BluetoothCacheMode.Cached).AsTask();
                    WaitBle(gattServicesTask, "getting cached services");
                }

                if (ShowProgressToast) updateProgress(30);

                Thread.Sleep(_delayCmd);

                if (gattServicesTask.Result.Status != GattCommunicationStatus.Success)
                    exitProcess($"Failed to get services ({GattStatusText(gattServicesTask.Result.Status, gattServicesTask.Result.ProtocolError)})");

                LogLine($"[{lh.Name}] Got services: {gattServicesTask.Result.Services.Count}");

                foreach (var _serv in gattServicesTask.Result.Services.ToArray())
                {
                    LogLine($"[{lh.Name}] Service Attr: {_serv.AttributeHandle} Uuid: {_serv.Uuid}");
                }

                using var service = gattServicesTask.Result.Services.SingleOrDefault(s => s.Uuid == _powerServGuid);
                // The services left open keep the connection busy and are never used
                foreach (var _serv in gattServicesTask.Result.Services.Where(s => s != service)) _serv.Dispose();

                if (ShowProgressToast) updateProgress(40);

                Thread.Sleep(_delayCmd);

                if (service == null) exitProcess($"Could not find power service");

                LogLine($"[{lh.Name}] Found power service");

                var powerCharacteristicsTask = service.GetCharacteristicsAsync(BluetoothCacheMode.Uncached).AsTask();
                WaitBle(powerCharacteristicsTask, "getting characteristics");

                if (powerCharacteristicsTask.Result.Status != GattCommunicationStatus.Success)
                {
                    LogLine($"[{lh.Name}] Uncached characteristics failed: {GattStatusText(powerCharacteristicsTask.Result.Status, powerCharacteristicsTask.Result.ProtocolError)}, connection {btDevice.ConnectionStatus}, session {gattSession?.SessionStatus.ToString() ?? "none"}; trying cached");
                    Thread.Sleep(_delayCmd);
                    powerCharacteristicsTask = service.GetCharacteristicsAsync(BluetoothCacheMode.Cached).AsTask();
                    WaitBle(powerCharacteristicsTask, "getting cached characteristics");
                }

                if (ShowProgressToast) updateProgress(50);

                Thread.Sleep(_delayCmd);

                if (powerCharacteristicsTask.Result.Status != GattCommunicationStatus.Success)
                    exitProcess($"Could not get power service characteristics ({GattStatusText(powerCharacteristicsTask.Result.Status, powerCharacteristicsTask.Result.ProtocolError)})");

                var powerChar = powerCharacteristicsTask.Result.Characteristics.SingleOrDefault(c => c.Uuid == _powerCharGuid);

                if (ShowProgressToast) updateProgress(60);

                Thread.Sleep(_delayCmd);

                if (powerChar == null) exitProcess($"Could not get power characteristic");

                if (ShowProgressToast) updateProgress(70);

                Thread.Sleep(_delayCmd);

                LogLine($"[{lh.Name}] Found power characteristic");

                if (ShowProgressToast) updateProgress(80);

                string data = v1_OFF;
                if (command == "WAKEUP") data = v1_ON;

                if (lh.V2)
                {
                    data = v2_OFF;
                    if (command == "WAKEUP") data = v2_ON;
                }

                string[] values = data.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                byte[] bytes = new byte[values.Length];

                for (int i = 0; i < values.Length; i++)
                    bytes[i] = Convert.ToByte(values[i], (_dataFormat == DataFormat.Dec ? 10 : (_dataFormat == DataFormat.Hex ? 16 : 2)));

                var writer = new DataWriter();
                writer.ByteOrder = ByteOrder.LittleEndian;
                writer.WriteBytes(bytes);

                var buff = writer.DetachBuffer();

                LogLine($"[{lh.Name}] Sending {command} command to {lh.Name}");
                var writeResultTask = powerChar.WriteValueAsync(buff).AsTask();
                WaitBle(writeResultTask, $"writing {command}");

                if (ShowProgressToast) updateProgress(95);

                Thread.Sleep(_delayCmd);

                if (writeResultTask.Result != GattCommunicationStatus.Success) exitProcess($"Failed to write {command} command ({writeResultTask.Result})");

                lh.LastCmd = (command == "WAKEUP") ? LastCmd.WAKEUP : LastCmd.SLEEP;
                lh.PoweredOn = (command == "WAKEUP") ? true : false;

                btDevice.Dispose();

                LogLine($"[{lh.Name}] SUCCESS command {command}");

                if (ShowProgressToast) updateProgress(100, "Command received!");

                Thread.Sleep(_delayCmd);

                LastCmdSent = lh.LastCmd;
                LastCmdStamp = DateTime.Now;

                lh.Action = Action.NONE;

                lh.ProcessDone = true;
                lh.ResetFailures();

                ChangeBSMsg(lh.Name, lh.PoweredOn, lh.LastCmd, lh.Action);
                UpdateRetryMenu();

                // All the discovered stations got the command: take the progress toast out
                // of the notification center instead of leaving it there.
                if (_lighthouses.All(l => l.ProcessDone)) RemoveProgressToast();

                Interlocked.Exchange(ref processingCmdSync, 0);

                LogLine($"[{lh.Name}] END Processing");
            }
            catch (Exception ex)
            {
                try
                {
                    HandleProcessFailure(lh, command, ex);
                }
                catch (Exception e)
                {
                    LogLine($"[{lh.Name}] Exception handling the failure: {e}");
                }
                finally
                {
                    Interlocked.Exchange(ref processingCmdSync, 0);
                }
            }
        }

        // A failed command waits for the station's backoff delay before the next try (the
        // BLE watcher calls back several times a second) and after Lighthouse.MaxAttempts
        // failures in a row the station gives up with a single notification, instead of
        // retrying (and toasting) every couple of seconds forever.
        private void HandleProcessFailure(Lighthouse lh, string command, Exception ex)
        {
            Exception _ex = (ex is AggregateException agg && agg.InnerException != null) ? agg.InnerException : ex;
            bool _expected = _ex is ProcessError;
            LogLine($"[{lh.Name}] ERROR {(_expected ? "" : "Exception ")}Processing {command}: {(_expected ? _ex.Message : _ex.ToString())}");

            TimeSpan? delay = lh.RegisterFailure(command, _ex.Message);
            lh.LastCmd = LastCmd.ERROR;
            lh.Action = Action.NONE;
            string _verb = (command == "WAKEUP") ? "wake up" : "put to sleep";

            if (delay is TimeSpan d)
            {
                LogLine($"[{lh.Name}] Failure {lh.ConsecutiveFailures}/{Lighthouse.MaxAttempts}, next try in {d.TotalSeconds:0} s");
                UpdateProgressToastStatus($"BS {lh.Name}", $"Failed: {_ex.Message}. Retry in {d.TotalSeconds:0} s [{lh.ConsecutiveFailures}/{Lighthouse.MaxAttempts}]");
            }
            else
            {
                LogLine($"[{lh.Name}] GAVE UP on {command} after {Lighthouse.MaxAttempts} failures, last error: {_ex.Message}");
                lh.ProcessDone = true;
                if (_lighthouses.All(l => l.ProcessDone)) RemoveProgressToast();
                BalloonMsg($"Could not {_verb} after {Lighthouse.MaxAttempts} attempts: {_ex.Message}\nBase Stations > Retry failed Base Stations tries again.", $"BS {lh.Name}");
            }

            ChangeBSMsg(lh.Name, lh.PoweredOn, lh.LastCmd, lh.Action);
            UpdateRetryMenu();
        }

        private static string GattStatusText(GattCommunicationStatus status, byte? protocolError)
        {
            return protocolError.HasValue ? $"{status}, protocol error 0x{protocolError.Value:X2}" : status.ToString();
        }

        // A BLE call that never completes would keep processingCmdSync taken for good
        private static void WaitBle(Task task, string what, int seconds = 30)
        {
            if (!task.Wait(TimeSpan.FromSeconds(seconds))) throw new ProcessError($"Timeout {what}");
        }

        private void UpdateProgressToastStatus(string title, string status)
        {
            try
            {
                if (!ShowProgressToast || ptoastNotificationList.Count == 0) return;
                var data = new Windows.UI.Notifications.NotificationData { SequenceNumber = 0 };
                data.Values["title"] = title;
                data.Values["progressStatus"] = status;
                ToastNotificationManagerCompat.CreateToastNotifier().Update(data, "LHProcess", "LHProcess");
            }
            catch (Exception ex)
            {
                LogLine($"[LightHouse] Could not update progress toast: {ex.Message}");
            }
        }

        private GattSession OpenGattSession(Lighthouse lh, BluetoothLEDevice btDevice)
        {
            try
            {
                var sessionTask = GattSession.FromDeviceIdAsync(btDevice.BluetoothDeviceId).AsTask();
                WaitBle(sessionTask, "opening GATT session", 10);
                var session = sessionTask.Result;
                if (session == null) return null;
                session.MaintainConnection = true;
                DateTime _until = DateTime.Now.AddSeconds(10);
                while (session.SessionStatus != GattSessionStatus.Active && DateTime.Now < _until) Thread.Sleep(250);
                LogLine($"[{lh.Name}] GATT session {session.SessionStatus}, connection {btDevice.ConnectionStatus}");
                return session;
            }
            catch (Exception ex)
            {
                LogLine($"[{lh.Name}] GATT session not available: {ex.Message}");
                return null;
            }
        }

        // Remove the Windows pairing of the station (a stale pairing keeps a stale GATT
        // cache, a usual cause of "Unreachable" while the station still advertises) and
        // pair it again. Base Stations also work unpaired, so a failed re-pair is only logged.
        private void RepairLighthouse(Lighthouse lh)
        {
            lh.RecoveryTried = true;
            try
            {
                var deviceTask = BluetoothLEDevice.FromBluetoothAddressAsync(lh.Address).AsTask();
                WaitBle(deviceTask, "connecting for recovery", 15);
                bool _removed = false;
                using (var device = deviceTask.Result)
                {
                    if (device == null)
                    {
                        LogLine($"[{lh.Name}] Recovery: station not reachable");
                        return;
                    }
                    var pairing = device.DeviceInformation.Pairing;
                    LogLine($"[{lh.Name}] Recovery: paired={pairing.IsPaired} canPair={pairing.CanPair} connection={device.ConnectionStatus} id={device.DeviceId}");
                    if (pairing.IsPaired)
                    {
                        var unpairTask = pairing.UnpairAsync().AsTask();
                        WaitBle(unpairTask, "unpairing", 15);
                        LogLine($"[{lh.Name}] Recovery: unpair: {unpairTask.Result.Status}");
                        _removed = unpairTask.Result.Status == Windows.Devices.Enumeration.DeviceUnpairingResultStatus.Unpaired;
                    }
                }

                if (!_removed)
                {
                    LogLine($"[{lh.Name}] Recovery: no pairing removed, nothing to pair again");
                    return;
                }

                Thread.Sleep(2000);

                var device2Task = BluetoothLEDevice.FromBluetoothAddressAsync(lh.Address).AsTask();
                WaitBle(device2Task, "connecting to pair", 15);
                using var device2 = device2Task.Result;
                if (device2 == null)
                {
                    LogLine($"[{lh.Name}] Recovery: station not reachable to pair again");
                    return;
                }

                var pairing2 = device2.DeviceInformation.Pairing;
                if (pairing2.IsPaired || !pairing2.CanPair)
                {
                    LogLine($"[{lh.Name}] Recovery: not paired again (paired={pairing2.IsPaired} canPair={pairing2.CanPair})");
                    return;
                }

                var custom = pairing2.Custom;
                Windows.Foundation.TypedEventHandler<Windows.Devices.Enumeration.DeviceInformationCustomPairing, Windows.Devices.Enumeration.DevicePairingRequestedEventArgs> accept = (s, a) => a.Accept();
                custom.PairingRequested += accept;
                try
                {
                    var pairTask = custom.PairAsync(Windows.Devices.Enumeration.DevicePairingKinds.ConfirmOnly, Windows.Devices.Enumeration.DevicePairingProtectionLevel.None).AsTask();
                    WaitBle(pairTask, "pairing");
                    LogLine($"[{lh.Name}] Recovery: pair again: {pairTask.Result.Status}");
                }
                finally
                {
                    custom.PairingRequested -= accept;
                }
            }
            catch (Exception ex)
            {
                LogLine($"[{lh.Name}] Recovery failed: {ex.Message}");
            }
        }

        private void UpdateRetryMenu()
        {
            try
            {
                bool _anyFailed = _lighthouses.Any(l => l.GaveUp);
                BeginInvoke((MethodInvoker)delegate {
                    RetryFailedToolStripMenuItem.Enabled = _anyFailed;
                });
            }
            catch (Exception ex)
            {
                LogLine($"[BSMANAGER] Could not update the retry menu: {ex.Message}");
            }
        }

        private void RetryFailedToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                if (SetProgressToast) ShowProgressToast = true;
                foreach (Lighthouse lh in _lighthouses.Where(l => l.GaveUp || l.LastCmd == LastCmd.ERROR))
                {
                    LogLine($"[{lh.Name}] Retry requested from the menu");
                    lh.ResetFailures();
                    lh.ProcessDone = false;
                }
                RetryFailedToolStripMenuItem.Enabled = false;
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void OpenLogFolderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo(LogDir) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void RemoveProgressToast()
        {
            try
            {
                if (ptoastNotificationList.Count == 0) return;
                ptoastNotificationList.Clear();
                ToastNotificationManagerCompat.History.Remove("LHProcess", "LHProcess");
                LogLine("[LightHouse] Removed progress toast");
            }
            catch (Exception ex)
            {
                LogLine($"[LightHouse] Could not remove progress toast: {ex.Message}");
            }
        }

        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            while (true)
            {
                if (0 == Interlocked.Exchange(ref processingCmdSync, 1)) break;
                Thread.Sleep(100);
            }

        }

        private void Form1_FormClosed(object sender, FormClosedEventArgs e)
        {
            traceDbg.Close();
            traceEx.Close();
        }

        private void quitToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void createDesktopShortcutToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try {
                // WScript.Shell through late binding: no COM interop assembly to generate at build time
                dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
                string shortcutAddress = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "BSManager.lnk");
                dynamic shortcut = shell.CreateShortcut(shortcutAddress);
                shortcut.Description = "Open BSManager";
                shortcut.Hotkey = "";
                shortcut.TargetPath = MyExecutableWithPath;
                shortcut.Save();
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void licenseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            openlink("https://github.com/mann1x/BSManager/LICENSE");
        }

        private void documentationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            openlink("https://github.com/mann1x/BSManager/");
        }

        private void toolStripRunAtStartup_Click(object sender, EventArgs e)
        {

            using (RegistryKey registryStart = Registry.CurrentUser.OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Run", true))
            {
                if (!toolStripRunAtStartup.Checked)
                {
                    registryStart.SetValue("BSManager", MyExecutableWithPath);
                    toolStripRunAtStartup.Checked = true;
                }
                else
                {
                    registryStart.DeleteValue("BSManager", false);
                    toolStripRunAtStartup.Checked = false;
                }
            }

        }

        private void openlink(string uri)
        {
            var psi = new ProcessStartInfo();
            psi.UseShellExecute = true;
            psi.FileName = uri;
            Process.Start(psi);
        }

        private string MyExecutableWithPath
        {
            get
            {
                string filepath = Process.GetCurrentProcess().MainModule.FileName;
                string extension = Path.GetExtension(filepath).ToLower();
                if (String.Equals(extension, ".dll"))
                {
                    string folder = Path.GetDirectoryName(filepath);
                    string fileName = Path.GetFileNameWithoutExtension(filepath);
                    fileName = String.Concat(fileName, ".exe");
                    filepath = Path.Combine(folder, fileName);
                }
                return filepath;
            }
        }

        private string[] ProcListLoad(string _filename, string friendlyListName)
        {
            try
            {
                string[] _list = null;
                if (File.Exists(_filename))
                {
                    _list = File.ReadLines(_filename).ToArray();
                    LogLine($"[CONFIG] Loaded custom processes list for {friendlyListName} killing: {string.Join(", ", _list)}");
                }
                return _list;
            }
            catch (Exception ex)
            {
                HandleEx(ex);
                return null;
            }
        }


        private void FindRuntime()
        {
            try
            {
                using (RegistryKey registryManage = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {
                    ManagementObjectSearcher searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Service");
                    var collection = searcher.Get().Cast<ManagementBaseObject>()
                            .Where(mbo => (string)mbo.GetPropertyValue("Name") == "PiServiceLauncher")
                            .Select(mbo => (string)mbo.GetPropertyValue("PathName"));

                    if (collection.Any())
                    {
                        RuntimePath = Path.GetDirectoryName(collection.First());

                        LogLine($"[CONFIG] Found Runtime={RuntimePath}");
                        registryManage.SetValue("ManageRuntimePath", RuntimePath);
                        
                    }
                    else
                    {
                        BalloonMsg($"[CONFIG] Pimax Runtime not found");
                        LogLine($"[CONFIG] Pimax Runtime not found");
                    }
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }

}

        private void toolStripDebugLog_Click(object sender, EventArgs e)
        {

            using (RegistryKey registryDebug = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
            {
                if (!toolStripDebugLog.Checked)
                {
                    registryDebug.SetValue("DebugLog", "1");
                    toolStripDebugLog.Checked = true;
                    debugLog = true;
                    LogLine($"[BSMANAGER] Debug Log enabled, log folder: {LogDir}");
                }
                else
                {
                    LogLine($"[BSMANAGER] Debug Log disabled");
                    registryDebug.DeleteValue("DebugLog", false);
                    toolStripDebugLog.Checked = false;
                    debugLog = false;
                }

            }
        }

        private void disableProgressToastToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey registryManage = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {
                    if (!disableProgressToastToolStripMenuItem.Checked)
                    {
                        SetProgressToast = false;
                        ShowProgressToast = false;
                        registryManage.DeleteValue("ShowProgressToast", false);
                        disableProgressToastToolStripMenuItem.Checked = true;
                    }
                    else
                    {
                        SetProgressToast = true;
                        ShowProgressToast = true;
                        registryManage.SetValue("ShowProgressToast", "1");
                        disableProgressToastToolStripMenuItem.Checked = false;
                    }
                }

            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }
       
        private void RuntimeToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey registryManage = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {
                    if (!RuntimeToolStripMenuItem.Checked)
                    {
                            ManageRuntime = true;
                            registryManage.SetValue("ManageRuntime", "1");
                            RuntimeToolStripMenuItem.Checked = true;
                    }
                    else
                    {
                        ManageRuntime = false;
                        registryManage.DeleteValue("ManageRuntime", false);
                        RuntimeToolStripMenuItem.Checked = false;
                    }
                }

            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }

        }
        private void SetBaseStationsControl(bool auto, bool state)
        {
            try
            {
                AutoControl = auto;
                ManualState = state;
                AutoControlToolStripMenuItem.Checked = auto;
                WakeUpNowToolStripMenuItem.Checked = !auto && state;
                StandbyNowToolStripMenuItem.Checked = !auto && !state;

                using (RegistryKey registrySettings = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {
                    if (auto) registrySettings.DeleteValue("ManualControl", false);
                    else registrySettings.SetValue("ManualControl", state ? "ON" : "OFF");
                }

                LogLine(auto ? "[BSMANAGER] Base Stations follow the HMD" : $"[BSMANAGER] Base Stations manual control, set {(state ? "ON" : "OFF")}");

                // Let the BLE watcher bring every Base Station to the wanted state
                if (SetProgressToast) ShowProgressToast = true;
                foreach (Lighthouse lh in _lighthouses)
                {
                    lh.ResetFailures();
                    lh.ProcessDone = false;
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        private void AutoControlToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Unchecking keeps the Base Stations as the HMD wants them now
            SetBaseStationsControl(!AutoControlToolStripMenuItem.Checked, HeadSetState);
        }

        private void WakeUpNowToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetBaseStationsControl(false, true);
        }

        private void StandbyNowToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SetBaseStationsControl(false, false);
        }

        private void OpenXRToolStripMenuItem_Click(object sender, EventArgs e)
        {
            try
            {
                using (RegistryKey registrySettings = Registry.CurrentUser.OpenSubKey("SOFTWARE\\ManniX\\BSManager", true))
                {
                    if (!OpenXRToolStripMenuItem.Checked)
                    {
                        // Asks for administrator rights once (UAC); later switches run without prompts
                        if (!OpenXRRuntime.EnsureCanSwitch())
                        {
                            MessageBox.Show("The OpenXR switch needs administrator permission once, to be allowed to change the system OpenXR runtime.",
                                "BSManager", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        OpenXRSwitch = true;
                        registrySettings.SetValue("OpenXRSwitch", "1");
                        OpenXRToolStripMenuItem.Checked = true;
                        if (HeadSetState) OpenXRRuntime.SwitchToSteamVR();
                    }
                    else
                    {
                        OpenXRSwitch = false;
                        registrySettings.DeleteValue("OpenXRSwitch", false);
                        OpenXRToolStripMenuItem.Checked = false;
                        OpenXRRuntime.Restore();
                    }
                }
            }
            catch (Exception ex)
            {
                HandleEx(ex);
            }
        }

        public new void Dispose()
        {
            ProcessLHtimer.Enabled = false;
            ProcessLHtimer.Stop();
            removeWatcher.Stop();
            insertWatcher.Stop();
            watcher.Stop();
            Dispose(true);
        }


    }
    public class ProcessError : Exception
    {
        public ProcessError()
        {
        }

        public ProcessError(string message) : base(message)
        {
        }

        public ProcessError(string message, Exception innerException) : base(message, innerException)
        {
        }

        protected ProcessError(SerializationInfo info, StreamingContext context) : base(info, context)
        {
        }

        ProcessError(int severity, string message) : base(message)
        {
        }
    }

}
