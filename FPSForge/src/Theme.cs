using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FPSForge
{
    public static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(10, 14, 21);
        public static readonly Color Sidebar = Color.FromArgb(12, 17, 26);
        public static readonly Color Surface = Color.FromArgb(18, 25, 38);
        public static readonly Color SurfaceHi = Color.FromArgb(23, 33, 49);
        public static readonly Color Surface2 = Color.FromArgb(28, 40, 57);
        public static readonly Color Border = Color.FromArgb(35, 48, 67);
        public static readonly Color BorderSoft = Color.FromArgb(26, 36, 51);
        public static readonly Color Ink = Color.FromArgb(243, 247, 253);
        public static readonly Color TextDim = Color.FromArgb(154, 168, 188);
        public static readonly Color Muted = Color.FromArgb(100, 116, 139);
        public static readonly Color Accent = Color.FromArgb(201, 255, 61);
        public static readonly Color AccentEnd = Color.FromArgb(112, 242, 184);
        public static readonly Color AccentDark = Color.FromArgb(8, 17, 13);
        public static readonly Color Cyan = Color.FromArgb(61, 220, 255);
        public static readonly Color Purple = Color.FromArgb(140, 124, 255);
        public static readonly Color Orange = Color.FromArgb(255, 177, 61);
        public static readonly Color Red = Color.FromArgb(255, 92, 122);
        public static readonly Color Green = Color.FromArgb(69, 224, 139);
        public static readonly Color Blue = Color.FromArgb(90, 167, 255);

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();
        private static bool _bahns = true;

        public static Color A(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0f, Math.Min(1f, t));
            return Color.FromArgb(
                (int)(a.R + (b.R - a.R) * t),
                (int)(a.G + (b.G - a.G) * t),
                (int)(a.B + (b.B - a.B) * t));
        }

        public static Font Font(float px, FontStyle style = FontStyle.Regular)
        {
            string key = "ui|" + px + "|" + (int)style;
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            f = new Font("Segoe UI", px, style, GraphicsUnit.Pixel);
            FontCache[key] = f;
            return f;
        }

        public static Font Display(float px, FontStyle style = FontStyle.Bold)
        {
            if (_bahns)
            {
                string key = "dp|" + px + "|" + (int)style;
                Font f;
                if (FontCache.TryGetValue(key, out f)) return f;
                try
                {
                    f = new Font("Bahnschrift", px, style, GraphicsUnit.Pixel);
                    FontCache[key] = f;
                    return f;
                }
                catch { _bahns = false; }
            }
            return Font(px, style);
        }

        public static GraphicsPath Round(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            if (r.Width <= 0 || r.Height <= 0) return p;
            float d = Math.Min(radius * 2f, Math.Min(r.Width, r.Height));
            if (d <= 0.5f) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Color c, RectangleF r, float rad)
        {
            using (GraphicsPath p = Round(r, rad))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillRoundGradient(Graphics g, RectangleF r, Color c1, Color c2, float angle, float rad)
        {
            using (GraphicsPath p = Round(r, rad))
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, angle)) g.FillPath(b, p);
        }

        public static void DrawRound(Graphics g, Color c, RectangleF r, float rad, float width = 1f)
        {
            using (GraphicsPath p = Round(r, rad))
            using (Pen pen = new Pen(c, width)) g.DrawPath(pen, p);
        }

        public static void DrawRoundGradient(Graphics g, RectangleF r, Color c1, Color c2, float angle, float width, float rad)
        {
            using (GraphicsPath p = Round(r, rad))
            using (LinearGradientBrush b = new LinearGradientBrush(r, c1, c2, angle))
            using (Pen pen = new Pen(b, width)) g.DrawPath(pen, p);
        }

        public static void Text(Graphics g, string text, Font f, Color c, RectangleF r, StringAlignment h = StringAlignment.Near, StringAlignment v = StringAlignment.Center, bool wrap = false, bool ellipsis = true)
        {
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = h;
                sf.LineAlignment = v;
                sf.Trimming = ellipsis ? StringTrimming.EllipsisCharacter : StringTrimming.None;
                sf.FormatFlags = wrap ? 0 : StringFormatFlags.NoWrap;
                sf.FormatFlags |= StringFormatFlags.NoClip;
                using (SolidBrush b = new SolidBrush(c)) g.DrawString(text ?? "", f, b, r, sf);
            }
        }

        public static SizeF Measure(Graphics g, string text, Font f, float maxWidth = 10000f)
        {
            return g.MeasureString(text ?? "", f, new SizeF(maxWidth, 10000f));
        }

        public static string Hex(Color c) { return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2"); }

        public static Color FromHex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return Color.Gray;
            hex = hex.TrimStart('#');
            if (hex.Length == 8)
            {
                return Color.FromArgb(
                    Convert.ToInt32(hex.Substring(0, 2), 16), Convert.ToInt32(hex.Substring(2, 2), 16),
                    Convert.ToInt32(hex.Substring(4, 2), 16), Convert.ToInt32(hex.Substring(6, 2), 16));
            }
            if (hex.Length == 6)
            {
                return Color.FromArgb(255, Convert.ToInt32(hex.Substring(0, 2), 16),
                    Convert.ToInt32(hex.Substring(2, 2), 16), Convert.ToInt32(hex.Substring(4, 2), 16));
            }
            return Color.Gray;
        }

        public static Color ColorFromName(string name, Color fallback)
        {
            switch (name)
            {
                case "bg": return Bg;
                case "sidebar": return Sidebar;
                case "surface": return Surface;
                case "surfaceHi": return SurfaceHi;
                case "surface2": return Surface2;
                case "border": return Border;
                case "borderSoft": return BorderSoft;
                case "text": return Ink;
                case "textDim": return TextDim;
                case "muted": return Muted;
                case "accent": return Accent;
                case "accentEnd": return AccentEnd;
                case "accentDark": return AccentDark;
                case "cyan": return Cyan;
                case "purple": return Purple;
                case "orange": return Orange;
                case "red": return Red;
                case "green": return Green;
                case "blue": return Blue;
            }
            return fallback;
        }
    }

    public enum IconKind
    {
        None, Bolt, Dashboard, Sliders, Gamepad, Monitor, History, Check, X, Minus, Maximize, Restore,
        Play, Plus, Refresh, Trash, Shield, ShieldAlert, Mouse, Sparkles, Gauge, Cpu, Timer, Cleanup,
        TaskManager, Reboot, Search, Info, Warning, ChevronRight, ChevronDown, Power, Lock, External,
        Stop, Clock, Folder, Layers, Windows, Hdd, Wifi, Globe, Save, Rocket
    }

    public static class Icons
    {
        public static void Draw(Graphics g, IconKind kind, RectangleF r, Color color, float stroke = 1.8f)
        {
            if (kind == IconKind.None || r.Width <= 0 || r.Height <= 0) return;
            GraphicsState st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = Math.Min(r.Width, r.Height) / 24f;
            g.TranslateTransform(r.X + (r.Width - 24f * s) / 2f, r.Y + (r.Height - 24f * s) / 2f);
            g.ScaleTransform(s, s);
            using (Pen pen = new Pen(color, stroke))
            {
                pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
                using (SolidBrush br = new SolidBrush(color))
                {
                    switch (kind)
                    {
                        case IconKind.Bolt:
                        case IconKind.Rocket:
                            if (kind == IconKind.Bolt)
                            {
                                PointF[] pts = { new PointF(13.2f, 1.8f), new PointF(4.2f, 13.8f), new PointF(10.8f, 13.8f), new PointF(9.6f, 22.2f), new PointF(20f, 9.4f), new PointF(13.2f, 9.4f) };
                                FillPoly(g, br, pts);
                            }
                            else
                            {
                                // Rocket
                                g.DrawArc(pen, 7f, 7f, 10f, 10f, 180, 180);
                                g.DrawLine(pen, 8f, 8f, 5f, 7f); g.DrawLine(pen, 5f, 7f, 6.5f, 10.5f); g.DrawLine(pen, 6.5f, 10.5f, 8.5f, 11.5f);
                                g.DrawLine(pen, 16f, 8f, 19f, 7f); g.DrawLine(pen, 19f, 7f, 17.5f, 10.5f); g.DrawLine(pen, 17.5f, 10.5f, 15.5f, 11.5f);
                                g.DrawLine(pen, 10f, 16f, 7f, 19.5f); g.DrawLine(pen, 14f, 16f, 17f, 19.5f);
                                g.DrawEllipse(pen, 10.2f, 6.5f, 3.6f, 3.6f);
                            }
                            break;
                        case IconKind.Dashboard:
                            DrawRoundRect(g, br, 3, 3, 7.4f, 7.4f, 1.8f);
                            DrawRoundRect(g, br, 13.6f, 3, 7.4f, 7.4f, 1.8f);
                            DrawRoundRect(g, br, 3, 13.6f, 7.4f, 7.4f, 1.8f);
                            DrawRoundRect(g, br, 13.6f, 13.6f, 7.4f, 7.4f, 1.8f);
                            break;
                        case IconKind.Sliders:
                            g.DrawLine(pen, 3f, 6f, 21f, 6f); g.DrawLine(pen, 3f, 12f, 21f, 12f); g.DrawLine(pen, 3f, 18f, 21f, 18f);
                            FillCircle(g, br, 8f, 6f, 2.6f); FillCircle(g, br, 16f, 12f, 2.6f); FillCircle(g, br, 10f, 18f, 2.6f);
                            break;
                        case IconKind.Gamepad:
                            using (GraphicsPath gp = new GraphicsPath())
                            {
                                gp.AddArc(2.2f, 6.2f, 9f, 9f, 90, 180);
                                gp.AddArc(12.8f, 6.2f, 9f, 9f, 270, 180);
                                gp.AddLine(17.4f, 15.6f, 18.4f, 19.6f);
                                gp.AddArc(15.5f, 17.2f, 5.2f, 4.6f, 0, 150);
                                gp.AddLine(15.5f, 20.2f, 8.5f, 20.2f);
                                gp.AddArc(3.3f, 17.2f, 5.2f, 4.6f, 30, 150);
                                gp.AddLine(5.6f, 19.6f, 6.6f, 15.6f);
                                gp.CloseFigure();
                                g.DrawPath(pen, gp);
                            }
                            g.DrawLine(pen, 7.4f, 10.8f, 10.6f, 10.8f); g.DrawLine(pen, 9f, 9.2f, 9f, 12.4f);
                            FillCircle(g, br, 15.2f, 9.6f, 1.25f); FillCircle(g, br, 17.4f, 11.8f, 1.25f);
                            break;
                        case IconKind.Monitor:
                            DrawRoundRect(g, pen, 2.6f, 3.6f, 18.8f, 12.8f, 2.4f);
                            g.DrawLine(pen, 12f, 16.4f, 12f, 20.4f); g.DrawLine(pen, 8f, 20.4f, 16f, 20.4f);
                            break;
                        case IconKind.History:
                            g.DrawArc(pen, 4f, 4f, 16f, 16f, 40, 290);
                            g.DrawLines(pen, new PointF[] { new PointF(3.4f, 8.2f), new PointF(5.2f, 4.8f), new PointF(8.8f, 5.6f) });
                            g.DrawLine(pen, 12f, 8f, 12f, 12.4f); g.DrawLine(pen, 12f, 12.4f, 15f, 14.2f);
                            break;
                        case IconKind.Check:
                            g.DrawLines(pen, new PointF[] { new PointF(4.5f, 12.6f), new PointF(9.6f, 17.6f), new PointF(19.4f, 6.8f) });
                            break;
                        case IconKind.X:
                            g.DrawLine(pen, 6f, 6f, 18f, 18f); g.DrawLine(pen, 18f, 6f, 6f, 18f);
                            break;
                        case IconKind.Minus:
                            g.DrawLine(pen, 5f, 12f, 19f, 12f);
                            break;
                        case IconKind.Maximize:
                            g.DrawRectangle(pen, 5f, 5f, 14f, 14f);
                            break;
                        case IconKind.Restore:
                            g.DrawRectangle(pen, 5f, 8.5f, 10.5f, 10.5f);
                            g.DrawLines(pen, new PointF[] { new PointF(8.5f, 5.5f), new PointF(18.5f, 5.5f), new PointF(18.5f, 15.5f) });
                            break;
                        case IconKind.Play:
                            FillPoly(g, br, new PointF[] { new PointF(7f, 4.2f), new PointF(20f, 12f), new PointF(7f, 19.8f) });
                            break;
                        case IconKind.Stop:
                            DrawRoundRect(g, br, 5.5f, 5.5f, 13f, 13f, 2f);
                            break;
                        case IconKind.Plus:
                            g.DrawLine(pen, 12f, 5f, 12f, 19f); g.DrawLine(pen, 5f, 12f, 19f, 12f);
                            break;
                        case IconKind.Refresh:
                            g.DrawArc(pen, 4f, 4f, 16f, 16f, 30, 290);
                            g.DrawLines(pen, new PointF[] { new PointF(16.5f, 3.4f), new PointF(20.2f, 6.6f), new PointF(16.4f, 8.4f) });
                            break;
                        case IconKind.Trash:
                            g.DrawLine(pen, 4f, 6.5f, 20f, 6.5f);
                            g.DrawLines(pen, new PointF[] { new PointF(9f, 6.5f), new PointF(9.6f, 3.6f), new PointF(14.4f, 3.6f), new PointF(15f, 6.5f) });
                            g.DrawLines(pen, new PointF[] { new PointF(6.2f, 6.5f), new PointF(7.2f, 20.4f), new PointF(16.8f, 20.4f), new PointF(17.8f, 6.5f) });
                            g.DrawLine(pen, 10f, 10.2f, 10.4f, 16.8f); g.DrawLine(pen, 14f, 10.2f, 13.6f, 16.8f);
                            break;
                        case IconKind.Shield:
                        case IconKind.ShieldAlert:
                            using (GraphicsPath sp = new GraphicsPath())
                            {
                                sp.AddLines(new PointF[] { new PointF(12f, 2.6f), new PointF(20f, 5.8f), new PointF(20f, 11.6f) });
                                sp.AddBezier(20f, 11.6f, 20f, 16.4f, 16f, 19.8f, 12f, 21.6f);
                                sp.AddBezier(12f, 21.6f, 8f, 19.8f, 4f, 16.4f, 4f, 11.6f);
                                sp.CloseFigure(); g.DrawPath(pen, sp);
                                if (kind == IconKind.Shield) g.DrawLines(pen, new PointF[] { new PointF(8.2f, 12f), new PointF(11f, 14.8f), new PointF(16f, 9.4f) });
                                else { g.DrawLine(pen, 12f, 7.6f, 12f, 12.8f); FillCircle(g, br, 12f, 16f, 1.1f); }
                            }
                            break;
                        case IconKind.Mouse:
                            DrawRoundRect(g, pen, 6f, 2.8f, 12f, 18.4f, 6f);
                            g.DrawLine(pen, 12f, 3.2f, 12f, 9f);
                            g.DrawLine(pen, 12f, 9f, 12f, 11f);
                            break;
                        case IconKind.Sparkles:
                        case IconKind.Cleanup:
                            DrawStar4(g, br, 10f, 10f, 7.2f, 2.2f);
                            DrawStar4(g, br, 18f, 17.5f, 4.4f, 1.4f);
                            DrawStar4(g, br, 17.5f, 5.6f, 2.6f, 0.9f);
                            if (kind == IconKind.Cleanup) { g.DrawLine(pen, 4f, 4.6f, 7.6f, 4.6f); g.DrawLine(pen, 3.6f, 20f, 7.8f, 16.2f); }
                            break;
                        case IconKind.Gauge:
                            g.DrawArc(pen, 3.4f, 5f, 17.2f, 17.2f, 160, 220);
                            g.DrawLine(pen, 12f, 13.6f, 16.2f, 9.2f);
                            FillCircle(g, br, 12f, 13.6f, 1.8f);
                            break;
                        case IconKind.Cpu:
                            DrawRoundRect(g, pen, 6f, 6f, 12f, 12f, 2.2f);
                            DrawRoundRect(g, br, 9.4f, 9.4f, 5.2f, 5.2f, 1.2f);
                            for (int i = 0; i < 3; i++)
                            {
                                float p = 9f + i * 3f;
                                g.DrawLine(pen, p, 2.6f, p, 6f); g.DrawLine(pen, p, 18f, p, 21.4f);
                                g.DrawLine(pen, 2.6f, p, 6f, p); g.DrawLine(pen, 18f, p, 21.4f, p);
                            }
                            break;
                        case IconKind.Timer:
                            g.DrawEllipse(pen, 4f, 5.2f, 16f, 16f);
                            g.DrawLine(pen, 12f, 2.4f, 12f, 5.2f); g.DrawLine(pen, 9f, 2.4f, 15f, 2.4f);
                            g.DrawLine(pen, 18.4f, 6.6f, 20f, 5f);
                            g.DrawLine(pen, 12f, 13.2f, 12f, 9.2f); g.DrawLine(pen, 12f, 13.2f, 15.2f, 15f);
                            break;
                        case IconKind.TaskManager:
                            DrawRoundRect(g, pen, 3f, 3.4f, 18f, 17.2f, 2.6f);
                            g.DrawLine(pen, 7.6f, 16.4f, 7.6f, 12.4f); g.DrawLine(pen, 12f, 16.4f, 12f, 8f); g.DrawLine(pen, 16.4f, 16.4f, 16.4f, 10.6f);
                            break;
                        case IconKind.Reboot:
                        case IconKind.Power:
                            if (kind == IconKind.Power)
                            {
                                g.DrawArc(pen, 4.2f, 4.6f, 15.6f, 15.6f, 300, 300);
                                g.DrawLine(pen, 12f, 2.8f, 12f, 11.4f);
                            }
                            else
                            {
                                g.DrawArc(pen, 4f, 4f, 16f, 16f, 50, 270);
                                g.DrawLines(pen, new PointF[] { new PointF(15.4f, 2.8f), new PointF(19.4f, 5.8f), new PointF(15.6f, 8.4f) });
                            }
                            break;
                        case IconKind.Search:
                            g.DrawEllipse(pen, 4f, 4f, 12.6f, 12.6f); g.DrawLine(pen, 15.2f, 15.2f, 20.4f, 20.4f);
                            break;
                        case IconKind.Info:
                            g.DrawEllipse(pen, 3.4f, 3.4f, 17.2f, 17.2f); FillCircle(g, br, 12f, 8f, 1.2f); g.DrawLine(pen, 12f, 11f, 12f, 16.6f);
                            break;
                        case IconKind.Warning:
                            using (GraphicsPath wp = new GraphicsPath())
                            {
                                wp.AddLines(new PointF[] { new PointF(12f, 3.2f), new PointF(21.4f, 19.8f), new PointF(2.6f, 19.8f) });
                                wp.CloseFigure(); g.DrawPath(pen, wp);
                            }
                            g.DrawLine(pen, 12f, 9f, 12f, 14f); FillCircle(g, br, 12f, 17f, 1.1f);
                            break;
                        case IconKind.ChevronRight:
                            g.DrawLines(pen, new PointF[] { new PointF(9f, 5f), new PointF(16f, 12f), new PointF(9f, 19f) });
                            break;
                        case IconKind.ChevronDown:
                            g.DrawLines(pen, new PointF[] { new PointF(5f, 9f), new PointF(12f, 16f), new PointF(19f, 9f) });
                            break;
                        case IconKind.Lock:
                            DrawRoundRect(g, pen, 4.6f, 10.4f, 14.8f, 10.4f, 2.4f);
                            g.DrawArc(pen, 7.6f, 3.4f, 8.8f, 12f, 180, 180);
                            FillCircle(g, br, 12f, 15.4f, 1.4f);
                            break;
                        case IconKind.External:
                            g.DrawLines(pen, new PointF[] { new PointF(13f, 5f), new PointF(19f, 5f), new PointF(19f, 11f) });
                            g.DrawLine(pen, 19f, 5f, 11f, 13f);
                            g.DrawLines(pen, new PointF[] { new PointF(10f, 6.4f), new PointF(5f, 6.4f), new PointF(5f, 19f), new PointF(17.6f, 19f), new PointF(17.6f, 14f) });
                            break;
                        case IconKind.Clock:
                            g.DrawEllipse(pen, 3.4f, 3.4f, 17.2f, 17.2f);
                            g.DrawLine(pen, 12f, 7.4f, 12f, 12.2f); g.DrawLine(pen, 12f, 12.2f, 15.4f, 14.2f);
                            break;
                        case IconKind.Folder:
                            using (GraphicsPath fp = new GraphicsPath())
                            {
                                fp.AddLines(new PointF[] { new PointF(3f, 6.4f), new PointF(3f, 18.6f), new PointF(21f, 18.6f), new PointF(21f, 8.2f), new PointF(11.8f, 8.2f), new PointF(9.8f, 5.2f), new PointF(3f, 5.2f) });
                                fp.CloseFigure(); g.DrawPath(pen, fp);
                            }
                            break;
                        case IconKind.Layers:
                            g.DrawLines(pen, new PointF[] { new PointF(12f, 3.4f), new PointF(21f, 8f), new PointF(12f, 12.6f), new PointF(3f, 8f), new PointF(12f, 3.4f) });
                            g.DrawLines(pen, new PointF[] { new PointF(3.4f, 12f), new PointF(12f, 16.4f), new PointF(20.6f, 12f) });
                            g.DrawLines(pen, new PointF[] { new PointF(3.4f, 15.8f), new PointF(12f, 20.2f), new PointF(20.6f, 15.8f) });
                            break;
                        case IconKind.Windows:
                            DrawRoundRect(g, br, 3f, 3.4f, 8.2f, 8.2f, 1f); DrawRoundRect(g, br, 12.8f, 3.4f, 8.2f, 8.2f, 1f);
                            DrawRoundRect(g, br, 3f, 13.2f, 8.2f, 8.2f, 1f); DrawRoundRect(g, br, 12.8f, 13.2f, 8.2f, 8.2f, 1f);
                            break;
                        case IconKind.Hdd:
                            DrawRoundRect(g, pen, 3f, 5f, 18f, 14f, 3f);
                            g.DrawLine(pen, 3.6f, 13.4f, 20.4f, 13.4f); FillCircle(g, br, 16.8f, 16.2f, 1.1f); g.DrawLine(pen, 7f, 16.2f, 10.6f, 16.2f);
                            break;
                        case IconKind.Wifi:
                            g.DrawArc(pen, 3f, 8.2f, 18f, 15f, 225, 90);
                            g.DrawArc(pen, 6.8f, 11.6f, 10.4f, 9f, 225, 90);
                            FillCircle(g, br, 12f, 18.2f, 1.5f);
                            break;
                        case IconKind.Globe:
                            g.DrawEllipse(pen, 3.4f, 3.4f, 17.2f, 17.2f);
                            g.DrawEllipse(pen, 8.2f, 3.4f, 7.6f, 17.2f); g.DrawLine(pen, 3.6f, 12f, 20.4f, 12f);
                            break;
                        case IconKind.Save:
                            DrawRoundRect(g, pen, 4f, 4f, 16f, 16f, 2.4f);
                            g.DrawRectangle(pen, 8f, 4f, 7.6f, 5f); g.DrawRectangle(pen, 7.4f, 13f, 9.2f, 7f);
                            break;
                    }
                }
            }
            g.Restore(st);
        }

        private static void FillPoly(Graphics g, Brush b, PointF[] pts) { using (GraphicsPath p = new GraphicsPath()) { p.AddPolygon(pts); g.FillPath(b, p); } }
        private static void FillCircle(Graphics g, Brush b, float cx, float cy, float r) { g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f); }
        private static void DrawRoundRect(Graphics g, Pen pen, float x, float y, float w, float h, float rad) { using (GraphicsPath p = RoundRect(x, y, w, h, rad)) g.DrawPath(pen, p); }
        private static void DrawRoundRect(Graphics g, Brush br, float x, float y, float w, float h, float rad) { using (GraphicsPath p = RoundRect(x, y, w, h, rad)) g.FillPath(br, p); }
        private static GraphicsPath RoundRect(float x, float y, float w, float h, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2f;
            p.AddArc(x, y, d, d, 180, 90); p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90); p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }
        private static void DrawStar4(Graphics g, Brush br, float cx, float cy, float outer, float inner)
        {
            PointF[] pts = new PointF[8];
            for (int i = 0; i < 8; i++)
            {
                double a = Math.PI * i / 4.0 - Math.PI / 2.0;
                float rr = (i % 2 == 0) ? outer : inner;
                pts[i] = new PointF(cx + (float)Math.Cos(a) * rr, cy + (float)Math.Sin(a) * rr);
            }
            FillPoly(g, br, pts);
        }
    }

    public static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
        public struct MEMORYSTATUSEX
        {
            public uint dwLength; public uint dwMemoryLoad;
            public ulong ullTotalPhys; public ulong ullAvailPhys;
            public ulong ullTotalPageFile; public ulong ullAvailPageFile;
            public ulong ullTotalVirtual; public ulong ullAvailVirtual; public ulong ullAvailExtendedVirtual;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);
        [DllImport("user32.dll")]
        public static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        public static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);
        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        public static extern uint TimeBeginPeriod(uint uPeriod);
        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        public static extern uint TimeEndPeriod(uint uPeriod);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, int[] pvParam, uint fWinIni);
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool SystemParametersInfo(uint uiAction, uint uiParam, IntPtr pvParam, uint fWinIni);
        [DllImport("dwmapi.dll")]
        public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        public const int WM_NCLBUTTONDOWN = 0xA1;
        public const int HTCAPTION = 0x2;
        public const uint SPI_SETMOUSE = 0x0004;
        public const uint SPI_SETKEYBOARDDELAY = 0x0017;
        public const uint SPI_SETUIEFFECTS = 0x103F;
        public const uint SPIF_UPDATEINIFILE = 0x01;
        public const uint SPIF_SENDCHANGE = 0x02;

        public static double MemoryLoadPercent()
        {
            MEMORYSTATUSEX m = new MEMORYSTATUSEX();
            m.dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
            if (GlobalMemoryStatusEx(ref m)) return m.dwMemoryLoad;
            return 0;
        }
    }
}
