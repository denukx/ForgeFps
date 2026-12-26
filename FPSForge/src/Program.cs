using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace FPSForge
{
    internal static class Program
    {
        private static bool HasArg(string[] args, string a)
        {
            foreach (string s in args) if (string.Equals(s, a, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            bool selfTest = HasArg(args, "--selftest");
            SystemInfo.Load();
            TweakEngine.EnsureInit();

            if (selfTest)
            {
                RunSelfTest();
                return;
            }

            if (!SystemInfo.IsAdmin && !HasArg(args, "--no-elevate") && !HasArg(args, "--elevated"))
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--elevated");
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    Process.Start(psi);
                    return;
                }
                catch { /* user cancelled UAC - continue in limited mode */ }
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
            {
                try { AppLog.Add("Необроблена помилка: " + e.Exception.Message, "error"); } catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
            {
                try { File.AppendAllText(Storage.PathOf("crash.log"), DateTime.Now + " " + e.ExceptionObject + Environment.NewLine); } catch { }
            };

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                try { File.AppendAllText(Storage.PathOf("crash.log"), DateTime.Now + " " + ex + Environment.NewLine); } catch { }
                MessageBox.Show("Критична помилка FPS Forge:\n" + ex.Message, "FPS Forge", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void RunSelfTest()
        {
            StringBuilder sb = new StringBuilder();
            string path = Storage.PathOf("selftest.txt");
            try
            {
                SystemInfo.Load();
                TweakEngine.EnsureInit();
                Storage.EnsureDir();
                sb.AppendLine("=== FPS FORGE SELFTEST ===");
                sb.AppendLine("CPU: " + SystemInfo.CpuName + " | cores=" + SystemInfo.CpuCores + " threads=" + SystemInfo.CpuThreads);
                sb.AppendLine("GPU: " + SystemInfo.GpuName + " | driver=" + SystemInfo.GpuDriver + " | nvidia=" + SystemInfo.IsNvidia);
                sb.AppendLine("OS: " + SystemInfo.OsFull + " | build=" + SystemInfo.BuildNumber);
                sb.AppendLine("RAM: " + SystemInfo.RamTotalGb.ToString("0.0") + " GB | Screen: " + SystemInfo.ScreenW + "x" + SystemInfo.ScreenH + "@" + SystemInfo.RefreshRate);
                sb.AppendLine("Admin: " + SystemInfo.IsAdmin);
                BackupManager.EnsureLoaded();
                foreach (Tweak t in TweakEngine.All)
                {
                    sb.AppendLine("Tweak " + t.Id + ": available=" + TweakEngine.IsAvailable(t.Id) + " active=" + TweakEngine.IsActive(t.Id) + " detail=" + TweakEngine.Detail(t.Id));
                }
                sb.AppendLine("RebootPending: " + TweakEngine.IsRebootPending());
                sb.AppendLine("Backup entries: " + BackupManager.Count + " hasBackup=" + BackupManager.HasBackup);
                sb.AppendLine("Startup: totalBackups=" + BackupManager.CountStartupEntries());
                {
                    System.Collections.Generic.List<StartupEntry> startup = StartupManager.Scan();
                    int enabled = 0;
                    foreach (StartupEntry se in startup) if (se.Enabled) enabled++;
                    sb.AppendLine("Startup entries: total=" + startup.Count + " enabled=" + enabled);
                    foreach (StartupEntry se in startup)
                    {
                        sb.AppendLine("  Startup: " + se.Name + " [" + se.SourceCode + "] enabled=" + se.Enabled + " admin=" + se.Admin + (StartupManager.HasBackup(se) ? " [backup]" : ""));
                    }
                }
                GameStore store = GameLibrary.LoadStore();
                string report;
                int added = GameLibrary.ScanAndMerge(store, out report);
                sb.AppendLine("Game scan: found/new=" + added + " report=" + report + " total=" + store.Games.Count);
                foreach (GameEntry g in store.Games) sb.AppendLine("  Game: " + g.Name + " [" + g.Source + "] -> " + g.Path + (File.Exists(g.Path) ? "" : " (missing)"));
                TempScanResult tr = TempCleaner.Measure();
                sb.AppendLine("Temp: " + TempCleaner.FormatBytes(tr.Bytes) + " in " + tr.Files + " files");
                HardwareMonitor.Start();
                Thread.Sleep(3500);
                sb.AppendLine("Monitor: CPU=" + HardwareMonitor.CpuPercent + "% RAM=" + HardwareMonitor.MemPercent + "% (" + HardwareMonitor.MemUsedMb + "/" + HardwareMonitor.MemTotalMb + " MB) GPU=" + HardwareMonitor.GpuPercent + "%");
                HardwareMonitor.Stop();
                sb.AppendLine("DONE");
            }
            catch (Exception ex)
            {
                sb.AppendLine("SELFTEST ERROR: " + ex);
            }
            try { File.WriteAllText(path, sb.ToString(), Encoding.UTF8); } catch { }
        }
    }
}
