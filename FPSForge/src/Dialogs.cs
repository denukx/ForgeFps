using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class AppDialog : Form
    {
        private bool _result;
        private string _title, _message;
        private IconKind _icon;
        private Color _iconColor;
        private NeonButton _ok, _cancel;
        private RectangleF _cardRect;
        private const int DialogWidth = 500;

        private AppDialog(string title, string message, IconKind icon, Color iconColor, string okText, string cancelText, bool danger)
        {
            _title = title; _message = message ?? ""; _icon = icon; _iconColor = iconColor;
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(17, 24, 36);
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            KeyPreview = true;

            Font msgFont = Theme.Font(13.5f, FontStyle.Regular);
            int textX = 88;
            int textW = DialogWidth - textX - 30;
            SizeF ms;
            using (Graphics g = CreateGraphics()) ms = g.MeasureString(_message, msgFont, textW);
            int msgH = Math.Max(24, (int)Math.Ceiling(ms.Height) + 4);
            int msgY = 58;
            int btnH = 40;
            int btnY = msgY + msgH + 22;
            int clientH = btnY + btnH + 24;
            ClientSize = new Size(DialogWidth, clientH);
            _cardRect = new RectangleF(4, 4, DialogWidth - 8, clientH - 8);

            int cancelW = string.IsNullOrEmpty(cancelText) ? 0 : Math.Max(124, TextRenderer.MeasureText(cancelText, Theme.Font(13.5f, FontStyle.Bold)).Width + 40);
            int okW = Math.Max(140, TextRenderer.MeasureText(okText, Theme.Font(13.5f, FontStyle.Bold)).Width + 44);
            int bx = DialogWidth - 28 - okW;
            _ok = new NeonButton(okText, IconKind.None, ButtonStyle.Primary, okW, btnH);
            _ok.Backdrop = BackColor;
            _ok.Location = new Point(bx, btnY);
            _ok.Click += delegate { _result = true; DialogResult = DialogResult.OK; Close(); };
            Controls.Add(_ok);
            if (!string.IsNullOrEmpty(cancelText))
            {
                bx -= 10 + cancelW;
                _cancel = new NeonButton(cancelText, IconKind.None, ButtonStyle.Secondary, cancelW, btnH);
                _cancel.Backdrop = BackColor;
                _cancel.Location = new Point(bx, btnY);
                _cancel.Click += delegate { _result = false; DialogResult = DialogResult.Cancel; Close(); };
                Controls.Add(_cancel);
            }
            KeyDown += delegate(object s, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Escape) { _result = false; DialogResult = DialogResult.Cancel; Close(); }
                else if (e.KeyCode == Keys.Enter) { _result = true; DialogResult = DialogResult.OK; Close(); }
            };
            Shown += delegate { _ok.Focus(); };
        }

        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ClassStyle |= 0x20000; return cp; }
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
            using (SolidBrush bb = new SolidBrush(Color.FromArgb(17, 24, 36))) g.FillRectangle(bb, ClientRectangle);
            Theme.DrawRound(g, Color.FromArgb(42, 58, 80), new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f), 18f, 1f);
            Theme.DrawRound(g, Color.FromArgb(20, 30, 44), new RectangleF(1.5f, 1.5f, Width - 3f, Height - 3f), 17f, 1f);

            Theme.FillRound(g, Theme.A(_iconColor, 28), new RectangleF(28f, 26f, 46f, 46f), 13f);
            Icons.Draw(g, _icon, new RectangleF(39f, 37f, 24f, 24f), _iconColor, 2f);
            Theme.Text(g, _title, Theme.Font(18f, FontStyle.Bold), Theme.Ink, new RectangleF(88f, 24f, Width - 118f, 28f), StringAlignment.Near, StringAlignment.Center);
            Theme.Text(g, _message, Theme.Font(13.5f), Theme.TextDim, new RectangleF(88f, 58f, Width - 118f, Height - 58f - 86f), StringAlignment.Near, StringAlignment.Near, true, false);
        }

        public static bool Confirm(IWin32Window owner, string title, string message, string okText, IconKind icon = IconKind.Info, Color? iconColor = null, string cancelText = "Скасувати")
        {
            Color c = iconColor.HasValue ? iconColor.Value : Theme.Accent;
            using (AppDialog d = new AppDialog(title, message, icon, c, okText, cancelText, false))
            {
                d.ShowDialog(owner);
                return d._result;
            }
        }

        public static void Info(IWin32Window owner, string title, string message, IconKind icon = IconKind.Check, Color? iconColor = null)
        {
            Color c = iconColor.HasValue ? iconColor.Value : Theme.Green;
            using (AppDialog d = new AppDialog(title, message, icon, c, "Зрозуміло", null, false))
            {
                d.ShowDialog(owner);
            }
        }
    }
}
