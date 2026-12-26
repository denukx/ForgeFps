using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;

namespace FPSForge
{
    public class ShortcutTile : Control
    {
        private readonly IconKind _icon;
        private readonly Color _color;
        private readonly string _title;
        private readonly string _sub;
        private readonly Action _action;
        private bool _hover;

        public ShortcutTile(string title, string sub, IconKind icon, Color color, Action action)
        {
            _title = title; _sub = sub; _icon = icon; _color = color; _action = action;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface;
            Cursor = Cursors.Hand;
            TabStop = false;
            Height = 64;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (_action != null) _action();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Surface)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, _hover ? Color.FromArgb(25, 37, 55) : Color.FromArgb(21, 30, 45), r, 12f);
            Theme.DrawRound(g, _hover ? Theme.A(_color, 120) : Color.FromArgb(31, 45, 64), r, 12f, 1f);

            Theme.FillRound(g, Theme.A(_color, _hover ? 34 : 24), new RectangleF(11f, (Height - 36f) / 2f, 36f, 36f), 10f);
            Icons.Draw(g, _icon, new RectangleF(20f, (Height - 36f) / 2f + 9f, 18f, 18f), _color, 1.9f);

            float tx = 57f;
            float rightW = 26f;
            Theme.Text(g, _title, Theme.Font(12.4f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, 12f, Width - tx - rightW, 20f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, _sub, Theme.Font(10.2f), Color.FromArgb(140, 156, 177), new RectangleF(tx, 32f, Width - tx - rightW, 18f), StringAlignment.Near, StringAlignment.Center);
            Icons.Draw(g, IconKind.ChevronRight, new RectangleF(Width - 25f, (Height - 15f) / 2f, 15f, 15f), _hover ? _color : Theme.Muted, 1.9f);
        }
    }

    public class SystemShortcutsCard : RoundPanel
    {
        private readonly List<ShortcutTile> _tiles = new List<ShortcutTile>();
        private const int Pad = 20;
        private const int HeaderH = 46;
        private const int TileH = 64;
        private const int Gap = 8;
        private const int ColGap = 12;
        private const int TileCount = 9;

        public SystemShortcutsCard(MainForm shell)
        {
            FillColor = Theme.Surface;
            BorderColor = Theme.BorderSoft;
            OuterColor = Theme.Bg;
            Radius = 16f;
            BackColor = Theme.Bg;

            Add("Діагностика DirectX", "Відеокарта, драйвери та звук", IconKind.Monitor, Theme.Accent, shell,
                "dxdiag.exe", "");
            Add("Частота оновлення", "Дисплей, Гц і динамічна частота", IconKind.Gauge, Theme.Cyan, shell,
                "ms-settings:display-advanced", "");
            Add("Автозавантаження Windows", "Системний список програм", IconKind.Power, Theme.Orange, shell,
                "ms-settings:startupapps", "");
            Add("Схеми живлення", "Додаткові параметри та плани", IconKind.Bolt, Theme.Green, shell,
                "control.exe", "powercfg.cpl");
            Add("Ігрові функції", "Game Mode і фоновий запис", IconKind.Gamepad, Theme.Purple, shell,
                "ms-settings:gaming-gamemode", "");
            Add("Відомості про систему", "Повна діагностика ПК", IconKind.Info, Theme.Blue, shell,
                "msinfo32.exe", "");
            AddAction("Очистити DNS-кеш", "Скинути кеш імен мережі", IconKind.Globe, Theme.Cyan, delegate { FlushDns(shell); });
            AddAction("Очистити кеш шейдерів", "DirectX / NVIDIA / AMD / Intel", IconKind.Cleanup, Theme.Purple, delegate { ClearShaderCache(shell); });
            AddAction("Перезапустити Провідник", "Панель завдань і робочий стіл", IconKind.Refresh, Theme.Orange, delegate { RestartExplorer(shell); });
        }

        private void Add(string title, string sub, IconKind icon, Color color, MainForm shell, string file, string args)
        {
            string f = file, a = args, t = title;
            ShortcutTile tile = new ShortcutTile(title, sub, icon, color, delegate { OpenTool(shell, f, a, t); });
            _tiles.Add(tile);
            Controls.Add(tile);
        }

        private void AddAction(string title, string sub, IconKind icon, Color color, Action action)
        {
            ShortcutTile tile = new ShortcutTile(title, sub, icon, color, action);
            _tiles.Add(tile);
            Controls.Add(tile);
        }

        private static void OpenTool(MainForm shell, string file, string args, string title)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, args);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                if (shell != null) shell.ShowToast("Не вдалося відкрити", title + ": " + ex.Message, ToastKind.Error, 5);
            }
        }

        public static int PreferredHeight(int width)
        {
            int cols = width >= 700 ? 2 : 1;
            int rows = (TileCount + cols - 1) / cols;
            return HeaderH + rows * TileH + Math.Max(0, rows - 1) * Gap + 14;
        }

        private void LayoutTiles()
        {
            int cols = Width >= 700 ? 2 : 1;
            int tileW = Math.Max(120, (Width - Pad * 2 - ColGap * (cols - 1)) / cols);
            int y = HeaderH;
            for (int i = 0; i < _tiles.Count; i++)
            {
                int col = i % cols;
                int row = i / cols;
                _tiles[i].SetBounds(Pad + col * (tileW + ColGap), y + row * (TileH + Gap), tileW, TileH);
            }
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            LayoutTiles();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            Theme.Text(g, "ШВИДКІ ДІЇ ТА ПЕРЕХОДИ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 17f, Width - 240f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "WINDOWS  •  FPS FORGE", Theme.Font(9.4f, FontStyle.Bold), Theme.Muted, new RectangleF(Width - 260f, 17f, 240f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);
        }

        private static void FlushDns(MainForm shell)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ipconfig.exe", "/flushdns");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                string output;
                int code;
                using (Process p = Process.Start(psi))
                {
                    output = p.StandardOutput.ReadToEnd() + "\n" + p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(8000)) { try { p.Kill(); } catch { } code = -1; }
                    else code = p.ExitCode;
                }
                if (code == 0)
                {
                    AppLog.Add("DNS-кеш очищено", "success");
                    if (shell != null) shell.ShowToast("DNS-кеш очищено", "Локальний кеш імен мережі скинуто.", ToastKind.Success, 3);
                }
                else
                {
                    AppLog.Add("Не вдалося очистити DNS-кеш (ipconfig /flushdns, код " + code + ")", "error");
                    if (shell != null) shell.ShowToast("Не вдалося очистити DNS-кеш", "ipconfig /flushdns завершився з кодом " + code + ".", ToastKind.Error, 5);
                }
            }
            catch (Exception ex)
            {
                AppLog.Add("Помилка очищення DNS-кешу: " + ex.Message, "error");
                if (shell != null) shell.ShowToast("Не вдалося очистити DNS-кеш", ex.Message, ToastKind.Error, 5);
            }
        }

        private static string[] ShaderCacheRoots()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new string[] {
                Path.Combine(local, "D3DSCache"),
                Path.Combine(local, @"NVIDIA\DXCache"),
                Path.Combine(local, @"NVIDIA\GLCache"),
                Path.Combine(local, @"NVIDIA Corporation\NV_Cache"),
                Path.Combine(local, @"AMD\DxCache"),
                Path.Combine(local, @"AMD\GLCache"),
                Path.Combine(local, @"AMD\VkCache"),
                Path.Combine(local, @"Intel\ShaderCache")
            };
        }

        private static bool IsReparse(string dir)
        {
            try { return (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0; }
            catch { return true; }
        }

        private static void MeasureCacheDir(string dir, ref long bytes, ref int files)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    try { FileInfo fi = new FileInfo(f); bytes += fi.Length; files++; } catch { }
                }
                foreach (string d in Directory.GetDirectories(dir))
                {
                    if (IsReparse(d)) continue;
                    MeasureCacheDir(d, ref bytes, ref files);
                }
            }
            catch { }
        }

        private static void DeleteCacheDir(string dir, ref long bytes, ref int files, ref int errors)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
            try
            {
                foreach (string f in Directory.GetFiles(dir))
                {
                    try { long len = new FileInfo(f).Length; File.Delete(f); bytes += len; files++; }
                    catch { errors++; }
                }
                foreach (string d in Directory.GetDirectories(dir))
                {
                    if (IsReparse(d)) continue;
                    DeleteCacheDir(d, ref bytes, ref files, ref errors);
                    try { if (Directory.GetFileSystemEntries(d).Length == 0) Directory.Delete(d, false); } catch { }
                }
            }
            catch { errors++; }
        }

        private static void ClearShaderCache(MainForm shell)
        {
            string[] roots = ShaderCacheRoots();
            long bytes = 0; int files = 0;
            foreach (string root in roots) MeasureCacheDir(root, ref bytes, ref files);
            if (files == 0)
            {
                if (shell != null) shell.ShowToast("Кеш шейдерів порожній", "FPS Forge не знайшов файлів кешу DirectX/NVIDIA/AMD/Intel.", ToastKind.Info, 3);
                return;
            }
            string msg = "Буде очищено кеш шейдерів DirectX / NVIDIA / AMD / Intel: " + TempCleaner.FormatBytes(bytes) + " (" + files + " файлів). Наступні запуски ігор можуть деякий час компілювати шейдери заново. Продовжити?";
            bool ok = shell == null || AppDialog.Confirm(shell, "Очистити кеш шейдерів?", msg, "Очистити", IconKind.Cleanup, Theme.Purple, "Скасувати");
            if (!ok) return;
            long freed = 0; int deleted = 0, errors = 0;
            try { if (shell != null) shell.Cursor = Cursors.WaitCursor; } catch { }
            try { foreach (string root in roots) DeleteCacheDir(root, ref freed, ref deleted, ref errors); }
            finally { try { if (shell != null) shell.Cursor = Cursors.Default; } catch { } }
            AppLog.Add("Очищено кеш шейдерів: " + deleted + " файлів, " + TempCleaner.FormatBytes(freed) + (errors > 0 ? ", помилок: " + errors : ""), errors > 0 ? "warn" : "success");
            if (shell != null) shell.ShowToast("Кеш шейдерів очищено", "Звільнено " + TempCleaner.FormatBytes(freed) + " • файлів: " + deleted + (errors > 0 ? " • не вдалося: " + errors : ""), ToastKind.Success, 4);
        }

        private static void RestartExplorer(MainForm shell)
        {
            bool ok = shell == null || AppDialog.Confirm(shell, "Перезапустити Провідник?",
                "Панель завдань, робочий стіл і відкриті вікна Провідника зникнуть на кілька секунд. Закрий непотрібні вікна заздалегідь. Продовжити?",
                "Перезапустити", IconKind.Refresh, Theme.Orange, "Скасувати");
            if (!ok) return;
            int killed = 0;
            try
            {
                foreach (Process p in Process.GetProcessesByName("explorer"))
                {
                    try { p.Kill(); killed++; } catch { }
                    finally { try { p.Dispose(); } catch { } }
                }
                System.Threading.Thread.Sleep(700);
                ProcessStartInfo psi = new ProcessStartInfo("explorer.exe");
                psi.UseShellExecute = true;
                Process.Start(psi);
                AppLog.Add("Провідник перезапущено", "success");
                if (shell != null) shell.ShowToast("Провідник перезапущено", "Панель завдань має з'явитися за кілька секунд.", ToastKind.Success, 3);
            }
            catch (Exception ex)
            {
                AppLog.Add("Не вдалося перезапустити Провідник: " + ex.Message, "error");
                if (shell != null) shell.ShowToast("Не вдалося перезапустити Провідник", ex.Message + " Відкрий Диспетчер завдань → Запустити explorer.exe.", ToastKind.Error, 6);
            }
        }
    }
}
