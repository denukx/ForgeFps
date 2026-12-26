using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FPSForge
{
    public class RoundPanel : Panel
    {
        public Color FillColor = Theme.Surface;
        public Color BorderColor = Theme.BorderSoft;
        public Color OuterColor = Theme.Bg;
        public float Radius = 16f;
        public float BorderWidth = 1f;

        public RoundPanel()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(OuterColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            using (GraphicsPath p = Theme.Round(r, Radius))
            using (SolidBrush b = new SolidBrush(FillColor))
            {
                g.FillPath(b, p);
                if (BorderWidth > 0f && BorderColor.A > 0)
                {
                    using (Pen pen = new Pen(BorderColor, BorderWidth)) g.DrawPath(pen, p);
                }
            }
        }
    }

    public enum ButtonStyle { Primary, Secondary, Dark, Ghost, Danger, AccentOutline }

    public class NeonButton : Control
    {
        private bool _hover, _down;
        private ButtonStyle _style = ButtonStyle.Primary;
        private IconKind _icon = IconKind.None;
        private Color _backdrop = Theme.Bg;
        public int Radius = 12;

        public ButtonStyle Style { get { return _style; } set { _style = value; Invalidate(); } }
        public IconKind Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public Color Backdrop { get { return _backdrop; } set { _backdrop = value; Invalidate(); } }
        public new string Text { get { return base.Text; } set { base.Text = value; Invalidate(); } }

        public NeonButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Font = Theme.Font(13.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(160, 42);
            SetStyle(ControlStyles.StandardClick | ControlStyles.StandardDoubleClick, true);
        }

        public NeonButton(string text, IconKind icon, ButtonStyle style, int width, int height) : this()
        {
            Text = text; Icon = icon; Style = style; Size = new Size(width, height);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Focus(); Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { _hover = false; _down = false; Cursor = Enabled ? Cursors.Hand : Cursors.Default; Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override bool IsInputKey(Keys keyData) { return keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(_backdrop)) g.FillRectangle(bb, ClientRectangle);

            float alpha = Enabled ? 1f : 0.38f;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Color textColor;

            switch (_style)
            {
                case ButtonStyle.Primary:
                    {
                        Color c1 = Theme.Mix(Theme.Accent, Color.White, _hover ? 0.22f : 0.06f);
                        Color c2 = Theme.Mix(Theme.AccentEnd, Color.White, _hover ? 0.18f : 0.02f);
                        if (_down) { c1 = Theme.Mix(c1, Color.Black, 0.08f); c2 = Theme.Mix(c2, Color.Black, 0.08f); }
                        Theme.FillRoundGradient(g, r, Theme.A(c1, (int)(255 * alpha)), Theme.A(c2, (int)(255 * alpha)), 0f, Radius);
                        textColor = Theme.A(Theme.AccentDark, (int)(255 * alpha));
                        if (_hover && Enabled)
                        {
                            using (Pen pen = new Pen(Theme.A(Color.White, 70), 1f)) { using (GraphicsPath p = Theme.Round(new RectangleF(1f, 1f, Width - 2f, Height - 2f), Radius)) g.DrawPath(pen, p); }
                        }
                    }
                    break;
                case ButtonStyle.Secondary:
                    {
                        Color fill = _hover ? Color.FromArgb(32, 45, 63) : Theme.Surface2;
                        if (_down) fill = Theme.Mix(fill, Color.Black, 0.15f);
                        Theme.FillRound(g, Theme.A(fill, (int)(255 * alpha)), r, Radius);
                        Theme.DrawRound(g, Theme.A(_hover ? Theme.Muted : Theme.Border, (int)(255 * alpha)), r, Radius, 1f);
                        textColor = Theme.A(Theme.Ink, (int)(255 * alpha));
                    }
                    break;
                case ButtonStyle.Dark:
                    {
                        Color fill = _hover ? Color.FromArgb(24, 34, 50) : Color.FromArgb(13, 19, 29);
                        Theme.FillRound(g, Theme.A(fill, (int)(255 * alpha)), r, Radius);
                        Theme.DrawRound(g, Theme.A(_hover ? Color.FromArgb(62, 82, 108) : Color.FromArgb(38, 52, 72), (int)(255 * alpha)), r, Radius, 1f);
                        textColor = Theme.A(Theme.Ink, (int)(255 * alpha));
                    }
                    break;
                case ButtonStyle.Ghost:
                    {
                        if (_hover) Theme.FillRound(g, Theme.A(Theme.Surface2, (int)(200 * alpha)), r, Radius);
                        textColor = Theme.A(_hover ? Theme.Ink : Theme.TextDim, (int)(255 * alpha));
                    }
                    break;
                case ButtonStyle.Danger:
                    {
                        Color fill = _hover ? Color.FromArgb(54, 27, 39) : Color.FromArgb(35, 23, 33);
                        Theme.FillRound(g, Theme.A(fill, (int)(255 * alpha)), r, Radius);
                        Theme.DrawRound(g, Theme.A(_hover ? Theme.Red : Color.FromArgb(108, 50, 69), (int)(255 * alpha)), r, Radius, 1f);
                        textColor = Theme.A(_hover ? Color.FromArgb(255, 130, 152) : Theme.Red, (int)(255 * alpha));
                    }
                    break;
                case ButtonStyle.AccentOutline:
                    {
                        Color fill = _hover ? Color.FromArgb(34, 49, 22) : Color.FromArgb(22, 32, 16);
                        Theme.FillRound(g, Theme.A(fill, (int)(255 * alpha)), r, Radius);
                        Theme.DrawRound(g, Theme.A(Theme.A(Theme.Accent, _hover ? 200 : 110), (int)(255 * alpha)), r, Radius, 1f);
                        textColor = Theme.A(Theme.Accent, (int)(255 * alpha));
                    }
                    break;
                default: textColor = Theme.Ink; break;
            }

            Font f = Font;
            float iconSize = Math.Min(18f, Height - 18f);
            float gap = 8f;
            bool hasText = !string.IsNullOrEmpty(Text);
            bool hasIcon = _icon != IconKind.None;
            SizeF ts = hasText ? g.MeasureString(Text, f) : SizeF.Empty;
            float contentW = (hasIcon ? iconSize : 0f) + (hasIcon && hasText ? gap : 0f) + (hasText ? ts.Width : 0f);
            float startX = (Width - contentW) / 2f;
            if (hasIcon)
            {
                RectangleF ir = new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize);
                Icons.Draw(g, _icon, ir, textColor, 2f);
                startX += iconSize + (hasText ? gap : 0f);
            }
            if (hasText)
            {
                RectangleF tr = new RectangleF(startX - 1f, 0f, ts.Width + 4f, Height);
                Theme.Text(g, Text, f, textColor, tr, StringAlignment.Near, StringAlignment.Center, false, false);
            }
            if (Focused && Enabled && ShowFocusCues)
            {
                RectangleF fr = new RectangleF(2.5f, 2.5f, Width - 5f, Height - 5f);
                Theme.DrawRound(g, Theme.A(Theme.Ink, 110), fr, Math.Max(2f, Radius - 2f), 1f);
            }
        }
    }

    public class IconButton : Control
    {
        private bool _hover, _down;
        private IconKind _icon = IconKind.X;
        private Color _iconColor = Theme.TextDim, _hoverColor = Theme.Ink, _hoverBack = Theme.Surface2, _backdrop = Theme.Bg;
        private bool _danger;
        public float IconScale = 0.52f;
        public int Radius = 8;

        public IconKind Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public Color IconColor { get { return _iconColor; } set { _iconColor = value; Invalidate(); } }
        public Color HoverColor { get { return _hoverColor; } set { _hoverColor = value; Invalidate(); } }
        public Color HoverBack { get { return _hoverBack; } set { _hoverBack = value; Invalidate(); } }
        public Color Backdrop { get { return _backdrop; } set { _backdrop = value; Invalidate(); } }
        public bool Danger { get { return _danger; } set { _danger = value; Invalidate(); } }

        public IconButton()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(34, 34);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        public IconButton(IconKind icon, int size, Color backdrop) : this()
        {
            Icon = icon; Size = new Size(size, size); Backdrop = backdrop;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bb = new SolidBrush(_backdrop)) g.FillRectangle(bb, ClientRectangle);
            if (_hover)
            {
                Color hb = _danger ? Color.FromArgb(70, 45, 58) : _hoverBack;
                Theme.FillRound(g, hb, new RectangleF(0, 0, Width, Height), Radius);
            }
            float sz = Math.Min(Width, Height) * IconScale;
            Color c = !Enabled ? Theme.A(_iconColor, 90) : (_hover ? (_danger ? Theme.Red : _hoverColor) : _iconColor);
            if (_down) c = Theme.Mix(c, Color.Black, 0.2f);
            Icons.Draw(g, _icon, new RectangleF((Width - sz) / 2f, (Height - sz) / 2f, sz, sz), c, 2f);
        }
    }

    public class MiniButton : Control
    {
        private bool _hover, _down;
        private Color _accent = Theme.Orange;
        private Color _backdrop = Theme.Surface;
        private IconKind _icon = IconKind.None;

        public Color AccentColor { get { return _accent; } set { _accent = value; Invalidate(); } }
        public Color Backdrop { get { return _backdrop; } set { _backdrop = value; Invalidate(); } }
        public IconKind Icon { get { return _icon; } set { _icon = value; Invalidate(); } }

        public MiniButton(string text, IconKind icon, int width)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text; _icon = icon; Size = new Size(width, 24);
            Font = Theme.Font(9.8f, FontStyle.Bold);
            Cursor = Cursors.Hand; TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left && Enabled) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(_backdrop)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            int fillA = !Enabled ? 12 : (_hover ? 50 : 22);
            if (_down && Enabled) fillA += 18;
            int borderA = !Enabled ? 40 : (_hover ? 170 : 86);
            Theme.FillRound(g, Theme.A(_accent, fillA), r, Height / 2f);
            Theme.DrawRound(g, Theme.A(_accent, borderA), r, Height / 2f, 1f);
            Color tc = !Enabled ? Theme.A(Theme.Muted, 150) : (_hover ? Theme.Mix(_accent, Color.White, 0.22f) : _accent);
            string txt = Text ?? "";
            bool hasIcon = _icon != IconKind.None;
            float iconSz = 12f, gap = 5f;
            SizeF ts = string.IsNullOrEmpty(txt) ? SizeF.Empty : g.MeasureString(txt, Font);
            float cw = (hasIcon ? iconSz + (!string.IsNullOrEmpty(txt) ? gap : 0f) : 0f) + (string.IsNullOrEmpty(txt) ? 0f : ts.Width);
            float x = (Width - cw) / 2f;
            if (hasIcon)
            {
                Icons.Draw(g, _icon, new RectangleF(x, (Height - iconSz) / 2f, iconSz, iconSz), tc, 2.2f);
                x += iconSz + (!string.IsNullOrEmpty(txt) ? gap : 0f);
            }
            if (!string.IsNullOrEmpty(txt))
                Theme.Text(g, txt, Font, tc, new RectangleF(x - 1f, 0f, ts.Width + 4f, Height), StringAlignment.Near, StringAlignment.Center, false, false);
        }
    }

    public class NavButton : Control
    {
        private bool _hover, _active;
        private IconKind _icon;
        private Color _backdrop = Theme.Sidebar;

        public IconKind Icon { get { return _icon; } set { _icon = value; Invalidate(); } }
        public bool Active { get { return _active; } set { _active = value; Invalidate(); } }
        public Color Backdrop { get { return _backdrop; } set { _backdrop = value; Invalidate(); } }

        public NavButton(string text, IconKind icon)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Text = text; Icon = icon; Height = 44; Cursor = Cursors.Hand;
            Font = Theme.Font(13.5f, FontStyle.Bold);
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(_backdrop)) g.FillRectangle(b, ClientRectangle);
            RectangleF r = new RectangleF(0, 0, Width, Height);
            if (_active)
            {
                Theme.FillRound(g, Color.FromArgb(25, 37, 22), r, 10f);
                Theme.DrawRound(g, Color.FromArgb(48, 70, 30), new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 10f, 1f);
                Theme.FillRound(g, Theme.Accent, new RectangleF(0f, 11f, 3f, Height - 22f), 1.5f);
            }
            else if (_hover)
            {
                Theme.FillRound(g, Color.FromArgb(21, 29, 42), r, 10f);
            }
            Color ic = _active ? Theme.Accent : (_hover ? Theme.Ink : Theme.Muted);
            Color tc = _active ? Theme.Ink : (_hover ? Theme.Ink : Theme.TextDim);
            Icons.Draw(g, _icon, new RectangleF(14f, (Height - 18f) / 2f, 18f, 18f), ic, 1.9f);
            Theme.Text(g, Text, Font, tc, new RectangleF(44f, 0f, Width - 52f, Height), StringAlignment.Near, StringAlignment.Center);
        }
    }

    public class ToggleSwitch : Control
    {
        private bool _checked;
        private float _pos;
        private Timer _anim;
        private bool _hover;

        public event EventHandler CheckedChanged;
        public Color Backdrop = Theme.Surface;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                StartAnim();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(46, 26);
            Cursor = Cursors.Hand;
            TabStop = false;
            _anim = new Timer(); _anim.Interval = 15;
            _anim.Tick += delegate
            {
                float target = _checked ? 1f : 0f;
                float diff = target - _pos;
                if (Math.Abs(diff) < 0.04f) { _pos = target; _anim.Stop(); }
                else _pos += diff * 0.38f;
                Invalidate();
            };
        }

        public void SetCheckedSilent(bool value)
        {
            _checked = value; _pos = value ? 1f : 0f; Invalidate();
        }

        private void StartAnim() { _anim.Start(); }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled) Checked = !Checked;
            base.OnMouseDown(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush bb = new SolidBrush(Backdrop)) g.FillRectangle(bb, ClientRectangle);
            float t = _pos;
            Color off = _hover ? Color.FromArgb(54, 70, 92) : Color.FromArgb(42, 56, 76);
            Color track = Theme.Mix(off, Theme.Accent, t);
            if (!Enabled) track = Theme.A(track, 95);
            Theme.FillRound(g, track, new RectangleF(1f, 2f, Width - 6f, Height - 4f), (Height - 4f) / 2f);
            float thumbD = Height - 8f;
            float x = 4f + t * (Width - 6f - 4f - 4f - thumbD);
            Color thumb = Enabled ? (t > 0.5f ? Theme.AccentDark : Color.FromArgb(214, 224, 238)) : Color.FromArgb(130, 140, 155);
            using (SolidBrush sb = new SolidBrush(Color.FromArgb(45, 0, 0, 0))) g.FillEllipse(sb, x, 5f, thumbD, thumbD);
            using (SolidBrush tb = new SolidBrush(thumb)) g.FillEllipse(tb, x, 4f, thumbD, thumbD);
        }
    }

    public class ScoreRing : Control
    {
        private Timer _timer;
        private float _shown, _from, _target;
        private DateTime _animStart;
        private const float AnimMs = 700f;

        public Color Backdrop = Theme.Bg;
        public Color BackdropEnd = Color.Empty;
        public string Caption = "ІНДЕКС БУСТУ";
        public string Status = "";
        public Color AccentStart = Color.FromArgb(104, 242, 198);
        public Color AccentEndColor = Theme.Accent;

        public int Value
        {
            get { return (int)Math.Round(_target); }
            set
            {
                _target = Math.Max(0, Math.Min(100, value));
                _from = _shown; _animStart = DateTime.Now;
                if (!_timer.Enabled) _timer.Start();
            }
        }

        public ScoreRing()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(200, 200);
            _timer = new Timer(); _timer.Interval = 15;
            _timer.Tick += delegate
            {
                float p = (float)(DateTime.Now - _animStart).TotalMilliseconds / AnimMs;
                if (p >= 1f) { p = 1f; _timer.Stop(); }
                float eased = 1f - (float)Math.Pow(1f - p, 3);
                _shown = _from + (_target - _from) * eased;
                Invalidate();
            };
        }

        public void SetValueInstant(int v) { _timer.Stop(); _target = v; _shown = v; Invalidate(); }
        public void AnimateTo(int v) { _shown = 0; _from = 0; Value = v; }
        public void Retarget(int v) { Value = v; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            if (BackdropEnd.IsEmpty)
            {
                using (SolidBrush bb = new SolidBrush(Backdrop)) g.FillRectangle(bb, ClientRectangle);
            }
            else
            {
                using (LinearGradientBrush gb = new LinearGradientBrush(new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)), Backdrop, BackdropEnd, 0f))
                    g.FillRectangle(gb, ClientRectangle);
            }

            float size = Math.Min(Width, Height);
            float cx = Width / 2f, cy = Height / 2f;
            float ringR = size / 2f - 24f;
            float thick = Math.Max(8f, size * 0.065f);

            // tick marks
            for (int i = 0; i < 48; i++)
            {
                double ang = Math.PI * 2.0 * i / 48.0 - Math.PI / 2.0;
                bool major = i % 4 == 0;
                float r1 = ringR + thick / 2f + 7f;
                float r2 = r1 + (major ? 5f : 3f);
                Color tc = major ? Color.FromArgb(66, 86, 110) : Color.FromArgb(36, 49, 67);
                using (Pen tp = new Pen(tc, 1.4f))
                {
                    tp.StartCap = LineCap.Round; tp.EndCap = LineCap.Round;
                    g.DrawLine(tp, cx + (float)Math.Cos(ang) * r1, cy + (float)Math.Sin(ang) * r1,
                        cx + (float)Math.Cos(ang) * r2, cy + (float)Math.Sin(ang) * r2);
                }
            }

            RectangleF arcRect = new RectangleF(cx - ringR, cy - ringR, ringR * 2f, ringR * 2f);
            using (Pen track = new Pen(Color.FromArgb(28, 40, 56), thick))
            {
                track.StartCap = LineCap.Round; track.EndCap = LineCap.Round;
                g.DrawArc(track, arcRect, 135f, 270f);
            }
            float pct = Math.Max(0f, Math.Min(1f, _shown / 100f));
            if (pct > 0.004f)
            {
                float sweep = 270f * pct;
                RectangleF brRect = new RectangleF(arcRect.X - ringR, arcRect.Y - ringR, arcRect.Width * 2f, arcRect.Height * 2f);
                using (LinearGradientBrush lb = new LinearGradientBrush(brRect, AccentStart, AccentEndColor, 50f))
                {
                    using (Pen glow = new Pen(Theme.A(AccentStart, 34), thick + 8f))
                    {
                        glow.StartCap = LineCap.Round; glow.EndCap = LineCap.Round;
                        g.DrawArc(glow, arcRect, 135f, sweep);
                    }
                    using (Pen pen = new Pen(lb, thick))
                    {
                        pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
                        g.DrawArc(pen, arcRect, 135f, sweep);
                    }
                }
                double endAng = (135f + sweep) * Math.PI / 180.0;
                float ex = cx + (float)Math.Cos(endAng) * ringR;
                float ey = cy + (float)Math.Sin(endAng) * ringR;
                using (SolidBrush wb = new SolidBrush(Color.FromArgb(255, 255, 255, 240))) g.FillEllipse(wb, ex - thick * 0.22f, ey - thick * 0.22f, thick * 0.44f, thick * 0.44f);
            }

            string num = ((int)Math.Round(_shown)).ToString();
            float numSize = size * 0.27f;
            Font nf = Theme.Display(numSize, FontStyle.Bold);
            RectangleF nr = new RectangleF(0, cy - numSize * 0.78f, Width, numSize * 1.12f);
            Theme.Text(g, num, nf, Theme.Ink, nr, StringAlignment.Center, StringAlignment.Center, false, false);
            Font cf = Theme.Font(Math.Max(9.5f, size * 0.052f), FontStyle.Bold);
            RectangleF cr = new RectangleF(0, cy + numSize * 0.24f, Width, 18f);
            Theme.Text(g, Caption, cf, Theme.Muted, cr, StringAlignment.Center, StringAlignment.Center, false, false);
            if (!string.IsNullOrEmpty(Status))
            {
                Font sf = Theme.Font(Math.Max(9.5f, size * 0.054f), FontStyle.Bold);
                RectangleF sr = new RectangleF(0, cy + numSize * 0.24f + 18f, Width, 18f);
                Theme.Text(g, Status, sf, Theme.Mix(AccentStart, AccentEndColor, 0.5f), sr, StringAlignment.Center, StringAlignment.Center, false, false);
            }
        }
    }

    public class ScrollHost : Panel
    {
        public readonly Panel Content;
        private int _contentHeight;
        private int _scrollY;
        private bool _dragging;
        private float _dragGrab;
        private bool _barHover;
        private const int BarArea = 12;
        private const int BarWidth = 5;

        public ScrollHost()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            Content = new Panel();
            Content.BackColor = Theme.Bg;
            Content.Location = new Point(0, 0);
            Controls.Add(Content);
        }

        public int ContentWidth { get { return Math.Max(100, Width - BarArea); } }
        public int MaxScroll { get { return Math.Max(0, _contentHeight - Height); } }

        public void SetContentHeight(int h)
        {
            _contentHeight = Math.Max(0, h);
            ClampScroll();
            UpdateLayout();
        }

        private void ClampScroll()
        {
            if (_scrollY > MaxScroll) _scrollY = MaxScroll;
            if (_scrollY < 0) _scrollY = 0;
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (Content != null) Content.Width = ContentWidth;
            ClampScroll();
            UpdateLayout();
        }

        private void UpdateLayout()
        {
            if (Content == null) return;
            int cw = ContentWidth;
            if (Content.Width != cw) Content.Width = cw;
            int ch = Math.Max(0, _contentHeight);
            if (Content.Height != ch) Content.Height = ch;
            Content.Location = new Point(0, -_scrollY);
            Invalidate();
        }

        public void ScrollBy(int dy)
        {
            int ns = Math.Max(0, Math.Min(MaxScroll, _scrollY + dy));
            if (ns == _scrollY) return;
            _scrollY = ns;
            UpdateLayout();
        }

        public void ScrollToTop() { _scrollY = 0; UpdateLayout(); }

        private RectangleF GetThumbRect()
        {
            if (MaxScroll <= 0) return RectangleF.Empty;
            float h = Math.Max(44f, (Height - 8f) * ((float)Height / _contentHeight));
            float travel = Height - 8f - h;
            float y = 4f + travel * ((float)_scrollY / MaxScroll);
            return new RectangleF(Width - BarWidth - 3f, y, BarWidth, h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (MaxScroll <= 0) return;
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = Width - BarWidth - 3f;
            using (SolidBrush tb = new SolidBrush(Color.FromArgb(18, 28, 42))) g.FillRectangle(tb, x, 4f, BarWidth, Height - 8f);
            RectangleF th = GetThumbRect();
            Color c = (_dragging || _barHover) ? Theme.Mix(Theme.Accent, Theme.Muted, 0.25f) : Color.FromArgb(64, 84, 110);
            Theme.FillRound(g, c, th, BarWidth / 2f);
        }

        private void SetFromThumbY(float thumbTop)
        {
            if (MaxScroll <= 0) return;
            float h = Math.Max(44f, (Height - 8f) * ((float)Height / _contentHeight));
            float travel = Height - 8f - h;
            if (travel <= 0f) return;
            float ratio = Math.Max(0f, Math.Min(1f, (thumbTop - 4f) / travel));
            _scrollY = (int)Math.Round(ratio * MaxScroll);
            UpdateLayout();
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.X >= Width - BarArea && MaxScroll > 0 && e.Button == MouseButtons.Left)
            {
                RectangleF th = GetThumbRect();
                if (e.Y >= th.Top && e.Y <= th.Bottom) { _dragging = true; _dragGrab = e.Y - th.Top; }
                else { _dragging = true; _dragGrab = th.Height / 2f; SetFromThumbY(e.Y - _dragGrab); }
                Capture = true; Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            bool hover = e.X >= Width - BarArea && MaxScroll > 0;
            if (hover != _barHover) { _barHover = hover; Invalidate(); }
            if (_dragging) SetFromThumbY(e.Y - _dragGrab);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging) { _dragging = false; Capture = false; Invalidate(); }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (MaxScroll > 0) ScrollBy(-(e.Delta / 120) * 86);
        }
    }

    public class WheelRouter : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL) return false;
            Control c = Control.FromHandle(m.HWnd);
            if (c == null)
            {
                IntPtr h = WindowFromPoint(new POINT { X = (short)((long)m.LParam & 0xFFFF), Y = (short)(((long)m.LParam >> 16) & 0xFFFF) });
                c = Control.FromHandle(h);
            }
            ScrollHost host = null;
            Control cur = c;
            while (cur != null)
            {
                host = cur as ScrollHost;
                if (host != null) break;
                cur = cur.Parent;
            }
            if (host == null) return false;
            int delta = (short)(((long)m.WParam >> 16) & 0xFFFF);
            if (host.MaxScroll > 0) host.ScrollBy(-(delta / 120) * 86);
            return true;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X; public int Y; }
        [System.Runtime.InteropServices.DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(POINT p);
    }

    public enum ToastKind { Success, Info, Warning, Error }

    public class ToastHost : Control
    {
        private string _message = "";
        private string _title = "";
        private ToastKind _kind = ToastKind.Success;
        private Timer _timer;
        private int _remaining;

        public ToastHost()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Size = new Size(360, 66);
            Visible = false;
            _timer = new Timer(); _timer.Interval = 1000;
            _timer.Tick += delegate
            {
                _remaining--;
                if (_remaining <= 0) { _timer.Stop(); Visible = false; }
            };
        }

        public void ShowToast(string title, string message, ToastKind kind, int seconds = 4)
        {
            _title = title ?? ""; _message = message ?? ""; _kind = kind; _remaining = seconds;
            _timer.Stop(); _timer.Start();
            Visible = true;
            BringToFront();
            Invalidate();
        }

        public void HideToast() { _timer.Stop(); Visible = false; }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
            Theme.FillRound(g, Color.FromArgb(245, 20, 29, 43), r, 14f);
            Theme.DrawRound(g, Color.FromArgb(48, 64, 86), r, 14f, 1f);
            Color ac = _kind == ToastKind.Success ? Theme.Green : _kind == ToastKind.Error ? Theme.Red : _kind == ToastKind.Warning ? Theme.Orange : Theme.Cyan;
            IconKind ic = _kind == ToastKind.Success ? IconKind.Check : _kind == ToastKind.Error || _kind == ToastKind.Warning ? IconKind.Warning : IconKind.Info;
            Theme.FillRound(g, Color.FromArgb(30, ac), new RectangleF(12f, 13f, 40f, 40f), 11f);
            Icons.Draw(g, ic, new RectangleF(22f, 23f, 20f, 20f), ac, 2f);
            bool hasTitle = !string.IsNullOrEmpty(_title);
            if (hasTitle)
            {
                Theme.Text(g, _title, Theme.Font(12.5f, FontStyle.Bold), Theme.Ink, new RectangleF(64f, 11f, Width - 78f, 20f), StringAlignment.Near, StringAlignment.Center);
                Theme.Text(g, _message, Theme.Font(11.5f), Theme.TextDim, new RectangleF(64f, 31f, Width - 78f, 24f), StringAlignment.Near, StringAlignment.Center);
            }
            else
            {
                Theme.Text(g, _message, Theme.Font(12.5f, FontStyle.Bold), Theme.Ink, new RectangleF(64f, 8f, Width - 78f, Height - 16f), StringAlignment.Near, StringAlignment.Center);
            }
        }
    }
}
