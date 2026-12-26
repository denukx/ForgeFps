using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Threading;
using System.Windows.Forms;

namespace FPSForge
{
    public class HardwareCard : Control
    {
        public HardwareCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Bg)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, Theme.Surface, r, 16f);
            Theme.DrawRound(g, Theme.BorderSoft, r, 16f, 1f);
            Theme.Text(g, "ОБЛАДНАННЯ ТА СИСТЕМА", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 40f, 16f));

            string plan; string gd;
            if (!PowerPlan.GetActive(out gd)) { plan = "Невідомо"; gd = ""; } else plan = PowerPlan.FriendlyName(gd);
            string ram = HardwareMonitor.MemTotalGb > 0 ? HardwareMonitor.MemTotalGb.ToString("0.0") + " ГБ" : SystemInfo.RamTotalGb.ToString("0.0") + " ГБ";
            string osValue = SystemInfo.OsName;

            float pad = 20f, gap = 16f;
            float cw = (Width - pad * 2f - gap) / 2f;
            float ch = 70f;
            float top = 48f;
            DrawCell(g, 0, pad, top, cw, ch, "ВІДЕОКАРТА", SystemInfo.GpuName, "Драйвер " + (string.IsNullOrEmpty(SystemInfo.GpuDriver) ? "—" : SystemInfo.GpuDriver), IconKind.Layers, Theme.Accent);
            DrawCell(g, 1, pad + cw + gap, top, cw, ch, "ПРОЦЕСОР", SystemInfo.CpuName, SystemInfo.CpuCores + " ядер  •  " + SystemInfo.CpuThreads + " потоків", IconKind.Cpu, Theme.Cyan);
            DrawCell(g, 2, pad, top + ch + 4f, cw, ch, "ОПЕРАТИВНА ПАМ'ЯТЬ", ram, "Зайнято " + HardwareMonitor.MemUsedGb.ToString("0.0") + " ГБ  •  " + HardwareMonitor.MemPercent + "%", IconKind.Hdd, Theme.Purple);
            DrawCell(g, 3, pad + cw + gap, top + ch + 4f, cw, ch, "ДИСПЛЕЙ", SystemInfo.ScreenW + " × " + SystemInfo.ScreenH + "  •  " + SystemInfo.RefreshRate + " Гц", "Основна панель Windows", IconKind.Monitor, Theme.Orange);
            DrawCell(g, 4, pad, top + (ch + 4f) * 2f, cw, ch, "ОПЕРАЦІЙНА СИСТЕМА", osValue, SystemInfo.OsBuild, IconKind.Windows, Theme.Blue);
            DrawCell(g, 5, pad + cw + gap, top + (ch + 4f) * 2f, cw, ch, "СХЕМА ЖИВЛЕННЯ", plan, "Активна схема Windows", IconKind.Gauge, Theme.Green);
        }

        private void DrawCell(Graphics g, int idx, float x, float y, float w, float h, string label, string value, string sub, IconKind icon, Color color)
        {
            Theme.FillRound(g, Theme.A(color, 22), new RectangleF(x, y + 5f, 34f, 34f), 10f);
            Icons.Draw(g, icon, new RectangleF(x + 8f, y + 13f, 18f, 18f), color, 1.8f);
            float tx = x + 44f, tw = w - 44f;
            Theme.Text(g, label, Theme.Font(9.2f, FontStyle.Bold), Theme.Muted, new RectangleF(tx, y + 1f, tw, 14f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, value, Theme.Font(12.3f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, y + 15f, tw, 20f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, sub, Theme.Font(10.3f), Color.FromArgb(135, 150, 172), new RectangleF(tx, y + 34f, tw, 17f), StringAlignment.Near, StringAlignment.Center);
        }
    }

    public class ProcItem { public string Name; public double MemMb; }

    public class ProcessesCard : Control
    {
        public List<ProcItem> Items = new List<ProcItem>();

        public ProcessesCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        private static string PrettyName(string n)
        {
            switch ((n ?? "").ToLowerInvariant())
            {
                case "explorer": return "Проводник Windows";
                case "chrome": return "Google Chrome";
                case "msedge": return "Microsoft Edge";
                case "dota2": return "Dota 2";
                case "steam": return "Steam";
                case "steamwebhelper": return "Steam Web Helper";
                case "discord": return "Discord";
                case "telegram": return "Telegram";
                case "opencode-cli": return "OpenCode CLI";
                case "opencode-desktop": return "OpenCode Desktop";
                case "code": return "Visual Studio Code";
                case "svchost": return "Служби Windows (svchost)";
                case "dwm": return "Диспетчер вікон (DWM)";
                case "msiafterburner": return "MSI Afterburner";
            }
            string s = n ?? "?";
            if (s.Length == 0) return s;
            return char.ToUpper(s[0]) + s.Substring(1);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Bg)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, Theme.Surface, r, 16f);
            Theme.DrawRound(g, Theme.BorderSoft, r, 16f, 1f);
            Theme.Text(g, "ТОП ПРОЦЕСІВ ЗА ПАМ'ЯТТЮ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 180f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "оновлюється кожні 3 с", Theme.Font(10f), Theme.Muted, new RectangleF(Width - 180f, 18f, 160f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);

            Color[] cols = { Theme.Accent, Theme.Cyan, Theme.Purple, Theme.Orange, Theme.Blue, Theme.Green };
            float rowH = 38f;
            float y = 44f;
            for (int i = 0; i < Items.Count && i < 8; i++)
            {
                ProcItem it = Items[i];
                float ry = y + i * rowH;
                if (i % 2 == 0) Theme.FillRound(g, Color.FromArgb(20, 29, 43), new RectangleF(14f, ry, Width - 28f, rowH - 4f), 10f);
                Color c = cols[i % cols.Length];
                Theme.FillRound(g, Theme.A(c, 24), new RectangleF(22f, ry + 4f, 27f, 27f), 8f);
                string pn = PrettyName(it.Name);
                Theme.Text(g, (pn.Length > 0 ? pn.Substring(0, 1) : "?").ToUpperInvariant(), Theme.Display(12f, FontStyle.Bold), c, new RectangleF(22f, ry + 4f, 27f, 27f), StringAlignment.Center, StringAlignment.Center, false, false);
                Theme.Text(g, pn, Theme.Font(12.3f, FontStyle.Bold), Theme.Ink, new RectangleF(59f, ry, Width - 59f - 110f, rowH - 4f), StringAlignment.Near, StringAlignment.Center);
                string mem = it.MemMb >= 1024 ? (it.MemMb / 1024.0).ToString("0.00") + " ГБ" : Math.Round(it.MemMb) + " МБ";
                Theme.Text(g, mem, Theme.Display(12f, FontStyle.Bold), Theme.TextDim, new RectangleF(Width - 130f, ry, 100f, rowH - 4f), StringAlignment.Far, StringAlignment.Center, false, false);
            }
            if (Items.Count == 0)
                Theme.Text(g, "Збираємо дані про процеси…", Theme.Font(12f), Theme.Muted, new RectangleF(20f, 60f, Width - 40f, 40f), StringAlignment.Center, StringAlignment.Center);
        }
    }

    public class ActionRow : Control
    {
        public readonly string Title;
        private string _sub;
        private readonly IconKind _icon;
        private readonly Color _color;
        private bool _hover;

        public ActionRow(string title, string sub, IconKind icon, Color color)
        {
            Title = title; _sub = sub; _icon = icon; _color = color;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Surface; Cursor = Cursors.Hand; TabStop = false;
            Height = 84;
        }

        public void SetSubtitle(string sub) { if (sub != _sub) { _sub = sub; Invalidate(); } }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Surface)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, _hover ? Color.FromArgb(26, 38, 55) : Color.FromArgb(22, 32, 47), r, 12f);
            Theme.DrawRound(g, _hover ? Theme.A(_color, 120) : Color.FromArgb(32, 46, 66), r, 12f, 1f);
            Theme.FillRound(g, Theme.A(_color, 26), new RectangleF(12f, (Height - 38f) / 2f, 38f, 38f), 11f);
            Icons.Draw(g, _icon, new RectangleF(21f, (Height - 38f) / 2f + 9f, 20f, 20f), _color, 1.9f);
            Theme.Text(g, Title, Theme.Font(12.8f, FontStyle.Bold), Theme.Ink, new RectangleF(60f, 14f, Width - 60f - 36f, 20f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, _sub ?? "", Theme.Font(10.4f), Color.FromArgb(142, 158, 180), new RectangleF(60f, 36f, Width - 60f - 34f, 36f), StringAlignment.Near, StringAlignment.Near, true, false);
            Icons.Draw(g, IconKind.ChevronRight, new RectangleF(Width - 27f, (Height - 15f) / 2f, 15f, 15f), _hover ? _color : Theme.Muted, 1.9f);
        }
    }

    public class SystemPage : PageBase
    {
        private readonly NeonButton _btnRefresh;
        private readonly NeonButton _btnTools;
        private readonly HardwareCard _hardware = new HardwareCard();
        private readonly LiveLoadCard _live = new LiveLoadCard();
        private readonly ProcessesCard _processes = new ProcessesCard();
        private readonly RoundPanel _maintenance = new RoundPanel();
        private readonly SystemShortcutsCard _shortcuts;
        private readonly ActionRow _rowTemp;
        private readonly ActionRow _rowTask;
        private readonly ActionRow _rowReboot;
        private long _tempBytes = -1; private int _tempFiles;
        private bool _tempMeasuring;
        private int _tick;

        public override string PageTitle { get { return "Система та моніторинг"; } }
        public override string PageSubtitle { get { return "Живе навантаження, залізо, обслуговування та корисні переходи Windows"; } }

        public SystemPage(MainForm shell) : base(shell)
        {
            _btnRefresh = new NeonButton("Оновити", IconKind.Refresh, ButtonStyle.Secondary, 128, 38);
            _btnRefresh.Click += delegate { Shell.RefreshAll(); RefreshProcesses(); Shell.ShowToast("Дані оновлено", "Показники системи перечитано.", ToastKind.Info, 2); };
            _btnTools = new NeonButton("Швидкі дії", IconKind.External, ButtonStyle.Secondary, 146, 38);
            _btnTools.Click += delegate { Scroll.ScrollBy(99999); };
            _shortcuts = new SystemShortcutsCard(shell);

            _rowTemp = new ActionRow("Очистити Temp", "Рахуємо тимчасові файли…", IconKind.Cleanup, Theme.Accent);
            _rowTask = new ActionRow("Диспетчер завдань", "Подивитись усі процеси Windows", IconKind.TaskManager, Theme.Cyan);
            _rowReboot = new ActionRow("Перезавантажити ПК", "Застосувати всі зміни після ребуту", IconKind.Reboot, Theme.Orange);
            _rowTemp.Click += delegate { CleanTemp(); };
            _rowTask.Click += delegate { try { Process.Start("taskmgr.exe"); } catch { Shell.ShowToast("Помилка", "Не вдалося відкрити Диспетчер завдань.", ToastKind.Error, 4); } };
            _rowReboot.Click += delegate { Reboot(); };

            Scroll.Content.Controls.Add(_hardware);
            Scroll.Content.Controls.Add(_live);
            Scroll.Content.Controls.Add(_processes);
            Scroll.Content.Controls.Add(_maintenance);
            Scroll.Content.Controls.Add(_shortcuts);

            _maintenance.FillColor = Theme.Surface; _maintenance.BorderColor = Theme.BorderSoft; _maintenance.OuterColor = Theme.Bg; _maintenance.Radius = 16f;
            SectionLabel lbl = new SectionLabel("Обслуговування", "");
            lbl.Backdrop = Theme.Surface; lbl.Location = new Point(14, 12); lbl.Size = new Size(270, 26);
            _maintenance.Controls.Add(lbl);
            _maintenance.Controls.Add(_rowTemp); _maintenance.Controls.Add(_rowTask); _maintenance.Controls.Add(_rowReboot);
            HookResize();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnRefresh, _btnTools); }

        protected override void LayoutPage()
        {
            int W = Scroll.ContentWidth;
            int inner = W - 56;
            if (inner < 420) return;
            int x = 28, y = 16;
            if (inner >= 880)
            {
                int rightW = 306, gap = 16;
                int leftW = inner - rightW - gap;
                int h1 = 286, h2 = 360;
                _hardware.SetBounds(x, y, leftW, h1);
                _live.SetBounds(x + leftW + gap, y, rightW, h1);
                _processes.SetBounds(x, y + h1 + 14, leftW, h2);
                _maintenance.SetBounds(x + leftW + gap, y + h1 + 14, rightW, h2);
                int sy = y + h1 + 14 + h2 + 14;
                int sh = SystemShortcutsCard.PreferredHeight(inner);
                _shortcuts.SetBounds(x, sy, inner, sh);
                Scroll.SetContentHeight(sy + sh + 16);
            }
            else
            {
                int h1 = 286, h2 = 360;
                _hardware.SetBounds(x, y, inner, h1);
                _live.SetBounds(x, y + h1 + 14, inner, h1);
                _processes.SetBounds(x, y + (h1 + 14) * 2, inner, h2);
                _maintenance.SetBounds(x, y + (h1 + 14) * 2 + h2 + 14, inner, h2);
                int sy = y + (h1 + 14) * 2 + h2 + 14 + h2 + 14;
                int sh = SystemShortcutsCard.PreferredHeight(inner);
                _shortcuts.SetBounds(x, sy, inner, sh);
                Scroll.SetContentHeight(sy + sh + 16);
            }
            LayoutMaintenance();
        }

        private void LayoutMaintenance()
        {
            int w = _maintenance.Width - 28;
            int y = 48;
            foreach (ActionRow row in new ActionRow[] { _rowTemp, _rowTask, _rowReboot })
            {
                row.SetBounds(14, y, w, 84); y += 94;
            }
        }

        public override void OnShown()
        {
            base.OnShown();
            RefreshProcesses();
            if (_tempBytes < 0 && !_tempMeasuring) MeasureTempAsync();
        }

        public override void RefreshState()
        {
            _hardware.Invalidate(); _live.Invalidate(); _processes.Invalidate();
            if (!_tempMeasuring && _tempBytes >= 0) UpdateTempSubtitle();
        }

        public override void OnUiTick()
        {
            _live.Invalidate();
            _hardware.Invalidate();
            _tick++;
            if (_tick % 3 == 0) { RefreshProcesses(); _processes.Invalidate(); }
        }

        private void RefreshProcesses()
        {
            Dictionary<string, long> map = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            Process[] ps = null;
            try
            {
                ps = Process.GetProcesses();
                foreach (Process p in ps)
                {
                    try
                    {
                        string n = p.ProcessName;
                        if (string.IsNullOrEmpty(n) || n == "Idle" || n == "System") continue;
                        long ws = 0;
                        try { ws = p.WorkingSet64; } catch { }
                        if (ws <= 0) continue;
                        long cur; map.TryGetValue(n, out cur); map[n] = cur + ws;
                    }
                    catch { }
                }
            }
            catch { }
            finally { if (ps != null) foreach (Process p in ps) { try { p.Dispose(); } catch { } } }
            List<ProcItem> list = new List<ProcItem>();
            foreach (KeyValuePair<string, long> kv in map) { ProcItem it = new ProcItem(); it.Name = kv.Key; it.MemMb = kv.Value / 1048576.0; list.Add(it); }
            list.Sort(delegate(ProcItem a, ProcItem b) { return b.MemMb.CompareTo(a.MemMb); });
            while (list.Count > 8) list.RemoveAt(list.Count - 1);
            _processes.Items = list;
        }

        private void UpdateTempSubtitle()
        {
            if (_tempBytes < 0) { _rowTemp.SetSubtitle("Рахуємо тимчасові файли…"); return; }
            if (_tempBytes < 1048576L) _rowTemp.SetSubtitle("Майже порожньо  •  файлів: " + _tempFiles);
            else _rowTemp.SetSubtitle("Звільнити ≈ " + TempCleaner.FormatBytes(_tempBytes) + "  •  файлів: " + _tempFiles);
        }

        private void MeasureTempAsync()
        {
            if (_tempMeasuring) return;
            _tempMeasuring = true;
            _rowTemp.SetSubtitle("Рахуємо тимчасові файли…");
            Thread t = new Thread(delegate()
            {
                TempScanResult res = new TempScanResult();
                try { res = TempCleaner.Measure(); } catch { }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _tempMeasuring = false; _tempBytes = res.Bytes; _tempFiles = res.Files; UpdateTempSubtitle();
                    });
                }
                catch { _tempMeasuring = false; }
            });
            t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }

        private void CleanTemp()
        {
            if (_tempMeasuring) return;
            string sizeTxt = _tempBytes > 0 ? TempCleaner.FormatBytes(_tempBytes) : "невідомо";
            bool ok = AppDialog.Confirm(FindForm(), "Очистити тимчасові файли?",
                "Буде видалено вміст папки %TEMP% (≈ " + sizeTxt + ", файлів: " + _tempFiles + "). Файли, які зараз використовуються програмами, залишаться недоторканими. Продовжити?",
                "Очистити", IconKind.Cleanup, Theme.Accent, "Скасувати");
            if (!ok) return;
            TempScanResult res = new TempScanResult();
            try { res = TempCleaner.Clean(); } catch { }
            AppLog.Add("Очищено Temp: звільнено " + TempCleaner.FormatBytes(res.Bytes) + " (" + res.Files + " файлів)", "success");
            Shell.ShowToast("Temp очищено", "Звільнено " + TempCleaner.FormatBytes(res.Bytes) + " • файлів: " + res.Files, ToastKind.Success, 4);
            _tempBytes = -1; MeasureTempAsync();
        }

        private void Reboot()
        {
            bool pending = TweakEngine.IsRebootPending();
            string msg = pending
                ? "Частина оптимізацій (HAGS, пріоритет потоків) почне діяти після перезавантаження. Перезавантажити ПК зараз? Збережи відкриті документи."
                : "Перезавантажити комп'ютер зараз? Збережи відкриті документи.";
            bool ok = AppDialog.Confirm(FindForm(), "Перезавантажити комп'ютер?", msg, "Перезавантажити", IconKind.Reboot, Theme.Orange, "Пізніше");
            if (ok) Shell.RebootPc();
        }
    }
}
