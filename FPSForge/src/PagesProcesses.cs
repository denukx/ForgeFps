using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class ProcessGroupRow : Control
    {
        public readonly BackgroundProcessGroup Group;
        public readonly ToggleSwitch Toggle;
        public event EventHandler SelectionChanged;
        private bool _hover;
        private static readonly Color HoverColor = Color.FromArgb(23, 33, 48);

        public ProcessGroupRow(BackgroundProcessGroup group)
        {
            Group = group;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; TabStop = false; Height = 72;
            Toggle = new ToggleSwitch();
            Toggle.Backdrop = Theme.Surface;
            Toggle.CheckedChanged += delegate { if (SelectionChanged != null) SelectionChanged(this, EventArgs.Empty); };
            Controls.Add(Toggle);
        }

        public bool Selected { get { return Toggle.Checked; } }

        public void SetSelectedSilent(bool selected) { Toggle.SetCheckedSilent(selected); Toggle.Invalidate(); Invalidate(); }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            if (Toggle != null) Toggle.Location = new Point(Width - 20 - Toggle.Width, (Height - Toggle.Height) / 2);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true; Toggle.Backdrop = HoverColor; Toggle.Invalidate(); Invalidate(); base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; Toggle.Backdrop = Theme.Surface; Toggle.Invalidate(); Invalidate(); base.OnMouseLeave(e);
        }

        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Toggle.Checked = !Toggle.Checked;
        }

        private static Color AppColor(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            if (n.IndexOf("discord", StringComparison.Ordinal) >= 0) return Theme.Purple;
            if (n.IndexOf("steam", StringComparison.Ordinal) >= 0) return Theme.Blue;
            if (n.IndexOf("chrome", StringComparison.Ordinal) >= 0 || n.IndexOf("msedge", StringComparison.Ordinal) >= 0) return Theme.Cyan;
            if (n.IndexOf("firefox", StringComparison.Ordinal) >= 0) return Theme.Orange;
            if (n.IndexOf("telegram", StringComparison.Ordinal) >= 0) return Theme.Blue;
            if (n.IndexOf("spotify", StringComparison.Ordinal) >= 0) return Theme.Green;
            Color[] palette = new Color[] { Theme.Cyan, Theme.Purple, Theme.Orange, Theme.Green, Theme.Blue, Theme.Accent };
            int h = 0; foreach (char c in n) h = (h * 31 + c) & 0x7fffffff;
            return palette[h % palette.Length];
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Surface)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0, 0, Width, Height);
            if (_hover) Theme.FillRound(g, HoverColor, r, 12f);
            if (Toggle.Checked) Theme.DrawRound(g, Theme.A(Theme.Accent, 80), new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 12f, 1f);

            Color ac = AppColor(Group.Name);
            float iy = (Height - 38f) / 2f;
            Theme.FillRound(g, Theme.A(ac, Toggle.Checked ? 34 : 24), new RectangleF(11f, iy, 38f, 38f), 11f);
            string initial = string.IsNullOrEmpty(Group.Name) ? "?" : Group.Name.Substring(0, 1).ToUpperInvariant();
            Theme.Text(g, initial, Theme.Display(15.5f, FontStyle.Bold), ac, new RectangleF(11f, iy, 38f, 38f), StringAlignment.Center, StringAlignment.Center, false, false);

            float toggleLeft = Width - 20f - 46f;
            float memX = toggleLeft - 132f;
            float tx = 60f;
            float textW = Math.Max(120f, memX - tx - 12f);
            Theme.Text(g, Group.DisplayName, Theme.Font(13.2f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, 10f, textW, 21f), StringAlignment.Near, StringAlignment.Center);
            string sub = string.IsNullOrEmpty(Group.Title) ? "Фоновий процес" : Group.Title;
            if (Group.Count > 1) sub += "  •  процесів: " + Group.Count;
            Theme.Text(g, sub, Theme.Font(10.3f), Color.FromArgb(140, 156, 177), new RectangleF(tx, 30f, textW, 18f), StringAlignment.Near, StringAlignment.Center);

            Theme.Text(g, TempCleaner.FormatBytes(Group.WorkingSet), Theme.Font(12.5f, FontStyle.Bold), Theme.Ink, new RectangleF(memX, 0f, 118f, Height), StringAlignment.Far, StringAlignment.Center);
        }
    }

    public class ProcessManagerCard : RoundPanel
    {
        public readonly NeonButton BtnClose;
        private int _selCount, _totalCount;
        private long _selBytes, _totalBytes;

        public ProcessManagerCard()
        {
            FillColor = Theme.Surface;
            BorderColor = Theme.BorderSoft;
            OuterColor = Theme.Bg;
            Radius = 16f;
            BtnClose = new NeonButton("Закрити вибрані", IconKind.Trash, ButtonStyle.Danger, 214, 42);
            BtnClose.Radius = 11;
            BtnClose.Backdrop = Theme.Surface;
            BtnClose.Enabled = false;
            Controls.Add(BtnClose);
        }

        public void SetState(int selectedCount, long selectedBytes, int totalCount, long totalBytes)
        {
            _selCount = selectedCount; _selBytes = selectedBytes; _totalCount = totalCount; _totalBytes = totalBytes;
            BtnClose.Enabled = selectedCount > 0;
            BtnClose.Text = selectedCount > 0 ? "Закрити вибрані (" + selectedCount + ")" : "Закрити вибрані";
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (BtnClose != null) BtnClose.Location = new Point(Width - 24 - BtnClose.Width, Height - 22 - BtnClose.Height);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            float textW = Math.Max(280f, Width - 24f - BtnClose.Width - 20f - 28f);
            Theme.Text(g, "ФОНОВІ ПРОГРАМИ ПЕРЕД ГРОЮ", Theme.Font(10.5f, FontStyle.Bold), Theme.Accent, new RectangleF(28f, 17f, textW, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "Вибрано " + _selCount + " з " + _totalCount, Theme.Display(21f, FontStyle.Bold), Theme.Ink, new RectangleF(27f, 37f, textW, 28f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "Познач зайві програми нижче й закрий їх перед грою. Системні та службові процеси не показуються. Незбережені дані в закритих програмах можуть бути втрачені.",
                Theme.Font(11.3f), Theme.TextDim, new RectangleF(29f, 70f, textW, 58f), StringAlignment.Near, StringAlignment.Near, true, false);
            string right = _selCount > 0 ? "Звільниться ~" + TempCleaner.FormatBytes(_selBytes) : "Разом: " + TempCleaner.FormatBytes(_totalBytes);
            Theme.Text(g, right, Theme.Font(10f, FontStyle.Bold), _selCount > 0 ? Theme.Orange : Theme.Muted, new RectangleF(Width - 270f, 17f, 246f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);
        }
    }

    public class ProcessEmptyCard : Control
    {
        public ProcessEmptyCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg; Height = 146;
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
            Icons.Draw(g, IconKind.TaskManager, new RectangleF(36f, 40f, 20f, 20f), Theme.Cyan, 1.9f);
            Theme.Text(g, "Фонових програм не знайдено", Theme.Display(17f, FontStyle.Bold), Theme.Ink, new RectangleF(84f, 26f, Width - 108f, 26f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, "FPS Forge не побачив застосунків, які можна безпечно закрити. Натисни «Оновити», якщо щось запускалося.", Theme.Font(11.3f), Theme.TextDim, new RectangleF(84f, 54f, Width - 112f, 54f), StringAlignment.Near, StringAlignment.Near, true, false);
        }
    }

    public class ProcessesPage : PageBase
    {
        private readonly NeonButton _btnRefresh;
        private readonly ProcessManagerCard _overview = new ProcessManagerCard();
        private readonly ProcessEmptyCard _empty = new ProcessEmptyCard();
        private readonly List<ProcessGroupRow> _rows = new List<ProcessGroupRow>();
        private SectionLabel _label;
        private RoundPanel _card;
        private readonly List<BackgroundProcessGroup> _groups = new List<BackgroundProcessGroup>();
        private bool _busy;

        public override string PageTitle { get { return "Фонові процеси"; } }
        public override string PageSubtitle { get { return "Познач зайві програми та закрий їх перед грою — звільниться RAM і CPU"; } }

        public ProcessesPage(MainForm shell) : base(shell)
        {
            _btnRefresh = new NeonButton("Оновити", IconKind.Refresh, ButtonStyle.Secondary, 128, 38);
            _btnRefresh.Click += delegate
            {
                Reload();
                Shell.ShowToast("Список оновлено", "Запущені фонові програми перечитано.", ToastKind.Info, 2);
            };
            _overview.BtnClose.Click += delegate { CloseSelected(); };
            Scroll.Content.Controls.Add(_overview);
            HookResize();
            Reload();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnRefresh); }

        public override void OnShown()
        {
            Reload();
            Scroll.ScrollToTop();
            RefreshState();
        }

        private void ClearDynamic()
        {
            foreach (ProcessGroupRow row in _rows) { try { row.Parent.Controls.Remove(row); row.Dispose(); } catch { } }
            _rows.Clear();
            if (_card != null) { try { Scroll.Content.Controls.Remove(_card); _card.Dispose(); } catch { } _card = null; }
            if (_label != null) { try { Scroll.Content.Controls.Remove(_label); _label.Dispose(); } catch { } _label = null; }
            try { Scroll.Content.Controls.Remove(_empty); } catch { }
            _groups.Clear();
        }

        private void Reload()
        {
            ClearDynamic();
            List<BackgroundProcessGroup> groups = BackgroundProcessManager.Scan(20);
            _groups.AddRange(groups);
            if (groups.Count > 0)
            {
                _label = new SectionLabel("ЗНАЙДЕНІ ФОНОВІ ПРОГРАМИ", "програм: " + groups.Count);
                _card = new RoundPanel();
                _card.FillColor = Theme.Surface; _card.BorderColor = Theme.BorderSoft; _card.OuterColor = Theme.Bg; _card.Radius = 16f;
                foreach (BackgroundProcessGroup g in groups)
                {
                    ProcessGroupRow row = new ProcessGroupRow(g);
                    row.SelectionChanged += delegate { UpdateOverview(); };
                    _card.Controls.Add(row);
                    _rows.Add(row);
                }
                Scroll.Content.Controls.Add(_label);
                Scroll.Content.Controls.Add(_card);
            }
            else
            {
                Scroll.Content.Controls.Add(_empty);
            }
            UpdateOverview();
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
            else
            {
                _label.SetBounds(x, y, inner, 26);
                y += 28;
                int n = _rows.Count;
                int ch = 12 + n * 76;
                _card.SetBounds(x, y, inner, ch);
                for (int i = 0; i < n; i++) _rows[i].SetBounds(6, 6 + i * 76, inner - 12, 72);
                y += ch + 14;
            }
            Scroll.SetContentHeight(y + 12);
        }

        public override void RefreshState()
        {
            UpdateOverview();
        }

        private void UpdateOverview()
        {
            int selected = 0; long selBytes = 0, totalBytes = 0;
            foreach (ProcessGroupRow row in _rows)
            {
                totalBytes += row.Group.WorkingSet;
                if (row.Selected) { selected++; selBytes += row.Group.WorkingSet; }
            }
            _overview.SetState(selected, selBytes, _rows.Count, totalBytes);
        }

        private void CloseSelected()
        {
            if (_busy) return;
            List<BackgroundProcessGroup> selected = new List<BackgroundProcessGroup>();
            long bytes = 0;
            foreach (ProcessGroupRow row in _rows) if (row.Selected) { selected.Add(row.Group); bytes += row.Group.WorkingSet; }
            if (selected.Count == 0) return;
            List<string> names = new List<string>();
            int limit = Math.Min(selected.Count, 8);
            for (int i = 0; i < limit; i++) names.Add(selected[i].DisplayName);
            string what = string.Join(", ", names.ToArray());
            if (selected.Count > limit) what += " та ще " + (selected.Count - limit);
            _busy = true;
            bool ok = AppDialog.Confirm(this, "Закрити вибрані програми?",
                "Буде примусово закрито: " + what + ".\n\nРазом ~" + TempCleaner.FormatBytes(bytes) + ". Незбережені дані в цих програмах можуть бути втрачені. Продовжити?",
                "Закрити", IconKind.Warning, Theme.Red, "Скасувати");
            if (!ok) { _busy = false; return; }
            List<string> errors = new List<string>();
            int killed = BackgroundProcessManager.CloseGroups(selected, errors);
            _busy = false;
            AppLog.Add("Закрито фонові програми: " + killed + " процесів, ~" + TempCleaner.FormatBytes(bytes), errors.Count > 0 ? "warn" : "success");
            Reload();
            Shell.RefreshAll();
            if (killed > 0) Shell.ShowToast("Фонові програми закрито", "Закрито процесів: " + killed + " • орієнтовно звільнено " + TempCleaner.FormatBytes(bytes), ToastKind.Success, 4);
            if (errors.Count > 0)
            {
                string err = string.Join("\n", errors.ToArray());
                Shell.ShowToast("Деякі процеси не закрито", errors.Count + " помилок; деталі в журналі.", ToastKind.Warning, 5);
                AppLog.Add("Помилки закриття процесів: " + err, "error");
            }
        }
    }
}
