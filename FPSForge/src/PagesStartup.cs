using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class StartupOverviewCard : RoundPanel
    {
        public readonly NeonButton BtnUndo;
        private int _enabled, _total, _backups;

        public StartupOverviewCard()
        {
            FillColor = Theme.Surface;
            BorderColor = Theme.BorderSoft;
            OuterColor = Theme.Bg;
            Radius = 16f;
            BtnUndo = new NeonButton("Відкотити зміни", IconKind.History, ButtonStyle.Danger, 190, 42);
            BtnUndo.Radius = 11;
            BtnUndo.Backdrop = Theme.Surface;
            Controls.Add(BtnUndo);
        }

        public void SetState(int enabled, int total, int backups)
        {
            _enabled = enabled; _total = total; _backups = backups;
            BtnUndo.Enabled = backups > 0;
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (BtnUndo != null) BtnUndo.Location = new Point(Width - 24 - BtnUndo.Width, Height - 22 - BtnUndo.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float textRight = Width - 24f - (BtnUndo == null ? 0f : BtnUndo.Width) - 20f;
            float textW = Math.Max(260f, textRight - 28f);
            Theme.Text(g, "АВТОЗАВАНТАЖЕННЯ ПЕРЕД ГРОЮ", Theme.Font(10.5f, FontStyle.Bold), Theme.Accent, new RectangleF(28f, 17f, textW, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "Увімкнено " + _enabled + " з " + _total, Theme.Display(21f, FontStyle.Bold), Theme.Ink, new RectangleF(27f, 37f, textW, 28f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "Вимкнення не видаляє запис: для Run змінюється лише StartupApproved, для Store-застосунків — StartupTask. Зміни діють після входу в Windows; оригінал можна повернути точково або кнопкою праворуч.",
                Theme.Font(11.3f), Theme.TextDim, new RectangleF(29f, 70f, textW, 62f), StringAlignment.Near, StringAlignment.Near, true, false);

            string backupText = "Змінених записів: " + _backups;
            Color bc = _backups > 0 ? Theme.Orange : Theme.Muted;
            Theme.Text(g, backupText, Theme.Font(10f, FontStyle.Bold), bc, new RectangleF(Width - 250f, 17f, 226f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);
        }
    }

    public class StartupEmptyCard : Control
    {
        public StartupEmptyCard()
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
            Theme.FillRound(g, Theme.A(Theme.Cyan, 24), new RectangleF(24f, 28f, 44f, 44f), 12f);
            Icons.Draw(g, IconKind.Search, new RectangleF(36f, 40f, 20f, 20f), Theme.Cyan, 1.9f);
            Theme.Text(g, "Run-записів не знайдено", Theme.Display(17f, FontStyle.Bold), Theme.Ink, new RectangleF(84f, 26f, Width - 108f, 26f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, "FPS Forge не знайшов записів у HKCU/HKLM Run чи папках автозавантаження. Додай програму в Windows або натисни «Оновити».", Theme.Font(11.3f), Theme.TextDim, new RectangleF(84f, 54f, Width - 112f, 54f), StringAlignment.Near, StringAlignment.Near, true, false);
        }
    }

    public class StartupRow : Control
    {
        public readonly StartupEntry Entry;
        public readonly ToggleSwitch Toggle;
        public readonly MiniButton BtnRollback;
        public event EventHandler Toggled;
        public event EventHandler RollbackRequested;
        private bool _hover, _busy, _hasUndo;
        private static readonly Color HoverColor = Color.FromArgb(23, 33, 48);

        public StartupRow(StartupEntry entry)
        {
            Entry = entry;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; TabStop = false; Height = 78;

            Toggle = new ToggleSwitch();
            Toggle.Backdrop = Theme.Surface;
            Toggle.CheckedChanged += delegate
            {
                if (_busy) return;
                if (Toggled != null) Toggled(this, EventArgs.Empty);
            };
            Controls.Add(Toggle);

            BtnRollback = new MiniButton("Відкотити", IconKind.History, 92);
            BtnRollback.Size = new Size(92, 26);
            BtnRollback.AccentColor = Theme.Orange;
            BtnRollback.Backdrop = Theme.Surface;
            BtnRollback.Visible = false;
            BtnRollback.Click += delegate
            {
                if (!_busy && RollbackRequested != null) RollbackRequested(this, EventArgs.Empty);
            };
            Controls.Add(BtnRollback);
        }

        public bool ToggleChecked { get { return Toggle.Checked; } }

        public void RefreshState()
        {
            Toggle.SetCheckedSilent(Entry.Enabled);
            Toggle.Enabled = !_busy && !Entry.PolicyLocked;
            _hasUndo = StartupManager.HasBackup(Entry);
            BtnRollback.Visible = _hasUndo;
            BtnRollback.Enabled = _hasUndo && !_busy;
            if (_hover) { Toggle.Backdrop = HoverColor; BtnRollback.Backdrop = HoverColor; }
            else { Toggle.Backdrop = Theme.Surface; BtnRollback.Backdrop = Theme.Surface; }
            LayoutControls();
            Toggle.Invalidate(); BtnRollback.Invalidate();
            Invalidate();
        }

        public void SetBusy(bool busy)
        {
            _busy = busy;
            Toggle.Enabled = !busy && !Entry.PolicyLocked;
            BtnRollback.Enabled = !busy && _hasUndo;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Hand;
            Invalidate();
        }

        private void LayoutControls()
        {
            int toggleLeft = Width - 20 - Toggle.Width;
            Toggle.Location = new Point(toggleLeft, (Height - Toggle.Height) / 2);
            int pillX = toggleLeft - 14 - 96;
            if (_hasUndo) BtnRollback.Location = new Point(pillX - 10 - BtnRollback.Width, (Height - BtnRollback.Height) / 2);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Toggle != null) LayoutControls();
        }

        private static Color RowColor(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.IndexOf("discord", StringComparison.Ordinal) >= 0) return Theme.Purple;
            if (n.IndexOf("steam", StringComparison.Ordinal) >= 0) return Theme.Blue;
            if (n.IndexOf("roblox", StringComparison.Ordinal) >= 0) return Theme.Red;
            if (n.IndexOf("msedge", StringComparison.Ordinal) >= 0 || n.IndexOf("chrome", StringComparison.Ordinal) >= 0) return Theme.Cyan;
            if (n.IndexOf("firefox", StringComparison.Ordinal) >= 0) return Theme.Orange;
            if (n.IndexOf("security", StringComparison.Ordinal) >= 0) return Theme.Green;
            Color[] palette = new Color[] { Theme.Cyan, Theme.Purple, Theme.Orange, Theme.Green, Theme.Blue, Theme.Accent };
            int h = 0;
            foreach (char c in n) h = (h * 31 + c) & 0x7fffffff;
            return palette[h % palette.Length];
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Toggle.Backdrop = HoverColor; BtnRollback.Backdrop = HoverColor;
            Toggle.Invalidate(); BtnRollback.Invalidate(); Invalidate(); base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Toggle.Backdrop = Theme.Surface; BtnRollback.Backdrop = Theme.Surface;
            Toggle.Invalidate(); BtnRollback.Invalidate(); Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!_busy && Toggle.Enabled) Toggle.Checked = !Toggle.Checked;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Surface)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0, 0, Width, Height);
            if (_hover && !_busy) Theme.FillRound(g, HoverColor, r, 12f);

            float toggleLeft = Width - 20f - 46f;
            float pillW = 96f;
            float pillX = toggleLeft - 14f - pillW;
            float rollbackX = pillX - 10f - 92f;
            float tx = 60f;
            float textW = Math.Max(140f, (_hasUndo ? rollbackX : pillX) - tx - 12f);

            Color ac = RowColor(Entry.Name);
            float iy = (Height - 38f) / 2f;
            Theme.FillRound(g, Theme.A(ac, 28), new RectangleF(11f, iy, 38f, 38f), 11f);
            string initial = string.IsNullOrEmpty(Entry.Name) ? "?" : Entry.Name.Substring(0, 1).ToUpperInvariant();
            Theme.Text(g, initial, Theme.Display(15.5f, FontStyle.Bold), ac, new RectangleF(11f, iy, 38f, 38f), StringAlignment.Center, StringAlignment.Center, false, false);

            Theme.Text(g, Entry.Name, Theme.Font(13.2f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, 8f, textW, 21f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, Entry.Command ?? "", Theme.Font(10.3f), Color.FromArgb(140, 156, 177), new RectangleF(tx, 28f, textW, 18f), StringAlignment.Near, StringAlignment.Center);

            Color sourceColor = Entry.Admin ? Theme.Orange : Theme.Cyan;
            string sourceTag = Entry.SourceCode.ToUpperInvariant();
            Font tagFont = Theme.Font(8.6f, FontStyle.Bold);
            SizeF ts = g.MeasureString(sourceTag, tagFont);
            float tw = ts.Width + 14f;
            RectangleF pr = new RectangleF(tx, 51f, tw, 18f);
            Theme.FillRound(g, Theme.A(sourceColor, 22), pr, 9f);
            Theme.DrawRound(g, Theme.A(sourceColor, 72), pr, 9f, 1f);
            Theme.Text(g, sourceTag, tagFont, sourceColor, pr, StringAlignment.Center, StringAlignment.Center, false, false);
            string meta = Entry.Admin ? "•  системний запис" : (Entry.IsUwp ? "•  завдання запуску Store" : (Entry.IsFolder ? "•  файл автозавантаження" : "•  реєстр користувача"));
            Theme.Text(g, meta, Theme.Font(10f), Theme.Muted, new RectangleF(tx + tw + 8f, 51f, Math.Max(40f, textW - tw - 8f), 18f), StringAlignment.Near, StringAlignment.Center);

            string st; Color sc;
            if (Entry.PolicyLocked) { st = "Політика"; sc = Theme.Orange; }
            else if (Entry.Enabled) { st = "Увімкнено"; sc = Theme.Green; }
            else { st = "Вимкнено"; sc = Theme.Muted; }
            Color fill = Entry.PolicyLocked ? Theme.A(Theme.Orange, 22) : (Entry.Enabled ? Theme.A(Theme.Green, 22) : Color.FromArgb(23, 33, 48));
            RectangleF sr = new RectangleF(pillX, (Height - 24f) / 2f, pillW, 24f);
            Theme.FillRound(g, fill, sr, 12f);
            Color dotc = Entry.PolicyLocked ? Theme.Orange : (Entry.Enabled ? Theme.Green : Theme.Muted);
            using (SolidBrush db = new SolidBrush(dotc)) g.FillEllipse(db, sr.X + 10f, sr.Y + 9f, 6f, 6f);
            Theme.Text(g, st, Theme.Font(10f, FontStyle.Bold), Entry.PolicyLocked ? Theme.Orange : (Entry.Enabled ? Theme.Green : Theme.TextDim), new RectangleF(sr.X + 20f, sr.Y, sr.Width - 26f, sr.Height), StringAlignment.Near, StringAlignment.Center, false, false);
        }
    }

    public class StartupPage : PageBase
    {
        private readonly StartupOverviewCard _overview = new StartupOverviewCard();
        private readonly StartupEmptyCard _empty = new StartupEmptyCard();
        private readonly NeonButton _btnRefresh;
        private readonly NeonButton _btnWindows;
        private readonly List<StartupRow> _rows = new List<StartupRow>();
        private readonly List<SectionLabel> _labels = new List<SectionLabel>();
        private readonly List<RoundPanel> _cards = new List<RoundPanel>();
        private readonly List<List<StartupRow>> _groups = new List<List<StartupRow>>();
        private bool _busy;

        public override string PageTitle { get { return "Автозапуск"; } }
        public override string PageSubtitle { get { return "Вимкни зайві програми перед грою — Run-записи залишаються, змінюється лише дозвіл на запуск"; } }

        public StartupPage(MainForm shell) : base(shell)
        {
            _btnRefresh = new NeonButton("Оновити", IconKind.Refresh, ButtonStyle.Secondary, 128, 38);
            _btnWindows = new NeonButton("Параметри Windows", IconKind.External, ButtonStyle.Secondary, 190, 38);
            _btnRefresh.Click += delegate
            {
                ReloadEntries();
                Shell.RefreshAll();
                Shell.ShowToast("Список оновлено", "Записи автозавантаження перечитано з Windows.", ToastKind.Info, 2);
            };
            _btnWindows.Click += delegate { OpenWindowsStartupSettings(); };
            _overview.BtnUndo.Click += delegate { RollbackAllStartup(); };

            Scroll.Content.Controls.Add(_overview);
            HookResize();
            ReloadEntries();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnRefresh, _btnWindows); }

        public override void OnShown()
        {
            ReloadEntries();
            Scroll.ScrollToTop();
            RefreshState();
        }

        private void ClearDynamic()
        {
            foreach (List<StartupRow> group in _groups)
                foreach (StartupRow row in group) { try { row.Parent.Controls.Remove(row); row.Dispose(); } catch { } }
            foreach (RoundPanel card in _cards) { try { Scroll.Content.Controls.Remove(card); card.Dispose(); } catch { } }
            foreach (SectionLabel label in _labels) { try { Scroll.Content.Controls.Remove(label); label.Dispose(); } catch { } }
            try { Scroll.Content.Controls.Remove(_empty); } catch { }
            _rows.Clear(); _labels.Clear(); _cards.Clear(); _groups.Clear();
        }

        private static string RecordsWord(int n)
        {
            return BackupCard.Plural(n, "запис", "записи", "записів");
        }

        private void ReloadEntries()
        {
            ClearDynamic();
            List<StartupEntry> entries = StartupManager.Scan();
            List<string> order = new List<string>();
            Dictionary<string, List<StartupEntry>> bySource = new Dictionary<string, List<StartupEntry>>();
            foreach (StartupEntry e in entries)
            {
                string key = e.Source + "|" + e.SourceCode;
                if (!bySource.ContainsKey(key)) { bySource[key] = new List<StartupEntry>(); order.Add(key); }
                bySource[key].Add(e);
            }
            foreach (string key in order)
            {
                List<StartupEntry> groupEntries = bySource[key];
                string sourceName = groupEntries[0].Source;
                SectionLabel lbl = new SectionLabel(sourceName, groupEntries.Count + " " + RecordsWord(groupEntries.Count));
                RoundPanel card = new RoundPanel();
                card.FillColor = Theme.Surface; card.BorderColor = Theme.BorderSoft; card.OuterColor = Theme.Bg; card.Radius = 16f;
                List<StartupRow> rows = new List<StartupRow>();
                foreach (StartupEntry e in groupEntries)
                {
                    StartupRow row = new StartupRow(e);
                    row.Toggled += OnRowToggled;
                    row.RollbackRequested += OnRowRollback;
                    card.Controls.Add(row);
                    rows.Add(row); _rows.Add(row);
                }
                _groups.Add(rows); _labels.Add(lbl); _cards.Add(card);
                Scroll.Content.Controls.Add(lbl);
                Scroll.Content.Controls.Add(card);
            }
            if (entries.Count == 0) Scroll.Content.Controls.Add(_empty);
            RefreshState();
            LayoutPage();
        }

        protected override void LayoutPage()
        {
            int W = Scroll.ContentWidth;
            int inner = W - 56;
            if (inner < 420) return;
            int x = 28, y = 14;
            _overview.SetBounds(x, y, inner, 154);
            y += 154 + 14;
            if (_groups.Count == 0)
            {
                _empty.SetBounds(x, y, inner, 146);
                y += 146 + 14;
            }
            for (int gi = 0; gi < _groups.Count; gi++)
            {
                _labels[gi].SetBounds(x, y, inner, 26);
                y += 28;
                int n = _groups[gi].Count;
                int ch = 12 + n * 80;
                _cards[gi].SetBounds(x, y, inner, ch);
                for (int i = 0; i < n; i++) _groups[gi][i].SetBounds(6, 6 + i * 80, inner - 12, 78);
                y += ch + 14;
            }
            Scroll.SetContentHeight(y + 12);
        }

        public override void RefreshState()
        {
            int total = 0, enabled = 0;
            foreach (StartupRow row in _rows)
            {
                total++;
                if (row.Entry.Enabled) enabled++;
                row.RefreshState();
            }
            _overview.SetState(enabled, total, BackupManager.CountStartupEntries());
            _overview.Invalidate();
        }

        private void PromptAdmin(string message)
        {
            bool go = AppDialog.Confirm(this, "Потрібні права адміністратора", message, "Перезапустити", IconKind.ShieldAlert, Theme.Orange, "Пізніше");
            if (go) Shell.RelaunchAsAdmin();
        }

        private void OnRowToggled(object sender, EventArgs e)
        {
            if (_busy) return;
            StartupRow row = sender as StartupRow;
            if (row == null) return;
            StartupEntry entry = row.Entry;
            bool want = row.ToggleChecked;
            _busy = true;
            row.SetBusy(true);
            string err = StartupManager.SetEnabled(entry, want);
            row.SetBusy(false);
            _busy = false;
            if (err != null)
            {
                AppLog.Add("Помилка автозапуску «" + entry.Name + "»: " + err, "error");
                Shell.RefreshAll();
                row.RefreshState();
                Shell.ShowToast("Не вдалося змінити автозапуск", entry.Name + ": " + err, ToastKind.Error, 5);
                if (!SystemInfo.IsAdmin && err.IndexOf("адміністратор", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    PromptAdmin("Запис «" + entry.Name + "» розташований у системному розділі реєстру. Перезапустити FPS Forge від імені адміністратора, щоб змінити його?");
                }
                return;
            }
            AppLog.Add((want ? "Автозапуск увімкнено: " : "Автозапуск вимкнено: ") + entry.Name + " (" + entry.Source + ")", want ? "info" : "success");
            Shell.RefreshAll();
            row.RefreshState();
            Shell.ShowToast(want ? "Автозапуск увімкнено" : "Автозапуск вимкнено",
                entry.Name + (want ? " • запускатиметься з Windows" : " • не запускатиметься з Windows"),
                want ? ToastKind.Info : ToastKind.Success, 3);
        }

        private void OnRowRollback(object sender, EventArgs e)
        {
            if (_busy) return;
            StartupRow row = sender as StartupRow;
            if (row == null) return;
            StartupEntry entry = row.Entry;
            if (!StartupManager.HasBackup(entry)) return;
            if (entry.Admin && !SystemInfo.IsAdmin)
            {
                PromptAdmin("Щоб відкотити системний запис «" + entry.Name + "», потрібні права адміністратора. Перезапустити FPS Forge з підвищенням прав?");
                row.RefreshState();
                return;
            }
            _busy = true;
            bool ok = AppDialog.Confirm(this, "Відкотити запис автозапуску?",
                "Повернути оригінальний стан StartupApproved для «" + entry.Name + "»? Інші записи автозавантаження та оптимізації не зміняться.",
                "Відкотити", IconKind.History, Theme.Orange, "Скасувати");
            if (!ok) { _busy = false; row.RefreshState(); return; }
            RollbackResult res = StartupManager.RollbackEntry(entry);
            _busy = false;
            if (res.Success)
            {
                ReloadEntries();
                Shell.RefreshAll();
                Shell.ShowToast("Автозапуск відкочено", res.Message, ToastKind.Success, 4);
            }
            else
            {
                Shell.RefreshAll();
                row.RefreshState();
                Shell.ShowToast("Не вдалося відкотити", res.Message, ToastKind.Error, 5);
                AppDialog.Info(this, "Відкат не завершено", res.Message, IconKind.Warning, Theme.Red);
            }
        }

        private void RollbackAllStartup()
        {
            if (_busy) return;
            BackupManager.EnsureLoaded();
            int n = BackupManager.CountStartupEntries();
            if (n == 0)
            {
                Shell.ShowToast("Немає що відкочувати", "Змін автозавантаження ще не було.", ToastKind.Info, 3);
                return;
            }
            if (!SystemInfo.IsAdmin && StartupManager.HasMachineBackups())
            {
                PromptAdmin("У резервній копії є системні записи автозавантаження (HKLM). Перезапусти FPS Forge від імені адміністратора, щоб відкотити їх.");
                return;
            }
            bool ok = AppDialog.Confirm(this, "Відкотити зміни автозапуску?",
                "Буде повернуто оригінальний стан StartupApproved для " + n + " " + RecordsWord(n) + ". Оптимізації та інші записи залишаться без змін. Run-записи не видалялися.",
                "Відкотити", IconKind.History, Theme.Orange, "Скасувати");
            if (!ok) return;
            _busy = true;
            RollbackResult res = StartupManager.RollbackAll();
            _busy = false;
            ReloadEntries();
            Shell.RefreshAll();
            if (res.Success) Shell.ShowToast("Автозапуск відкочено", res.Message, ToastKind.Success, 4);
            else
            {
                Shell.ShowToast("Відкат не завершено", res.Message, ToastKind.Error, 5);
                AppDialog.Info(this, "Відкат не завершено", res.Message + (res.Errors.Count > 0 ? "\n\n" + string.Join("\n", res.Errors.ToArray()) : ""), IconKind.Warning, Theme.Red);
            }
        }

        private void OpenWindowsStartupSettings()
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("ms-settings:startupapps");
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                Shell.ShowToast("Не вдалося відкрити", "Параметри автозавантаження Windows: " + ex.Message, ToastKind.Error, 5);
            }
        }
    }
}
