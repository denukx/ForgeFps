using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class SectionLabel : Control
    {
        public string RightText = "";
        public Color Backdrop = Theme.Bg;

        public SectionLabel(string text, string right)
        {
            Text = text; RightText = right;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 26; TabStop = false;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(Backdrop)) g.FillRectangle(b, ClientRectangle);
            Theme.Text(g, (Text ?? "").ToUpperInvariant(), Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(4f, 0f, Width - 140f, Height), StringAlignment.Near, StringAlignment.Center, false, false);
            if (!string.IsNullOrEmpty(RightText))
                Theme.Text(g, RightText, Theme.Font(10f, FontStyle.Bold), Theme.Muted, new RectangleF(Width - 180f, 0f, 176f, Height), StringAlignment.Far, StringAlignment.Center, false, false);
        }
    }

    public class TweakRow : Control
    {
        public readonly Tweak Tweak;
        public readonly ToggleSwitch Toggle;
        public readonly MiniButton BtnRollback;
        public event EventHandler Toggled;
        public event EventHandler RollbackRequested;
        private bool _hover, _busy, _hasUndo;
        private static readonly Color HoverColor = Color.FromArgb(23, 33, 48);

        public TweakRow(Tweak tweak)
        {
            Tweak = tweak;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Cursor = Cursors.Hand; TabStop = false; Height = 80;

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

        public void RefreshState()
        {
            Toggle.SetCheckedSilent(TweakEngine.IsActive(Tweak.Id));
            bool avail = TweakEngine.IsAvailable(Tweak.Id);
            Toggle.Enabled = avail && !_busy;
            _hasUndo = BackupManager.HasTweakBackup(Tweak.Id);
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
            Toggle.Enabled = !busy && TweakEngine.IsAvailable(Tweak.Id);
            BtnRollback.Enabled = !busy && _hasUndo;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Hand;
            Invalidate();
        }

        public bool ToggleChecked { get { return Toggle.Checked; } }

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

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            if (!_busy)
            {
                Toggle.Backdrop = HoverColor; BtnRollback.Backdrop = HoverColor;
                Toggle.Invalidate(); BtnRollback.Invalidate();
            }
            Invalidate(); base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Toggle.Backdrop = Theme.Surface; BtnRollback.Backdrop = Theme.Surface;
            Toggle.Invalidate(); BtnRollback.Invalidate();
            Invalidate(); base.OnMouseLeave(e);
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

            bool active = TweakEngine.IsActive(Tweak.Id);
            bool avail = TweakEngine.IsAvailable(Tweak.Id);
            Color iconColor = !avail ? Theme.Muted : (active ? Theme.Accent : Theme.Muted);
            float iy = (Height - 38f) / 2f;
            Theme.FillRound(g, Theme.A(iconColor, active ? 28 : 20), new RectangleF(11f, iy, 38f, 38f), 11f);
            Icons.Draw(g, Tweak.Icon, new RectangleF(20f, iy + 9f, 20f, 20f), iconColor, 1.9f);

            float tx = 62f;
            float toggleLeft = Width - 20f - 46f;
            float pillW = 96f;
            float pillX = toggleLeft - 14f - pillW;
            float rollbackX = pillX - 10f - 92f;
            float textW = Math.Max(140f, (_hasUndo ? rollbackX : pillX) - tx - 12f);

            Theme.Text(g, Tweak.Title, Theme.Font(13.5f, FontStyle.Bold), avail ? Theme.Ink : Theme.TextDim, new RectangleF(tx, 10f, textW, 21f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, Tweak.Desc, Theme.Font(11.5f), Color.FromArgb(145, 160, 181), new RectangleF(tx, 30f, textW, 18f), StringAlignment.Near, StringAlignment.Center);

            // Meta line: tag pill + impact
            Color tagColor = Theme.Green;
            string tag;
            if (!avail) { tag = "НЕДОСТУПНО"; tagColor = Theme.Muted; }
            else if (Tweak.Reboot && active && TweakEngine.IsRebootPending()) { tag = "ПОТРІБЕН РЕБУТ"; tagColor = Theme.Orange; }
            else if (!Tweak.Recommended) { tag = "ОПЦІЙНО"; tagColor = Theme.Purple; }
            else if (Tweak.Reboot) { tag = "ПІСЛЯ РЕБУТУ"; tagColor = Theme.Cyan; }
            else if (Tweak.Id == TweakId.PowerPlan) { tag = "ЖИВЛЕННЯ"; tagColor = Theme.Cyan; }
            else if (Tweak.Id == TweakId.VisualFx) { tag = "ІНТЕРФЕЙС"; tagColor = Theme.Cyan; }
            else { tag = "БЕЗПЕЧНО"; tagColor = Theme.Green; }
            tag = tag.ToUpperInvariant();
            Font tagFont = Theme.Font(8.8f, FontStyle.Bold);
            SizeF ts = g.MeasureString(tag, tagFont);
            float tw = ts.Width + 14f;
            RectangleF pr = new RectangleF(tx, 53f, tw, 18f);
            Theme.FillRound(g, Theme.A(tagColor, 24), pr, 9f);
            Theme.DrawRound(g, Theme.A(tagColor, 72), pr, 9f, 1f);
            Theme.Text(g, tag, tagFont, tagColor, pr, StringAlignment.Center, StringAlignment.Center, false, false);
            Theme.Text(g, "•  " + Tweak.Impact, Theme.Font(10.5f), Theme.Muted, new RectangleF(tx + tw + 8f, 53f, Math.Max(30f, textW - tw - 8f), 18f), StringAlignment.Near, StringAlignment.Center);

            // Status pill
            string st; Color sc;
            if (!avail) { st = "Недоступно"; sc = Theme.Muted; }
            else if (active) { st = "Активно"; sc = Theme.Green; }
            else { st = Tweak.Admin && !SystemInfo.IsAdmin ? "Немає прав" : "Вимкнено"; sc = Tweak.Admin && !SystemInfo.IsAdmin ? Theme.Orange : Theme.Muted; }
            Color fill = sc == Theme.Green ? Theme.A(Theme.Green, 22) : (sc == Theme.Orange ? Theme.A(Theme.Orange, 22) : Color.FromArgb(23, 33, 48));
            RectangleF sr = new RectangleF(pillX, (Height - 24f) / 2f, pillW, 24f);
            Theme.FillRound(g, fill, sr, 12f);
            using (SolidBrush db = new SolidBrush(sc)) g.FillEllipse(db, sr.X + 10f, sr.Y + 9f, 6f, 6f);
            Theme.Text(g, st, Theme.Font(10f, FontStyle.Bold), sc == Theme.Muted ? Theme.TextDim : sc, new RectangleF(sr.X + 20f, sr.Y, sr.Width - 26f, sr.Height), StringAlignment.Near, StringAlignment.Center, false, false);
        }
    }

    public class TweaksPage : PageBase
    {
        private readonly NeonButton _btnMax;
        private readonly NeonButton _btnQuick;
        private readonly List<TweakRow> _rows = new List<TweakRow>();
        private readonly List<SectionLabel> _labels = new List<SectionLabel>();
        private readonly List<RoundPanel> _cards = new List<RoundPanel>();
        private readonly List<List<TweakRow>> _groups = new List<List<TweakRow>>();
        private readonly List<MiniButton> _groupUndo = new List<MiniButton>();
        private readonly List<TweakId[]> _groupIds = new List<TweakId[]>();
        private bool _busy;

        public override string PageTitle { get { return "Оптимізації"; } }
        public override string PageSubtitle { get { return "Керуй твіками окремо; після зміни кожен твік чи групу можна відкотити, не чіпаючи решту"; } }

        public TweaksPage(MainForm shell) : base(shell)
        {
            _btnMax = new NeonButton("Максимум FPS", IconKind.Bolt, ButtonStyle.Primary, 152, 38);
            _btnQuick = new NeonButton("Без ребуту", IconKind.Rocket, ButtonStyle.Secondary, 136, 38);
            _btnMax.Click += delegate { Shell.ApplyBoost(true); };
            _btnQuick.Click += delegate { Shell.ApplyBoost(false); };

            TweakEngine.EnsureInit();
            List<string> order = new List<string>();
            foreach (Tweak t in TweakEngine.All) if (!order.Contains(t.Group)) order.Add(t.Group);

            foreach (string grp in order)
            {
                List<Tweak> groupTweaks = new List<Tweak>();
                foreach (Tweak t in TweakEngine.All) if (t.Group == grp) groupTweaks.Add(t);
                string groupTitle = grp;
                TweakId[] groupIds = new TweakId[groupTweaks.Count];
                for (int i = 0; i < groupTweaks.Count; i++) groupIds[i] = groupTweaks[i].Id;

                SectionLabel lbl = new SectionLabel(groupTitle, groupTweaks.Count + " " + BackupCard.Plural(groupTweaks.Count, "твік", "твіки", "твіків"));
                MiniButton undoGroup = new MiniButton("Відкотити групу", IconKind.History, 138);
                undoGroup.AccentColor = Theme.Orange;
                undoGroup.Backdrop = Theme.Bg;
                undoGroup.Click += delegate { OnGroupRollback(groupTitle, groupIds); };

                RoundPanel card = new RoundPanel();
                card.FillColor = Theme.Surface; card.BorderColor = Theme.BorderSoft; card.OuterColor = Theme.Bg; card.Radius = 16f;
                List<TweakRow> rows = new List<TweakRow>();
                foreach (Tweak t in groupTweaks)
                {
                    TweakRow row = new TweakRow(t);
                    row.Toggled += OnRowToggled;
                    row.RollbackRequested += OnRowRollback;
                    card.Controls.Add(row);
                    rows.Add(row); _rows.Add(row);
                }
                _groups.Add(rows); _labels.Add(lbl); _cards.Add(card); _groupUndo.Add(undoGroup); _groupIds.Add(groupIds);
                Scroll.Content.Controls.Add(lbl);
                Scroll.Content.Controls.Add(undoGroup);
                Scroll.Content.Controls.Add(card);
            }
            HookResize();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnQuick, _btnMax); }

        private void OnRowToggled(object sender, EventArgs e)
        {
            TweakRow row = sender as TweakRow;
            if (row == null || _busy) return;
            _busy = true;
            Tweak t = row.Tweak;
            bool want = row.ToggleChecked;
            row.SetBusy(true);
            string err = TweakEngine.Apply(t.Id, want);
            row.SetBusy(false);
            _busy = false;
            if (err != null)
            {
                AppLog.Add("Помилка твіка «" + t.Title + "»: " + err, "error");
                Shell.RefreshAll();
                Shell.ShowToast("Не вдалося змінити", t.Title + ": " + err, ToastKind.Error, 5);
                if (!SystemInfo.IsAdmin && err.IndexOf("адміністратор", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    bool go = AppDialog.Confirm(this, "Потрібні права адміністратора",
                        "Ця оптимізація змінює системні параметри Windows. Перезапустити FPS Forge від імені адміністратора, щоб застосувати її?",
                        "Перезапустити", IconKind.ShieldAlert, Theme.Orange, "Пізніше");
                    if (go) Shell.RelaunchAsAdmin();
                }
                return;
            }
            AppLog.Add((want ? "Увімкнено: " : "Вимкнено: ") + t.Title, want ? "success" : "info");
            string tail;
            if (want)
            {
                if (t.Reboot) tail = " • потрібен ребут";
                else if (t.Id == TweakId.KeyboardDelay) tail = " • застосовано одразу";
                else tail = " • активовано";
            }
            else
            {
                if (t.Reboot) tail = " • повернено стандарт • потрібен ребут";
                else tail = " • повернено стандарт";
            }
            string msg = t.Title + tail;
            Shell.RefreshAll();
            Shell.ShowToast(want ? "Оптимізацію увімкнено" : "Оптимізацію вимкнено", msg, want ? ToastKind.Success : ToastKind.Info, 3);
        }

        private void OnRowRollback(object sender, EventArgs e)
        {
            TweakRow row = sender as TweakRow;
            if (row == null || _busy) return;
            _busy = true;
            Shell.RequestSelectiveRollback(new TweakId[] { row.Tweak.Id }, row.Tweak.Title);
            _busy = false;
            Shell.RefreshAll();
        }

        private void OnGroupRollback(string groupTitle, TweakId[] ids)
        {
            if (_busy) return;
            _busy = true;
            Shell.RequestSelectiveRollback(ids, groupTitle);
            _busy = false;
            Shell.RefreshAll();
        }

        protected override void LayoutPage()
        {
            int W = Scroll.ContentWidth;
            int inner = W - 56;
            if (inner < 420) return;
            int y = 12;
            for (int gi = 0; gi < _cards.Count; gi++)
            {
                _labels[gi].SetBounds(28, y, inner - 150, 26);
                _groupUndo[gi].SetBounds(28 + inner - 138, y + 1, 138, 24);
                y += 28;
                int n = _groups[gi].Count;
                int ch = 12 + n * 82;
                _cards[gi].SetBounds(28, y, inner, ch);
                for (int i = 0; i < n; i++) _groups[gi][i].SetBounds(6, 6 + i * 82, inner - 12, 80);
                y += ch + 14;
            }
            Scroll.SetContentHeight(y + 12);
        }

        public override void RefreshState()
        {
            foreach (TweakRow r in _rows) r.RefreshState();
            for (int i = 0; i < _groupUndo.Count; i++)
            {
                bool has = BackupManager.HasAnyTweakBackup(_groupIds[i]);
                _groupUndo[i].Enabled = has && !_busy;
                _groupUndo[i].Invalidate();
            }
        }
    }
}
