using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FPSForge
{
    public class LogEntry
    {
        public string Time { get; set; }
        public string Message { get; set; }
        public string Kind { get; set; }
    }

    public class GameEntry
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public string Source { get; set; }
        public string AddedAt { get; set; }
        // Профіль гри: прив'язка логічних потоків CPU і список фонових програм для BelowNormal на сесію.
        public string CpuMode { get; set; }
        public string CpuMask { get; set; }
        public List<string> LowerApps { get; set; }
        private bool _autoAttach = true;
        public bool AutoAttach { get { return _autoAttach; } set { _autoAttach = value; } }
    }

    public class GameStore
    {
        public List<GameEntry> Games { get; set; }
        public List<string> RemovedPaths { get; set; }
        public GameStore() { Games = new List<GameEntry>(); RemovedPaths = new List<string>(); }
    }

    public static class Storage
    {
        // FPSFORGE_DATA_DIR дозволяє ізольовані тестові/portable-запуски, не торкаючись робочих даних.
        public static readonly string Dir = ResolveDir();

        private static string ResolveDir()
        {
            try
            {
                string custom = Environment.GetEnvironmentVariable("FPSFORGE_DATA_DIR");
                if (!string.IsNullOrEmpty(custom)) return System.IO.Path.GetFullPath(custom);
            }
            catch { }
            return System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FPSForge");
        }

        public static void EnsureDir()
        {
            try { if (!Directory.Exists(Dir)) Directory.CreateDirectory(Dir); } catch { }
        }

        public static string PathOf(string fileName) { return System.IO.Path.Combine(Dir, fileName); }

        public static T Load<T>(string fileName, T fallback) where T : class
        {
            try
            {
                string p = PathOf(fileName);
                if (!File.Exists(p)) return fallback;
                string json = File.ReadAllText(p, Encoding.UTF8);
                if (string.IsNullOrWhiteSpace(json)) return fallback;
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 8 * 1024 * 1024;
                T obj = js.Deserialize<T>(json);
                return obj ?? fallback;
            }
            catch { return fallback; }
        }

        public static void Save<T>(string fileName, T obj)
        {
            try
            {
                EnsureDir();
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 8 * 1024 * 1024;
                string json = js.Serialize(obj);
                string p = PathOf(fileName);
                string tmp = p + ".tmp";
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(p)) File.Delete(p);
                File.Move(tmp, p);
            }
            catch { }
        }
    }

    public static class AppLog
    {
        public static List<LogEntry> Entries = new List<LogEntry>();
        public static event EventHandler Changed;
        private static bool _loaded;

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            List<LogEntry> list = Storage.Load<List<LogEntry>>("log.json", new List<LogEntry>());
            if (list != null) Entries = list;
        }

        public static void Add(string message, string kind = "info")
        {
            EnsureLoaded();
            LogEntry e = new LogEntry();
            e.Time = DateTime.Now.ToString("dd.MM  HH:mm");
            e.Message = message; e.Kind = kind;
            Entries.Insert(0, e);
            if (Entries.Count > 80) Entries.RemoveRange(80, Entries.Count - 80);
            Storage.Save("log.json", Entries);
            try { File.AppendAllText(Storage.PathOf("fpsforge.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " [" + kind + "] " + message + Environment.NewLine, Encoding.UTF8); } catch { }
            if (Changed != null) Changed(null, EventArgs.Empty);
        }
    }

    public static class SystemInfo
    {
        public static string CpuName = "Процесор";
        public static int CpuCores, CpuThreads;
        public static string GpuName = "Відеокарта";
        public static string GpuDriver = "";
        public static string OsName = "Windows";
        public static string OsBuild = "";
        public static string OsFull = "";
        public static int BuildNumber;
        public static bool IsAdmin;
        public static bool IsNvidia, IsAmd;
        public static ulong RamTotalBytes;
        public static double RamTotalGb;
        public static int ScreenW, ScreenH, RefreshRate;
        public static bool Loaded;
        private static readonly object Sync = new object();

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct DEVMODE
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
            public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
            public int dmFields;
            public int dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
            public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
            public short dmLogPixels;
            public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
            public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        }

        [DllImport("user32.dll", CharSet = CharSet.Ansi)]
        private static extern bool EnumDisplaySettings(string deviceName, int modeNum, ref DEVMODE devMode);

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal p = new WindowsPrincipal(id);
                    return p.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch { return false; }
        }

        public static void Load()
        {
            lock (Sync)
            {
                if (Loaded) return;
                IsAdmin = IsAdministrator();
                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0"))
                    {
                        if (k != null)
                        {
                            string s = k.GetValue("ProcessorNameString") as string;
                            if (!string.IsNullOrEmpty(s)) CpuName = Regex.Replace(s.Trim(), @"\s+", " ");
                        }
                    }
                }
                catch { }
                CpuThreads = Environment.ProcessorCount;
                CpuCores = Math.Max(1, CpuThreads / 2);
                try
                {
                    using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"))
                    {
                        foreach (ManagementObject o in s.Get())
                        {
                            string n = Convert.ToString(o["Name"]);
                            if (!string.IsNullOrEmpty(n)) { CpuName = Regex.Replace(n.Trim(), @"\s+", " "); CpuCores = Convert.ToInt32(o["NumberOfCores"]); CpuThreads = Convert.ToInt32(o["NumberOfLogicalProcessors"]); break; }
                        }
                    }
                }
                catch { }

                string bestGpu = null; string bestDriver = "";
                try
                {
                    using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, DriverVersion, AdapterRAM, CurrentHorizontalResolution, CurrentVerticalResolution, CurrentRefreshRate FROM Win32_VideoController"))
                    {
                        foreach (ManagementObject o in s.Get())
                        {
                            string n = Convert.ToString(o["Name"]);
                            if (string.IsNullOrEmpty(n)) continue;
                            bool basic = n.IndexOf("Basic Display", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Basic Render", StringComparison.OrdinalIgnoreCase) >= 0;
                            bool discrete = n.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0 || n.IndexOf("Arc", StringComparison.OrdinalIgnoreCase) >= 0;
                            if (basic) continue;
                            if (bestGpu == null || discrete)
                            {
                                if (bestGpu == null || (bestGpu.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0 && discrete))
                                {
                                    bestGpu = n; bestDriver = Convert.ToString(o["DriverVersion"]);
                                }
                            }
                        }
                    }
                }
                catch { }
                if (!string.IsNullOrEmpty(bestGpu)) { GpuName = bestGpu; GpuDriver = bestDriver ?? ""; }
                IsNvidia = GpuName.IndexOf("NVIDIA", StringComparison.OrdinalIgnoreCase) >= 0 || GpuName.IndexOf("GeForce", StringComparison.OrdinalIgnoreCase) >= 0;
                IsAmd = GpuName.IndexOf("AMD", StringComparison.OrdinalIgnoreCase) >= 0 || GpuName.IndexOf("Radeon", StringComparison.OrdinalIgnoreCase) >= 0;

                try
                {
                    using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                    {
                        if (k != null)
                        {
                            string prod = Convert.ToString(k.GetValue("ProductName"));
                            string disp = Convert.ToString(k.GetValue("DisplayVersion"));
                            string build = Convert.ToString(k.GetValue("CurrentBuildNumber"));
                            string ubr = Convert.ToString(k.GetValue("UBR"));
                            int bn;
                            if (!int.TryParse(build, out bn)) bn = Environment.OSVersion.Version.Build;
                            BuildNumber = bn;
                            if (bn >= 22000 && prod.StartsWith("Windows 10")) prod = "Windows 11" + prod.Substring("Windows 10".Length);
                            OsName = prod;
                            OsBuild = (string.IsNullOrEmpty(disp) ? "" : disp + " • ") + "build " + build + (string.IsNullOrEmpty(ubr) ? "" : "." + ubr);
                            OsFull = OsName + " • " + OsBuild;
                        }
                    }
                }
                catch { OsName = "Windows"; OsBuild = "build " + Environment.OSVersion.Version.Build; OsFull = OsName + " • " + OsBuild; }

                try
                {
                    Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
                    m.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
                    if (Native.GlobalMemoryStatusEx(ref m)) { RamTotalBytes = m.ullTotalPhys; RamTotalGb = m.ullTotalPhys / 1073741824.0; }
                }
                catch { }

                try
                {
                    DEVMODE dm = new DEVMODE();
                    dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
                    if (EnumDisplaySettings(null, -1, ref dm))
                    {
                        ScreenW = dm.dmPelsWidth; ScreenH = dm.dmPelsHeight; RefreshRate = dm.dmDisplayFrequency;
                    }
                }
                catch { }
                if (ScreenW == 0) { ScreenW = Screen.PrimaryScreen.Bounds.Width; ScreenH = Screen.PrimaryScreen.Bounds.Height; }
                Loaded = true;
            }
        }
    }

    public static class HardwareMonitor
    {
        public static volatile int CpuPercent;
        public static volatile int GpuPercent = -1;
        public static volatile int MemPercent;
        public static volatile int MemUsedMb;
        public static int MemTotalMb;
        private static Thread _thread;
        private static volatile bool _running;
        private static ulong _prevIdle, _prevKernel, _prevUser;
        private static bool _hasCpuPrev;
        private static Dictionary<string, long> _gpuPrev = new Dictionary<string, long>();
        private static DateTime _gpuPrevTime = DateTime.MinValue;
        private static bool _gpuWarned;

        public static void Start()
        {
            if (_running) return;
            _running = true;
            Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
            m.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
            if (Native.GlobalMemoryStatusEx(ref m)) MemTotalMb = (int)(m.ullTotalPhys / 1048576UL);
            _thread = new Thread(Loop);
            _thread.IsBackground = true;
            _thread.Priority = ThreadPriority.BelowNormal;
            _thread.Start();
        }

        public static void Stop() { _running = false; }

        public static double MemUsedGb { get { return MemUsedMb / 1024.0; } }
        public static double MemTotalGb { get { return MemTotalMb / 1024.0; } }

        private static ulong ToU64(Native.FILETIME ft) { return ((ulong)ft.dwHighDateTime << 32) | ft.dwLowDateTime; }

        private static void Loop()
        {
            while (_running)
            {
                try
                {
                    Native.FILETIME idle, kernel, user;
                    if (Native.GetSystemTimes(out idle, out kernel, out user))
                    {
                        ulong i = ToU64(idle), k = ToU64(kernel), u = ToU64(user);
                        if (_hasCpuPrev)
                        {
                            ulong di = i - _prevIdle, dk = k - _prevKernel, du = u - _prevUser;
                            ulong total = dk + du;
                            if (total > 0)
                            {
                                double busy = (double)(total - Math.Min(di, total)) / total * 100.0;
                                CpuPercent = (int)Math.Round(Math.Max(0, Math.Min(100, busy)));
                            }
                        }
                        _prevIdle = i; _prevKernel = k; _prevUser = u; _hasCpuPrev = true;
                    }
                    Native.MEMORYSTATUSEX m = new Native.MEMORYSTATUSEX();
                    m.dwLength = (uint)Marshal.SizeOf(typeof(Native.MEMORYSTATUSEX));
                    if (Native.GlobalMemoryStatusEx(ref m))
                    {
                        ulong used = m.ullTotalPhys - m.ullAvailPhys;
                        MemTotalMb = (int)(m.ullTotalPhys / 1048576UL);
                        MemUsedMb = (int)(used / 1048576UL);
                        MemPercent = m.ullTotalPhys > 0 ? (int)Math.Round((double)used / m.ullTotalPhys * 100.0) : 0;
                    }
                    int g = ReadGpu();
                    if (g >= 0 || GpuPercent < 0) GpuPercent = g;
                }
                catch { }
                int slept = 0;
                while (slept < 1000 && _running) { Thread.Sleep(100); slept += 100; }
            }
        }

        private static int ReadGpu()
        {
            try
            {
                PerformanceCounterCategory cat = new PerformanceCounterCategory("GPU Engine");
                InstanceDataCollectionCollection all = cat.ReadCategory();
                InstanceDataCollection col = null;
                foreach (InstanceDataCollection c in all.Values)
                {
                    if (string.Equals(c.CounterName, "Utilization Percentage", StringComparison.OrdinalIgnoreCase)) { col = c; break; }
                }
                if (col == null) return -1;
                DateTime now = DateTime.UtcNow;
                double dt = (now - _gpuPrevTime).TotalSeconds;
                Dictionary<string, long> next = new Dictionary<string, long>();
                if (dt > 0.1 && dt < 20 && _gpuPrev.Count > 0)
                {
                    double sum = 0;
                    foreach (InstanceData inst in col.Values)
                    {
                        string name = inst.InstanceName;
                        if (name == null || name.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        long raw = inst.Sample.RawValue;
                        next[name] = raw;
                        long prev;
                        if (_gpuPrev.TryGetValue(name, out prev))
                        {
                            long d = raw - prev;
                            if (d > 0) sum += (double)d / (dt * 10000000.0) * 100.0;
                        }
                    }
                    _gpuPrev = next; _gpuPrevTime = now;
                    if (next.Count == 0) return 0;
                    return (int)Math.Round(Math.Max(0, Math.Min(100, sum)));
                }
                else
                {
                    foreach (InstanceData inst in col.Values)
                    {
                        string name = inst.InstanceName;
                        if (name == null || name.IndexOf("engtype_3D", StringComparison.OrdinalIgnoreCase) < 0) continue;
                        next[name] = inst.Sample.RawValue;
                    }
                    _gpuPrev = next; _gpuPrevTime = now;
                    return 0;
                }
            }
            catch (Exception ex)
            {
                if (!_gpuWarned) { _gpuWarned = true; try { File.AppendAllText(Storage.PathOf("fpsforge.log"), "GPU counter: " + ex.Message + Environment.NewLine); } catch { } }
                return -1;
            }
        }
    }

    public class TempScanResult { public long Bytes; public int Files; }

    public static class TempCleaner
    {
        public static string TempPath { get { return Path.GetTempPath(); } }

        private static bool SkipDir(DirectoryInfo d)
        {
            try { return (d.Attributes & FileAttributes.ReparsePoint) != 0; } catch { return true; }
        }

        public static TempScanResult Measure()
        {
            TempScanResult res = new TempScanResult();
            try { Walk(new DirectoryInfo(TempPath), res, false); } catch { }
            return res;
        }

        private static void Walk(DirectoryInfo dir, TempScanResult res, bool delete)
        {
            if (!dir.Exists) return;
            FileInfo[] files;
            try { files = dir.GetFiles(); } catch { return; }
            foreach (FileInfo f in files)
            {
                try
                {
                    res.Bytes += f.Length; res.Files++;
                    if (delete) { f.Attributes = FileAttributes.Normal; f.Delete(); }
                }
                catch { }
            }
            DirectoryInfo[] dirs;
            try { dirs = dir.GetDirectories(); } catch { return; }
            foreach (DirectoryInfo sub in dirs)
            {
                if (SkipDir(sub)) continue;
                Walk(sub, res, delete);
                if (delete) { try { if (sub.GetFiles().Length == 0 && sub.GetDirectories().Length == 0) sub.Delete(); } catch { } }
            }
        }

        public static TempScanResult Clean()
        {
            TempScanResult res = new TempScanResult();
            try { Walk(new DirectoryInfo(TempPath), res, true); } catch { }
            return res;
        }

        public static string FormatBytes(long bytes)
        {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0") + " ГБ";
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0") + " МБ";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0") + " КБ";
            return bytes + " Б";
        }
    }

    public static class GameLibrary
    {
        private static readonly string[] SkipNames = new string[] {
            "steamworks shared", "steam linux runtime", "proton", "steamvr", "obs studio", "wallpaper engine",
            "steam 中国", "steam china", "steam client", "steam audio", "steam playtest", "dedicated server"
        };

        public static GameStore LoadStore()
        {
            GameStore s = Storage.Load<GameStore>("games.json", null);
            if (s == null) s = new GameStore();
            if (s.Games == null) s.Games = new List<GameEntry>();
            if (s.RemovedPaths == null) s.RemovedPaths = new List<string>();
            foreach (GameEntry g in s.Games)
            {
                if (g.LowerApps == null) g.LowerApps = new List<string>();
            }
            return s;
        }

        public static void SaveStore(GameStore s) { Storage.Save("games.json", s); }

        public static bool IsRemoved(GameStore store, string path)
        {
            foreach (string p in store.RemovedPaths) if (string.Equals(p, path, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool ContainsPath(GameStore store, string path)
        {
            foreach (GameEntry g in store.Games) if (string.Equals(g.Path, path, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static int ScanAndMerge(GameStore store, out string report)
        {
            List<GameEntry> found = new List<GameEntry>();
            try { ScanSteam(found); } catch (Exception ex) { try { File.AppendAllText(Storage.PathOf("fpsforge.log"), "Steam scan: " + ex.Message + Environment.NewLine); } catch { } }
            try { ScanEpic(found); } catch (Exception ex) { try { File.AppendAllText(Storage.PathOf("fpsforge.log"), "Epic scan: " + ex.Message + Environment.NewLine); } catch { } }
            int added = 0;
            foreach (GameEntry g in found)
            {
                if (g == null || string.IsNullOrEmpty(g.Path) || !File.Exists(g.Path)) continue;
                if (IsRemoved(store, g.Path)) continue;
                if (ContainsPath(store, g.Path)) continue;
                bool sameName = false;
                foreach (GameEntry e in store.Games) if (string.Equals(e.Name, g.Name, StringComparison.OrdinalIgnoreCase) && string.Equals(e.Source, g.Source, StringComparison.OrdinalIgnoreCase)) { sameName = true; break; }
                if (sameName) continue;
                store.Games.Add(g); added++;
            }
            SaveStore(store);
            report = "Знайдено ігор: " + found.Count + ", додано: " + added;
            return added;
        }

        private static string SteamRoot()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))
                {
                    if (k == null) return null;
                    string p = Convert.ToString(k.GetValue("SteamPath"));
                    if (string.IsNullOrEmpty(p)) return null;
                    return Path.GetFullPath(p.Replace('/', '\\'));
                }
            }
            catch { return null; }
        }

        private static List<string> SteamLibraries(string root)
        {
            List<string> libs = new List<string>();
            if (string.IsNullOrEmpty(root)) return libs;
            libs.Add(root);
            string vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
            try
            {
                if (File.Exists(vdf))
                {
                    string text = File.ReadAllText(vdf);
                    foreach (Match m in Regex.Matches(text, "\"path\"\\s+\"([^\"]+)\""))
                    {
                        string p = Regex.Unescape(m.Groups[1].Value).Replace("\\\\", "\\").Replace('/', '\\').TrimEnd('\\');
                        if (!string.IsNullOrEmpty(p) && Directory.Exists(p))
                        {
                            bool exists = false;
                            foreach (string l in libs) if (string.Equals(l, p, StringComparison.OrdinalIgnoreCase)) { exists = true; break; }
                            if (!exists) libs.Add(p);
                        }
                    }
                }
            }
            catch { }
            return libs;
        }

        private static void ScanSteam(List<GameEntry> found)
        {
            string root = SteamRoot();
            if (root == null) return;
            foreach (string lib in SteamLibraries(root))
            {
                string apps = Path.Combine(lib, "steamapps");
                if (!Directory.Exists(apps)) continue;
                string[] manifests;
                try { manifests = Directory.GetFiles(apps, "appmanifest_*.acf"); } catch { continue; }
                foreach (string file in manifests)
                {
                    try
                    {
                        string text = File.ReadAllText(file);
                        Match mn = Regex.Match(text, "\"name\"\\s+\"([^\"]+)\"");
                        Match md = Regex.Match(text, "\"installdir\"\\s+\"([^\"]+)\"");
                        if (!mn.Success || !md.Success) continue;
                        string name = mn.Groups[1].Value.Trim();
                        string dirName = md.Groups[1].Value.Trim();
                        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(dirName)) continue;
                        bool skip = false;
                        string lower = name.ToLowerInvariant();
                        foreach (string s in SkipNames) if (lower.Contains(s)) { skip = true; break; }
                        if (skip) continue;
                        string dir = Path.Combine(apps, "common", dirName);
                        if (!Directory.Exists(dir)) continue;
                        string exe = FindGameExe(dir, name);
                        if (string.IsNullOrEmpty(exe)) continue;
                        GameEntry g = new GameEntry();
                        g.Name = name; g.Path = exe; g.Source = "Steam"; g.AddedAt = DateTime.Now.ToString("yyyy-MM-dd");
                        found.Add(g);
                    }
                    catch { }
                }
            }
        }

        private static void ScanEpic(List<GameEntry> found)
        {
            string man = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Epic", "EpicGamesLauncher", "Data", "Manifests");
            if (!Directory.Exists(man)) return;
            string[] files;
            try { files = Directory.GetFiles(man, "*.item"); } catch { return; }
            JavaScriptSerializer js = new JavaScriptSerializer();
            foreach (string file in files)
            {
                try
                {
                    string json = File.ReadAllText(file);
                    Dictionary<string, object> d = js.DeserializeObject(json) as Dictionary<string, object>;
                    if (d == null) continue;
                    string name = d.ContainsKey("DisplayName") ? Convert.ToString(d["DisplayName"]) : null;
                    string loc = d.ContainsKey("InstallLocation") ? Convert.ToString(d["InstallLocation"]) : null;
                    string launch = d.ContainsKey("LaunchExecutable") ? Convert.ToString(d["LaunchExecutable"]) : null;
                    if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(loc) || !Directory.Exists(loc)) continue;
                    string exe = null;
                    if (!string.IsNullOrEmpty(launch))
                    {
                        string rel = launch.Replace('/', '\\').TrimStart('\\');
                        string cand = Path.Combine(loc, rel);
                        if (File.Exists(cand)) exe = Path.GetFullPath(cand);
                    }
                    if (exe == null) exe = FindGameExe(loc, name);
                    if (exe == null) continue;
                    GameEntry g = new GameEntry();
                    g.Name = name; g.Path = exe; g.Source = "Epic Games"; g.AddedAt = DateTime.Now.ToString("yyyy-MM-dd");
                    found.Add(g);
                }
                catch { }
            }
        }

        private static string Sanitize(string s)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in (s ?? "").ToLowerInvariant()) if (char.IsLetterOrDigit(c)) sb.Append(c);
            return sb.ToString();
        }

        public static string FindGameExe(string installDir, string displayName)
        {
            string best = null; int bestScore = 0;
            string nameSan = Sanitize(displayName);
            string[] tokens = Regex.Split((displayName ?? "").ToLowerInvariant(), "[^a-z0-9а-яіїєґ]+");
            string[] bad = { "unins", "setup", "install", "vcredist", "dxsetup", "dxwebsetup", "crash", "report", "helper", "updater", "repair", "config", "editor", "server", "benchmark", "touchup", "cleanup", "easyanticheat", "battleye", "eac_", "prereq", "dotnet", "python" };
            try
            {
                foreach (string f in SafeEnumerateExe(new DirectoryInfo(installDir), 0, 5))
                {
                    string file = Path.GetFileName(f);
                    string fn = Sanitize(Path.GetFileNameWithoutExtension(f));
                    if (fn.Length < 2) continue;
                    int score = 0;
                    if (fn == nameSan && nameSan.Length > 0) score += 130;
                    else if (nameSan.Length >= 4 && (fn.StartsWith(nameSan) || nameSan.StartsWith(fn))) score += 80;
                    int matched = 0;
                    foreach (string tok in tokens)
                    {
                        if (tok.Length < 3) continue;
                        if (fn.Contains(tok)) { score += 22; matched++; }
                        else if (tok.Length >= 5 && fn.Contains(tok.Substring(0, 4))) { score += 7; matched++; }
                    }
                    if (matched > 0) score += Math.Min(12, matched * 3);
                    foreach (string b in bad) if (fn.Contains(b)) { score -= 90; break; }
                    if (fn.Contains("launcher")) score -= 25;
                    string lowerPath = f.ToLowerInvariant();
                    if (lowerPath.IndexOf("redist", StringComparison.Ordinal) >= 0 || lowerPath.IndexOf("_commonredist", StringComparison.Ordinal) >= 0 || lowerPath.IndexOf("support", StringComparison.Ordinal) >= 0) score -= 100;
                    if (lowerPath.IndexOf("win64", StringComparison.Ordinal) >= 0 || lowerPath.IndexOf("x64", StringComparison.Ordinal) >= 0) score += 5;
                    if (score > bestScore) { bestScore = score; best = f; }
                }
            }
            catch { }
            if (bestScore >= 20) return Path.GetFullPath(best);
            return null;
        }

        private static IEnumerable<string> SafeEnumerateExe(DirectoryInfo dir, int depth, int maxDepth)
        {
            if (depth > maxDepth) yield break;
            string[] files = null;
            try { files = Directory.GetFiles(dir.FullName, "*.exe"); } catch { }
            if (files != null) foreach (string f in files) yield return f;
            DirectoryInfo[] subs = null;
            try { subs = dir.GetDirectories(); } catch { }
            if (subs == null) yield break;
            foreach (DirectoryInfo sub in subs)
            {
                string ln = sub.Name.ToLowerInvariant();
                if (ln == "redist" || ln == "_commonredist" || ln == "support" || ln == "directx" || ln == "dotnet" || ln == "installers") continue;
                try { if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                foreach (string f in SafeEnumerateExe(sub, depth + 1, maxDepth)) yield return f;
            }
        }

        public static string DetectNameFromExe(string path)
        {
            string fallback = Path.GetFileNameWithoutExtension(path);
            try
            {
                FileVersionInfo vi = FileVersionInfo.GetVersionInfo(path);
                string pn = (vi.ProductName ?? "").Trim();
                string generic = (vi.FileDescription ?? "").Trim();
                string cand = !string.IsNullOrEmpty(pn) ? pn : generic;
                if (!string.IsNullOrEmpty(cand))
                {
                    cand = Regex.Replace(cand, @"\s+", " ").Trim();
                    if (cand.Length >= 2 && cand.Length <= 42 && cand.IndexOf("setup", StringComparison.OrdinalIgnoreCase) < 0 && cand.IndexOf("launcher", StringComparison.OrdinalIgnoreCase) < 0) return cand;
                }
            }
            catch { }
            if (fallback.Length > 1) return char.ToUpper(fallback[0]) + fallback.Substring(1);
            return fallback;
        }
    }
}
