using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class CpuChip : Control
    {
        public readonly int LogicalId;
        private bool _selected;
        private bool _hover;
        public event EventHandler SelectionChanged;

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        public CpuChip(int id)
        {
            LogicalId = id;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(44, 34);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            _selected = !_selected;
            Invalidate();
            if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(Theme.Surface)) g.FillRectangle(bg, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            if (_selected)
            {
                Theme.FillRound(g, Theme.Accent, r, 9f);
                if (_hover) Theme.DrawRound(g, Color.FromArgb(255, 255, 255, 150), r, 9f, 1f);
                Theme.Text(g, LogicalId.ToString(), Theme.Font(12.2f, FontStyle.Bold), Theme.AccentDark, r, StringAlignment.Center, StringAlignment.Center, false, false);
            }
            else
            {
                Theme.FillRound(g, _hover ? Color.FromArgb(29, 42, 61) : Theme.Surface2, r, 9f);
                Theme.DrawRound(g, _hover ? Theme.A(Theme.Accent, 130) : Theme.BorderSoft, r, 9f, 1f);
                Theme.Text(g, LogicalId.ToString(), Theme.Font(12.2f, FontStyle.Bold), Theme.Ink, r, StringAlignment.Center, StringAlignment.Center, false, false);
            }
        }
    }

    public class PriorityAppRow : Control
    {
        public readonly string AppName;
        public readonly ToggleSwitch Toggle;
        public event EventHandler SelectionChanged;
        private readonly string _display;
        private readonly bool _running;
        private readonly long _bytes;
        private readonly int _count;
        private bool _hover;

        public bool Selected { get { return Toggle.Checked; } }

        public PriorityAppRow(string name, string display, bool running, long bytes, int count, bool selected)
        {
            AppName = name; _display = display; _running = running; _bytes = bytes; _count = count;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 48; BackColor = Theme.Surface; Cursor = Cursors.Hand; TabStop = false;
            Toggle = new ToggleSwitch();
            Toggle.Backdrop = Theme.Surface;
            Toggle.SetCheckedSilent(selected);
            Toggle.CheckedChanged += delegate { if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty); };
            Controls.Add(Toggle);
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Toggle != null) Toggle.Location = new Point(Width - 12 - Toggle.Width, (Height - Toggle.Height) / 2);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Toggle.Backdrop = Color.FromArgb(23, 33, 48); Toggle.Invalidate(); Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Toggle.Backdrop = Theme.Surface; Toggle.Invalidate(); Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); Toggle.Checked = !Toggle.Checked; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(Theme.Surface)) g.FillRectangle(bg, ClientRectangle);
            if (_hover) Theme.FillRound(g, Color.FromArgb(23, 33, 48), new RectangleF(0, 0, Width, Height), 10f);
            float right = Toggle.Left - 12f;
            Theme.Text(g, _display, Theme.Font(12.2f, FontStyle.Bold), Theme.Ink, new RectangleF(14f, 4f, right - 14f, 20f), StringAlignment.Near, StringAlignment.Center);
            string sub = _running ? TempCleaner.FormatBytes(_bytes) + (_count > 1 ? "  •  процесів: " + _count : "") : "зараз не запущено";
            Theme.Text(g, sub, Theme.Font(9.7f), _running ? Theme.TextDim : Theme.Muted, new RectangleF(14f, 23f, right - 14f, 16f), StringAlignment.Near, StringAlignment.Center);
        }
    }

    public class GameProfileDialog : Form
    {
        private static readonly Color DialogBg = Color.FromArgb(17, 24, 36);
        private readonly GameEntry _game;
        private readonly CpuTopologyInfo _topo;
        private string _mode;
        private ulong _selectedMask;
        private readonly List<CpuChip> _chips = new List<CpuChip>();
        private readonly List<PriorityAppRow> _appRows = new List<PriorityAppRow>();
        private NeonButton _btnAll, _btnNoSmt, _btnManual;
        private readonly NeonButton _save, _cancel;
        private Label _cpuSummary;
        private ToggleSwitch _autoToggle;
        private readonly ScrollHost _scroll = new ScrollHost();
        private bool _saved;

        private GameProfileDialog(GameEntry game)
        {
            _game = game;
            _topo = CpuAffinity.Topology();
            _mode = CpuAffinity.GetMode(game);
            if (_mode != "all" && _mode != "nosmt" && _mode != "manual") _mode = "all";
            if (_mode == "nosmt" && !_topo.CanDisableSmt) _mode = "all";
            if (_mode == "manual")
            {
                ulong parsed;
                if (CpuAffinity.TryParseHex(game.CpuMask, out parsed) && (parsed & _topo.AllMask) != 0) _selectedMask = parsed & _topo.AllMask;
                else _selectedMask = _topo.AllMask;
            }
            else if (_mode == "nosmt") _selectedMask = _topo.NoSmtMask;
            else _selectedMask = _topo.AllMask;

            Text = "Профіль гри — " + game.Name;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            ClientSize = new Size(780, 720);
            BackColor = DialogBg;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Font = Theme.Font(11f);

            _scroll.SetBounds(10, 92, ClientSize.Width - 20, ClientSize.Height - 92 - 82);
            _scroll.BackColor = DialogBg;
            _scroll.Content.BackColor = DialogBg;
            Controls.Add(_scroll);

            _save = new NeonButton("Зберегти", IconKind.Save, ButtonStyle.Primary, 176, 40);
            _save.Backdrop = DialogBg; _save.Location = new Point(ClientSize.Width - 28 - _save.Width, ClientSize.Height - 24 - _save.Height);
            _save.Click += delegate { if (TrySave()) { _saved = true; DialogResult = DialogResult.OK; Close(); } };
            Controls.Add(_save);
            _cancel = new NeonButton("Скасувати", IconKind.None, ButtonStyle.Secondary, 140, 40);
            _cancel.Backdrop = DialogBg; _cancel.Location = new Point(_save.Left - 12 - _cancel.Width, _save.Top);
            _cancel.Click += delegate { DialogResult = DialogResult.Cancel; Close(); };
            Controls.Add(_cancel);
            KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) { DialogResult = DialogResult.Cancel; Close(); } };

            BuildCards();
        }

        public static bool Show(IWin32Window owner, GameEntry game)
        {
            if (game == null) return false;
            using (GameProfileDialog d = new GameProfileDialog(game))
            {
                d.ShowDialog(owner);
                return d._saved;
            }
        }

        private void BuildCards()
        {
            int cw = Math.Max(620, _scroll.ContentWidth - 40);
            int x = 20;
            int y = 10;

            // ---- CARDS: CPU affinity ----
            RoundPanel cpuCard = new RoundPanel();
            cpuCard.FillColor = Theme.Surface; cpuCard.BorderColor = Theme.BorderSoft; cpuCard.OuterColor = DialogBg; cpuCard.Radius = 14f;
            _scroll.Content.Controls.Add(cpuCard);

            Label kicker = MakeLabel("ПОТОКИ CPU", Theme.Font(10.5f, FontStyle.Bold), Theme.Accent, 22, 14, cw - 44, 16);
            cpuCard.Controls.Add(kicker);
            Label cpuDesc = MakeLabel("Прив'язка діє лише на процес гри на час сесії FPS Forge (запуск тут або автопідхоплення зі Steam); Windows не змінюється. Сучасні ігри зазвичай краще працюють на всіх потоках; «Без SMT» — для старих або щоб звільнити потоки під фон.",
                Theme.Font(11.1f), Theme.TextDim, 22, 34, cw - 44, 48);
            cpuCard.Controls.Add(cpuDesc);

            _btnAll = new NeonButton("Усі потоки (" + _topo.LogicalCount + ")", IconKind.Cpu, ButtonStyle.Secondary, 190, 38);
            _btnNoSmt = new NeonButton(_topo.CanDisableSmt ? "Без SMT (" + CpuAffinity.CountBits(_topo.NoSmtMask) + ")" : "Без SMT (н/д)", IconKind.Cpu, ButtonStyle.Secondary, 190, 38);
            _btnManual = new NeonButton("Вручну", IconKind.Sliders, ButtonStyle.Secondary, 126, 38);
            _btnAll.Backdrop = Theme.Surface; _btnNoSmt.Backdrop = Theme.Surface; _btnManual.Backdrop = Theme.Surface;
            _btnAll.Font = Theme.Font(11.5f, FontStyle.Bold); _btnNoSmt.Font = Theme.Font(11.5f, FontStyle.Bold); _btnManual.Font = Theme.Font(11.5f, FontStyle.Bold);
            _btnAll.Location = new Point(22, 88); _btnNoSmt.Location = new Point(22 + 190 + 10, 88); _btnManual.Location = new Point(22 + 190 + 10 + 190 + 10, 88);
            _btnNoSmt.Enabled = _topo.CanDisableSmt;
            _btnAll.Click += delegate { SetMode("all"); };
            _btnNoSmt.Click += delegate { if (_topo.CanDisableSmt) SetMode("nosmt"); };
            _btnManual.Click += delegate { SetMode("manual"); };
            cpuCard.Controls.Add(_btnAll); cpuCard.Controls.Add(_btnNoSmt); cpuCard.Controls.Add(_btnManual);

            int chipY = 138;
            int cols = Math.Max(4, Math.Min(12, (cw - 44 + 8) / 52));
            int rows = (_topo.LogicalCount + cols - 1) / cols;
            for (int i = 0; i < _topo.LogicalCount; i++)
            {
                CpuChip chip = new CpuChip(i);
                chip.Location = new Point(22 + (i % cols) * 52, chipY + (i / cols) * 42);
                chip.Selected = (_selectedMask & (1UL << i)) != 0;
                chip.SelectionChanged += CpuChip_Changed;
                cpuCard.Controls.Add(chip);
                _chips.Add(chip);
            }
            int summaryY = chipY + rows * 34 + Math.Max(0, rows - 1) * 8 + 10;
            _cpuSummary = MakeLabel("", Theme.Font(11f, FontStyle.Bold), Theme.Ink, 22, summaryY, cw - 44, 20);
            _cpuSummary.AutoEllipsis = true;
            cpuCard.Controls.Add(_cpuSummary);
            int cpuH = summaryY + 22 + 12;
            cpuCard.SetBounds(x, y, cw, cpuH);

            // ---- CARD: background apps for BelowNormal ----
            y += cpuH + 14;
            RoundPanel bgCard = new RoundPanel();
            bgCard.FillColor = Theme.Surface; bgCard.BorderColor = Theme.BorderSoft; bgCard.OuterColor = DialogBg; bgCard.Radius = 14f;
            _scroll.Content.Controls.Add(bgCard);
            Label bgKick = MakeLabel("ФОНОВІ ПРОГРАМИ ПІД ЧАС ГРИ", Theme.Font(10.5f, FontStyle.Bold), Theme.Purple, 22, 14, cw - 44, 16);
            bgCard.Controls.Add(bgKick);
            Label bgDesc = MakeLabel("Вибрані програми не закриваються: FPS Forge знижує їхній пріоритет до Below Normal на час сесії, а після виходу з гри повертає попередній рівень. Зміна застосовується до вже запущених процесів.",
                Theme.Font(11.1f), Theme.TextDim, 22, 34, cw - 44, 38);
            bgCard.Controls.Add(bgDesc);

            List<BackgroundProcessGroup> scanned = BackgroundProcessManager.Scan(20);
            List<BackgroundProcessGroup> candidates = new List<BackgroundProcessGroup>();
            Dictionary<string, BackgroundProcessGroup> seen = new Dictionary<string, BackgroundProcessGroup>(StringComparer.OrdinalIgnoreCase);
            foreach (BackgroundProcessGroup g in scanned) { candidates.Add(g); seen[g.Name] = g; }
            if (_game.LowerApps != null)
            {
                foreach (string n in _game.LowerApps)
                {
                    if (string.IsNullOrEmpty(n) || seen.ContainsKey(n)) continue;
                    BackgroundProcessGroup ghost = new BackgroundProcessGroup();
                    ghost.Name = n; ghost.Title = "";
                    candidates.Add(ghost); seen[n] = ghost;
                }
            }
            int rowY = 82;
            if (candidates.Count == 0)
            {
                Label none = MakeLabel("Зараз немає запущених фонових програм для вибору. Список з'явиться, коли вони працюватимуть.", Theme.Font(11.1f), Theme.Muted, 22, 82, cw - 44, 20);
                bgCard.Controls.Add(none);
                rowY = 104;
            }
            else
            {
                foreach (BackgroundProcessGroup g in candidates)
                {
                    bool selected = false;
                    if (_game.LowerApps != null)
                        foreach (string n in _game.LowerApps) if (string.Equals(n, g.Name, StringComparison.OrdinalIgnoreCase)) { selected = true; break; }
                    PriorityAppRow row = new PriorityAppRow(g.Name, BackgroundProcessManager.FriendlyName(g.Name), g.Count > 0, g.WorkingSet, g.Count, selected);
                    row.SetBounds(8, rowY, cw - 16, 48);
                    bgCard.Controls.Add(row);
                    _appRows.Add(row);
                    rowY += 48;
                }
            }
            int bgH = rowY + 10;
            bgCard.SetBounds(x, y, cw, bgH);

            y += bgH + 14;
            RoundPanel autoCard = new RoundPanel();
            autoCard.FillColor = Theme.Surface; autoCard.BorderColor = Theme.BorderSoft; autoCard.OuterColor = DialogBg; autoCard.Radius = 14f;
            _scroll.Content.Controls.Add(autoCard);
            Label autoKick = MakeLabel("АВТОПІДХОПЛЕННЯ ЗАПУСКУ", Theme.Font(10.5f, FontStyle.Bold), Theme.Purple, 22, 14, cw - 44, 16);
            autoCard.Controls.Add(autoKick);
            Label autoDesc = MakeLabel("Якщо увімкнено, FPS Forge сам застосує цей профіль, коли гру запущено зі Steam або ярлика (поки FPS Forge відкритий). Вимкни, щоб не підхоплювати цю гру. Кнопка «×» на картці видаляє гру з бібліотеки повністю.",
                Theme.Font(11.1f), Theme.TextDim, 22, 34, cw - 44 - 100, 58);
            autoCard.Controls.Add(autoDesc);
            _autoToggle = new ToggleSwitch();
            _autoToggle.Backdrop = Theme.Surface;
            _autoToggle.SetCheckedSilent(_game.AutoAttach);
            _autoToggle.Location = new Point(cw - 22 - _autoToggle.Width, 24);
            autoCard.Controls.Add(_autoToggle);
            autoCard.SetBounds(x, y, cw, 104);

            _scroll.SetContentHeight(y + 104 + 18);
            UpdateModeUi();
        }

        private static Label MakeLabel(string text, Font font, Color color, int x, int y, int w, int h)
        {
            Label l = new Label();
            l.Text = text; l.Font = font; l.ForeColor = color; l.BackColor = Theme.Surface;
            l.AutoSize = false; l.UseMnemonic = false;
            l.SetBounds(x, y, w, h);
            l.TextAlign = ContentAlignment.TopLeft;
            return l;
        }

        private void UpdateModeUi()
        {
            _btnAll.Style = _mode == "all" ? ButtonStyle.AccentOutline : ButtonStyle.Secondary;
            _btnNoSmt.Style = _mode == "nosmt" ? ButtonStyle.AccentOutline : ButtonStyle.Secondary;
            _btnManual.Style = _mode == "manual" ? ButtonStyle.AccentOutline : ButtonStyle.Secondary;
            for (int i = 0; i < _chips.Count; i++) _chips[i].Selected = (_selectedMask & (1UL << i)) != 0;
            if (_mode == "all") _cpuSummary.Text = "Обрано: усі " + _topo.LogicalCount + " потоків CPU";
            else if (_mode == "nosmt") _cpuSummary.Text = "Обрано: " + CpuAffinity.CountBits(_topo.NoSmtMask) + " із " + _topo.LogicalCount + " — по одному на фізичне ядро  •  потоки " + CpuAffinity.SelectedList(_topo.NoSmtMask, _topo.LogicalCount);
            else _cpuSummary.Text = "Обрано: " + CpuAffinity.CountBits(_selectedMask) + " із " + _topo.LogicalCount + " потоків  •  " + CpuAffinity.SelectedList(_selectedMask, _topo.LogicalCount);
        }

        private void SetMode(string mode)
        {
            if (mode == "nosmt" && !_topo.CanDisableSmt) return;
            _mode = mode;
            if (mode == "all") _selectedMask = _topo.AllMask;
            else if (mode == "nosmt") _selectedMask = _topo.NoSmtMask;
            else if (_selectedMask == 0) _selectedMask = _topo.AllMask;
            UpdateModeUi();
        }

        private ulong ChipMask()
        {
            ulong mask = 0;
            foreach (CpuChip c in _chips) if (c.Selected) mask |= 1UL << c.LogicalId;
            return mask;
        }

        private void CpuChip_Changed(object sender, EventArgs e)
        {
            ulong mask = ChipMask();
            if (mask == 0)
            {
                CpuChip c = sender as CpuChip;
                if (c != null) { c.Selected = true; c.Invalidate(); mask = ChipMask(); }
            }
            _mode = "manual";
            _selectedMask = mask;
            UpdateModeUi();
        }

        private bool TrySave()
        {
            if (_mode == "manual" && _selectedMask == 0)
            {
                AppDialog.Info(this, "Не вибрано жодного потоку", "Познач принаймні один логічний потік CPU або вибери «Усі потоки».", IconKind.Warning, Theme.Orange);
                return false;
            }
            _game.CpuMode = _mode;
            _game.CpuMask = _mode == "manual" ? CpuAffinity.FormatHex(_selectedMask) : null;
            _game.AutoAttach = _autoToggle.Checked;
            List<string> lower = new List<string>();
            foreach (PriorityAppRow row in _appRows) if (row.Selected) lower.Add(row.AppName);
            _game.LowerApps = lower;
            return true;
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            using (GraphicsPath p = Theme.Round(new RectangleF(0, 0, Width, Height), 18f)) Region = new Region(p);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(DialogBg)) g.FillRectangle(b, ClientRectangle);
            Theme.DrawRound(g, Color.FromArgb(42, 58, 80), new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 18f, 1f);
            Theme.Text(g, "ПРОФІЛЬ ГРИ", Theme.Font(10.5f, FontStyle.Bold), Theme.Accent, new RectangleF(28f, 18f, 300f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, _game.Name ?? "", Theme.Display(21f, FontStyle.Bold), Theme.Ink, new RectangleF(27f, 36f, Width - 54f, 30f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, _game.Path ?? "", Theme.Font(10.2f), Theme.TextDim, new RectangleF(29f, 66f, Width - 58f, 18f), StringAlignment.Near, StringAlignment.Center);
            using (Pen pen = new Pen(Theme.BorderSoft, 1f)) g.DrawLine(pen, 24f, Height - 82f, Width - 24f, Height - 82f);
            Theme.Text(g, "Діє наступного запуску гри: «Грати» або автопідхоплення зі Steam.", Theme.Font(9.8f), Theme.Muted, new RectangleF(28f, Height - 70f, 388f, 18f), StringAlignment.Near, StringAlignment.Center, false, false);
        }
    }
}
