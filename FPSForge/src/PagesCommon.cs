using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public abstract class PageBase : UserControl
    {
        protected readonly MainForm Shell;
        protected new readonly ScrollHost Scroll;
        public abstract string PageTitle { get; }
        public abstract string PageSubtitle { get; }

        protected PageBase(MainForm shell)
        {
            Shell = shell;
            Dock = DockStyle.Fill;
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            Scroll = new ScrollHost();
            Scroll.Dock = DockStyle.Fill;
            Controls.Add(Scroll);
        }

        protected abstract void LayoutPage();
        public abstract void ActivateHeader(HeaderBar header);
        public virtual void OnShown() { Scroll.ScrollToTop(); RefreshState(); }
        public virtual void OnUiTick() { }
        public virtual void RefreshState() { }
        public virtual void OnFirstActivate() { }
        protected void HookResize()
        {
            Scroll.Resize += delegate { try { LayoutPage(); } catch { } };
        }
    }

    public class HeroCard : RoundPanel
    {
        public readonly NeonButton BtnMax;
        public readonly NeonButton BtnQuick;
        public readonly ScoreRing Ring;
        private int _active, _total;
        private bool _reboot;
        public static readonly Color GradL = Color.FromArgb(22, 32, 48);
        public static readonly Color GradR = Color.FromArgb(13, 21, 33);

        public HeroCard()
        {
            Radius = 18f; FillColor = GradL; BorderColor = Theme.BorderSoft; BackColor = GradL;
            BtnMax = new NeonButton("МАКСИМАЛЬНИЙ БУСТ", IconKind.Bolt, ButtonStyle.Primary, 230, 48);
            BtnMax.Backdrop = Color.FromArgb(21, 31, 46);
            BtnMax.Radius = 13;
            BtnQuick = new NeonButton("Швидкий буст", IconKind.Rocket, ButtonStyle.Secondary, 164, 48);
            BtnQuick.Backdrop = Color.FromArgb(19, 29, 43);
            BtnQuick.Radius = 13;
            Ring = new ScoreRing();
            Ring.Size = new Size(188, 188);
            Controls.Add(BtnMax); Controls.Add(BtnQuick); Controls.Add(Ring);
        }

        public void SetState(int active, int total, bool reboot)
        {
            _active = active; _total = total; _reboot = reboot;
            Invalidate();
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Ring == null) return;
            int rs = Height >= 240 ? 188 : 172;
            Ring.Size = new Size(rs, rs);
            int rx = Math.Max(0, Width - rs - 28);
            int ry = (Height - rs) / 2;
            Ring.Location = new Point(rx, ry);
            float t1 = Width > 0 ? Math.Max(0f, Math.Min(1f, rx / (float)Width)) : 0f;
            float t2 = Width > 0 ? Math.Max(0f, Math.Min(1f, (rx + rs) / (float)Width)) : 1f;
            Ring.Backdrop = Theme.Mix(GradL, GradR, t1);
            Ring.BackdropEnd = Theme.Mix(GradL, GradR, t2);
            if (BtnMax != null)
            {
                BtnMax.Location = new Point(28, Height - 64);
                BtnQuick.Location = new Point(28 + 230 + 10, Height - 64);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = Theme.Round(r, Radius))
            {
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(-1, -1, Width + 2, Height + 2), GradL, GradR, 0f))
                    g.FillPath(lb, p);
                GraphicsState st = g.Save();
                g.SetClip(p);
                using (SolidBrush glow = new SolidBrush(Theme.A(Theme.Cyan, 10))) g.FillEllipse(glow, -110, Height - 170, 320, 320);
                using (SolidBrush glow2 = new SolidBrush(Theme.A(Theme.Accent, 8))) g.FillEllipse(glow2, Width - 360, -160, 320, 320);
                for (int i = 0; i < 7; i++)
                {
                    using (Pen lp = new Pen(Theme.A(Theme.Ink, 6), 1f)) g.DrawLine(lp, Width - 150 + i * 16, 0, Width - 300 + i * 16, Height);
                }
                g.Restore(st);
                using (LinearGradientBrush bp = new LinearGradientBrush(r, Theme.A(Theme.Accent, 78), Theme.BorderSoft, 0f))
                using (Pen pen = new Pen(bp, 1f)) g.DrawPath(pen, p);
            }

            int ringSize = Ring.Width;
            int textW = Math.Max(200, Width - ringSize - 28 - 28 - 18);
            Theme.Text(g, "ГОТОВНІСТЬ СИСТЕМИ", Theme.Font(10.5f, FontStyle.Bold), Theme.A(Theme.Accent, 235), new RectangleF(29f, 20f, textW, 16f), StringAlignment.Near, StringAlignment.Center, false, false);

            string head;
            if (_reboot) head = "Залишився ребут";
            else if (_total > 0 && _active >= _total) head = "Система на максимумі";
            else if (_active * 2 >= _total) head = "Майже на піку";
            else head = "Час розігнати FPS";
            Theme.Text(g, head, Theme.Display(25f, FontStyle.Bold), Theme.Ink, new RectangleF(28f, 38f, textW + 4f, 34f), StringAlignment.Near, StringAlignment.Center, false, false);

            string sub;
            if (_reboot) sub = "Усі твіки активні. HAGS і пріоритет потоків запрацюють після перезавантаження.";
            else if (_total > 0 && _active >= _total) sub = "Усі рекомендації вже працюють. Відкрий бібліотеку ігор — і вперед за FPS.";
            else if (_active == 0) sub = "Жодна оптимізація ще не активна. Один клік — і Windows налаштована під ігри.";
            else sub = "Активно " + _active + " з " + _total + " оптимізацій. До максимуму залишилось " + Math.Max(0, _total - _active) + ".";
            Theme.Text(g, sub, Theme.Font(12.5f), Theme.TextDim, new RectangleF(29f, 76f, textW, 42f), StringAlignment.Near, StringAlignment.Near, true, false);

            Icons.Draw(g, IconKind.Shield, new RectangleF(28f, 128f, 15f, 15f), Theme.Green, 1.8f);
            Theme.Text(g, "Резервна копія перед кожним кроком", Theme.Font(11f, FontStyle.Bold), Color.FromArgb(150, 166, 186), new RectangleF(49f, 125f, textW, 20f));
        }
    }

    public class LiveLoadCard : Control
    {
        public LiveLoadCard()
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

            Theme.Text(g, "ЖИВЕ НАВАНТАЖЕННЯ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 120f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            using (SolidBrush d = new SolidBrush(Theme.Green)) g.FillEllipse(d, Width - 100f, 23f, 6f, 6f);
            Theme.Text(g, "ONLINE", Theme.Font(9.5f, FontStyle.Bold), Theme.Green, new RectangleF(Width - 90f, 18f, 70f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);

            int cpu = HardwareMonitor.CpuPercent;
            int ram = HardwareMonitor.MemPercent;
            int gpu = HardwareMonitor.GpuPercent;
            DrawRow(g, 0, "Процесор", cpu + "%", cpu, 0, Theme.Accent, IconKind.Cpu);
            DrawRow(g, 1, "Пам'ять", ram + "%  ·  " + HardwareMonitor.MemUsedGb.ToString("0.0") + " / " + HardwareMonitor.MemTotalGb.ToString("0.0") + " ГБ", ram, 1, Theme.Cyan, IconKind.Layers);
            DrawRow(g, 2, "Відеокарта (3D)", gpu >= 0 ? gpu + "%" : "н/д", gpu >= 0 ? gpu : 0, 2, Theme.Purple, IconKind.Gauge);
        }

        private void DrawRow(Graphics g, int idx, string label, string value, int pct, int colorIdx, Color color, IconKind icon)
        {
            int rowH = 62;
            int y = 50 + idx * rowH;
            float x0 = 20f;
            Theme.FillRound(g, Theme.A(color, 24), new RectangleF(x0, y + 7f, 34f, 34f), 10f);
            Icons.Draw(g, icon, new RectangleF(x0 + 8f, y + 15f, 18f, 18f), color, 1.9f);
            float tx = x0 + 44f;
            float tw = Width - tx - 20f;
            Font vf = Theme.Display(13.2f, FontStyle.Bold);
            float vw = Math.Min(tw - 60f, g.MeasureString(value, vf).Width + 4f);
            Theme.Text(g, label, Theme.Font(12.2f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, y + 1f, Math.Max(40f, tw - vw - 8f), 20f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, value, vf, idx == 1 ? Theme.Ink : color, new RectangleF(tx + tw - vw, y + 1f, vw, 20f), StringAlignment.Far, StringAlignment.Center, false, false);
            RectangleF bar = new RectangleF(tx, y + 28f, tw, 6f);
            Theme.FillRound(g, Color.FromArgb(26, 38, 55), bar, 3f);
            float p = Math.Max(0f, Math.Min(100f, pct)) / 100f;
            if (p > 0.015f)
            {
                RectangleF fill = new RectangleF(tx, y + 28f, Math.Max(6f, tw * p), 6f);
                Color light = Theme.Mix(color, Color.White, 0.25f);
                using (GraphicsPath path = Theme.Round(fill, 3f))
                using (LinearGradientBrush lb = new LinearGradientBrush(new RectangleF(tx, y + 27f, Math.Max(12f, tw * p), 8f), color, light, 0f)) g.FillPath(lb, path);
            }
        }
    }

    public class TweakSummaryCard : Control
    {
        private int _hover = -1;
        private int _active, _total;

        public TweakSummaryCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Cursor = Cursors.Hand;
        }

        public void SetState(int active, int total) { _active = active; _total = total; Invalidate(); }

        private RectangleF TileRect(int i)
        {
            float pad = 20f, gap = 12f, top = 52f;
            float tw = (Width - pad * 2f - gap) / 2f;
            float th = (Height - top - 16f - gap * 2f) / 3f;
            int col = i % 2, row = i / 2;
            return new RectangleF(pad + col * (tw + gap), top + row * (th + gap), tw, th);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = -1;
            List<Tweak> all = TweakEngine.All;
            for (int i = 0; i < all.Count; i++) if (TileRect(i).Contains(e.Location)) { h = i; break; }
            if (h != _hover) { _hover = h; Invalidate(); }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e) { _hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { base.OnClick(e); ShellNav(); }
        private void ShellNav()
        {
            MainForm f = FindForm() as MainForm;
            if (f != null) f.ActivatePage(1);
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

            Theme.Text(g, "ОГЛЯД ОПТИМІЗАЦІЙ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 160f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            int shown = _active;
            string chip = _active + " з " + _total + " активно";
            Font cf = Theme.Font(10.5f, FontStyle.Bold);
            SizeF cs = g.MeasureString(chip, cf);
            float cw = cs.Width + 22f;
            RectangleF cr = new RectangleF(Width - 20f - cw, 14f, cw, 24f);
            Theme.FillRound(g, _active >= _total && _total > 0 ? Theme.A(Theme.Accent, 26) : Theme.Surface2, cr, 12f);
            Theme.DrawRound(g, _active >= _total && _total > 0 ? Theme.A(Theme.Accent, 80) : Theme.Border, cr, 12f, 1f);
            Theme.Text(g, chip, cf, _active >= _total && _total > 0 ? Theme.Accent : Theme.TextDim, cr, StringAlignment.Center, StringAlignment.Center, false, false);

            List<Tweak> all = TweakEngine.All;
            for (int i = 0; i < all.Count && i < 6; i++)
            {
                Tweak t = all[i];
                RectangleF tr = TileRect(i);
                bool active = TweakEngine.IsActive(t.Id);
                bool available = TweakEngine.IsAvailable(t.Id);
                bool hov = _hover == i;
                Color iconColor = active ? Theme.Accent : Theme.Muted;
                Theme.FillRound(g, hov ? Color.FromArgb(27, 40, 58) : Color.FromArgb(22, 32, 47), tr, 12f);
                Theme.DrawRound(g, hov ? Theme.A(Theme.Accent, 90) : Color.FromArgb(32, 46, 66), tr, 12f, 1f);
                Theme.FillRound(g, Theme.A(iconColor, active ? 28 : 20), new RectangleF(tr.X + 12f, tr.Y + (tr.Height - 34f) / 2f, 34f, 34f), 10f);
                Icons.Draw(g, t.Icon, new RectangleF(tr.X + 20f, tr.Y + (tr.Height - 34f) / 2f + 8f, 18f, 18f), iconColor, 1.9f);

                float tx = tr.X + 56f;
                float tw = tr.Width - 66f;
                string tileTitle = t.Title;
                if (t.Id == TweakId.GameModeDvr) tileTitle = "Ігровий режим і Game DVR";
                Theme.Text(g, tileTitle, Theme.Font(12.5f, FontStyle.Bold), active ? Theme.Ink : Color.FromArgb(206, 216, 230), new RectangleF(tx, tr.Y + 11f, tw, 20f), StringAlignment.Near, StringAlignment.Center);

                string st; Color sc;
                if (!available) { st = "Недоступно"; sc = Theme.Muted; }
                else if (active)
                {
                    bool rb = t.Reboot && TweakEngine.IsRebootPending();
                    st = rb ? "Активно • потрібен ребут" : "Активно";
                    sc = rb ? Theme.Orange : Theme.Green;
                }
                else if (t.Admin && !SystemInfo.IsAdmin) { st = "Потрібен адмін"; sc = Theme.Orange; }
                else { st = "Вимкнено"; sc = Theme.Muted; }
                using (SolidBrush sb = new SolidBrush(sc)) g.FillEllipse(sb, tx, tr.Y + 38f, 6f, 6f);
                Theme.Text(g, st, Theme.Font(10.5f, FontStyle.Bold), sc, new RectangleF(tx + 12f, tr.Y + 32f, tw - 12f, 17f), StringAlignment.Near, StringAlignment.Center);
                Theme.Text(g, t.Impact, Theme.Font(10f), Theme.Muted, new RectangleF(tx, tr.Y + 50f, tw, 16f), StringAlignment.Near, StringAlignment.Center);
            }
        }
    }

    public class SpecsCard : Control
    {
        public SpecsCard()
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
            Theme.Text(g, "ТВОЄ ЗАЛІЗО", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 40f, 16f));

            string planGuid; string plan = "Невідомо";
            if (PowerPlan.GetActive(out planGuid)) plan = PowerPlan.FriendlyName(planGuid);
            string os = SystemInfo.OsName ?? "Windows";
            string osShort = os;
            if (os.StartsWith("Windows ", StringComparison.OrdinalIgnoreCase))
            {
                string[] parts = os.Substring(8).Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length >= 2) osShort = "Windows " + parts[0] + " " + parts[1];
                else if (parts.Length == 1) osShort = "Windows " + parts[0];
            }
            DrawRow(g, 0, "ВІДЕОКАРТА", SystemInfo.GpuName, IconKind.Layers, Theme.Accent);
            DrawRow(g, 1, "ПРОЦЕСОР", SystemInfo.CpuName, IconKind.Cpu, Theme.Cyan);
            DrawRow(g, 2, "ОПЕРАТИВНА ПАМ'ЯТЬ", SystemInfo.RamTotalGb.ToString("0.0").Replace(".0", "") + " ГБ  ·  " + SystemInfo.CpuCores + " ядер / " + SystemInfo.CpuThreads + " потоків", IconKind.Hdd, Theme.Purple);
            string buildShort = SystemInfo.OsBuild ?? "";
            int bsep = buildShort.IndexOf(' ');
            if (bsep > 0) buildShort = buildShort.Substring(0, bsep);
            DrawRow(g, 3, "ОПЕРАЦІЙНА СИСТЕМА", osShort + "  ·  " + buildShort, IconKind.Windows, Theme.Blue);
            DrawRow(g, 4, "СХЕМА ЖИВЛЕННЯ", plan, IconKind.Gauge, Theme.Orange);
        }

        private void DrawRow(Graphics g, int idx, string label, string value, IconKind icon, Color color)
        {
            float y = 46f + idx * 62f;
            Theme.FillRound(g, Theme.A(color, 22), new RectangleF(18f, y + 8f, 34f, 34f), 10f);
            Icons.Draw(g, icon, new RectangleF(26f, y + 16f, 18f, 18f), color, 1.8f);
            Theme.Text(g, label, Theme.Font(9.3f, FontStyle.Bold), Theme.Muted, new RectangleF(62f, y + 3f, Width - 76f, 14f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, value, Theme.Font(12.3f, FontStyle.Bold), Theme.Ink, new RectangleF(62f, y + 18f, Width - 74f, 20f), StringAlignment.Near, StringAlignment.Center);
        }
    }

    public class DashboardPage : PageBase
    {
        private readonly HeroCard _hero = new HeroCard();
        private readonly LiveLoadCard _live = new LiveLoadCard();
        private readonly TweakSummaryCard _summary = new TweakSummaryCard();
        private readonly SpecsCard _specs = new SpecsCard();
        private readonly NeonButton _btnRefresh;

        public override string PageTitle { get { return "Огляд системи"; } }
        public override string PageSubtitle { get { return "Готовність ПК до гри та швидкий буст продуктивності"; } }

        public DashboardPage(MainForm shell) : base(shell)
        {
            _btnRefresh = new NeonButton("Оновити стан", IconKind.Refresh, ButtonStyle.Secondary, 164, 38);
            _btnRefresh.Click += delegate
            {
                Shell.RefreshAll();
                Shell.ShowToast("Стан оновлено", "Активність оптимізацій перевірено ще раз.", ToastKind.Info, 2);
            };
            _hero.BtnMax.Click += delegate { Shell.ApplyBoost(true); };
            _hero.BtnQuick.Click += delegate { Shell.ApplyBoost(false); };
            Scroll.Content.Controls.Add(_hero);
            Scroll.Content.Controls.Add(_live);
            Scroll.Content.Controls.Add(_summary);
            Scroll.Content.Controls.Add(_specs);
            HookResize();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnRefresh); }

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
                int h1 = 250, h2 = 368;
                _hero.SetBounds(x, y, leftW, h1);
                _live.SetBounds(x + leftW + gap, y, rightW, h1);
                _summary.SetBounds(x, y + h1 + 14, leftW, h2);
                _specs.SetBounds(x + leftW + gap, y + h1 + 14, rightW, h2);
                Scroll.SetContentHeight(y + h1 + 14 + h2 + 16);
            }
            else
            {
                int hHero = 250, hLive = 250, hSum = 368, hSpec = 368;
                _hero.SetBounds(x, y, inner, hHero);
                _live.SetBounds(x, y + hHero + 14, inner, hLive);
                _summary.SetBounds(x, y + hHero + 14 + hLive + 14, inner, hSum);
                _specs.SetBounds(x, y + hHero + 14 + hLive + 14 + hSum + 14, inner, hSpec);
                Scroll.SetContentHeight(y + hHero + 14 + hLive + 14 + hSum + 14 + hSpec + 16);
            }
        }

        public override void RefreshState()
        {
            TweakEngine.EnsureInit();
            int total = 0, active = 0;
            foreach (Tweak t in TweakEngine.All)
            {
                if (!t.Recommended || !TweakEngine.IsAvailable(t.Id)) continue;
                total++;
                if (TweakEngine.IsActive(t.Id)) active++;
            }
            bool pending = TweakEngine.IsRebootPending();
            int score = total > 0 ? 36 + (int)Math.Round(64.0 * active / total) : 36;
            if (active >= total && total > 0) score = pending ? 90 : 100;
            _hero.Ring.Status = pending ? "ПОТРІБЕН РЕБУТ" : (active >= total ? "МАКСИМУМ" : (active == 0 ? "ЧАС БУСТИТИ" : "Є ПОТЕНЦІАЛ"));
            _hero.Ring.Value = score;
            _hero.SetState(active, total, pending);
            _summary.SetState(active, total);
            _specs.Invalidate();
            _live.Invalidate();
        }

        public override void OnUiTick() { _live.Invalidate(); }
    }
}
