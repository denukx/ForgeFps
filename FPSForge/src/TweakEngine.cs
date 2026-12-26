using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using Microsoft.Win32;

namespace FPSForge
{
    public class RegBackup
    {
        public string Hive { get; set; }
        public string Key { get; set; }
        public string Name { get; set; }
        public string Kind { get; set; }
        public bool Existed { get; set; }
        public string Value { get; set; }
        public string CapturedAt { get; set; }
        // TweakId прив'язує запис до конкретної оптимізації; Scope відрізняє твіки від автозавантаження.
        public string TweakId { get; set; }
        public string Scope { get; set; }
    }

    public class BackupState
    {
        public List<RegBackup> Entries { get; set; }
        public string OriginalPowerPlanGuid { get; set; }
        public string OriginalPowerPlanName { get; set; }
        public string CreatedPowerPlanGuid { get; set; }
        public string CreatedAt { get; set; }
        public bool SearchServiceCaptured { get; set; }
        public bool SearchWasRunning { get; set; }
        public BackupState()
        {
            Entries = new List<RegBackup>();
            OriginalPowerPlanGuid = ""; OriginalPowerPlanName = "";
            CreatedPowerPlanGuid = ""; CreatedAt = "";
        }
    }

    public class RebootState
    {
        public bool Pending { get; set; }
        public ulong BootTicks { get; set; }
    }

    public static class RegUtil
    {
        public static RegistryKey Base(string hive)
        {
            return hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
        }

        public static bool Read(string hive, string keyPath, string name, out object value, out RegistryValueKind kind)
        {
            value = null; kind = RegistryValueKind.Unknown;
            try
            {
                using (RegistryKey root = Base(hive))
                using (RegistryKey k = root.OpenSubKey(keyPath, false))
                {
                    if (k == null) return false;
                    object v = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                    if (v == null) return false;
                    kind = k.GetValueKind(name);
                    value = v;
                    return true;
                }
            }
            catch { return false; }
        }

        public static void Write(string hive, string keyPath, string name, object value, RegistryValueKind kind)
        {
            using (RegistryKey root = Base(hive))
            using (RegistryKey k = root.CreateSubKey(keyPath))
            {
                if (k == null) throw new InvalidOperationException("Не вдалося відкрити ключ реєстру: " + hive + "\\" + keyPath);
                k.SetValue(name, value, kind);
            }
        }

        public static void Delete(string hive, string keyPath, string name)
        {
            try
            {
                using (RegistryKey root = Base(hive))
                using (RegistryKey k = root.OpenSubKey(keyPath, true))
                {
                    if (k != null) k.DeleteValue(name, false);
                }
            }
            catch { }
        }

        public static string Encode(object value, RegistryValueKind kind)
        {
            if (value == null) return "";
            switch (kind)
            {
                case RegistryValueKind.DWord: return Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord: return Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture);
                case RegistryValueKind.Binary: return Convert.ToBase64String((byte[])value);
                case RegistryValueKind.MultiString: return string.Join("\n", (string[])value);
                default: return Convert.ToString(value, CultureInfo.InvariantCulture);
            }
        }

        public static object Decode(string value, RegistryValueKind kind)
        {
            switch (kind)
            {
                case RegistryValueKind.DWord: return int.Parse(value, CultureInfo.InvariantCulture);
                case RegistryValueKind.QWord: return long.Parse(value, CultureInfo.InvariantCulture);
                case RegistryValueKind.Binary: return Convert.FromBase64String(value ?? "");
                case RegistryValueKind.MultiString: return (value ?? "").Length == 0 ? new string[0] : value.Split('\n');
                default: return value ?? "";
            }
        }

        public static string ToText(object value)
        {
            if (value == null) return "";
            if (value is string[]) return string.Join(", ", (string[])value);
            if (value is byte[]) return "[" + ((byte[])value).Length + " байт]";
            return Convert.ToString(value, CultureInfo.InvariantCulture);
        }

        public static bool Equal(object a, object b, RegistryValueKind kind)
        {
            try
            {
                switch (kind)
                {
                    case RegistryValueKind.DWord:
                        return Convert.ToInt32(a, CultureInfo.InvariantCulture) == Convert.ToInt32(b, CultureInfo.InvariantCulture);
                    case RegistryValueKind.QWord:
                        return Convert.ToInt64(a, CultureInfo.InvariantCulture) == Convert.ToInt64(b, CultureInfo.InvariantCulture);
                    case RegistryValueKind.Binary:
                        {
                            byte[] x = a as byte[]; byte[] y = b as byte[];
                            if (x == null || y == null || x.Length != y.Length) return false;
                            for (int i = 0; i < x.Length; i++) if (x[i] != y[i]) return false;
                            return true;
                        }
                    case RegistryValueKind.MultiString:
                        {
                            string[] x = a as string[]; string[] y = b as string[];
                            if (x == null || y == null || x.Length != y.Length) return false;
                            for (int i = 0; i < x.Length; i++) if (!string.Equals(x[i], y[i], StringComparison.Ordinal)) return false;
                            return true;
                        }
                    default:
                        return string.Equals(Convert.ToString(a, CultureInfo.InvariantCulture), Convert.ToString(b, CultureInfo.InvariantCulture), StringComparison.Ordinal);
                }
            }
            catch { return false; }
        }
    }

    public static class PowerPlan
    {
        public const string UltimateGuid = "e9a42b02-d5df-448d-aa00-03f14749eb61";
        public const string FpsForgeUltimateGuid = "f5a1c0de-7f3b-4c2d-9e1f-0a1b2c3d4e5f";
        public const string HighGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
        public const string BalancedGuid = "381b4222-f694-41f0-9685-ff5bb260df2e";
        public const string SaverGuid = "a1841308-3541-4fab-bc81-f71556f20b4a";

        public static string Run(string args, out int exitCode)
        {
            exitCode = -1;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("powercfg.exe", args);
                psi.UseShellExecute = false; psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                try { psi.StandardOutputEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
                try { psi.StandardErrorEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage); } catch { }
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(12000)) { try { p.Kill(); } catch { } return ""; }
                    exitCode = p.ExitCode;
                    return o + (string.IsNullOrEmpty(e) ? "" : "\n" + e);
                }
            }
            catch { return ""; }
        }

        public static bool GetActive(out string guid)
        {
            guid = "";
            int code;
            string o = Run("-getactivescheme", out code);
            Match m = Regex.Match(o, "([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})");
            if (m.Success) { guid = m.Groups[1].Value.ToLowerInvariant(); return true; }
            return false;
        }

        public static string FriendlyName(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return "Невідома схема";
            switch (guid.ToLowerInvariant())
            {
                case UltimateGuid: return "Максимальна продуктивність";
                case FpsForgeUltimateGuid: return "Максимальна продуктивність";
                case HighGuid: return "Висока продуктивність";
                case BalancedGuid: return "Збалансована";
                case SaverGuid: return "Економія енергії";
                default: return "Власна схема";
            }
        }

        public static bool IsHighPerformancePlan(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            string g = guid.ToLowerInvariant();
            return g == UltimateGuid || g == FpsForgeUltimateGuid || g == HighGuid;
        }

        public static bool IsUltimatePlan(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return false;
            string g = guid.ToLowerInvariant();
            return g == UltimateGuid || g == FpsForgeUltimateGuid;
        }

        public static bool SetActive(string guid)
        {
            int code;
            Run("-setactive " + guid, out code);
            if (code == 0) return true;
            string cur;
            return GetActive(out cur) && string.Equals(cur, guid, StringComparison.OrdinalIgnoreCase);
        }

        public static bool EnsureUltimate(out string guid)
        {
            bool created;
            return EnsureUltimate(out guid, out created);
        }

        public static bool EnsureUltimate(out string guid, out bool created)
        {
            guid = ""; created = false;
            int code;
            string list = Run("-list", out code);
            if (list.IndexOf(FpsForgeUltimateGuid, StringComparison.OrdinalIgnoreCase) >= 0) { guid = FpsForgeUltimateGuid; return true; }
            if (list.IndexOf(UltimateGuid, StringComparison.OrdinalIgnoreCase) >= 0) { guid = UltimateGuid; return true; }

            // Фіксований GUID: копію Ultimate Performance завжди легко знайти й прибрати під час відкату.
            string dup = Run("-duplicatescheme " + UltimateGuid + " " + FpsForgeUltimateGuid, out code);
            if (code == 0)
            {
                if (dup.IndexOf(FpsForgeUltimateGuid, StringComparison.OrdinalIgnoreCase) >= 0) { guid = FpsForgeUltimateGuid; created = true; return true; }
                MatchCollection ms = Regex.Matches(dup, "([0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12})");
                if (ms.Count > 0)
                {
                    guid = ms[ms.Count - 1].Groups[1].Value.ToLowerInvariant();
                    created = true;
                    return true;
                }
            }

            // Запасний варіант: High Performance є на кожній Windows.
            guid = HighGuid;
            return File.Exists(Environment.ExpandEnvironmentVariables(@"%WINDIR%\System32\powercfg.exe"));
        }

        public static bool DeleteScheme(string guid)
        {
            if (string.IsNullOrEmpty(guid)) return true;
            string g = guid.ToLowerInvariant();
            // Ніколи не чіпаємо вбудовані схеми Windows.
            if (g == UltimateGuid || g == HighGuid || g == BalancedGuid || g == SaverGuid) return true;
            int code;
            string o = Run("-delete " + guid, out code);
            if (code == 0) return true;
            string list = Run("-list", out code);
            return list.IndexOf(guid, StringComparison.OrdinalIgnoreCase) < 0;
        }

        public static bool DeleteFpsForgeScheme(string keepGuid)
        {
            if (string.Equals(keepGuid, FpsForgeUltimateGuid, StringComparison.OrdinalIgnoreCase)) return true;
            return DeleteScheme(FpsForgeUltimateGuid);
        }
    }

    public static class BackupManager
    {
        public static BackupState State = new BackupState();
        private static bool _loaded;

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;
            BackupState s = Storage.Load<BackupState>("backup.json", null);
            if (s != null) State = s;
            if (State.Entries == null) State.Entries = new List<RegBackup>();
            if (State.OriginalPowerPlanGuid == null) State.OriginalPowerPlanGuid = "";
            if (State.OriginalPowerPlanName == null) State.OriginalPowerPlanName = "";
            if (State.CreatedPowerPlanGuid == null) State.CreatedPowerPlanGuid = "";
            if (State.CreatedAt == null) State.CreatedAt = "";

            // Міграція старих бекапів: раніше записи не мали власника, тому визначаємо твік за ключем.
            for (int i = State.Entries.Count - 1; i >= 0; i--)
            {
                RegBackup b = State.Entries[i];
                if (b == null) { State.Entries.RemoveAt(i); continue; }
                if (b.Hive == null) b.Hive = "";
                if (b.Key == null) b.Key = "";
                if (b.Name == null) b.Name = "";
                if (b.Kind == null) b.Kind = "String";
                if (b.Value == null) b.Value = "";
                if (string.IsNullOrEmpty(b.Scope))
                {
                    if (string.Equals(b.TweakId, "startup", StringComparison.OrdinalIgnoreCase)) { b.Scope = "startup"; b.TweakId = ""; }
                    else b.Scope = "tweak";
                }
                if (ScopeOf(b) == "startup") b.TweakId = "";
                else if (string.IsNullOrEmpty(b.TweakId))
                {
                    TweakId? inferred = TweakEngine.InferTweakId(b);
                    if (inferred.HasValue) b.TweakId = inferred.Value.ToString();
                }
            }
        }

        public static void Reload() { _loaded = false; EnsureLoaded(); }

        public static void Save() { EnsureLoaded(); Storage.Save("backup.json", State); }

        public static string ScopeOf(RegBackup b)
        {
            if (b == null) return "tweak";
            if (!string.IsNullOrEmpty(b.Scope)) return b.Scope.ToLowerInvariant();
            return string.Equals(b.TweakId, "startup", StringComparison.OrdinalIgnoreCase) ? "startup" : "tweak";
        }

        public static RegBackup Find(string hive, string key, string name)
        {
            EnsureLoaded();
            foreach (RegBackup b in State.Entries)
                if (b.Hive == hive && string.Equals(b.Key, key, StringComparison.OrdinalIgnoreCase) && b.Name == name) return b;
            return null;
        }

        private static RegBackup Capture(string hive, string key, string name, string tweakId, string scope)
        {
            EnsureLoaded();
            RegBackup existing = Find(hive, key, name);
            if (existing != null)
            {
                if (ScopeOf(existing) == "tweak" && string.IsNullOrEmpty(existing.TweakId) && !string.IsNullOrEmpty(tweakId))
                {
                    existing.TweakId = tweakId;
                    Save();
                }
                return existing;
            }
            RegBackup b = new RegBackup();
            b.Hive = hive; b.Key = key; b.Name = name; b.CapturedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            b.TweakId = tweakId ?? ""; b.Scope = scope;
            object val; RegistryValueKind kind;
            bool exists = RegUtil.Read(hive, key, name, out val, out kind);
            b.Existed = exists;
            if (exists) { b.Kind = kind.ToString(); b.Value = RegUtil.Encode(val, kind); }
            else { b.Kind = "String"; b.Value = ""; }
            if (State.Entries.Count == 0 && string.IsNullOrEmpty(State.CreatedAt)) State.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            State.Entries.Add(b);
            Save();
            return b;
        }

        public static RegBackup BackupValue(string hive, string key, string name, string tweakId)
        {
            return Capture(hive, key, name, tweakId, "tweak");
        }

        public static RegBackup BackupStartupValue(string hive, string key, string name)
        {
            return Capture(hive, key, name, "", "startup");
        }

        public static RegBackup FindStartup(string hive, string approvedKey, string name)
        {
            EnsureLoaded();
            foreach (RegBackup b in State.Entries)
                if (ScopeOf(b) == "startup" && b.Hive == hive &&
                    string.Equals(b.Key, approvedKey, StringComparison.OrdinalIgnoreCase) && b.Name == name) return b;
            return null;
        }

        public static bool HasStartupBackup(string hive, string approvedKey, string name)
        {
            return FindStartup(hive, approvedKey, name) != null;
        }

        public static int CountStartupEntries()
        {
            EnsureLoaded();
            // Логічні записи автозавантаження: пара State + UserEnabledStartupOnce одного UWP-завдання — це один запис.
            int n = 0;
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (RegBackup b in State.Entries)
            {
                if (ScopeOf(b) != "startup") continue;
                bool uwpPair = b.Key != null && b.Key.IndexOf("AppModel\\SystemAppData", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    (string.Equals(b.Name, "State", StringComparison.OrdinalIgnoreCase) || string.Equals(b.Name, "UserEnabledStartupOnce", StringComparison.OrdinalIgnoreCase));
                string id = uwpPair ? b.Hive + "|" + b.Key : b.Hive + "|" + b.Key + "|" + b.Name;
                if (seen.Add(id)) n++;
            }
            return n;
        }

        public static void CapturePowerPlan()
        {
            EnsureLoaded();
            if (!string.IsNullOrEmpty(State.OriginalPowerPlanGuid)) return;
            string guid;
            if (PowerPlan.GetActive(out guid))
            {
                State.OriginalPowerPlanGuid = guid;
                State.OriginalPowerPlanName = PowerPlan.FriendlyName(guid);
                if (State.Entries.Count == 0 && string.IsNullOrEmpty(State.CreatedAt)) State.CreatedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
                Save();
            }
        }

        public static void MarkPowerPlanCreated(string guid)
        {
            EnsureLoaded();
            State.CreatedPowerPlanGuid = guid ?? "";
            Save();
        }

        public static void ClearPowerPlan()
        {
            EnsureLoaded();
            State.OriginalPowerPlanGuid = "";
            State.OriginalPowerPlanName = "";
            State.CreatedPowerPlanGuid = "";
            if (State.Entries.Count == 0) State = new BackupState();
            Save();
        }

        public static void RemoveEntry(RegBackup entry)
        {
            if (entry == null) return;
            List<RegBackup> one = new List<RegBackup>();
            one.Add(entry);
            RemoveEntries(one);
        }

        public static void RemoveEntries(List<RegBackup> entries)
        {
            EnsureLoaded();
            if (entries == null || entries.Count == 0) return;
            for (int i = State.Entries.Count - 1; i >= 0; i--)
            {
                RegBackup b = State.Entries[i];
                for (int j = 0; j < entries.Count; j++)
                {
                    if (object.ReferenceEquals(b, entries[j])) { State.Entries.RemoveAt(i); break; }
                }
            }
            if (State.Entries.Count == 0 && string.IsNullOrEmpty(State.OriginalPowerPlanGuid)) State = new BackupState();
            Save();
        }

        public static void RestoreOriginal(RegBackup b)
        {
            RegistryValueKind kind = RegistryValueKind.String;
            try { kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), b.Kind, true); } catch { }
            if (b.Existed)
            {
                object val = RegUtil.Decode(b.Value, kind);
                RegUtil.Write(b.Hive, b.Key, b.Name, val, kind);
                object got; RegistryValueKind gotKind;
                if (!RegUtil.Read(b.Hive, b.Key, b.Name, out got, out gotKind) || !RegUtil.Equal(got, val, kind))
                    throw new InvalidOperationException("Windows не прийняв відновлене значення " + b.Name);
            }
            else
            {
                RegUtil.Delete(b.Hive, b.Key, b.Name);
                object got; RegistryValueKind gotKind;
                if (RegUtil.Read(b.Hive, b.Key, b.Name, out got, out gotKind))
                    throw new InvalidOperationException("Не вдалося видалити значення " + b.Name);
            }
        }

        public static bool HasMachineEntries()
        {
            EnsureLoaded();
            foreach (RegBackup b in State.Entries) if (b.Hive == "HKLM") return true;
            return false;
        }

        public static bool HasTweakBackup(TweakId id)
        {
            EnsureLoaded();
            if (id == TweakId.PowerPlan && !string.IsNullOrEmpty(State.OriginalPowerPlanGuid)) return true;
            string sid = id.ToString();
            foreach (RegBackup b in State.Entries)
                if (ScopeOf(b) == "tweak" && string.Equals(b.TweakId, sid, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool HasAnyTweakBackup(IEnumerable<TweakId> ids)
        {
            if (ids == null) return false;
            foreach (TweakId id in ids) if (HasTweakBackup(id)) return true;
            return false;
        }

        public static bool HasMachineEntriesForTweaks(IEnumerable<TweakId> ids)
        {
            EnsureLoaded();
            HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ids != null) foreach (TweakId id in ids) set.Add(id.ToString());
            if (set.Contains(TweakId.PowerPlan.ToString()) && !string.IsNullOrEmpty(State.OriginalPowerPlanGuid)) return true;
            foreach (RegBackup b in State.Entries)
            {
                if (ScopeOf(b) != "tweak" || b.Hive != "HKLM") continue;
                if (set.Contains(b.TweakId ?? "")) return true;
            }
            return false;
        }

        public static int CountBackedUpTweaks(IEnumerable<TweakId> ids)
        {
            if (ids == null) return 0;
            int n = 0; HashSet<TweakId> seen = new HashSet<TweakId>();
            foreach (TweakId id in ids) if (seen.Add(id) && HasTweakBackup(id)) n++;
            return n;
        }

        public static int Count { get { EnsureLoaded(); return State.Entries.Count + (string.IsNullOrEmpty(State.OriginalPowerPlanGuid) ? 0 : 1); } }
        public static bool HasBackup { get { EnsureLoaded(); return State.Entries.Count > 0 || !string.IsNullOrEmpty(State.OriginalPowerPlanGuid); } }
    }

    // Widgets лишається в enum тільки для сумісності зі старими backup.json: твік прибрано з UI,
    // бо на Windows 11 26H2 запис політики Dsh блокує UCPD.sys.
    public enum TweakId { GameModeDvr, PowerPlan, Hags, PrioritySeparation, MouseAccel, VisualFx, BackgroundApps, KeyboardDelay, PowerThrottling, SearchIndexing, NetworkResponse, Widgets }

    public class Tweak
    {
        public TweakId Id { get; set; }
        public string Group { get; set; }
        public string Title { get; set; }
        public string Desc { get; set; }
        public string Impact { get; set; }
        public string Tag { get; set; }
        public bool Admin { get; set; }
        public bool Reboot { get; set; }
        public bool Recommended { get; set; }
        public IconKind Icon { get; set; }
    }

    public class BatchResult
    {
        public int Applied;
        public int Already;
        public int Failed;
        public bool RebootSuggested;
        public List<string> Errors = new List<string>();
    }

    public class RollbackResult
    {
        public bool Success;
        public int Restored;
        public int Failed;
        public bool RebootRequired;
        public string Message = "";
        public List<string> Errors = new List<string>();
        public List<string> Warnings = new List<string>();
        public List<TweakId> Tweaks = new List<TweakId>();
    }

    public static class TweakEngine
    {
        private class RegSpec
        {
            public string Hive, Key, Name;
            public RegistryValueKind Kind;
            public object OnValue, OffValue;
        }

        public static readonly List<Tweak> All = new List<Tweak>();
        private static readonly Dictionary<TweakId, List<RegSpec>> RegSpecs = new Dictionary<TweakId, List<RegSpec>>();
        private static bool _init;
        private const string OptionalGroup = "Опційно — за бажанням";
        private const string SearchServiceKey = @"SYSTEM\CurrentControlSet\Services\WSearch";

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        public static void EnsureInit()
        {
            if (_init) return;
            _init = true;
            SystemInfo.Load();

            All.Add(new Tweak { Id = TweakId.GameModeDvr, Group = "Ігровий режим і планування", Title = "Ігровий режим + вимкнений Game DVR",
                Desc = "Пріоритет гри в Windows та вимкнення фонового запису відео, який з'їдає FPS.", Impact = "менше фонового навантаження",
                Tag = "Безпечно", Admin = false, Reboot = false, Recommended = true, Icon = IconKind.Gamepad });
            All.Add(new Tweak { Id = TweakId.PowerPlan, Group = "Ігровий режим і планування", Title = "Максимальна схема живлення",
                Desc = "Активація Ultimate Performance: процесор не паркується, затримки мінімальні.", Impact = "оцінно +3…10% FPS у CPU-іграх",
                Tag = "Живлення", Admin = true, Reboot = false, Recommended = true, Icon = IconKind.Gauge });
            All.Add(new Tweak { Id = TweakId.Hags, Group = "Ігровий режим і планування", Title = "Апаратне планування GPU (HAGS)",
                Desc = "Відеокарта сама керує чергою кадрів. Потрібен Windows 10 2004+ і свіжий драйвер.", Impact = "стабільніший фрейм-тайм",
                Tag = "Потрібен ребут", Admin = true, Reboot = true, Recommended = true, Icon = IconKind.Layers });
            All.Add(new Tweak { Id = TweakId.PrioritySeparation, Group = "Ігровий режим і планування", Title = "Пріоритет активних потоків",
                Desc = "Win32PrioritySeparation = 0x26: короткі кванти часу та перевага вікну гри.", Impact = "менше мікрофризів",
                Tag = "Потрібен ребут", Admin = true, Reboot = true, Recommended = true, Icon = IconKind.Bolt });
            All.Add(new Tweak { Id = TweakId.MouseAccel, Group = "Відгук системи та введення", Title = "Вимкнути прискорення миші",
                Desc = "Прибирає змішування руху з пікселями — приціл стає передбачуваним.", Impact = "точність прицілу",
                Tag = "Безпечно", Admin = false, Reboot = false, Recommended = true, Icon = IconKind.Mouse });
            All.Add(new Tweak { Id = TweakId.VisualFx, Group = "Відгук системи та введення", Title = "Мінімум візуальних ефектів",
                Desc = "Вимикає анімації вікон, тіні та прозорість інтерфейсу Windows. Менше навантаження на GPU.", Impact = "оцінно +1…4% FPS на слабких CPU",
                Tag = "Інтерфейс", Admin = false, Reboot = false, Recommended = true, Icon = IconKind.Sparkles });

            // Необов'язкові твіки: окрема група, не входять до «Максимуму FPS».
            All.Add(new Tweak { Id = TweakId.BackgroundApps, Group = OptionalGroup, Title = "Вимкнути фонові застосунки Windows",
                Desc = "Store-застосунки не працюють у фоні. Менше фонового RAM/CPU; частина сповіщень може не приходити.", Impact = "менше фонового навантаження",
                Tag = "Опційно", Admin = false, Reboot = false, Recommended = false, Icon = IconKind.Dashboard });
            All.Add(new Tweak { Id = TweakId.KeyboardDelay, Group = OptionalGroup, Title = "Швидкий повтор клавіатури",
                Desc = "KeyboardDelay=0: швидший повтор клавіш. На FPS не впливає; можливо, потрібен перезахід у сеанс.", Impact = "відгук введення",
                Tag = "Опційно", Admin = false, Reboot = false, Recommended = false, Icon = IconKind.Clock });
            All.Add(new Tweak { Id = TweakId.PowerThrottling, Group = OptionalGroup, Title = "Вимкнути обмеження живлення CPU",
                Desc = "Power Throttling (EcoQoS): Windows не пригальмовує потоки гри. Помічніше на гібридних CPU.", Impact = "потенційно стабільніший фрейм-тайм",
                Tag = "Опційно", Admin = true, Reboot = true, Recommended = false, Icon = IconKind.Timer });
            All.Add(new Tweak { Id = TweakId.SearchIndexing, Group = OptionalGroup, Title = "Вимкнути індексацію Windows Search",
                Desc = "Зупиняє службу WSearch і вимикає її автозапуск. Пошук файлів стане повільнішим.", Impact = "менше CPU/диска у фоні",
                Tag = "Опційно", Admin = true, Reboot = false, Recommended = false, Icon = IconKind.Search });
            All.Add(new Tweak { Id = TweakId.NetworkResponse, Group = OptionalGroup, Title = "Мережевий відгук для ігор",
                Desc = "Знімає обмеження мережевих пакетів і резерву CPU для фону. Не додає FPS; може зменшити мережеві лаги.", Impact = "мережевий відгук",
                Tag = "Опційно", Admin = true, Reboot = true, Recommended = false, Icon = IconKind.Wifi });

            RegSpecs[TweakId.GameModeDvr] = new List<RegSpec> {
                D("HKCU", @"Software\Microsoft\GameBar", "AutoGameModeEnabled", 1, 0),
                D("HKCU", @"Software\Microsoft\GameBar", "AllowAutoGameMode", 1, 0),
                D("HKCU", @"System\GameConfigStore", "GameDVR_Enabled", 0, 1),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", 0, 1),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\GameDVR", "HistoricalCaptureEnabled", 0, 1)
            };
            RegSpecs[TweakId.Hags] = new List<RegSpec> {
                D("HKLM", @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers", "HwSchMode", 2, 1)
            };
            RegSpecs[TweakId.PrioritySeparation] = new List<RegSpec> {
                D("HKLM", @"SYSTEM\CurrentControlSet\Control\PriorityControl", "Win32PrioritySeparation", 38, 2)
            };
            RegSpecs[TweakId.MouseAccel] = new List<RegSpec> {
                S("HKCU", @"Control Panel\Mouse", "MouseSpeed", "0", "1"),
                S("HKCU", @"Control Panel\Mouse", "MouseThreshold1", "0", "6"),
                S("HKCU", @"Control Panel\Mouse", "MouseThreshold2", "0", "10")
            };
            RegSpecs[TweakId.VisualFx] = new List<RegSpec> {
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", 2, 0),
                S("HKCU", @"Control Panel\Desktop", "MenuShowDelay", "0", "400"),
                S("HKCU", @"Control Panel\Desktop", "DragFullWindows", "0", "1"),
                S("HKCU", @"Control Panel\Desktop\WindowMetrics", "MinAnimate", "0", "1"),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarAnimations", 0, 1),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewAlphaSelect", 0, 1),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ListviewShadow", 0, 1),
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "EnableTransparency", 0, 1)
            };
            RegSpecs[TweakId.BackgroundApps] = new List<RegSpec> {
                D("HKCU", @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, 0)
            };
            RegSpecs[TweakId.KeyboardDelay] = new List<RegSpec> {
                S("HKCU", @"Control Panel\Keyboard", "KeyboardDelay", "0", "1")
            };
            RegSpecs[TweakId.PowerThrottling] = new List<RegSpec> {
                D("HKLM", @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling", "PowerThrottlingOff", 1, 0)
            };
            RegSpecs[TweakId.SearchIndexing] = new List<RegSpec> {
                D("HKLM", SearchServiceKey, "Start", 4, 2)
            };
            RegSpecs[TweakId.NetworkResponse] = new List<RegSpec> {
                D("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "NetworkThrottlingIndex", -1, 10),
                D("HKLM", @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile", "SystemResponsiveness", 0, 20)
            };
        }

        private static RegSpec D(string hive, string key, string name, int on, int off)
        {
            return new RegSpec { Hive = hive, Key = key, Name = name, Kind = RegistryValueKind.DWord, OnValue = on, OffValue = off };
        }
        private static RegSpec S(string hive, string key, string name, string on, string off)
        {
            return new RegSpec { Hive = hive, Key = key, Name = name, Kind = RegistryValueKind.String, OnValue = on, OffValue = off };
        }

        public static Tweak Find(TweakId id)
        {
            EnsureInit();
            foreach (Tweak t in All) if (t.Id == id) return t;
            return null;
        }

        // Визначає власника старого запису бекапу, який ще не має поля TweakId.
        public static TweakId? InferTweakId(RegBackup b)
        {
            if (b == null) return null;
            if (string.Equals(b.Scope, "startup", StringComparison.OrdinalIgnoreCase)) return null;
            string k = (b.Key ?? "").ToLowerInvariant();
            if (k.IndexOf("graphicsdrivers", StringComparison.Ordinal) >= 0) return TweakId.Hags;
            if (k.IndexOf("prioritycontrol", StringComparison.Ordinal) >= 0) return TweakId.PrioritySeparation;
            if (k.IndexOf("powerthrottling", StringComparison.Ordinal) >= 0) return TweakId.PowerThrottling;
            if (k.IndexOf("backgroundaccessapplications", StringComparison.Ordinal) >= 0) return TweakId.BackgroundApps;
            if (k.IndexOf("\\services\\wsearch", StringComparison.Ordinal) >= 0) return TweakId.SearchIndexing;
            if (k.IndexOf("multimedia\\systemprofile", StringComparison.Ordinal) >= 0) return TweakId.NetworkResponse;
            if (k.IndexOf("policies\\microsoft\\dsh", StringComparison.Ordinal) >= 0) return TweakId.Widgets;
            if (k.IndexOf("control panel\\mouse", StringComparison.Ordinal) >= 0) return TweakId.MouseAccel;
            if (k.IndexOf("control panel\\keyboard", StringComparison.Ordinal) >= 0) return TweakId.KeyboardDelay;
            if (k.IndexOf("visualeffects", StringComparison.Ordinal) >= 0 ||
                k.IndexOf("control panel\\desktop", StringComparison.Ordinal) >= 0 ||
                k.IndexOf("explorer\\advanced", StringComparison.Ordinal) >= 0 ||
                k.IndexOf("themes\\personalize", StringComparison.Ordinal) >= 0) return TweakId.VisualFx;
            if (k.IndexOf("gamebar", StringComparison.Ordinal) >= 0 ||
                k.IndexOf("gameconfigstore", StringComparison.Ordinal) >= 0 ||
                k.IndexOf("gamedvr", StringComparison.Ordinal) >= 0) return TweakId.GameModeDvr;
            return null;
        }

        private static bool TryParseTweakId(string text, out TweakId id)
        {
            id = TweakId.GameModeDvr;
            if (string.IsNullOrEmpty(text)) return false;
            try { id = (TweakId)Enum.Parse(typeof(TweakId), text, true); return true; }
            catch { return false; }
        }

        public static bool IsAvailable(TweakId id)
        {
            EnsureInit();
            if (id == TweakId.Hags) return SystemInfo.BuildNumber >= 19041;
            if (id == TweakId.SearchIndexing)
            {
                object v; RegistryValueKind k;
                return RegUtil.Read("HKLM", SearchServiceKey, "Start", out v, out k);
            }
            return true;
        }

        public static bool IsActive(TweakId id)
        {
            EnsureInit();
            if (id == TweakId.PowerPlan)
            {
                string g;
                return PowerPlan.GetActive(out g) && PowerPlan.IsUltimatePlan(g);
            }
            List<RegSpec> specs;
            if (!RegSpecs.TryGetValue(id, out specs)) return false;
            foreach (RegSpec s in specs)
            {
                object v; RegistryValueKind k;
                if (!RegUtil.Read(s.Hive, s.Key, s.Name, out v, out k)) return false;
                if (s.Kind == RegistryValueKind.DWord)
                {
                    try { if (Convert.ToInt32(v, CultureInfo.InvariantCulture) != Convert.ToInt32(s.OnValue, CultureInfo.InvariantCulture)) return false; }
                    catch { return false; }
                }
                else
                {
                    if (!string.Equals(Convert.ToString(v), Convert.ToString(s.OnValue), StringComparison.Ordinal)) return false;
                }
            }
            return true;
        }

        public static string Detail(TweakId id)
        {
            if (id == TweakId.PowerPlan)
            {
                string g;
                if (PowerPlan.GetActive(out g)) return PowerPlan.FriendlyName(g);
                return "Невідомо";
            }
            if (id == TweakId.Hags)
            {
                if (!IsAvailable(id)) return "Потрібен Windows 10 2004+";
                return IsActive(id) ? "HwSchMode = 2" : "HwSchMode вимкнено";
            }
            if (id == TweakId.BackgroundApps) return IsActive(id) ? "Фонові застосунки вимкнено" : "Фонові застосунки дозволені";
            if (id == TweakId.KeyboardDelay) return IsActive(id) ? "Затримка 0 (швидко)" : "Стандартна затримка";
            if (id == TweakId.PowerThrottling) return IsActive(id) ? "Power Throttling вимкнено" : "Стандартний режим";
            if (id == TweakId.SearchIndexing) return IsActive(id) ? "Служба зупинена, автозапуск вимкнено" : "Служба активна";
            if (id == TweakId.NetworkResponse) return IsActive(id) ? "Мережеві обмеження знято" : "Стандартні обмеження";
            return IsActive(id) ? "Активно" : "Стандартні значення Windows";
        }

        // Повертає null у разі успіху, інакше — текст помилки.
        public static string Apply(TweakId id, bool on)
        {
            EnsureInit();
            Tweak t = Find(id);
            if (t == null) return "Невідомий твік";
            if (!IsAvailable(id)) return "Недоступно на цій версії Windows";
            if (IsActive(id) == on) return null;

            if (id == TweakId.PowerPlan) return ApplyPowerPlan(on);
            if (id == TweakId.SearchIndexing) return ApplySearchIndexing(on);

            List<RegSpec> specs = RegSpecs[id];
            if (!SystemInfo.IsAdmin)
            {
                foreach (RegSpec s in specs) if (s.Hive == "HKLM") return "Потрібні права адміністратора";
            }
            try
            {
                // Бекап робимо перед будь-якою зміною (і ввімкненням, і вимкненням):
                // тоді «Відкотити» поверне стан, який був до цього перемикання.
                foreach (RegSpec s in specs) BackupManager.BackupValue(s.Hive, s.Key, s.Name, id.ToString());
                foreach (RegSpec s in specs)
                {
                    object val = on ? s.OnValue : s.OffValue;
                    RegUtil.Write(s.Hive, s.Key, s.Name, val, s.Kind);
                }

                // Перевіряємо, що Windows справді записала кожне значення.
                foreach (RegSpec s in specs)
                {
                    object got; RegistryValueKind gotKind;
                    object expected = on ? s.OnValue : s.OffValue;
                    if (!RegUtil.Read(s.Hive, s.Key, s.Name, out got, out gotKind) || gotKind != s.Kind || !RegUtil.Equal(got, expected, s.Kind))
                        throw new InvalidOperationException("Перевірка запису не вдалася: " + s.Name);
                }

                if (id == TweakId.MouseAccel) ApplyMouseApiFromRegistry();
                else if (id == TweakId.VisualFx) ApplyFxApiFromRegistry();
                else if (id == TweakId.KeyboardDelay) ApplyKeyboardDelayFromRegistry();
                if (t.Reboot) MarkRebootPending();
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                DiscardBackupIfUnchanged(id);
                return "Потрібні права адміністратора";
            }
            catch (Exception ex)
            {
                DiscardBackupIfUnchanged(id);
                return ex.Message;
            }
        }

        // Якщо запис не відбувся, не залишаємо фальшивий бекап,
        // доки фактичний стан реєстру збігається з оригіналом.
        private static void DiscardBackupIfUnchanged(TweakId id)
        {
            try
            {
                BackupManager.EnsureLoaded();
                string sid = id.ToString();
                List<RegBackup> entries = new List<RegBackup>();
                foreach (RegBackup b in BackupManager.State.Entries)
                    if (BackupManager.ScopeOf(b) == "tweak" && string.Equals(b.TweakId, sid, StringComparison.OrdinalIgnoreCase)) entries.Add(b);
                if (entries.Count == 0) return;
                foreach (RegBackup b in entries)
                {
                    RegistryValueKind kind = RegistryValueKind.String;
                    try { kind = (RegistryValueKind)Enum.Parse(typeof(RegistryValueKind), b.Kind, true); } catch { }
                    object got; RegistryValueKind gotKind;
                    bool exists = RegUtil.Read(b.Hive, b.Key, b.Name, out got, out gotKind);
                    if (exists != b.Existed) return;
                    if (exists && !RegUtil.Equal(got, RegUtil.Decode(b.Value, kind), kind)) return;
                }
                BackupManager.RemoveEntries(entries);
            }
            catch { }
        }

        private static string ApplyPowerPlan(bool on)
        {
            if (!SystemInfo.IsAdmin) return "Потрібні права адміністратора";
            BackupManager.CapturePowerPlan();
            if (on)
            {
                string guid; bool created;
                if (!PowerPlan.EnsureUltimate(out guid, out created)) return "Не вдалося створити схему Ultimate Performance";
                if (created) BackupManager.MarkPowerPlanCreated(guid);
                if (!PowerPlan.SetActive(guid)) return "Не вдалося активувати схему живлення";
                return null;
            }
            else
            {
                if (!PowerPlan.SetActive(PowerPlan.BalancedGuid))
                {
                    if (!PowerPlan.SetActive(PowerPlan.HighGuid)) return "Не вдалося перемкнути схему живлення";
                }
                return null;
            }
        }

        private static bool RunSc(string arguments, out string output)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("sc.exe", arguments);
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(10000)) { try { p.Kill(); } catch { } return false; }
                    output = o + "\n" + e;
                    return p.ExitCode == 0;
                }
            }
            catch { return false; }
        }

        private static bool SearchServiceRunning()
        {
            string o;
            RunSc("query WSearch", out o);
            return Regex.IsMatch(o ?? "", @"STATE\s*:\s*\d+\s+RUNNING", RegexOptions.IgnoreCase);
        }

        private static bool StopSearchService()
        {
            if (!SearchServiceRunning()) return true;
            string o;
            RunSc("stop WSearch", out o);
            for (int i = 0; i < 30; i++)
            {
                if (!SearchServiceRunning()) return true;
                Thread.Sleep(300);
            }
            return !SearchServiceRunning();
        }

        private static bool StartSearchService()
        {
            if (SearchServiceRunning()) return true;
            string o;
            RunSc("start WSearch", out o);
            for (int i = 0; i < 30; i++)
            {
                if (SearchServiceRunning()) return true;
                Thread.Sleep(300);
            }
            return SearchServiceRunning();
        }

        private static string ApplySearchIndexing(bool on)
        {
            if (!SystemInfo.IsAdmin) return "Потрібні права адміністратора";
            if (!IsAvailable(TweakId.SearchIndexing)) return "Служба Windows Search недоступна";
            string scOutput = "";
            try
            {
                RegBackup existingStart = BackupManager.Find("HKLM", SearchServiceKey, "Start");
                if (existingStart == null || !BackupManager.State.SearchServiceCaptured)
                {
                    BackupManager.State.SearchServiceCaptured = true;
                    BackupManager.State.SearchWasRunning = SearchServiceRunning();
                    BackupManager.Save();
                }
                BackupManager.BackupValue("HKLM", SearchServiceKey, "Start", "SearchIndexing");
                BackupManager.BackupValue("HKLM", SearchServiceKey, "DelayedAutoStart", "SearchIndexing");
                if (on)
                {
                    if (!RunSc("config WSearch start= disabled", out scOutput))
                        throw new InvalidOperationException("Не вдалося вимкнути автозапуск WSearch: " + (scOutput ?? "").Trim());
                    if (!StopSearchService()) throw new InvalidOperationException("Не вдалося зупинити службу WSearch");
                }
                else
                {
                    if (!RunSc("config WSearch start= delayed-auto", out scOutput))
                        throw new InvalidOperationException("Не вдалося увімкнути автозапуск WSearch: " + (scOutput ?? "").Trim());
                    if (!StartSearchService()) throw new InvalidOperationException("Не вдалося запустити службу WSearch");
                }
                object got; RegistryValueKind gk;
                if (!RegUtil.Read("HKLM", SearchServiceKey, "Start", out got, out gk) || Convert.ToInt32(got, CultureInfo.InvariantCulture) != (on ? 4 : 2))
                    throw new InvalidOperationException("Перевірка запису служби WSearch не вдалася");
                return null;
            }
            catch (UnauthorizedAccessException) { return "Потрібні права адміністратора"; }
            catch (Exception ex) { return ex.Message; }
        }

        private static void RestoreSearchServiceState(bool wasRunning)
        {
            try
            {
                object sv, dv; RegistryValueKind sk, dk;
                int start = 2, delayed = 0;
                if (RegUtil.Read("HKLM", SearchServiceKey, "Start", out sv, out sk))
                    int.TryParse(Convert.ToString(sv, CultureInfo.InvariantCulture), out start);
                bool hasDelayed = RegUtil.Read("HKLM", SearchServiceKey, "DelayedAutoStart", out dv, out dk);
                if (hasDelayed) int.TryParse(Convert.ToString(dv, CultureInfo.InvariantCulture), out delayed);
                string mode = start == 0 ? "boot" : (start == 1 ? "system" : (start == 2 ? (delayed == 1 ? "delayed-auto" : "auto") : (start == 4 ? "disabled" : "demand")));
                string o;
                RunSc("config WSearch start= " + mode, out o);
                // sc config може змінити DelayedAutoStart; повертаємо точні оригінальні значення.
                RegUtil.Write("HKLM", SearchServiceKey, "Start", start, RegistryValueKind.DWord);
                if (hasDelayed) RegUtil.Write("HKLM", SearchServiceKey, "DelayedAutoStart", delayed, RegistryValueKind.DWord);
                else RegUtil.Delete("HKLM", SearchServiceKey, "DelayedAutoStart");
                if (wasRunning) StartSearchService();
                else StopSearchService();
            }
            catch { }
        }

        private static void ResetSearchCaptureIfNoBackup()
        {
            try
            {
                if (BackupManager.State.SearchServiceCaptured && !BackupManager.HasTweakBackup(TweakId.SearchIndexing))
                {
                    BackupManager.State.SearchServiceCaptured = false;
                    BackupManager.State.SearchWasRunning = false;
                    BackupManager.Save();
                }
            }
            catch { }
        }

        private static void ApplyMouseApiFromRegistry()
        {
            try
            {
                int[] mp = new int[] { 1, 6, 10 };
                object mv; RegistryValueKind mk;
                if (RegUtil.Read("HKCU", @"Control Panel\Mouse", "MouseSpeed", out mv, out mk)) int.TryParse(Convert.ToString(mv, CultureInfo.InvariantCulture), out mp[0]);
                if (RegUtil.Read("HKCU", @"Control Panel\Mouse", "MouseThreshold1", out mv, out mk)) int.TryParse(Convert.ToString(mv, CultureInfo.InvariantCulture), out mp[1]);
                if (RegUtil.Read("HKCU", @"Control Panel\Mouse", "MouseThreshold2", out mv, out mk)) int.TryParse(Convert.ToString(mv, CultureInfo.InvariantCulture), out mp[2]);
                Native.SystemParametersInfo(Native.SPI_SETMOUSE, 0, mp, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
            }
            catch { }
        }

        private static void ApplyFxApiFromRegistry()
        {
            try
            {
                int fxMode = 0;
                object fx; RegistryValueKind fk;
                if (RegUtil.Read("HKCU", @"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects", "VisualFXSetting", out fx, out fk))
                    int.TryParse(Convert.ToString(fx, CultureInfo.InvariantCulture), out fxMode);
                // 2 = «найкраща швидкодія»: ефекти мають лишитися вимкненими; інакше повертаємо стандартні ефекти.
                Native.SystemParametersInfo(Native.SPI_SETUIEFFECTS, fxMode == 2 ? 0u : 1u, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
            }
            catch { }
        }

        private static void ApplyKeyboardDelayFromRegistry()
        {
            try
            {
                int delay = 1;
                object dv; RegistryValueKind dk;
                if (RegUtil.Read("HKCU", @"Control Panel\Keyboard", "KeyboardDelay", out dv, out dk))
                    int.TryParse(Convert.ToString(dv, CultureInfo.InvariantCulture), out delay);
                if (delay < 0) delay = 0;
                if (delay > 3) delay = 3;
                Native.SystemParametersInfo(Native.SPI_SETKEYBOARDDELAY, (uint)delay, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
            }
            catch { }
        }

        private static void ApplyLiveForTweak(TweakId id)
        {
            if (id == TweakId.MouseAccel) ApplyMouseApiFromRegistry();
            else if (id == TweakId.VisualFx) ApplyFxApiFromRegistry();
            else if (id == TweakId.KeyboardDelay) ApplyKeyboardDelayFromRegistry();
        }

        public static bool IsRebootPending()
        {
            RebootState rs = Storage.Load<RebootState>("reboot.json", null);
            if (rs == null || !rs.Pending) return false;
            if (rs.BootTicks != GetTickCount64())
            {
                rs.Pending = false;
                Storage.Save("reboot.json", rs);
                return false;
            }
            return true;
        }

        public static void MarkRebootPending()
        {
            RebootState rs = new RebootState();
            rs.Pending = true; rs.BootTicks = GetTickCount64();
            Storage.Save("reboot.json", rs);
        }

        public static void ClearRebootPending()
        {
            RebootState rs = new RebootState();
            rs.Pending = false; rs.BootTicks = GetTickCount64();
            Storage.Save("reboot.json", rs);
        }

        public static BatchResult ApplyProfile(bool includeRebootTweaks, bool logIt = true)
        {
            EnsureInit();
            BatchResult res = new BatchResult();
            foreach (Tweak t in All)
            {
                if (!t.Recommended || !IsAvailable(t.Id)) continue;
                if (t.Reboot && !includeRebootTweaks) continue;
                if (IsActive(t.Id)) { res.Already++; continue; }
                string err = Apply(t.Id, true);
                if (err == null)
                {
                    res.Applied++;
                    if (t.Reboot) res.RebootSuggested = true;
                }
                else
                {
                    res.Failed++;
                    res.Errors.Add(t.Title + ": " + err);
                }
            }
            if (res.RebootSuggested && IsRebootPending()) res.RebootSuggested = true;
            if (logIt)
            {
                string name = includeRebootTweaks ? "Максимум FPS" : "Швидкий буст";
                AppLog.Add(name + ": застосовано " + res.Applied + ", вже було " + res.Already + (res.Failed > 0 ? ", помилок " + res.Failed : ""), res.Failed > 0 ? "warn" : "success");
            }
            return res;
        }

        private static bool IsRebootBackup(RegBackup b)
        {
            if (BackupManager.ScopeOf(b) == "startup") return false;
            TweakId id;
            if (TryParseTweakId(b.TweakId, out id))
            {
                Tweak t = Find(id);
                if (t != null) return t.Reboot;
            }
            string k = (b.Key ?? "").ToLowerInvariant();
            return k.IndexOf("graphicsdrivers", StringComparison.Ordinal) >= 0 ||
                   k.IndexOf("prioritycontrol", StringComparison.Ordinal) >= 0 ||
                   k.IndexOf("powerthrottling", StringComparison.Ordinal) >= 0;
        }

        private static void CleanupPowerPlanCopy(RollbackResult res)
        {
            string original = BackupManager.State.OriginalPowerPlanGuid ?? "";
            string created = BackupManager.State.CreatedPowerPlanGuid ?? "";
            if (!string.IsNullOrEmpty(original) && string.Equals(original, PowerPlan.FpsForgeUltimateGuid, StringComparison.OrdinalIgnoreCase)) return;
            if (!string.IsNullOrEmpty(created))
            {
                if (string.Equals(created, original, StringComparison.OrdinalIgnoreCase)) return;
                if (!PowerPlan.DeleteScheme(created))
                    res.Warnings.Add("Схему живлення відновлено, але копію FPS Forge не вдалося видалити. Її можна прибрати вручну в powercfg.");
            }
            else if (!string.IsNullOrEmpty(original) && !string.Equals(original, PowerPlan.FpsForgeUltimateGuid, StringComparison.OrdinalIgnoreCase))
            {
                // Сумісність зі старими бекапами, де CreatedPowerPlanGuid ще не зберігався.
                if (!PowerPlan.DeleteScheme(PowerPlan.FpsForgeUltimateGuid))
                    res.Warnings.Add("Схему живлення відновлено, але копію FPS Forge не вдалося видалити. Її можна прибрати вручну в powercfg.");
            }
        }

        private static string TitlesFor(List<TweakId> ids)
        {
            List<string> titles = new List<string>();
            foreach (TweakId id in ids)
            {
                Tweak t = Find(id);
                if (t != null) titles.Add(t.Title);
            }
            return string.Join(", ", titles.ToArray());
        }

        // Точковий відкат: повертає лише вибрані твіки, не чіпаючи решту бекапу.
        public static RollbackResult RollbackTweaks(IEnumerable<TweakId> ids)
        {
            EnsureInit();
            BackupManager.EnsureLoaded();
            RollbackResult res = new RollbackResult();
            HashSet<TweakId> wanted = new HashSet<TweakId>();
            List<TweakId> order = new List<TweakId>();
            if (ids != null)
            {
                foreach (TweakId id in ids)
                {
                    if (wanted.Add(id)) order.Add(id);
                }
            }
            if (wanted.Count == 0) { res.Success = true; res.Message = "Не вибрано жодного твіка."; return res; }

            if (!SystemInfo.IsAdmin && BackupManager.HasMachineEntriesForTweaks(order))
            {
                res.Success = false;
                res.Message = "Для відкату системних змін потрібні права адміністратора.";
                return res;
            }

            List<RegBackup> targets = new List<RegBackup>();
            HashSet<TweakId> hadBackup = new HashSet<TweakId>();
            foreach (RegBackup b in BackupManager.State.Entries)
            {
                if (BackupManager.ScopeOf(b) != "tweak") continue;
                TweakId owner;
                if (!TryParseTweakId(b.TweakId, out owner) || !wanted.Contains(owner)) continue;
                targets.Add(b); hadBackup.Add(owner);
            }
            bool hasPower = wanted.Contains(TweakId.PowerPlan) && !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid);
            if (hasPower) hadBackup.Add(TweakId.PowerPlan);
            if (targets.Count == 0 && !hasPower)
            {
                res.Success = true;
                res.Message = "Для вибраних твіків немає резервних копій — відкочувати нічого.";
                return res;
            }

            bool searchWasCaptured = BackupManager.State.SearchServiceCaptured;
            bool searchWasRunning = BackupManager.State.SearchWasRunning;
            bool searchRestored = false;
            List<RegBackup> restoredEntries = new List<RegBackup>();
            HashSet<TweakId> live = new HashSet<TweakId>();
            foreach (RegBackup b in targets)
            {
                try
                {
                    BackupManager.RestoreOriginal(b);
                    res.Restored++;
                    restoredEntries.Add(b);
                    TweakId owner;
                    if (TryParseTweakId(b.TweakId, out owner)) live.Add(owner);
                    if (TryParseTweakId(b.TweakId, out owner) && owner == TweakId.SearchIndexing) searchRestored = true;
                    if (IsRebootBackup(b)) res.RebootRequired = true;
                }
                catch (Exception ex)
                {
                    res.Failed++;
                    res.Errors.Add((b.Name ?? "?") + ": " + ex.Message);
                }
            }

            bool powerRestored = false;
            if (hasPower)
            {
                try
                {
                    if (PowerPlan.SetActive(BackupManager.State.OriginalPowerPlanGuid))
                    {
                        res.Restored++;
                        powerRestored = true;
                        CleanupPowerPlanCopy(res);
                    }
                    else
                    {
                        res.Failed++;
                        res.Errors.Add("Не вдалося повернути схему живлення");
                    }
                }
                catch (Exception ex) { res.Failed++; res.Errors.Add("Схема живлення: " + ex.Message); }
            }

            if (restoredEntries.Count > 0) BackupManager.RemoveEntries(restoredEntries);
            if (powerRestored) BackupManager.ClearPowerPlan();
            foreach (TweakId id in live) ApplyLiveForTweak(id);
            if (searchRestored && searchWasCaptured) RestoreSearchServiceState(searchWasRunning);
            ResetSearchCaptureIfNoBackup();

            foreach (TweakId id in order)
            {
                if (!hadBackup.Contains(id)) continue;
                if (!BackupManager.HasTweakBackup(id)) res.Tweaks.Add(id);
            }

            res.Success = res.Failed == 0;
            if (res.Success)
            {
                if (res.Tweaks.Count == 1)
                {
                    Tweak t = Find(res.Tweaks[0]);
                    res.Message = "Відкочено «" + (t == null ? res.Tweaks[0].ToString() : t.Title) + "». Інші твіки не змінювалися.";
                }
                else if (res.Tweaks.Count > 0)
                {
                    res.Message = "Відкочено твіків: " + res.Tweaks.Count + " (" + TitlesFor(res.Tweaks) + "). Інші твіки не змінювалися.";
                }
                else
                {
                    res.Message = "Відкат виконано.";
                }
            }
            else
            {
                res.Message = "Відновлено " + res.Restored + ", помилок " + res.Failed + ". Невдалі зміни залишені в резервній копії для повторної спроби.";
            }

            if (res.RebootRequired) MarkRebootPending();
            else if (!BackupManager.HasBackup) ClearRebootPending();
            AppLog.Add("Точковий відкат: " + res.Message, res.Success ? "rollback" : "error");
            return res;
        }

        public static RollbackResult RollbackAll()
        {
            EnsureInit();
            BackupManager.EnsureLoaded();
            RollbackResult res = new RollbackResult();
            if (!BackupManager.HasBackup) { res.Success = true; res.Message = "Резервна копія порожня — змін для відкату немає."; return res; }
            if (!SystemInfo.IsAdmin && (BackupManager.HasMachineEntries() || !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid)))
            {
                res.Success = false; res.Message = "Для відкату системних змін потрібні права адміністратора.";
                return res;
            }

            List<RegBackup> targets = new List<RegBackup>(BackupManager.State.Entries);
            List<RegBackup> restoredEntries = new List<RegBackup>();
            HashSet<TweakId> live = new HashSet<TweakId>();
            bool searchWasCaptured = BackupManager.State.SearchServiceCaptured;
            bool searchWasRunning = BackupManager.State.SearchWasRunning;
            bool searchRestored = false;
            foreach (RegBackup b in targets)
            {
                try
                {
                    BackupManager.RestoreOriginal(b);
                    res.Restored++;
                    restoredEntries.Add(b);
                    TweakId owner;
                    if (TryParseTweakId(b.TweakId, out owner)) live.Add(owner);
                    if (TryParseTweakId(b.TweakId, out owner) && owner == TweakId.SearchIndexing) searchRestored = true;
                    if (IsRebootBackup(b)) res.RebootRequired = true;
                }
                catch (Exception ex)
                {
                    res.Failed++; res.Errors.Add(b.Key + "\\" + b.Name + ": " + ex.Message);
                }
            }

            bool hadPower = !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid);
            bool powerOk = false;
            if (hadPower)
            {
                try
                {
                    if (PowerPlan.SetActive(BackupManager.State.OriginalPowerPlanGuid))
                    {
                        res.Restored++;
                        powerOk = true;
                        CleanupPowerPlanCopy(res);
                    }
                    else { res.Failed++; res.Errors.Add("Не вдалося повернути схему живлення"); }
                }
                catch (Exception ex) { res.Failed++; res.Errors.Add("Схема живлення: " + ex.Message); }
            }

            foreach (TweakId id in live) ApplyLiveForTweak(id);
            if (searchRestored && searchWasCaptured) RestoreSearchServiceState(searchWasRunning);

            if (res.Failed == 0)
            {
                BackupManager.State = new BackupState();
                BackupManager.Save();
                res.Success = true;
                res.Message = "Відновлено значень: " + res.Restored + ". Систему повернуто до початкового стану.";
            }
            else
            {
                if (restoredEntries.Count > 0) BackupManager.RemoveEntries(restoredEntries);
                if (powerOk) BackupManager.ClearPowerPlan(); else BackupManager.Save();
                ResetSearchCaptureIfNoBackup();
                res.Success = false;
                res.Message = "Відновлено " + res.Restored + ", помилок " + res.Failed + ". Частину змін не вдалося відкотити.";
            }

            if (res.Success)
            {
                if (res.RebootRequired) MarkRebootPending(); else ClearRebootPending();
            }
            AppLog.Add("Відкат: " + res.Message, res.Success ? "rollback" : "error");
            return res;
        }
    }
}
