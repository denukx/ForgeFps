using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Windows.Forms;
using Microsoft.Win32;

namespace FPSForge
{
    public class TitleBar : Control
    {
        private readonly Form _form;
        private int _hover = -1;
        private bool _down;
        private const int BtnW = 46;

        public TitleBar(Form form)
        {
            _form = form;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
            TabStop = false;
        }

        private int HitButton(int x, int y)
        {
            if (y < 0 || y > Height) return -1;
            int right = Width;
            if (x >= right - BtnW * 3 && x < right - BtnW * 2) return 0;
            if (x >= right - BtnW * 2 && x < right - BtnW) return 1;
            if (x >= right - BtnW && x < right) return 2;
            return -1;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitButton(e.X, e.Y);
            if (h != _hover) { _hover = h; Cursor = h >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            if (_hover != -1) { _hover = -1; Invalidate(); }
            Cursor = Cursors.Default;
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                int h = HitButton(e.X, e.Y);
                if (h >= 0) { _down = true; Invalidate(); return; }
                Form f = FindForm();
                if (f != null)
                {
                    Native.ReleaseCapture();
                    Native.SendMessage(f.Handle, Native.WM_NCLBUTTONDOWN, Native.HTCAPTION, 0);
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (_down)
            {
                _down = false;
                int h = HitButton(e.X, e.Y);
                if (h >= 0)
                {
                    if (h == 0) _form.WindowState = FormWindowState.Minimized;
                    else if (h == 1) { MainForm mf = _form as MainForm; if (mf != null) mf.ToggleMaximize(); }
                    else _form.Close();
                }
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            if (HitButton(e.X, e.Y) < 0 && e.Button == MouseButtons.Left)
            {
                MainForm mf = _form as MainForm;
                if (mf != null) mf.ToggleMaximize();
            }
            base.OnMouseDoubleClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Bg)) g.FillRectangle(bb, ClientRectangle);

            // Logo
            RectangleF logo = new RectangleF(20f, (Height - 24f) / 2f, 24f, 24f);
            Theme.FillRoundGradient(g, logo, Color.FromArgb(216, 255, 84), Color.FromArgb(64, 220, 245), 45f, 7f);
            Icons.Draw(g, IconKind.Bolt, new RectangleF(logo.X + 3.5f, logo.Y + 3.5f, 17f, 17f), Theme.AccentDark, 1.5f);

            Font bf = Theme.Display(16f, FontStyle.Bold);
            float x = 53f;
            Theme.Text(g, "FPS", bf, Theme.Ink, new RectangleF(x, 6f, 40f, 20f), StringAlignment.Near, StringAlignment.Center, false, false);
            float w1 = g.MeasureString("FPS ", bf).Width;
            Theme.Text(g, "FORGE", bf, Theme.Accent, new RectangleF(x + w1, 6f, 64f, 20f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "GAME OPTIMIZER  •  BY DENUK", Theme.Font(8.2f, FontStyle.Bold), Theme.Muted, new RectangleF(53.5f, 23f, 230f, 12f), StringAlignment.Near, StringAlignment.Center, false, false);

            // Window buttons
            string[] dummy = null; if (dummy != null) { }
            Color normalColor = Theme.TextDim;
            for (int i = 0; i < 3; i++)
            {
                RectangleF br = new RectangleF(Width - BtnW * (3 - i), 0, BtnW, Height);
                bool hov = _hover == i;
                if (hov || (_down && _hover == i))
                {
                    Color hb = i == 2 ? Color.FromArgb(214, 58, 76) : Color.FromArgb(26, 36, 52);
                    using (SolidBrush b = new SolidBrush(_down && _hover == i && i != 2 ? Theme.Mix(hb, Color.Black, 0.15f) : hb)) g.FillRectangle(b, br);
                }
                Color ic = (hov && i == 2) ? Color.White : (hov ? Theme.Ink : normalColor);
                IconKind kind = i == 0 ? IconKind.Minus : (i == 1 ? (_form.WindowState == FormWindowState.Maximized ? IconKind.Restore : IconKind.Maximize) : IconKind.X);
                Icons.Draw(g, kind, new RectangleF(br.X + (BtnW - 16f) / 2f, (Height - 16f) / 2f, 16f, 16f), ic, 1.8f);
            }

            using (Pen p = new Pen(Color.FromArgb(17, 24, 36), 1f)) g.DrawLine(p, 0, Height - 1, Width, Height - 1);
        }
    }

    public class AdminCard : Control
    {
        private readonly MainForm _shell;
        private bool _hover;

        public AdminCard(MainForm shell)
        {
            _shell = shell;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Sidebar;
            Size = new Size(192, 92);
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true; Cursor = SystemInfo.IsAdmin ? Cursors.Default : Cursors.Hand; Invalidate(); base.OnMouseEnter(e);
        }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (!SystemInfo.IsAdmin) _shell.RelaunchAsAdmin();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Sidebar)) g.FillRectangle(bb, ClientRectangle);
            bool admin = SystemInfo.IsAdmin;
            Color ac = admin ? Theme.Green : Theme.Orange;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, admin ? Color.FromArgb(16, 25, 33) : Theme.Mix(Color.FromArgb(19, 26, 34), Color.FromArgb(40, 29, 18), _hover ? 0.55f : 0.25f), r, 13f);
            Theme.DrawRound(g, admin ? Color.FromArgb(29, 44, 47) : (_hover ? Color.FromArgb(120, 78, 34) : Color.FromArgb(54, 43, 31)), r, 13f, 1f);

            Theme.FillRound(g, Theme.A(ac, 26), new RectangleF(11f, 11f, 32f, 32f), 9f);
            Icons.Draw(g, admin ? IconKind.Shield : IconKind.ShieldAlert, new RectangleF(18f, 18f, 18f, 18f), ac, 1.8f);
            Theme.Text(g, admin ? "Адміністратор" : "Обмежені права", Theme.Font(12f, FontStyle.Bold), admin ? Theme.Ink : Color.FromArgb(255, 200, 140), new RectangleF(51f, 9f, Width - 58f, 20f));
            Theme.Text(g, admin ? "Усі твіки доступні" : "Натисни для підвищення", Theme.Font(10f), admin ? Theme.TextDim : Color.FromArgb(196, 156, 110), new RectangleF(51f, 27f, Width - 58f, 16f));
            using (Pen p = new Pen(Color.FromArgb(26, 37, 51), 1f)) g.DrawLine(p, 12, 52, Width - 12, 52);
            using (SolidBrush dot = new SolidBrush(ac)) g.FillEllipse(dot, 13f, 63f, 6f, 6f);
            bool rb = TweakEngine.IsRebootPending();
            Theme.Text(g, rb ? "v1.10 • by denuk • ребут" : "v1.10 • by denuk", Theme.Font(9.5f, FontStyle.Bold), rb ? Theme.Orange : Theme.Muted, new RectangleF(24f, 57f, Width - 32f, 18f));
        }
    }

    public class HeaderBar : Control
    {
        private string _title = "", _subtitle = "";
        private readonly List<Control> _actions = new List<Control>();
        public bool ShowRebootPill;
        private int _actionsLeft;

        public HeaderBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        public void SetContent(string title, string subtitle, bool reboot)
        {
            _title = title ?? ""; _subtitle = subtitle ?? ""; ShowRebootPill = reboot;
            Invalidate();
        }

        public void SetReboot(bool reboot)
        {
            if (ShowRebootPill == reboot) return;
            ShowRebootPill = reboot; LayoutActions(); Invalidate();
        }

        public void SetActions(params Control[] actions)
        {
            Controls.Clear(); _actions.Clear();
            if (actions != null) foreach (Control c in actions) if (c != null) { _actions.Add(c); Controls.Add(c); }
            LayoutActions();
        }

        protected override void OnResize(EventArgs e) { base.OnResize(e); LayoutActions(); }

        private void LayoutActions()
        {
            int total = 0, pillW = 0;
            foreach (Control c in _actions) total += c.Width + 10;
            if (ShowRebootPill) { pillW = 130 + 12; total += pillW; }
            int startX = Math.Max(28, Width - 28 - total + 10);
            int cur = startX;
            if (ShowRebootPill)
            {
                cur += pillW;
            }
            foreach (Control c in _actions)
            {
                c.Location = new Point(cur, (Height - c.Height) / 2 + 1);
                cur += c.Width + 10;
            }
            _actionsLeft = startX;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);
            int maxTextW = Math.Max(180, (_actions.Count > 0 || ShowRebootPill ? _actionsLeft : Width) - 28 - 16);
            Theme.Text(g, _title, Theme.Display(25f, FontStyle.Bold), Theme.Ink, new RectangleF(28f, 10f, maxTextW, 32f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, _subtitle, Theme.Font(12.5f), Theme.TextDim, new RectangleF(29f, 44f, maxTextW, 20f), StringAlignment.Near, StringAlignment.Center, false, true);
            if (ShowRebootPill)
            {
                float px = 28f; int total = 0;
                foreach (Control c in _actions) total += c.Width + 10;
                px = Width - 28 - total + 10 - 130 - 12;
                RectangleF pr = new RectangleF(px, (Height - 26f) / 2f, 130f, 26f);
                Theme.FillRound(g, Theme.A(Theme.Orange, 20), pr, 13f);
                Theme.DrawRound(g, Theme.A(Theme.Orange, 92), pr, 13f, 1f);
                using (SolidBrush db = new SolidBrush(Theme.Orange)) g.FillEllipse(db, px + 11f, pr.Y + 10f, 6f, 6f);
                Theme.Text(g, "ПОТРІБЕН РЕБУТ", Theme.Font(9.5f, FontStyle.Bold), Theme.Orange, new RectangleF(px + 22f, pr.Y, 104f, 26f), StringAlignment.Near, StringAlignment.Center, false, false);
            }
        }
    }

    public class MainForm : Form
    {
        private const int SidebarW = 216;
        private const int TitleH = 40;
        private const int HeaderH = 76;
        private int _edge = 4;

        private TitleBar _titleBar;
        private Panel _sidebar;
        private AdminCard _adminCard;
        private HeaderBar _header;
        private Panel _pageHost;
        private ToastHost _toast;
        private readonly List<NavButton> _navs = new List<NavButton>();
        private readonly List<PageBase> _pages = new List<PageBase>();
        private WheelRouter _wheelRouter;
        private Timer _uiTimer;
        private int _pageIndex = -1;

        // Game session
        private GameEntry _activeGame;
        private Process _gameProc;
        private DateTime _launchAt;
        private bool _timerHeld, _gameWarned, _gameEnding;
        private int _missTicks;
        private readonly List<LoweredProcessRecord> _gameLowered = new List<LoweredProcessRecord>();
        private DateTime _lastGameEnd = DateTime.MinValue;
        private DateTime _watchGamesAt = DateTime.MinValue;
        private List<GameEntry> _watchGames = new List<GameEntry>();

        // Dev automation (hidden flags: --page=N, --shot=<dir>)
        private int _startPage;
        private string _shotDir;
        private int _shotIndex;
        private Timer _shotTimer;

        public HeaderBar Header { get { return _header; } }
        public GameEntry ActiveGame { get { return _activeGame; } }

        public MainForm()
        {
            SystemInfo.Load();
            TweakEngine.EnsureInit();
            BackupManager.EnsureLoaded();
            AppLog.EnsureLoaded();

            Text = "FPS Forge by denuk — ігровий оптимізатор";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1240, 820);
            MinimumSize = new Size(1080, 720);
            BackColor = Theme.Bg;
            DoubleBuffered = true;
            KeyPreview = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            _titleBar = new TitleBar(this);
            Controls.Add(_titleBar);
            _titleBar.MouseDown += delegate(object s, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Activate(); };

            _sidebar = new Panel();
            _sidebar.BackColor = Theme.Sidebar;
            _sidebar.Paint += SidebarPaint;
            Controls.Add(_sidebar);

            string[] navTitles = { "Огляд", "Оптимізації", "Ігри", "Система", "Автозапуск", "Процеси", "Відкат" };
            IconKind[] navIcons = { IconKind.Dashboard, IconKind.Sliders, IconKind.Gamepad, IconKind.Monitor, IconKind.Power, IconKind.TaskManager, IconKind.History };
            for (int i = 0; i < navTitles.Length; i++)
            {
                int idx = i;
                NavButton nb = new NavButton(navTitles[i], navIcons[i]);
                nb.Backdrop = Theme.Sidebar;
                nb.Location = new Point(12, 38 + i * 50);
                nb.Size = new Size(SidebarW - 24, 44);
                nb.Click += delegate { ActivatePage(idx); };
                _sidebar.Controls.Add(nb);
                _navs.Add(nb);
            }
            _adminCard = new AdminCard(this);
            _adminCard.Location = new Point(12, 396);
            _sidebar.Controls.Add(_adminCard);
            _adminCard.BringToFront();

            _header = new HeaderBar();
            Controls.Add(_header);
            _pageHost = new Panel();
            _pageHost.BackColor = Theme.Bg;
            Controls.Add(_pageHost);

            PageBase[] pages = new PageBase[] { new DashboardPage(this), new TweaksPage(this), new GamesPage(this), new SystemPage(this), new StartupPage(this), new ProcessesPage(this), new RollbackPage(this) };
            foreach (PageBase p in pages)
            {
                p.Dock = DockStyle.Fill;
                p.Visible = false;
                _pageHost.Controls.Add(p);
                _pages.Add(p);
            }

            _toast = new ToastHost();
            Controls.Add(_toast);
            _toast.BringToFront();

            _wheelRouter = new WheelRouter();
            Application.AddMessageFilter(_wheelRouter);

            _uiTimer = new Timer();
            _uiTimer.Interval = 1000;
            _uiTimer.Tick += delegate { OnUiTick(); };

            string[] cmdArgs = Environment.GetCommandLineArgs();
            for (int i = 0; i < cmdArgs.Length; i++)
            {
                string a = cmdArgs[i];
                if (a.StartsWith("--page=", StringComparison.OrdinalIgnoreCase)) int.TryParse(a.Substring(7), out _startPage);
                else if (a.StartsWith("--shot=", StringComparison.OrdinalIgnoreCase)) _shotDir = a.Substring(7);
            }

            Resize += delegate { LayoutShell(); };
            Load += delegate
            {
                LayoutShell();
                int initial = string.IsNullOrEmpty(_shotDir) ? Math.Max(0, Math.Min(_pages.Count - 1, _startPage)) : 0;
                ActivatePage(initial);
                HardwareMonitor.Start();
                _uiTimer.Start();
                _pages[2].OnFirstActivate();
                if (!string.IsNullOrEmpty(_shotDir)) StartShotAutomation();
            };
            FormClosing += delegate
            {
                _uiTimer.Stop();
                if (_timerHeld) { Native.TimeEndPeriod(1); _timerHeld = false; }
                try { GameBoost.RestoreBackgroundProcesses(_gameLowered); } catch { _gameLowered.Clear(); }
                HardwareMonitor.Stop();
                Application.RemoveMessageFilter(_wheelRouter);
            };
        }

        private void SidebarPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush b = new SolidBrush(Theme.Sidebar)) g.FillRectangle(b, _sidebar.ClientRectangle);
            using (Pen p = new Pen(Color.FromArgb(20, 29, 42), 1f)) g.DrawLine(p, _sidebar.Width - 1, 0, _sidebar.Width - 1, _sidebar.Height);
            Theme.Text(g, "НАВІГАЦІЯ", Theme.Font(9.5f, FontStyle.Bold), Theme.Muted, new RectangleF(24f, 14f, 140f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
        }

        private void StartShotAutomation()
        {
            try { if (!Directory.Exists(_shotDir)) Directory.CreateDirectory(_shotDir); } catch { }
            TopMost = true;
            Activate();
            _shotIndex = 0;
            _shotTimer = new Timer();
            _shotTimer.Interval = 2200;
            _shotTimer.Tick += delegate
            {
                if (_shotTimer == null) return;
                if (_shotIndex >= 0 && _shotIndex < _pages.Count)
                {
                    string path = Path.Combine(_shotDir, _shotIndex + "-" + _pages[_shotIndex].GetType().Name + ".png");
                    CaptureSelf(path);
                }
                _shotIndex++;
                if (_shotIndex >= _pages.Count)
                {
                    _shotTimer.Stop();
                    Close();
                    return;
                }
                ActivatePage(_shotIndex);
                _shotTimer.Interval = 900;
            };
            _shotTimer.Start();
        }

        private void CaptureSelf(string path)
        {
            try
            {
                Rectangle r = Bounds;
                if (r.Width <= 0 || r.Height <= 0) return;
                using (Bitmap bmp = new Bitmap(r.Width, r.Height))
                {
                    using (Graphics g = Graphics.FromImage(bmp)) g.CopyFromScreen(r.Left, r.Top, 0, 0, r.Size);
                    bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                }
            }
            catch { }
        }

        public void ToggleMaximize()
        {
            if (WindowState == FormWindowState.Maximized) WindowState = FormWindowState.Normal;
            else
            {
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Maximized;
            }
            LayoutShell();
            _titleBar.Invalidate();
        }

        private void LayoutShell()
        {
            if (_titleBar == null || _sidebar == null) return;
            _edge = WindowState == FormWindowState.Maximized ? 0 : 4;
            int W = ClientSize.Width, H = ClientSize.Height;
            _titleBar.Location = new Point(_edge, _edge);
            _titleBar.Size = new Size(W - _edge * 2, TitleH);
            _sidebar.Location = new Point(_edge, _edge + TitleH);
            _sidebar.Size = new Size(SidebarW, H - _edge * 2 - TitleH);
            _adminCard.Location = new Point(12, _sidebar.Height - _adminCard.Height - 12);
            int mainX = _edge + SidebarW;
            int mainW = W - _edge * 2 - SidebarW;
            _header.Location = new Point(mainX, _edge + TitleH);
            _header.Size = new Size(mainW, HeaderH);
            _pageHost.Location = new Point(mainX, _edge + TitleH + HeaderH);
            _pageHost.Size = new Size(mainW, H - _edge - TitleH - HeaderH - _edge);
            _toast.Location = new Point(W - _toast.Width - 24, H - _toast.Height - 22);
            _titleBar.Invalidate();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutShell();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0084 && WindowState == FormWindowState.Normal)
            {
                int sx = unchecked((short)(long)m.LParam);
                int sy = unchecked((short)((long)m.LParam >> 16));
                Point pt = PointToClient(new Point(sx, sy));
                int b = 6;
                bool left = pt.X < b, right = pt.X >= ClientSize.Width - b, top = pt.Y < b, bottom = pt.Y >= ClientSize.Height - b;
                if (left && top) { m.Result = (IntPtr)13; return; }
                if (right && top) { m.Result = (IntPtr)14; return; }
                if (left && bottom) { m.Result = (IntPtr)16; return; }
                if (right && bottom) { m.Result = (IntPtr)17; return; }
                if (left) { m.Result = (IntPtr)10; return; }
                if (right) { m.Result = (IntPtr)11; return; }
                if (top) { m.Result = (IntPtr)12; return; }
                if (bottom) { m.Result = (IntPtr)15; return; }
            }
            base.WndProc(ref m);
        }

        public void ActivatePage(int idx)
        {
            if (idx < 0 || idx >= _pages.Count) return;
            _pageIndex = idx;
            for (int i = 0; i < _navs.Count; i++) _navs[i].Active = i == idx;
            for (int i = 0; i < _pages.Count; i++) _pages[i].Visible = i == idx;
            PageBase p = _pages[idx];
            _header.SetContent(p.PageTitle, p.PageSubtitle, TweakEngine.IsRebootPending());
            p.ActivateHeader(_header);
            _header.SetReboot(TweakEngine.IsRebootPending());
            _pages[idx].BringToFront();
            p.OnShown();
            _adminCard.Invalidate();
        }

        public void ShowToast(string title, string message, ToastKind kind = ToastKind.Success, int seconds = 4)
        {
            LayoutShell();
            _toast.ShowToast(title, message, kind, seconds);
        }

        public void UpdateHeaderReboot()
        {
            _header.SetReboot(TweakEngine.IsRebootPending());
            _header.Invalidate();
            _adminCard.Invalidate();
        }

        public void RefreshAll()
        {
            foreach (PageBase p in _pages) p.RefreshState();
            UpdateHeaderReboot();
        }

        public void RefreshCurrentHeaderReboot()
        {
            _header.SetReboot(TweakEngine.IsRebootPending());
            _adminCard.Invalidate();
        }

        private void OnUiTick()
        {
            if (_pageIndex >= 0 && _pageIndex < _pages.Count) _pages[_pageIndex].OnUiTick();
            if (_activeGame == null) TryAttachExternalGame();
            PollGame();
        }

        // Автопідхоплення гри, запущеної поза FPS Forge (Steam, ярлик, лаунчер).
        private static bool ProcessMatchesGame(Process p, GameEntry g)
        {
            try
            {
                string filePath = null;
                try { filePath = p.MainModule.FileName; } catch { return true; }
                if (string.IsNullOrEmpty(filePath)) return true;
                string gamePath = g.Path;
                try { filePath = Path.GetFullPath(filePath); gamePath = Path.GetFullPath(gamePath); } catch { }
                return string.Equals(filePath, gamePath, StringComparison.OrdinalIgnoreCase);
            }
            catch { return true; }
        }

        private void TryAttachExternalGame()
        {
            if (_activeGame != null) return;
            if ((DateTime.Now - _watchGamesAt).TotalSeconds >= 2)
            {
                try
                {
                    GameStore store = GameLibrary.LoadStore();
                    _watchGames = store.Games ?? new List<GameEntry>();
                }
                catch { _watchGames = new List<GameEntry>(); }
                _watchGamesAt = DateTime.Now;
            }
            if (_watchGames == null || _watchGames.Count == 0) return;
            Dictionary<string, GameEntry> byName = new Dictionary<string, GameEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (GameEntry g in _watchGames)
            {
                if (g == null || string.IsNullOrEmpty(g.Path)) continue;
                if (!g.AutoAttach) continue;
                string n = null;
                try { n = Path.GetFileNameWithoutExtension(g.Path); } catch { }
                if (string.IsNullOrEmpty(n) || byName.ContainsKey(n)) continue;
                byName[n] = g;
            }
            if (byName.Count == 0) return;
            Process[] all = null;
            try { all = Process.GetProcesses(); } catch { return; }
            GameEntry chosenGame = null;
            DateTime chosenStart = DateTime.MinValue;
            try
            {
                foreach (Process p in all)
                {
                    try
                    {
                        string n = p.ProcessName;
                        GameEntry g;
                        if (string.IsNullOrEmpty(n) || !byName.TryGetValue(n, out g)) continue;
                        DateTime started;
                        try { started = p.StartTime; } catch { continue; }
                        if (_lastGameEnd != DateTime.MinValue && started <= _lastGameEnd) continue;
                        if (started < chosenStart) continue;
                        if (!ProcessMatchesGame(p, g)) continue;
                        chosenGame = g; chosenStart = started;
                    }
                    catch { }
                }
            }
            finally
            {
                foreach (Process p in all) { try { p.Dispose(); } catch { } }
            }
            if (chosenGame == null) return;
            AttachExternalGame(chosenGame, chosenStart);
        }

        private void AttachExternalGame(GameEntry g, DateTime launchAt)
        {
            _activeGame = g; _gameProc = null; _launchAt = launchAt;
            _gameWarned = false; _gameEnding = false; _missTicks = 0;
            _gameLowered.Clear();
            if (!_timerHeld) { Native.TimeBeginPeriod(1); _timerHeld = true; }
            AppLog.Add("Автопідхоплення: " + g.Name + " запущено поза FPS Forge — застосовую профіль", "info");
            ShowToast("Гру виявлено", g.Name + " • застосовую профіль (High, потоки CPU, фон)", ToastKind.Info, 4);
            for (int i = 0; i < _pages.Count; i++) _pages[i].RefreshState();
        }

        private void OnUiTickBackup()
        {
            if (_pageIndex >= 0 && _pageIndex < _pages.Count) _pages[_pageIndex].OnUiTick();
        }

        public void RelaunchAsAdmin()
        {
            if (SystemInfo.IsAdmin) return;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(Application.ExecutablePath, "--elevated");
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                if (_timerHeld) { Native.TimeEndPeriod(1); _timerHeld = false; }
                Close();
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                {
                    AppLog.Add("Підвищення прав скасовано у вікні UAC", "warn");
                    ShowToast("Потрібні права адміністратора", "Запуск від імені адміністратора скасовано. Натисни «Так» у вікні UAC.", ToastKind.Warning, 5);
                }
                else
                {
                    AppLog.Add("Не вдалося перезапустити від адміністратора: " + ex.Message, "error");
                    ShowToast("Помилка запуску", "Не вдалося перезапустити від адміністратора. Запусти exe правою кнопкою → «Запуск від імені адміністратора».", ToastKind.Error, 6);
                }
            }
            catch
            {
                AppLog.Add("Не вдалося перезапустити від адміністратора", "error");
                ShowToast("Помилка запуску", "Не вдалося перезапустити від адміністратора. Запусти exe правою кнопкою → «Запуск від імені адміністратора».", ToastKind.Error, 6);
            }
        }

        public void ApplyBoost(bool includeRebootTweaks)
        {
            TweakEngine.EnsureInit();
            BatchResult res = TweakEngine.ApplyProfile(includeRebootTweaks);
            RefreshAll();
            if (res.Errors.Count > 0) AppLog.Add("Помилки бусту: " + string.Join("; ", res.Errors.ToArray()), "error");

            if (!SystemInfo.IsAdmin && res.Failed > 0)
            {
                if (res.Applied > 0) ShowToast("Частково застовано", "Застосовано " + res.Applied + " з " + (res.Applied + res.Failed) + ". Системні твіки потребують адміністратора.", ToastKind.Warning, 5);
                bool go = AppDialog.Confirm(this, "Потрібні права адміністратора",
                    "Схема живлення, HAGS і пріоритет потоків не застосовуються без прав адміністратора. Перезапустити FPS Forge від імені адміністратора, щоб застосувати їх?",
                    "Перезапустити від адміністратора", IconKind.ShieldAlert, Theme.Orange, "Пізніше");
                if (go) RelaunchAsAdmin();
                return;
            }

            if (res.Failed > 0 && res.Applied == 0)
            {
                ShowToast("Не вдалося застосувати", res.Errors.Count > 0 ? res.Errors[0] : "Перевір права доступу.", ToastKind.Error, 5);
            }
            else if (res.Applied > 0)
            {
                if (res.Failed > 0) ShowToast("Застосовано частково", "Оновлено: " + res.Applied + ", помилок: " + res.Failed + ".", ToastKind.Warning, 5);
                else ShowToast("Буст активовано", "Застосовано оптимізацій: " + res.Applied + (TweakEngine.IsRebootPending() ? ". Потрібен ребут для повного ефекту." : ". Ефект уже діє."), ToastKind.Success, 5);
            }
            else
            {
                ShowToast("Усе вже оптимізовано", TweakEngine.IsRebootPending() ? "Залишилось перезавантажити ПК." : "Рекомендовані оптимізації вже активні.", ToastKind.Info, 4);
            }

            if (res.Applied > 0 && TweakEngine.IsRebootPending())
            {
                bool rb = AppDialog.Confirm(this, "Потрібне перезавантаження",
                    "HAGS та пріоритет активних потоків почнуть працювати після перезавантаження Windows. Перезавантажити зараз?",
                    "Перезавантажити", IconKind.Reboot, Theme.Cyan, "Пізніше");
                if (rb) RebootPc();
            }
        }

        public void RebootPc()
        {
            try
            {
                AppLog.Add("Перезавантаження ПК для активації оптимізацій", "info");
                ProcessStartInfo psi = new ProcessStartInfo("shutdown.exe", "/r /t 5 /c \"FPS Forge: активація оптимізацій\"");
                psi.CreateNoWindow = true; psi.WindowStyle = ProcessWindowStyle.Hidden; psi.UseShellExecute = false;
                Process.Start(psi);
                ShowToast("Перезавантаження", "ПК перезавантажиться через 5 секунд.", ToastKind.Warning, 5);
            }
            catch (Exception ex)
            {
                ShowToast("Помилка", "Не вдалося перезавантажити: " + ex.Message, ToastKind.Error, 5);
            }
        }

        public void OpenRollbackDialog()
        {
            BackupManager.EnsureLoaded();
            if (!BackupManager.HasBackup)
            {
                ShowToast("Немає що відкочувати", "Резервна копія порожня — FPS Forge ще не змінював систему.", ToastKind.Info, 4);
                return;
            }
            if (!SystemInfo.IsAdmin && (BackupManager.HasMachineEntries() || !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid)))
            {
                bool go = AppDialog.Confirm(this, "Потрібні права адміністратора",
                    "Резервна копія містить системні зміни (HAGS, схема живлення, пріоритет потоків, політики або автозапуск). Щоб відкотити їх, перезапусти FPS Forge від імені адміністратора.",
                    "Перезапустити", IconKind.ShieldAlert, Theme.Orange, "Пізніше");
                if (go) RelaunchAsAdmin();
                return;
            }
            int count = BackupManager.Count;
            string what = "реєстр Windows";
            if (!string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid)) what += " і схема живлення";
            if (BackupManager.CountStartupEntries() > 0) what += " та автозавантаження";
            what += count == 1 ? " повернеться" : " повернуться";
            bool ok = AppDialog.Confirm(this, "Відкотити всі зміни?",
                "Буде відновлено " + count + " " + BackupCard.Plural(count, "збережене значення", "збережених значення", "збережених значень") + ": " + what + " до стану, який був до запуску оптимізацій. Резервна копія після цього очиститься.",
                "Відкотити", IconKind.History, Theme.Red, "Скасувати");
            if (!ok) return;

            RollbackResult res = TweakEngine.RollbackAll();
            RefreshAll();
            if (res.Success)
            {
                ShowToast("Відкат виконано", res.Message, ToastKind.Success, 5);
                if (res.RebootRequired)
                {
                    PromptRebootAfterRollback(res);
                }
                else
                {
                    AppDialog.Info(this, "Систему відновлено", res.Message + " Windows знову налаштований так само, як до оптимізацій." + WarningsText(res), IconKind.Check, Theme.Green);
                }
            }
            else
            {
                AppLog.Add("Відкат не завершено: " + res.Message, "error");
                RefreshAll();
                ShowToast("Відкат не завершено", res.Message, ToastKind.Error, 6);
                AppDialog.Info(this, "Відкат не завершено", res.Message + (res.Errors.Count > 0 ? "\n\n" + string.Join("\n", res.Errors.ToArray()) : ""), IconKind.Warning, Theme.Red);
            }
        }

        private static string WarningsText(RollbackResult res)
        {
            if (res == null || res.Warnings == null || res.Warnings.Count == 0) return "";
            return "\n\n" + string.Join("\n", res.Warnings.ToArray());
        }

        private void PromptRebootAfterRollback(RollbackResult res)
        {
            bool rb = AppDialog.Confirm(this, "Потрібне перезавантаження",
                "Відкат виконано, але системні параметри (HAGS, пріоритет потоків або Power Throttling) остаточно повернуться після перезавантаження Windows. Перезавантажити зараз?" + WarningsText(res),
                "Перезавантажити", IconKind.Reboot, Theme.Cyan, "Пізніше");
            if (rb) RebootPc();
        }

        // Точковий відкат одного твіка або групи: повертає лише вибране й не чіпає решту бекапу.
        public void RequestSelectiveRollback(TweakId[] ids, string scopeTitle)
        {
            BackupManager.EnsureLoaded();
            if (ids == null || ids.Length == 0) return;
            int count = BackupManager.CountBackedUpTweaks(ids);
            if (count == 0)
            {
                ShowToast("Немає що відкочувати", "Для «" + scopeTitle + "» резервної копії немає.", ToastKind.Info, 3);
                return;
            }
            if (!SystemInfo.IsAdmin && BackupManager.HasMachineEntriesForTweaks(ids))
            {
                bool go = AppDialog.Confirm(this, "Потрібні права адміністратора",
                    "Вибрані зміни містять системні параметри Windows. Перезапустити FPS Forge від імені адміністратора, щоб відкотити їх?",
                    "Перезапустити", IconKind.ShieldAlert, Theme.Orange, "Пізніше");
                if (go) RelaunchAsAdmin();
                return;
            }

            string title;
            string message;
            if (ids.Length == 1)
            {
                title = "Відкотити твік?";
                message = "Буде повернуто оригінальні значення лише для «" + scopeTitle + "». Інші оптимізації, автозавантаження та решта резервної копії залишаться без змін.";
            }
            else
            {
                title = "Відкотити «" + scopeTitle + "»?";
                message = "Буде повернуто оригінальні значення для " + count + " " + BackupCard.Plural(count, "зміненого твіка", "змінених твіків", "змінених твіків") + " у групі «" + scopeTitle + "». Інші твіки, автозавантаження та решта резервної копії залишаться без змін.";
            }
            bool ok = AppDialog.Confirm(this, title, message, "Відкотити", IconKind.History, Theme.Orange, "Скасувати");
            if (!ok) return;

            RollbackResult res = TweakEngine.RollbackTweaks(ids);
            RefreshAll();
            if (res.Success)
            {
                ShowToast("Точковий відкат виконано", res.Message, ToastKind.Success, 5);
                if (res.Warnings.Count > 0) AppLog.Add("Відкат: " + string.Join("; ", res.Warnings.ToArray()), "warn");
                if (res.RebootRequired) PromptRebootAfterRollback(res);
            }
            else
            {
                ShowToast("Відкат не завершено", res.Message, ToastKind.Error, 6);
                AppDialog.Info(this, "Відкат не завершено", res.Message + (res.Errors.Count > 0 ? "\n\n" + string.Join("\n", res.Errors.ToArray()) : ""), IconKind.Warning, Theme.Red);
            }
        }

        // ---------------- Game session -----------------

        public bool IsGameActive(GameEntry g)
        {
            return _activeGame != null && g != null && string.Equals(_activeGame.Path, g.Path, StringComparison.OrdinalIgnoreCase);
        }

        public bool LaunchGame(GameEntry g)
        {
            if (g == null) return false;
            if (_activeGame != null)
            {
                ShowToast("Ігрова сесія вже активна", "Активна гра: " + _activeGame.Name + ". Заверши її перед запуском іншої.", ToastKind.Warning, 4);
                return false;
            }
            if (!File.Exists(g.Path))
            {
                ShowToast("Файл не знайдено", "Не вдалося знайти " + g.Path, ToastKind.Error, 5);
                return false;
            }
            try
            {
                using (RegistryKey k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences"))
                {
                    if (k != null) k.SetValue(g.Path, "GpuPreference=2;", RegistryValueKind.String);
                }
            }
            catch { }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(g.Path);
                psi.WorkingDirectory = Path.GetDirectoryName(g.Path);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223) return false;
                ShowToast("Не вдалося запустити", ex.Message, ToastKind.Error, 5);
                return false;
            }
            catch (Exception ex)
            {
                ShowToast("Не вдалося запустити", ex.Message, ToastKind.Error, 5);
                return false;
            }

            _activeGame = g; _gameProc = null; _launchAt = DateTime.Now;
            _gameWarned = false; _gameEnding = false; _missTicks = 0;
            _gameLowered.Clear();
            Native.TimeBeginPeriod(1); _timerHeld = true;
            AppLog.Add("Запуск гри з бустом: " + g.Name, "info");
            ShowToast("Запускаємо " + g.Name, "Шукаємо процес гри для High priority та 1 мс таймера…", ToastKind.Info, 3);
            for (int i = 0; i < _pages.Count; i++) _pages[i].RefreshState();
            return true;
        }

        private void PollGame()
        {
            if (_activeGame == null) return;
            if (_gameProc != null)
            {
                try
                {
                    if (_gameProc.HasExited) { EndGame(null); return; }
                    _missTicks = 0;
                    return;
                }
                catch { EndGame(null); return; }
            }
            string procName = "";
            try { procName = Path.GetFileNameWithoutExtension(_activeGame.Path); } catch { }
            if (string.IsNullOrEmpty(procName)) return;
            Process[] ps = null;
            try
            {
                ps = Process.GetProcessesByName(procName);
                Process target = null; DateTime newest = DateTime.MinValue;
                foreach (Process p in ps)
                {
                    try
                    {
                        DateTime st = p.StartTime;
                        if (st > newest) { newest = st; target = p; }
                    }
                    catch { }
                }
                if (target != null && newest >= _launchAt.AddSeconds(-8))
                {
                    _gameProc = target; _missTicks = 0;
                    string cpuLabel = "";
                    string affinityError = null;
                    CpuTopologyInfo topo; ulong mask;
                    if (!CpuAffinity.TryResolve(_activeGame, out topo, out mask, out affinityError))
                    {
                        AppLog.Add("Гра " + _activeGame.Name + ": " + affinityError, "warn");
                    }
                    else if (CpuAffinity.HasCustomAffinity(_activeGame))
                    {
                        try
                        {
                            target.ProcessorAffinity = new IntPtr(unchecked((long)mask));
                            cpuLabel = " • CPU " + CpuAffinity.CountBits(mask) + "/" + topo.LogicalCount;
                            AppLog.Add("Гра " + _activeGame.Name + ": прив'язка CPU до потоків " + CpuAffinity.SelectedList(mask, topo.LogicalCount), "info");
                        }
                        catch (Exception ex)
                        {
                            affinityError = "Не вдалося застосувати прив'язку CPU: " + ex.Message;
                            AppLog.Add("Гра " + _activeGame.Name + ": " + affinityError, "warn");
                        }
                    }
                    int lowered = 0;
                    try
                    {
                        lowered = GameBoost.LowerBackgroundProcesses(_activeGame.LowerApps, new int[] { target.Id }, _gameLowered);
                    }
                    catch (Exception ex)
                    {
                        AppLog.Add("Гра " + _activeGame.Name + ": не вдалося знизити пріоритет фонових програм (" + ex.Message + ")", "warn");
                    }
                    if (lowered > 0) AppLog.Add("Гра " + _activeGame.Name + ": знижено до BelowNormal фонових процесів — " + lowered, "info");
                    try
                    {
                        target.PriorityClass = ProcessPriorityClass.High;
                        AppLog.Add("Гра " + _activeGame.Name + ": пріоритет HIGH + таймер 1 мс" + cpuLabel, "success");
                        string toastText = _activeGame.Name + " • HIGH • 1 мс таймер" + cpuLabel + (lowered > 0 ? " • фон: " + lowered + " нижче" : "");
                        ShowToast("Ігровий буст активний", toastText, ToastKind.Success, 4);
                    }
                    catch (Exception ex)
                    {
                        if (!_gameWarned)
                        {
                            _gameWarned = true;
                            AppLog.Add("Гра " + _activeGame.Name + ": пріоритет недоступний (" + ex.GetType().Name + ")", "warn");
                            ShowToast("Гра запущена", "Пріоритет не змінено (захист гри або права), але 1 мс таймер активний.", ToastKind.Warning, 5);
                        }
                    }
                    if (!string.IsNullOrEmpty(affinityError))
                        ShowToast("Прив'язка CPU не застосована", affinityError, ToastKind.Warning, 5);
                    for (int i = 0; i < _pages.Count; i++) _pages[i].RefreshState();
                }
                else
                {
                    _missTicks++;
                    if (_missTicks > 24)
                    {
                        EndGame("Процес гри не знайдено. Додай .exe самої гри, а не лаунчера.");
                    }
                }
            }
            catch (Exception ex)
            {
                _missTicks++;
                if (_missTicks > 24) EndGame("Помилка відстеження процесу: " + ex.Message);
            }
            finally
            {
                if (ps != null)
                {
                    foreach (Process p in ps) { if (p != null && p != _gameProc) { try { p.Dispose(); } catch { } } }
                }
            }
        }

        private void EndGame(string warning)
        {
            if (_gameEnding || _activeGame == null) return;
            _gameEnding = true;
            string name = _activeGame.Name;
            _lastGameEnd = DateTime.Now;
            if (_timerHeld) { Native.TimeEndPeriod(1); _timerHeld = false; }
            int restored = 0;
            try { restored = GameBoost.RestoreBackgroundProcesses(_gameLowered); } catch { _gameLowered.Clear(); }
            if (restored > 0) AppLog.Add("Пріоритет фонових програм відновлено: " + restored, "info");
            if (_gameProc != null) { try { _gameProc.Dispose(); } catch { } }
            _gameProc = null; _activeGame = null;
            AppLog.Add("Ігровий буст завершено: " + name, "info");
            if (!string.IsNullOrEmpty(warning)) ShowToast("Ігровий буст зупинено", warning, ToastKind.Warning, 6);
            else ShowToast("Гру завершено", name + " • ігровий буст вимкнено", ToastKind.Info, 4);
            for (int i = 0; i < _pages.Count; i++) _pages[i].RefreshState();
            _gameEnding = false;
        }
    }
}
