using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Microsoft.Win32;

namespace FPSForge
{
    // Внутрішньопроцесний регресійний прогін (компілюється tools\regress.ps1, не входить у FPSForge.exe).
    public static class Regression
    {
        private static readonly List<string> Lines = new List<string>();
        private static bool _failed;

        private static void Check(bool ok, string name)
        {
            Lines.Add((ok ? "PASS " : "FAIL ") + name);
            if (!ok) _failed = true;
        }

        private static void Note(string text) { Lines.Add("INFO " + text); }

        private static StartupEntry FindStartup(string name)
        {
            foreach (StartupEntry e in StartupManager.Scan()) if (e.Name == name) return e;
            return null;
        }

        private static StartupEntry FindUwpByKey(string keyPath)
        {
            foreach (StartupEntry e in StartupManager.Scan())
                if (e.IsUwp && string.Equals(e.UwpKeyPath, keyPath, StringComparison.OrdinalIgnoreCase)) return e;
            return null;
        }

        private static void ResetBackup()
        {
            BackupManager.State = new BackupState();
            BackupManager.Save();
        }

        private static bool ProbeHkcu(string key)
        {
            try
            {
                RegUtil.Write("HKCU", key, "Probe", 1, RegistryValueKind.DWord);
                try { Registry.CurrentUser.DeleteSubKeyTree(key, false); } catch { }
                return true;
            }
            catch { return false; }
        }

        public static string Run()
        {
            Lines.Clear(); _failed = false;
            string testKey = @"Software\FPSForge\SelfTest";
            string runKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
            string approvedKey = StartupManager.ApprovedRoot + @"\Run";
            string testName = "FPSForgeRegression-" + System.Diagnostics.Process.GetCurrentProcess().Id;
            string keyboardKey = @"Control Panel\Keyboard";
            string backgroundKey = @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications";
            bool restoreKeyboard = false;
            bool origKbExisted = false;
            object origKbVal = null;
            RegistryValueKind origKbKind = RegistryValueKind.String;
            int origDelay = 1;
            try
            {
                SystemInfo.Load();
                TweakEngine.EnsureInit();
                BackupManager.EnsureLoaded();

                // --- 1. Модель твіків і міграція старих бекапів ---
                int recommended = 0, optional = 0;
                foreach (Tweak t in TweakEngine.All) { if (t.Recommended) recommended++; else optional++; }
                Check(TweakEngine.All.Count == 11, "11 твіків у моделі (6 рекомендованих + 5 опційних)");
                Check(recommended == 6 && optional == 5, "6 рекомендованих, 5 опційних");
                Check(TweakEngine.Find(TweakId.PowerThrottling) != null, "PowerThrottling зареєстровано");
                Check(TweakEngine.Find(TweakId.BackgroundApps) != null, "BackgroundApps зареєстровано");
                Check(TweakEngine.Find(TweakId.SearchIndexing) != null, "SearchIndexing зареєстровано");
                Check(TweakEngine.Find(TweakId.NetworkResponse) != null, "NetworkResponse зареєстровано");
                Check(TweakEngine.Find(TweakId.Widgets) == null, "твік Widgets прибрано з UI");
                CpuTopologyInfo cpuProfileTopo = CpuAffinity.Topology();
                Check(cpuProfileTopo.LogicalCount == Environment.ProcessorCount, "CPU-профіль: логічних потоків = ProcessorCount");
                Check(CpuAffinity.CountBits(cpuProfileTopo.AllMask) == cpuProfileTopo.LogicalCount, "CPU-профіль: повна маска всіх потоків");
                GameEntry cpuProfileGame = new GameEntry();
                cpuProfileGame.CpuMode = "manual"; cpuProfileGame.CpuMask = "0F0";
                ulong cpuProfileMask; string cpuProfileError;
                bool cpuProfileOk = CpuAffinity.TryResolve(cpuProfileGame, out cpuProfileTopo, out cpuProfileMask, out cpuProfileError);
                Check(cpuProfileOk && CpuAffinity.CountBits(cpuProfileMask) == 4, "CPU-профіль: ручна маска 0F0 = 4 потоки");
                cpuProfileGame.CpuMode = "nosmt";
                cpuProfileOk = CpuAffinity.TryResolve(cpuProfileGame, out cpuProfileTopo, out cpuProfileMask, out cpuProfileError);
                Check(cpuProfileOk && cpuProfileMask == cpuProfileTopo.NoSmtMask, "CPU-профіль: без SMT = один потік на фізичне ядро");
                cpuProfileGame.CpuMode = "manual"; cpuProfileGame.CpuMask = "0";
                cpuProfileOk = CpuAffinity.TryResolve(cpuProfileGame, out cpuProfileTopo, out cpuProfileMask, out cpuProfileError);
                Check(!cpuProfileOk && cpuProfileMask == 0, "CPU-профіль: нульова маска відхилена");
                RegBackup legacy = new RegBackup();
                legacy.Key = @"Control Panel\Mouse"; legacy.Name = "MouseSpeed";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.MouseAccel, "міграція: MouseAccel");
                legacy.Key = @"Control Panel\Desktop\WindowMetrics"; legacy.Name = "MinAnimate";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.VisualFx, "міграція: MinAnimate -> VisualFx");
                legacy.Key = @"SOFTWARE\Policies\Microsoft\Dsh"; legacy.Name = "AllowNewsAndInterests";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.Widgets, "міграція: Widgets");
                legacy.Key = @"Control Panel\Keyboard"; legacy.Name = "KeyboardDelay";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.KeyboardDelay, "міграція: KeyboardDelay");
                legacy.Key = @"SYSTEM\CurrentControlSet\Control\Power\PowerThrottling"; legacy.Name = "PowerThrottlingOff";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.PowerThrottling, "міграція: PowerThrottling");
                legacy.Key = @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications"; legacy.Name = "GlobalUserDisabled";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.BackgroundApps, "міграція: BackgroundApps");
                legacy.Key = @"SYSTEM\CurrentControlSet\Services\WSearch"; legacy.Name = "Start";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.SearchIndexing, "міграція: SearchIndexing");
                legacy.Key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Multimedia\SystemProfile"; legacy.Name = "NetworkThrottlingIndex";
                Check(TweakEngine.InferTweakId(legacy) == TweakId.NetworkResponse, "міграція: NetworkResponse");

                // --- 1b. Чиста логіка власників бекапу (без запису в реєстр) ---
                ResetBackup();
                RegBackup m1 = new RegBackup(); m1.Hive = "HKCU"; m1.Key = testKey; m1.Name = "X"; m1.TweakId = "KeyboardDelay"; m1.Scope = "tweak";
                RegBackup m2 = new RegBackup(); m2.Hive = "HKCU"; m2.Key = testKey; m2.Name = "Y"; m2.TweakId = "MouseAccel"; m2.Scope = "tweak";
                RegBackup m3 = new RegBackup(); m3.Hive = "HKCU"; m3.Existed = false; m3.Scope = "startup"; m3.Key = StartupManager.ApprovedRoot + @"\Run"; m3.Name = "DiscordBackupProbe";
                RegBackup m4 = new RegBackup(); m4.Hive = "HKLM"; m4.Key = @"SYSTEM\CurrentControlSet\Control\GraphicsDrivers"; m4.Name = "HwSchMode"; m4.TweakId = "Hags"; m4.Scope = "tweak";
                BackupManager.State.Entries.Add(m1); BackupManager.State.Entries.Add(m2); BackupManager.State.Entries.Add(m3); BackupManager.State.Entries.Add(m4);
                BackupManager.State.OriginalPowerPlanGuid = "11111111-1111-1111-1111-111111111111";
                Check(BackupManager.HasTweakBackup(TweakId.KeyboardDelay), "HasTweakBackup знаходить KeyboardDelay");
                Check(!BackupManager.HasTweakBackup(TweakId.VisualFx), "HasTweakBackup не бачить відсутній VisualFx");
                Check(BackupManager.HasTweakBackup(TweakId.PowerPlan), "HasTweakBackup бачить схему живлення");
                Check(BackupManager.CountBackedUpTweaks(new TweakId[] { TweakId.KeyboardDelay, TweakId.MouseAccel, TweakId.VisualFx, TweakId.PowerPlan }) == 3, "CountBackedUpTweaks рахує лише наявні");
                Check(BackupManager.CountStartupEntries() == 1 && BackupManager.HasStartupBackup("HKCU", StartupManager.ApprovedRoot + @"\Run", "DiscordBackupProbe"), "startup-бекап окремо від твіків");
                Check(BackupManager.HasMachineEntriesForTweaks(new TweakId[] { TweakId.Hags }), "HKLM-твік вимагає адміна у HasMachineEntriesForTweaks");
                Check(!BackupManager.HasMachineEntriesForTweaks(new TweakId[] { TweakId.KeyboardDelay }), "HKCU-твік не вимагає адміна");
                if (!SystemInfo.IsAdmin)
                {
                    RollbackResult adminRes = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.Hags });
                    Check(!adminRes.Success && adminRes.Message.IndexOf("адміністратор", StringComparison.OrdinalIgnoreCase) >= 0, "без адміна відкат HKLM-твіка відхиляється до запису");
                    Check(TweakEngine.Apply(TweakId.Hags, !TweakEngine.IsActive(TweakId.Hags)) == "Потрібні права адміністратора", "без адміна Apply(HAGS) відхиляється");
                }
                List<StartupEntry> scan = StartupManager.Scan();
                bool scanOk = true;
                bool matchedEnabled = true;
                bool foundAdminEntry = false;
                foreach (StartupEntry se in scan)
                {
                    if (se == null || string.IsNullOrEmpty(se.Id) || string.IsNullOrEmpty(se.SourceCode)) scanOk = false;
                    if (se != null && !se.IsUwp && se.Enabled != StartupManager.ReadApprovedEnabled(se.Hive, se.ApprovedKey, se.ApprovedName)) matchedEnabled = false;
                    if (se != null && se.Admin) foundAdminEntry = true;
                }
                Check(scanOk, "Scan повертає коректні записи (" + scan.Count + ")");
                Check(matchedEnabled, "стан Enabled збігається з StartupApproved");
                if (foundAdminEntry && !SystemInfo.IsAdmin)
                {
                    StartupEntry adminSe = null;
                    foreach (StartupEntry se in scan) if (se.Admin && se.Enabled) { adminSe = se; break; }
                    if (adminSe != null) Check(StartupManager.SetEnabled(adminSe, false) == "Потрібні права адміністратора", "без адміна зміна HKLM-автозапуску відхиляється");
                }
                Check(StartupManager.SetEnabled(null, false) != null, "SetEnabled(null) повертає помилку, а не падає");
                ResetBackup();

                bool canWriteHkcu = ProbeHkcu(testKey);
                Note(canWriteHkcu ? "HKCU writable: повний регресійний прогін" : "SKIP registry-mutating tests: sandbox denies HKCU writes");
                if (canWriteHkcu)
                {
                // --- 2. Точковий відкат не чіпає сусідні записи ---
                ResetBackup();
                try { Registry.CurrentUser.DeleteSubKeyTree(testKey, false); } catch { }
                RegUtil.Write("HKCU", testKey, "A", 111, RegistryValueKind.DWord);
                RegUtil.Write("HKCU", testKey, "B", "orig", RegistryValueKind.String);
                RegUtil.Write("HKCU", testKey + "\\Other", "D", 555, RegistryValueKind.DWord);
                BackupManager.BackupValue("HKCU", testKey, "A", "KeyboardDelay");
                BackupManager.BackupValue("HKCU", testKey, "B", "KeyboardDelay");
                BackupManager.BackupValue("HKCU", testKey, "C", "KeyboardDelay"); // C не існувало
                BackupManager.BackupValue("HKCU", testKey + "\\Other", "D", "MouseAccel");
                RegUtil.Write("HKCU", testKey, "A", 222, RegistryValueKind.DWord);
                RegUtil.Write("HKCU", testKey, "B", "changed", RegistryValueKind.String);
                RegUtil.Write("HKCU", testKey, "C", "new", RegistryValueKind.String);
                RegUtil.Write("HKCU", testKey + "\\Other", "D", 999, RegistryValueKind.DWord);

                RollbackResult r = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.KeyboardDelay });
                Check(r.Success, "вибірковий відкат KeyboardDelay успішний");
                object av = null, bv = null, cv = null, dv = null; RegistryValueKind k;
                RegUtil.Read("HKCU", testKey, "A", out av, out k);
                RegUtil.Read("HKCU", testKey, "B", out bv, out k);
                bool cExists = RegUtil.Read("HKCU", testKey, "C", out cv, out k);
                RegUtil.Read("HKCU", testKey + "\\Other", "D", out dv, out k);
                Check(Convert.ToInt32(av, CultureInfo.InvariantCulture) == 111, "відновлено DWORD A=111");
                Check(Convert.ToString(bv, CultureInfo.InvariantCulture) == "orig", "відновлено String B=orig");
                Check(!cExists, "значення C, якого не існувало, видалено");
                Check(Convert.ToInt32(dv, CultureInfo.InvariantCulture) == 999, "сусідній бекап MouseAccel не чіпався (D=999)");
                Check(!BackupManager.HasTweakBackup(TweakId.KeyboardDelay), "бекап KeyboardDelay очищено");
                Check(BackupManager.HasTweakBackup(TweakId.MouseAccel), "бекап MouseAccel залишився");

                RollbackResult r2 = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.MouseAccel });
                RegUtil.Read("HKCU", testKey + "\\Other", "D", out dv, out k);
                Check(r2.Success && Convert.ToInt32(dv, CultureInfo.InvariantCulture) == 555, "другий вибірковий відкат повертає D=555");
                Check(!BackupManager.HasBackup, "бекап порожній після двох точкових відкатів");
                try { Registry.CurrentUser.DeleteSubKeyTree(testKey, false); } catch { }

                // --- 3. Реальний Apply + точковий відкат KeyboardDelay ---
                ResetBackup();
                if (RegUtil.Read("HKCU", keyboardKey, "KeyboardDelay", out origKbVal, out origKbKind))
                {
                    origKbExisted = true;
                    if (origKbKind == RegistryValueKind.String)
                    {
                        int.TryParse(Convert.ToString(origKbVal, CultureInfo.InvariantCulture), out origDelay);
                        restoreKeyboard = true;
                    }
                }
                if (restoreKeyboard)
                {
                    RegUtil.Write("HKCU", keyboardKey, "KeyboardDelay", "1", RegistryValueKind.String);
                    string err = TweakEngine.Apply(TweakId.KeyboardDelay, true);
                    Check(err == null, "Apply(KeyboardDelay, true): без помилки");
                    Check(TweakEngine.IsActive(TweakId.KeyboardDelay), "KeyboardDelay активний після Apply");
                    Check(BackupManager.HasTweakBackup(TweakId.KeyboardDelay), "перед зміною створено бекап KeyboardDelay");
                    object now = null; RegistryValueKind nk;
                    RegUtil.Read("HKCU", keyboardKey, "KeyboardDelay", out now, out nk);
                    Check(Convert.ToString(now, CultureInfo.InvariantCulture) == "0", "реєстр KeyboardDelay=0");
                    RollbackResult kr = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.KeyboardDelay });
                    RegUtil.Read("HKCU", keyboardKey, "KeyboardDelay", out now, out nk);
                    Check(kr.Success, "точковий відкат реального KeyboardDelay успішний");
                    Check(Convert.ToString(now, CultureInfo.InvariantCulture) == "1", "KeyboardDelay повернуто до стану перед Apply (1)");
                    Check(!BackupManager.HasBackup, "бекап очищено після реального відкату");

                    // Вимкнення вже активної опції теж має зберегти стан «до зміни».
                    ResetBackup();
                    RegUtil.Write("HKCU", keyboardKey, "KeyboardDelay", "0", RegistryValueKind.String);
                    string errOff = TweakEngine.Apply(TweakId.KeyboardDelay, false);
                    object offNow = null; RegistryValueKind ok;
                    RegUtil.Read("HKCU", keyboardKey, "KeyboardDelay", out offNow, out ok);
                    Check(errOff == null, "Apply(KeyboardDelay, false) без помилки");
                    Check(Convert.ToString(offNow, CultureInfo.InvariantCulture) == "1", "вимкнення записує KeyboardDelay=1");
                    Check(BackupManager.HasTweakBackup(TweakId.KeyboardDelay), "вимкнення створило бекап вихідного значення");
                    RollbackResult or = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.KeyboardDelay });
                    object restoredOff = null; RegistryValueKind rkOff;
                    RegUtil.Read("HKCU", keyboardKey, "KeyboardDelay", out restoredOff, out rkOff);
                    Check(or.Success && Convert.ToString(restoredOff, CultureInfo.InvariantCulture) == "0", "відкат після вимкнення повертає 0");
                    Check(!BackupManager.HasBackup, "бекап очищено після відкату вимкнення");
                }
                else
                {
                    Note("реальний KeyboardDelay тест пропущено: оригінальне значення не є String");
                }

                // --- 3b. Фонові застосунки: Apply + точковий відкат ---
                ResetBackup();
                {
                    bool oldBaExists = false;
                    object oldBa = null; RegistryValueKind oldBaKind = RegistryValueKind.DWord;
                    oldBaExists = RegUtil.Read("HKCU", backgroundKey, "GlobalUserDisabled", out oldBa, out oldBaKind);
                    try
                    {
                        // Тест має починатися зі стану «фонові застосунки дозволені», навіть якщо користувач уже ввімкнув твік.
                        RegUtil.Write("HKCU", backgroundKey, "GlobalUserDisabled", 0, RegistryValueKind.DWord);
                        string baErr = TweakEngine.Apply(TweakId.BackgroundApps, true);
                        object baNow = null; RegistryValueKind baKind;
                        RegUtil.Read("HKCU", backgroundKey, "GlobalUserDisabled", out baNow, out baKind);
                        Check(baErr == null, "Apply(BackgroundApps, true) без помилки");
                        Check(Convert.ToInt32(baNow, CultureInfo.InvariantCulture) == 1, "GlobalUserDisabled=1");
                        Check(BackupManager.HasTweakBackup(TweakId.BackgroundApps), "BackgroundApps: створено бекап");
                        RollbackResult baRes = TweakEngine.RollbackTweaks(new TweakId[] { TweakId.BackgroundApps });
                        object baBack = null; RegistryValueKind baBackKind;
                        bool baBackExists = RegUtil.Read("HKCU", backgroundKey, "GlobalUserDisabled", out baBack, out baBackKind);
                        Check(baRes.Success, "BackgroundApps: точковий відкат успішний");
                        Check(baBackExists && Convert.ToInt32(baBack, CultureInfo.InvariantCulture) == 0, "BackgroundApps: відкат повертає значення 0");
                        Check(!BackupManager.HasBackup, "BackgroundApps: бекап очищено");
                    }
                    finally
                    {
                        try
                        {
                            if (oldBaExists) RegUtil.Write("HKCU", backgroundKey, "GlobalUserDisabled", oldBa, oldBaKind);
                            else RegUtil.Delete("HKCU", backgroundKey, "GlobalUserDisabled");
                        }
                        catch { _failed = true; Lines.Add("WARN не вдалося відновити GlobalUserDisabled"); }
                        ResetBackup();
                    }
                }

                // --- 4. Автозавантаження: вимкнення/увімкнення + точковий відкат ---
                ResetBackup();
                RegUtil.Write("HKCU", runKey, testName, "\"C:\\Windows\\System32\\cmd.exe\" /c exit 0", RegistryValueKind.String);
                RegUtil.Delete("HKCU", approvedKey, testName);
                StartupEntry se = FindStartup(testName);
                Check(se != null, "Scan знаходить тестовий Run-запис");
                if (se != null)
                {
                    Check(se.Enabled, "новий Run-запис без StartupApproved вважається увімкненим");
                    string e1 = StartupManager.SetEnabled(se, false);
                    object raw = null; RegistryValueKind rk;
                    bool hasApproved = RegUtil.Read("HKCU", approvedKey, testName, out raw, out rk);
                    byte[] rawBytes = raw as byte[];
                    Check(e1 == null, "SetEnabled(false) без помилки");
                    Check(hasApproved && rk == RegistryValueKind.Binary && rawBytes != null && rawBytes.Length == 12 && rawBytes[0] == 3, "StartupApproved отримав 12-байтний блоб зі станом 03");
                    Check(!StartupManager.ReadApprovedEnabled("HKCU", approvedKey, testName), "стан після вимкнення — вимкнено");
                    Check(BackupManager.HasStartupBackup("HKCU", approvedKey, testName), "створено бекап StartupApproved");
                    StartupEntry seOff = FindStartup(testName);
                    Check(seOff != null && !seOff.Enabled, "повторний Scan бачить запис вимкненим");
                    RollbackResult sr = StartupManager.RollbackEntry(seOff);
                    object after = null; RegistryValueKind ak;
                    bool stillApproved = RegUtil.Read("HKCU", approvedKey, testName, out after, out ak);
                    Check(sr.Success && !stillApproved, "RollbackEntry прибирає створений StartupApproved");
                    StartupEntry seOn = FindStartup(testName);
                    Check(seOn != null && seOn.Enabled, "після відкату запис знову увімкнений");
                    Check(!BackupManager.HasStartupBackup("HKCU", approvedKey, testName), "бекап StartupApproved очищено");

                    // Сценарій: запис уже був вимкнений до втручання.
                    byte[] original = new byte[12];
                    original[0] = 3;
                    Array.Copy(BitConverter.GetBytes(DateTime.UtcNow.AddDays(-2).ToFileTimeUtc()), 0, original, 4, 8);
                    RegUtil.Write("HKCU", approvedKey, testName, original, RegistryValueKind.Binary);
                    StartupEntry seOrigOff = FindStartup(testName);
                    Check(seOrigOff != null && !seOrigOff.Enabled, "сканування бачить початково вимкнений запис");
                    string e2 = StartupManager.SetEnabled(seOrigOff, true);
                    object tmp = null; RegistryValueKind tk;
                    bool remains = RegUtil.Read("HKCU", approvedKey, testName, out tmp, out tk);
                    Check(e2 == null && !remains, "увімкнення прибирає блоп StartupApproved");
                    Check(StartupManager.ReadApprovedEnabled("HKCU", approvedKey, testName), "стан після увімкнення — увімкнено");
                    RegBackup sb = BackupManager.FindStartup("HKCU", approvedKey, testName);
                    Check(sb != null && sb.Existed && sb.Kind == "Binary", "бекап зберіг оригінальний Binary-блоб");
                    StartupEntry seEnabled = FindStartup(testName);
                    RollbackResult sr2 = StartupManager.RollbackEntry(seEnabled);
                    object restored = null; RegistryValueKind rk2;
                    RegUtil.Read("HKCU", approvedKey, testName, out restored, out rk2);
                    byte[] restoredBytes = restored as byte[];
                    bool same = restoredBytes != null && restoredBytes.Length == original.Length;
                    if (same) for (int i = 0; i < original.Length; i++) if (restoredBytes[i] != original[i]) { same = false; break; }
                    Check(sr2.Success && same, "відкат повертає байт-у-байт оригінальний StartupApproved");
                    StartupEntry seBackOff = FindStartup(testName);
                    Check(seBackOff != null && !seBackOff.Enabled, "після відкату запис знову вимкнений");
                    Check(!BackupManager.HasBackup, "після відкату бекап порожній");
                }

                // --- 5. Store/MSIX StartupTask (AppModel) ---
                StartupEntry uEnable = null, uDisable = null;
                int uwpCount = 0;
                foreach (StartupEntry ue in StartupManager.Scan())
                {
                    if (!ue.IsUwp) continue;
                    uwpCount++;
                    if (ue.PolicyLocked) continue;
                    if (!ue.Enabled && uEnable == null) uEnable = ue;
                    if (ue.Enabled && uDisable == null) uDisable = ue;
                }
                Check(uwpCount > 0, "Scan знаходить UWP StartupTask (" + uwpCount + ")");
                if (uwpCount > 0)
                {
                    Check(uEnable != null || uDisable != null, "є UWP-задача, доступна для перемикання");
                }
                if (uEnable != null)
                {
                    string kp = uEnable.UwpKeyPath;
                    bool oStateExisted = false, oOnceExisted = false;
                    object oState = null, oOnce = null;
                    RegistryValueKind oStateKind = RegistryValueKind.DWord, oOnceKind = RegistryValueKind.DWord;
                    oStateExisted = RegUtil.Read("HKCU", kp, "State", out oState, out oStateKind);
                    oOnceExisted = RegUtil.Read("HKCU", kp, "UserEnabledStartupOnce", out oOnce, out oOnceKind);
                    try
                    {
                        ResetBackup();
                        string eu = StartupManager.SetEnabled(uEnable, true);
                        object sv = null, ov = null; RegistryValueKind sk, ok;
                        RegUtil.Read("HKCU", kp, "State", out sv, out sk);
                        RegUtil.Read("HKCU", kp, "UserEnabledStartupOnce", out ov, out ok);
                        Check(eu == null, "UWP SetEnabled(true) без помилки");
                        Check(Convert.ToInt32(sv, CultureInfo.InvariantCulture) == 2, "UWP State=2 (Enabled)");
                        Check(Convert.ToInt32(ov, CultureInfo.InvariantCulture) == 1, "UWP UserEnabledStartupOnce=1");
                        Check(StartupManager.HasBackup(uEnable), "UWP: створено бекап State/Once");
                        StartupEntry uFresh = FindUwpByKey(kp);
                        Check(uFresh != null && uFresh.Enabled, "повторний Scan бачить UWP-задачу увімкненою");
                        RollbackResult ur = StartupManager.RollbackEntry(uFresh);
                        RegUtil.Read("HKCU", kp, "State", out sv, out sk);
                        RegUtil.Read("HKCU", kp, "UserEnabledStartupOnce", out ov, out ok);
                        Check(ur.Success && Convert.ToInt32(sv, CultureInfo.InvariantCulture) == Convert.ToInt32(oState, CultureInfo.InvariantCulture), "UWP відкат повертає оригінальний State");
                        Check(Convert.ToInt32(ov, CultureInfo.InvariantCulture) == Convert.ToInt32(oOnce, CultureInfo.InvariantCulture), "UWP відкат повертає оригінальний UserEnabledStartupOnce");
                        Check(!StartupManager.HasBackup(uEnable), "UWP: бекап очищено після відкату");
                        Check(!BackupManager.HasBackup, "UWP: загальний бекап порожній");
                    }
                    finally
                    {
                        try
                        {
                            if (oStateExisted) RegUtil.Write("HKCU", kp, "State", oState, oStateKind); else RegUtil.Delete("HKCU", kp, "State");
                            if (oOnceExisted) RegUtil.Write("HKCU", kp, "UserEnabledStartupOnce", oOnce, oOnceKind); else RegUtil.Delete("HKCU", kp, "UserEnabledStartupOnce");
                        }
                        catch { _failed = true; Lines.Add("WARN не вдалося відновити UWP-задачу " + kp); }
                        ResetBackup();
                    }
                }
                if (uDisable != null)
                {
                    string kp = uDisable.UwpKeyPath;
                    bool oStateExisted = false, oOnceExisted = false;
                    object oState = null, oOnce = null;
                    RegistryValueKind oStateKind = RegistryValueKind.DWord, oOnceKind = RegistryValueKind.DWord;
                    oStateExisted = RegUtil.Read("HKCU", kp, "State", out oState, out oStateKind);
                    oOnceExisted = RegUtil.Read("HKCU", kp, "UserEnabledStartupOnce", out oOnce, out oOnceKind);
                    try
                    {
                        ResetBackup();
                        string ed = StartupManager.SetEnabled(uDisable, false);
                        object sv = null; RegistryValueKind sk;
                        RegUtil.Read("HKCU", kp, "State", out sv, out sk);
                        Check(ed == null, "UWP SetEnabled(false) без помилки");
                        Check(Convert.ToInt32(sv, CultureInfo.InvariantCulture) == 1, "UWP State=1 (DisabledByUser)");
                        Check(StartupManager.HasBackup(uDisable), "UWP: вимкнення створило бекап");
                        StartupEntry uFresh = FindUwpByKey(kp);
                        Check(uFresh != null && !uFresh.Enabled, "сканування бачить UWP-задачу вимкненою");
                        RollbackResult ur = StartupManager.RollbackEntry(uFresh);
                        RegUtil.Read("HKCU", kp, "State", out sv, out sk);
                        Check(ur.Success && Convert.ToInt32(sv, CultureInfo.InvariantCulture) == Convert.ToInt32(oState, CultureInfo.InvariantCulture), "UWP відкат після вимкнення повертає State");
                        Check(!StartupManager.HasBackup(uDisable), "UWP: бекап очищено після відкату вимкнення");
                    }
                    finally
                    {
                        try
                        {
                            if (oStateExisted) RegUtil.Write("HKCU", kp, "State", oState, oStateKind); else RegUtil.Delete("HKCU", kp, "State");
                            if (oOnceExisted) RegUtil.Write("HKCU", kp, "UserEnabledStartupOnce", oOnce, oOnceKind); else RegUtil.Delete("HKCU", kp, "UserEnabledStartupOnce");
                        }
                        catch { _failed = true; Lines.Add("WARN не вдалося відновити UWP-задачу " + kp); }
                        ResetBackup();
                    }
                }
                }
            }
            catch (Exception ex)
            {
                _failed = true;
                Lines.Add("EXCEPTION " + ex);
            }
            finally
            {
                try { RegUtil.Delete("HKCU", runKey, testName); } catch { }
                try { RegUtil.Delete("HKCU", approvedKey, testName); } catch { }
                try { Registry.CurrentUser.DeleteSubKeyTree(testKey, false); } catch { }
                if (restoreKeyboard)
                {
                    try
                    {
                        if (origKbExisted) RegUtil.Write("HKCU", keyboardKey, "KeyboardDelay", origKbVal, origKbKind);
                        else RegUtil.Delete("HKCU", keyboardKey, "KeyboardDelay");
                    }
                    catch { _failed = true; Lines.Add("WARN не вдалося відновити оригінальний KeyboardDelay у реєстрі"); }
                    try
                    {
                        Native.SystemParametersInfo(Native.SPI_SETKEYBOARDDELAY, (uint)origDelay, IntPtr.Zero, Native.SPIF_UPDATEINIFILE | Native.SPIF_SENDCHANGE);
                    }
                    catch { }
                }
                try
                {
                    ResetBackup();
                }
                catch { }
            }
            Lines.Add(_failed ? "RESULT FAILED" : "RESULT OK");
            return string.Join(Environment.NewLine, Lines.ToArray()) + Environment.NewLine;
        }
    }
}
