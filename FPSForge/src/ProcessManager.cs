using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace FPSForge
{
    public class BackgroundProcessGroup
    {
        public string Name { get; set; }
        public string Title { get; set; }
        public List<int> Pids { get; set; }
        public long WorkingSet { get; set; }
        public BackgroundProcessGroup() { Pids = new List<int>(); Title = ""; }
        public int Count { get { return Pids.Count; } }
        public double MemoryMb { get { return WorkingSet / 1048576.0; } }
        public string DisplayName
        {
            get
            {
                return BackgroundProcessManager.FriendlyName(Name);
            }
        }
    }

    public static class BackgroundProcessManager
    {
        private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "explorer", "dwm", "taskhostw", "sihost", "ctfmon", "runtimebroker", "searchhost", "searchapp",
            "startmenuexperiencehost", "shellhost", "textinputhost", "applicationframehost", "msedgewebview2",
            "securityhealthsystray", "securityhealthservice", "nvdisplay.container", "nvcontainer", "conhost",
            "registry", "memory compression", "system", "idle", "fontdrvhost", "winlogon", "csrss", "smss",
            "services", "lsass", "wininit", "spoolsv", "audiodg", "dllhost", "taskmgr", "fpsforge",
            "deepseek harness", "dsh-cua-windows", "dsh-cua-animator", "powershell", "pwsh", "cmd",
            "windowsterminal", "openconsole", "searchindexer", "searchprotocolhost", "searchfilterhost",
            "smartscreen", "chxsmartscreen", "consent", "werfault", "taskhost", "lockapp", "logonui"
        };

        private static readonly HashSet<string> KnownBackground = new HashSet<string>(StringComparer.OrdinalIgnoreCase) {
            "discord", "steam", "steamwebhelper", "chrome", "msedge", "firefox", "brave", "opera", "vivaldi",
            "telegram", "slack", "spotify", "zoom", "teams", "ms-teams", "whatsapp", "viber", "obs64", "obs32",
            "epicgameslauncher", "battle.net", "battle.net helper", "livelywallpaper", "wallpaper32", "wallpaper64",
            "translucenttb", "claude", "codex", "chatgpt"
        };

        private static bool IsProtected(string name)
        {
            if (string.IsNullOrEmpty(name)) return true;
            string n = name.ToLowerInvariant();
            if (Protected.Contains(n)) return true;
            if (n.StartsWith("deepseek", StringComparison.Ordinal) || n.StartsWith("dsh-", StringComparison.Ordinal)) return true;
            return false;
        }

        public static bool IsProtectedProcessName(string name) { return IsProtected(name); }

        public static string FriendlyName(string name)
        {
            string n = name ?? "";
            string l = n.ToLowerInvariant();
            if (l == "firefox") return "Firefox";
            if (l == "msedge") return "Microsoft Edge";
            if (l == "chrome") return "Google Chrome";
            if (l == "steamwebhelper") return "Steam Web Helper";
            if (l == "codex") return "Codex";
            if (l == "translucenttb") return "TranslucentTB";
            if (l == "livelywallpaper") return "Lively Wallpaper";
            if (l == "wallpaper32" || l == "wallpaper64") return "Wallpaper Engine";
            if (n.Length == 0) return n;
            return char.ToUpperInvariant(n[0]) + n.Substring(1);
        }

        public static List<BackgroundProcessGroup> Scan(int maxGroups)
        {
            Dictionary<string, BackgroundProcessGroup> groups = new Dictionary<string, BackgroundProcessGroup>(StringComparer.OrdinalIgnoreCase);
            int ownPid = Process.GetCurrentProcess().Id;
            int ownSession = -1;
            try { ownSession = Process.GetCurrentProcess().SessionId; } catch { }
            Process[] procs = null;
            try { procs = Process.GetProcesses(); } catch { return new List<BackgroundProcessGroup>(); }
            foreach (Process p in procs)
            {
                try
                {
                    int pid = p.Id;
                    if (pid <= 4 || pid == ownPid) continue;
                    string name = p.ProcessName;
                    if (IsProtected(name)) continue;
                    if (ownSession >= 0)
                    {
                        try { if (p.SessionId != ownSession) continue; } catch { continue; }
                    }
                    string title = "";
                    try { title = p.MainWindowTitle ?? ""; } catch { }
                    bool candidate = KnownBackground.Contains(name) || !string.IsNullOrEmpty(title);
                    if (!candidate) continue;
                    long ws = 0;
                    try { ws = p.WorkingSet64; } catch { }
                    BackgroundProcessGroup g;
                    if (!groups.TryGetValue(name, out g))
                    {
                        g = new BackgroundProcessGroup();
                        g.Name = name;
                        groups[name] = g;
                    }
                    g.Pids.Add(pid);
                    g.WorkingSet += ws;
                    if (string.IsNullOrEmpty(g.Title) && !string.IsNullOrEmpty(title)) g.Title = title;
                }
                catch { }
                finally { try { p.Dispose(); } catch { } }
            }
            List<BackgroundProcessGroup> list = new List<BackgroundProcessGroup>();
            foreach (BackgroundProcessGroup g in groups.Values) list.Add(g);
            list.Sort(delegate(BackgroundProcessGroup a, BackgroundProcessGroup b)
            {
                int m = b.WorkingSet.CompareTo(a.WorkingSet);
                if (m != 0) return m;
                return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
            if (maxGroups > 0 && list.Count > maxGroups) list.RemoveRange(maxGroups, list.Count - maxGroups);
            return list;
        }

        public static int CloseGroups(IEnumerable<BackgroundProcessGroup> groups, List<string> errors)
        {
            int killed = 0;
            int ownPid = Process.GetCurrentProcess().Id;
            foreach (BackgroundProcessGroup g in groups)
            {
                foreach (int pid in g.Pids)
                {
                    if (pid == ownPid || pid <= 4) continue;
                    try
                    {
                        using (Process p = Process.GetProcessById(pid))
                        {
                            if (IsProtected(p.ProcessName)) continue;
                            if (!string.Equals(p.ProcessName, g.Name, StringComparison.OrdinalIgnoreCase)) continue;
                            p.Kill();
                            killed++;
                        }
                    }
                    catch (ArgumentException) { /* процес уже завершився */ }
                    catch (Exception ex)
                    {
                        if (errors != null) errors.Add(g.Name + ": " + ex.Message);
                    }
                }
            }
            return killed;
        }
    }
}
