using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace FPSForge
{
    public class StartupEntry
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Command { get; set; }
        public string Source { get; set; }
        public string SourceCode { get; set; }
        public string Hive { get; set; }
        public string RunKey { get; set; }
        public string ApprovedKey { get; set; }
        public string ApprovedName { get; set; }
        public bool Enabled { get; set; }
        public bool Admin { get; set; }
        public bool IsFolder { get; set; }
        public bool IsUwp { get; set; }
        public bool PolicyLocked { get; set; }
        public string UwpKeyPath { get; set; }
        public int UwpState { get; set; }
        public string FilePath { get; set; }
    }

    public static class StartupManager
    {
        public const string ApprovedRoot = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved";
        private const string AppModelRoot = @"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData";

        private class RunSource
        {
            public string Hive, RunKey, ApprovedKey, Source, SourceCode;
            public bool Admin;
        }

        private static readonly RunSource[] RunSources = new RunSource[] {
            new RunSource { Hive = "HKCU", RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = ApprovedRoot + @"\Run", Source = "Поточний користувач", SourceCode = "HKCU · Run", Admin = false },
            new RunSource { Hive = "HKCU", RunKey = @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = ApprovedRoot + @"\Run32", Source = "Поточний користувач (32-біт)", SourceCode = "HKCU · Run32", Admin = false },
            new RunSource { Hive = "HKLM", RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = ApprovedRoot + @"\Run", Source = "Усі користувачі", SourceCode = "HKLM · Run", Admin = true },
            new RunSource { Hive = "HKLM", RunKey = @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", ApprovedKey = ApprovedRoot + @"\Run32", Source = "Усі користувачі (32-біт)", SourceCode = "HKLM · Run32", Admin = true }
        };

        private static int PriorityRank(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n == "discord") return 0;
            if (n == "steam") return 1;
            if (n.StartsWith("roblox", StringComparison.Ordinal)) return 2;
            if (n.IndexOf("epicgameslauncher", StringComparison.Ordinal) >= 0) return 3;
            if (n == "spotify") return 4;
            if (n == "telegram") return 5;
            if (n.IndexOf("msedge", StringComparison.Ordinal) >= 0 || n.IndexOf("chrome", StringComparison.Ordinal) >= 0) return 6;
            if (n.IndexOf("firefox", StringComparison.Ordinal) >= 0) return 7;
            return 20;
        }

        public static List<StartupEntry> Scan()
        {
            List<StartupEntry> list = new List<StartupEntry>();
            foreach (RunSource src in RunSources)
            {
                try
                {
                    using (RegistryKey root = RegUtil.Base(src.Hive))
                    using (RegistryKey k = root.OpenSubKey(src.RunKey, false))
                    {
                        if (k == null) continue;
                        string[] names = k.GetValueNames();
                        foreach (string name in names)
                        {
                            if (string.IsNullOrEmpty(name)) continue;
                            object v = k.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                            if (v == null) continue;
                            StartupEntry e = new StartupEntry();
                            e.Name = name;
                            e.Command = RegUtil.ToText(v);
                            e.Source = src.Source;
                            e.SourceCode = src.SourceCode;
                            e.Hive = src.Hive;
                            e.RunKey = src.RunKey;
                            e.ApprovedKey = src.ApprovedKey;
                            e.ApprovedName = name;
                            e.Admin = src.Admin;
                            e.IsFolder = false;
                            e.Enabled = ReadApprovedEnabled(src.Hive, src.ApprovedKey, name);
                            e.Id = src.SourceCode + "|" + name;
                            list.Add(e);
                        }
                    }
                }
                catch { }
            }

            AddStartupFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.Startup), "HKCU", false, "Автозавантаження користувача", "HKCU · StartupFolder");
            AddStartupFolder(list, Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), "HKLM", true, "Спільне автозавантаження", "HKLM · StartupFolder");
            AddUwpStartupTasks(list);

            SortForDisplay(list);
            return list;
        }

        private static bool UwpStateEnabled(int state)
        {
            // Windows.ApplicationModel.StartupTaskState: 0 Disabled, 1 DisabledByUser, 2 Enabled, 3 DisabledByPolicy, 4 EnabledByPolicy.
            return state == 2 || state == 4;
        }

        private static string FriendlyUwpName(string packageFamily, string taskId)
        {
            string p = packageFamily ?? "";
            int u = p.LastIndexOf('_');
            if (u > 0) p = p.Substring(0, u);
            string low = p.ToLowerInvariant();
            if (low.StartsWith("claude", StringComparison.Ordinal)) return "Claude";
            if (low.IndexOf("livelywallpaper", StringComparison.Ordinal) >= 0) return "Lively Wallpaper";
            if (low.IndexOf("translucenttb", StringComparison.Ordinal) >= 0) return "TranslucentTB";
            if (low.IndexOf("windowsterminal", StringComparison.Ordinal) >= 0) return "Windows Terminal";
            if (low.IndexOf("openai.codex", StringComparison.Ordinal) >= 0) return "Codex";
            if (low.IndexOf("unityhub", StringComparison.Ordinal) >= 0) return "Unity Hub";

            int dot = p.IndexOf('.');
            string s = (dot >= 0 && dot + 1 < p.Length) ? p.Substring(dot + 1) : p;
            s = s.Replace('.', ' ').Replace('_', ' ');
            s = Regex.Replace(s, "([a-z0-9])([A-Z])", "$1 $2");
            s = Regex.Replace(s, "\\s+", " ").Trim();
            if (string.IsNullOrEmpty(s)) s = string.IsNullOrEmpty(taskId) ? packageFamily : taskId;
            return s ?? "Store-застосунок";
        }

        private static void AddUwpStartupTasks(List<StartupEntry> list)
        {
            // Store/MSIX-застосунки з extension windows.startup зберігають дозвіл у StartupTask (AppModel),
            // а не в Run/StartupApproved. Task Manager показує саме ці задачі окремо.
            try
            {
                using (RegistryKey root = Registry.CurrentUser.OpenSubKey(AppModelRoot, false))
                {
                    if (root == null) return;
                    foreach (string packageFamily in root.GetSubKeyNames())
                    {
                        try
                        {
                            using (RegistryKey pkg = root.OpenSubKey(packageFamily, false))
                            {
                                if (pkg == null) continue;
                                foreach (string taskId in pkg.GetSubKeyNames())
                                {
                                    object stateObj = null;
                                    object onceObj = null;
                                    try
                                    {
                                        using (RegistryKey task = pkg.OpenSubKey(taskId, false))
                                        {
                                            if (task == null) continue;
                                            stateObj = task.GetValue("State", null);
                                            onceObj = task.GetValue("UserEnabledStartupOnce", null);
                                        }
                                    }
                                    catch { continue; }
                                    if (stateObj == null || onceObj == null) continue;
                                    int state;
                                    try { state = Convert.ToInt32(stateObj, CultureInfo.InvariantCulture); }
                                    catch { continue; }
                                    if (state < 0 || state > 4) continue;

                                    StartupEntry e = new StartupEntry();
                                    e.Name = FriendlyUwpName(packageFamily, taskId);
                                    e.Command = "StartupTask · " + taskId;
                                    e.Source = "Застосунки Microsoft Store";
                                    e.SourceCode = "UWP · StartupTask";
                                    e.Hive = "HKCU";
                                    e.RunKey = "";
                                    e.ApprovedKey = "";
                                    e.ApprovedName = "";
                                    e.Admin = false;
                                    e.IsFolder = false;
                                    e.IsUwp = true;
                                    e.UwpKeyPath = AppModelRoot + "\\" + packageFamily + "\\" + taskId;
                                    e.UwpState = state;
                                    e.Enabled = UwpStateEnabled(state);
                                    e.PolicyLocked = (state == 3 || state == 4);
                                    e.Id = "UWP|" + packageFamily + "|" + taskId;
                                    list.Add(e);
                                }
                            }
                        }
                        catch { }
                    }
                }
            }
            catch { }
        }

        private static void AddStartupFolder(List<StartupEntry> list, string folder, string hive, bool admin, string source, string sourceCode)
        {
            if (string.IsNullOrEmpty(folder)) return;
            try
            {
                if (!Directory.Exists(folder)) return;
                string approved = ApprovedRoot + @"\StartupFolder";
                foreach (string file in Directory.GetFiles(folder))
                {
                    string fileName = Path.GetFileName(file);
                    if (string.IsNullOrEmpty(fileName) || string.Equals(fileName, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                    StartupEntry e = new StartupEntry();
                    e.Name = fileName;
                    e.Command = file;
                    e.Source = source;
                    e.SourceCode = sourceCode;
                    e.Hive = hive;
                    e.RunKey = "";
                    e.ApprovedKey = approved;
                    e.ApprovedName = fileName;
                    e.Admin = admin;
                    e.IsFolder = true;
                    e.FilePath = file;
                    e.Enabled = ReadApprovedEnabled(hive, approved, fileName);
                    e.Id = sourceCode + "|" + fileName;
                    list.Add(e);
                }
            }
            catch { }
        }

        private static void SortForDisplay(List<StartupEntry> list)
        {
            // Групи вже йдуть у сталому порядку джерел; всередині групи — відомі ігрові/чат-клієнти, далі за алфавітом.
            int[] sourceOrder = new int[list.Count];
            string[] sourceKeys = new string[16];
            int sc = 0;
            for (int i = 0; i < list.Count; i++)
            {
                int idx = -1;
                for (int j = 0; j < sc; j++) if (sourceKeys[j] == list[i].SourceCode) { idx = j; break; }
                if (idx < 0 && sc < sourceKeys.Length) { sourceKeys[sc] = list[i].SourceCode; idx = sc; sc++; }
                sourceOrder[i] = idx < 0 ? 99 : idx;
            }
            // Стабільне сортування вставками: спочатку порядок джерела, потім пріоритет, потім ім'я.
            for (int i = 1; i < list.Count; i++)
            {
                StartupEntry cur = list[i];
                int curRank = PriorityRank(cur.Name);
                int curSrc = sourceOrder[i];
                int j = i - 1;
                while (j >= 0)
                {
                    int rj = PriorityRank(list[j].Name);
                    int sj = sourceOrder[j];
                    bool after = sj > curSrc ||
                        (sj == curSrc && (rj > curRank ||
                        (rj == curRank && string.Compare(list[j].Name, cur.Name, StringComparison.OrdinalIgnoreCase) > 0)));
                    if (!after) break;
                    list[j + 1] = list[j];
                    sourceOrder[j + 1] = sourceOrder[j];
                    j--;
                }
                list[j + 1] = cur;
                sourceOrder[j + 1] = curSrc;
            }
        }

        public static bool ReadApprovedEnabled(string hive, string approvedKey, string name)
        {
            object v; RegistryValueKind kind;
            if (!RegUtil.Read(hive, approvedKey, name, out v, out kind)) return true;
            if (v is byte[])
            {
                byte[] b = (byte[])v;
                if (b.Length == 0) return true;
                // Молодший біт першого байта — прапорець «вимкнено» (03/07...). 02/06 — увімкнено.
                return (b[0] & 1) == 0;
            }
            try { return (Convert.ToInt32(v, CultureInfo.InvariantCulture) & 1) == 0; }
            catch { return true; }
        }

        private static bool EntryExists(StartupEntry e)
        {
            if (e == null) return false;
            if (e.IsUwp)
            {
                int st;
                return ReadUwpState(e.UwpKeyPath, out st);
            }
            if (e.IsFolder) return !string.IsNullOrEmpty(e.FilePath) && File.Exists(e.FilePath);
            object v; RegistryValueKind k;
            return RegUtil.Read(e.Hive, e.RunKey, e.Name, out v, out k);
        }

        private static bool ReadUwpState(string keyPath, out int state)
        {
            state = 0;
            object v; RegistryValueKind kind;
            if (!RegUtil.Read("HKCU", keyPath, "State", out v, out kind)) return false;
            try { state = Convert.ToInt32(v, CultureInfo.InvariantCulture); return true; }
            catch { return false; }
        }

        private static List<RegBackup> UwpBackups(StartupEntry e)
        {
            List<RegBackup> list = new List<RegBackup>();
            if (e == null || !e.IsUwp) return list;
            BackupManager.EnsureLoaded();
            foreach (RegBackup b in BackupManager.State.Entries)
                if (BackupManager.ScopeOf(b) == "startup" && b.Hive == e.Hive &&
                    string.Equals(b.Key, e.UwpKeyPath, StringComparison.OrdinalIgnoreCase)) list.Add(b);
            return list;
        }

        public static bool HasBackup(StartupEntry e)
        {
            if (e == null) return false;
            BackupManager.EnsureLoaded();
            if (e.IsUwp) return UwpBackups(e).Count > 0;
            return BackupManager.HasStartupBackup(e.Hive, e.ApprovedKey, e.ApprovedName);
        }

        private static byte[] DisabledBytes()
        {
            byte[] data = new byte[12];
            data[0] = 3; data[1] = 0; data[2] = 0; data[3] = 0;
            byte[] ft = BitConverter.GetBytes(DateTime.UtcNow.ToFileTimeUtc());
            Array.Copy(ft, 0, data, 4, 8);
            return data;
        }

        // Повертає null у разі успіху, інакше — текст помилки.
        public static string SetEnabled(StartupEntry e, bool enabled)
        {
            if (e == null) return "Запис не знайдено";
            if (e.Enabled == enabled) return null;
            if (e.Admin && !SystemInfo.IsAdmin) return "Потрібні права адміністратора";
            if (e.IsUwp) return SetUwpEnabled(e, enabled);
            if (!EntryExists(e)) return "Запис більше не існує. Онови список автозавантаження.";

            bool hadBackupBefore = BackupManager.FindStartup(e.Hive, e.ApprovedKey, e.ApprovedName) != null;
            BackupManager.BackupStartupValue(e.Hive, e.ApprovedKey, e.ApprovedName);
            RegBackup backup = BackupManager.FindStartup(e.Hive, e.ApprovedKey, e.ApprovedName);
            try
            {
                if (enabled)
                {
                    // Увімкнення = прибрати блокувальний запис StartupApproved (стан Windows за замовчуванням).
                    RegUtil.Delete(e.Hive, e.ApprovedKey, e.ApprovedName);
                }
                else
                {
                    RegUtil.Write(e.Hive, e.ApprovedKey, e.ApprovedName, DisabledBytes(), RegistryValueKind.Binary);
                }
                if (ReadApprovedEnabled(e.Hive, e.ApprovedKey, e.ApprovedName) != enabled)
                    throw new InvalidOperationException("Windows не підтвердив зміну стану автозавантаження");
                e.Enabled = enabled;
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                TryCancelFailedChange(e, backup, hadBackupBefore);
                return "Потрібні права адміністратора";
            }
            catch (Exception ex)
            {
                TryCancelFailedChange(e, backup, hadBackupBefore);
                return ex.Message;
            }
        }

        private static string SetUwpEnabled(StartupEntry e, bool enabled)
        {
            if (e.PolicyLocked) return "Стан цього завдання керується політикою Windows; зміна недоступна.";
            int current;
            if (!ReadUwpState(e.UwpKeyPath, out current)) return "Запис більше не існує. Онови список автозавантаження.";
            if (UwpStateEnabled(current) == enabled) { e.UwpState = current; e.Enabled = enabled; return null; }

            bool hadBackupBefore = HasBackup(e);
            BackupManager.BackupStartupValue(e.Hive, e.UwpKeyPath, "State");
            // UserEnabledStartupOnce потрібен, щоб Store-застосунок міг запуститися після ввімкнення в Task Manager.
            BackupManager.BackupStartupValue(e.Hive, e.UwpKeyPath, "UserEnabledStartupOnce");
            try
            {
                int target = enabled ? 2 : 1; // 2 = Enabled, 1 = DisabledByUser
                RegUtil.Write(e.Hive, e.UwpKeyPath, "State", target, RegistryValueKind.DWord);
                if (enabled) RegUtil.Write(e.Hive, e.UwpKeyPath, "UserEnabledStartupOnce", 1, RegistryValueKind.DWord);
                int got;
                if (!ReadUwpState(e.UwpKeyPath, out got) || got != target)
                    throw new InvalidOperationException("Windows не підтвердив зміну стану завдання запуску");
                e.UwpState = got;
                e.Enabled = enabled;
                e.PolicyLocked = false;
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                TryCancelFailedUwp(e, hadBackupBefore);
                return "Потрібні права адміністратора";
            }
            catch (Exception ex)
            {
                TryCancelFailedUwp(e, hadBackupBefore);
                return ex.Message;
            }
        }

        private static void TryCancelFailedUwp(StartupEntry e, bool hadBackupBefore)
        {
            if (!hadBackupBefore)
            {
                foreach (RegBackup b in UwpBackups(e))
                {
                    try
                    {
                        BackupManager.RestoreOriginal(b);
                        BackupManager.RemoveEntry(b);
                    }
                    catch { }
                }
            }
            int st;
            if (ReadUwpState(e.UwpKeyPath, out st)) { e.UwpState = st; e.Enabled = UwpStateEnabled(st); e.PolicyLocked = (st == 3 || st == 4); }
        }

        private static void TryCancelFailedChange(StartupEntry e, RegBackup backup, bool hadBackupBefore)
        {
            // Якщо запис не вдався, не залишаємо систему в підвішеному стані й не тримаємо фальшивий бекап.
            if (backup != null && !hadBackupBefore)
            {
                try
                {
                    BackupManager.RestoreOriginal(backup);
                    BackupManager.RemoveEntry(backup);
                }
                catch { }
            }
            try { e.Enabled = ReadApprovedEnabled(e.Hive, e.ApprovedKey, e.ApprovedName); } catch { }
        }

        public static bool HasBackups()
        {
            return BackupManager.CountStartupEntries() > 0;
        }

        public static bool HasMachineBackups()
        {
            BackupManager.EnsureLoaded();
            foreach (RegBackup b in BackupManager.State.Entries)
                if (BackupManager.ScopeOf(b) == "startup" && b.Hive == "HKLM") return true;
            return false;
        }

        public static RollbackResult RollbackEntry(StartupEntry e)
        {
            BackupManager.EnsureLoaded();
            RollbackResult res = new RollbackResult();
            if (e == null) { res.Success = false; res.Message = "Запис не знайдено."; return res; }
            if (e.IsUwp)
            {
                List<RegBackup> uwp = UwpBackups(e);
                if (uwp.Count == 0) { res.Success = false; res.Message = "Для цього запису немає резервної копії."; return res; }
                List<RegBackup> done = new List<RegBackup>();
                foreach (RegBackup u in uwp)
                {
                    try
                    {
                        BackupManager.RestoreOriginal(u);
                        done.Add(u); res.Restored++;
                    }
                    catch (Exception ex)
                    {
                        res.Failed++; res.Errors.Add((u.Name ?? "?") + ": " + ex.Message);
                    }
                }
                if (done.Count > 0) BackupManager.RemoveEntries(done);
                res.Success = res.Failed == 0;
                if (res.Success)
                {
                    res.Message = "Оригінальний стан «" + e.Name + "» відновлено.";
                    int st;
                    if (ReadUwpState(e.UwpKeyPath, out st)) { e.UwpState = st; e.Enabled = UwpStateEnabled(st); e.PolicyLocked = (st == 3 || st == 4); }
                }
                else
                {
                    res.Message = "Не вдалося відкотити «" + e.Name + "»: " + (res.Errors.Count > 0 ? res.Errors[0] : "помилка запису");
                }
                AppLog.Add("Автозапуск: " + res.Message, res.Success ? "rollback" : "error");
                return res;
            }
            RegBackup b = BackupManager.FindStartup(e.Hive, e.ApprovedKey, e.ApprovedName);
            if (b == null) { res.Success = false; res.Message = "Для цього запису немає резервної копії."; return res; }
            if (b.Hive == "HKLM" && !SystemInfo.IsAdmin)
            {
                res.Success = false; res.Message = "Для відкату цього запису потрібні права адміністратора.";
                return res;
            }
            try
            {
                BackupManager.RestoreOriginal(b);
                BackupManager.RemoveEntry(b);
                res.Restored = 1;
                res.Success = true;
                res.Message = "Оригінальний стан «" + e.Name + "» відновлено.";
                e.Enabled = ReadApprovedEnabled(e.Hive, e.ApprovedKey, e.ApprovedName);
            }
            catch (Exception ex)
            {
                res.Success = false; res.Failed = 1;
                res.Message = "Не вдалося відкотити «" + e.Name + "»: " + ex.Message;
            }
            AppLog.Add("Автозапуск: " + res.Message, res.Success ? "rollback" : "error");
            return res;
        }

        public static RollbackResult RollbackAll()
        {
            BackupManager.EnsureLoaded();
            RollbackResult res = new RollbackResult();
            List<RegBackup> targets = new List<RegBackup>();
            foreach (RegBackup b in BackupManager.State.Entries)
                if (BackupManager.ScopeOf(b) == "startup") targets.Add(b);
            if (targets.Count == 0)
            {
                res.Success = true; res.Message = "Змін автозавантаження немає — відкочувати нічого.";
                return res;
            }
            if (!SystemInfo.IsAdmin)
            {
                foreach (RegBackup b in targets) if (b.Hive == "HKLM")
                {
                    res.Success = false; res.Message = "Для відкату системних записів автозавантаження потрібні права адміністратора.";
                    return res;
                }
            }
            List<RegBackup> restored = new List<RegBackup>();
            foreach (RegBackup b in targets)
            {
                try
                {
                    BackupManager.RestoreOriginal(b);
                    restored.Add(b); res.Restored++;
                }
                catch (Exception ex)
                {
                    res.Failed++; res.Errors.Add((b.Name ?? "?") + ": " + ex.Message);
                }
            }
            if (restored.Count > 0) BackupManager.RemoveEntries(restored);
            res.Success = res.Failed == 0;
            res.Message = res.Success
                ? "Відновлено значень автозавантаження: " + res.Restored + "."
                : "Відновлено " + res.Restored + ", помилок " + res.Failed + ". Невдалі записи залишені в резервній копії.";
            AppLog.Add("Відкат автозапуску: " + res.Message, res.Success ? "rollback" : "error");
            return res;
        }
    }
}
