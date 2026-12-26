using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace FPSForge
{
    public class GameCard : Control
    {
        public readonly GameEntry Game;
        public event EventHandler RemoveRequested;
        public event EventHandler ProfileRequested;
        private readonly MainForm _shell;
        private bool _hover, _playHover, _removeHover, _profileHover;
        private readonly ToolTip _tip = new ToolTip();

        public GameCard(GameEntry game, MainForm shell)
        {
            Game = game; _shell = shell;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 96; BackColor = Theme.Bg; TabStop = false;
            try
            {
                string tip = "Профіль гри: " + CpuAffinity.Summary(game);
                if (game.LowerApps != null && game.LowerApps.Count > 0) tip += " • фон: " + game.LowerApps.Count;
                if (!game.AutoAttach) tip += " • автопідхоплення вимкнено";
                tip += "\nПотоки CPU і пріоритет фонових програм";
                _tip.SetToolTip(this, tip);
            }
            catch { }
        }

        private RectangleF PlayRect { get { return new RectangleF(Width - 14 - 118, Height - 14 - 36, 118, 36); } }
        private RectangleF RemoveRect { get { return new RectangleF(Width - 14 - 28, 9, 28, 28); } }
        private RectangleF ProfileRect { get { return new RectangleF(Width - 14 - 28 - 8 - 80, 8, 80, 26); } }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            bool ph = PlayRect.Contains(e.Location);
            bool rh = RemoveRect.Contains(e.Location);
            bool fh = ProfileRect.Contains(e.Location);
            if (ph != _playHover || rh != _removeHover || fh != _profileHover)
            {
                _playHover = ph; _removeHover = rh; _profileHover = fh;
                Cursor = (ph || rh || fh) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
            base.OnMouseMove(e);
        }
        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false; _playHover = false; _removeHover = false; _profileHover = false; Cursor = Cursors.Default; Invalidate(); base.OnMouseLeave(e);
        }
        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            Point p = PointToClient(Cursor.Position);
            if (RemoveRect.Contains(p)) { if (RemoveRequested != null) RemoveRequested(this, EventArgs.Empty); }
            else if (ProfileRect.Contains(p)) { if (ProfileRequested != null) ProfileRequested(this, EventArgs.Empty); }
            else if (PlayRect.Contains(p)) { _shell.LaunchGame(Game); }
        }

        private void InitParts(out string txt)
        {
            string name = Game.Name ?? "?";
            string[] parts = name.Split(new char[] { ' ', ':', '-', '_', '.' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2) txt = (char.ToUpper(parts[0][0]) + "" + char.ToUpper(parts[1][0]) + "");
            else if (name.Length >= 2) txt = name.Substring(0, 2).ToUpperInvariant();
            else txt = name.ToUpperInvariant();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Bg)) g.FillRectangle(bb, ClientRectangle);
            bool active = _shell.IsGameActive(Game);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, _hover ? Color.FromArgb(21, 31, 46) : Theme.Surface, r, 15f);
            Theme.DrawRound(g, active ? Theme.A(Theme.Green, 130) : (_hover ? Theme.A(Theme.Accent, 82) : Theme.BorderSoft), r, 15f, 1f);

            // Art tile
            RectangleF tile = new RectangleF(14f, 20f, 56f, 56f);
            int hash = 0;
            foreach (char c in (Game.Name ?? "x")) hash = (hash * 31 + c) & 0x7fffffff;
            Color[][] pairs = new Color[][] {
                new Color[] { Color.FromArgb(201, 255, 61), Color.FromArgb(95, 240, 176) },
                new Color[] { Color.FromArgb(61, 220, 255), Color.FromArgb(101, 143, 255) },
                new Color[] { Color.FromArgb(255, 177, 61), Color.FromArgb(255, 106, 106) },
                new Color[] { Color.FromArgb(155, 130, 255), Color.FromArgb(91, 202, 255) }
            };
            Color[] pair = pairs[hash % pairs.Length];
            Theme.FillRoundGradient(g, tile, pair[0], pair[1], 45f, 15f);
            string initials; InitParts(out initials);
            Theme.Text(g, initials, Theme.Display(20f, FontStyle.Bold), Color.FromArgb(10, 18, 22), tile, StringAlignment.Center, StringAlignment.Center, false, false);

            float tx = 84f;
            float rightLimit = active ? 156f : 140f;
            float titleW = Width - tx - rightLimit - 8f;
            Theme.Text(g, Game.Name, Theme.Font(14.5f, FontStyle.Bold), Theme.Ink, new RectangleF(tx, 12f, Math.Max(80f, titleW), 22f), StringAlignment.Near, StringAlignment.Center);

            // Source + meta line
            string src = (Game.Source ?? "Вручну").ToUpperInvariant();
            Font srcFont = Theme.Font(8.8f, FontStyle.Bold);
            SizeF ss = g.MeasureString(src, srcFont);
            float sw = ss.Width + 14f;
            RectangleF sp = new RectangleF(tx, 56f, sw, 18f);
            bool steam = src.IndexOf("STEAM") >= 0, epic = src.IndexOf("EPIC") >= 0;
            Color sc = steam ? Theme.Cyan : (epic ? Color.FromArgb(205, 214, 230) : Theme.Accent);
            Theme.FillRound(g, Theme.A(sc, 22), sp, 9f);
            Theme.DrawRound(g, Theme.A(sc, 60), sp, 9f, 1f);
            Theme.Text(g, src, srcFont, sc, sp, StringAlignment.Center, StringAlignment.Center, false, false);

            string meta = active ? "Буст активний  •  1 мс таймер" : "High priority  •  1 мс таймер";
            Theme.Text(g, meta, Theme.Font(10.3f, FontStyle.Bold), active ? Theme.Green : Theme.Muted, new RectangleF(tx + sw + 9f, 56f, Math.Max(60f, PlayRect.X - (tx + sw + 9f) - 8f), 18f), StringAlignment.Near, StringAlignment.Center);

            string path = Game.Path ?? "";
            Theme.Text(g, path, Theme.Font(10.8f), Color.FromArgb(122, 138, 160), new RectangleF(tx, 35f, Math.Max(80f, PlayRect.X - tx - 10f), 18f), StringAlignment.Near, StringAlignment.Center);

            // Profile button (CPU affinity + background priority)
            RectangleF fr = ProfileRect;
            bool customProfile = CpuAffinity.HasCustomAffinity(Game) || (Game.LowerApps != null && Game.LowerApps.Count > 0);
            Color pc = _profileHover || customProfile ? Theme.Accent : Theme.Muted;
            Theme.FillRound(g, _profileHover ? Theme.A(Theme.Accent, 30) : Color.FromArgb(21, 30, 45), fr, 9f);
            Theme.DrawRound(g, _profileHover ? Theme.A(Theme.Accent, 120) : Theme.BorderSoft, fr, 9f, 1f);
            Icons.Draw(g, IconKind.Sliders, new RectangleF(fr.X + 9f, fr.Y + 7f, 13f, 13f), pc, 1.8f);
            Theme.Text(g, "Профіль", Theme.Font(9.5f, FontStyle.Bold), pc, new RectangleF(fr.X + 26f, fr.Y, fr.Width - 30f, fr.Height), StringAlignment.Near, StringAlignment.Center, false, false);

            // Remove button
            if (_hover || _removeHover)
            {
                if (_removeHover) Theme.FillRound(g, Theme.A(Theme.Red, 38), RemoveRect, 9f);
                Icons.Draw(g, IconKind.X, new RectangleF(RemoveRect.X + 7f, RemoveRect.Y + 7f, 14f, 14f), _removeHover ? Theme.Red : Theme.Muted, 1.8f);
            }

            // Play button
            RectangleF pr = PlayRect;
            if (active)
            {
                Theme.FillRound(g, Color.FromArgb(26, 52, 42), pr, 11f);
                Theme.DrawRound(g, Theme.A(Theme.Green, 130), pr, 11f, 1f);
                using (SolidBrush db = new SolidBrush(Theme.Green)) g.FillEllipse(db, pr.X + 16f, pr.Y + 15f, 6f, 6f);
                Theme.Text(g, "Активна", Theme.Font(12f, FontStyle.Bold), Theme.Green, new RectangleF(pr.X + 28f, pr.Y, pr.Width - 36f, pr.Height), StringAlignment.Center, StringAlignment.Center, false, false);
            }
            else
            {
                Color c1 = Theme.Mix(Theme.Accent, Color.White, _playHover ? 0.25f : 0.05f);
                Color c2 = Theme.Mix(Theme.AccentEnd, Color.White, _playHover ? 0.22f : 0.02f);
                Theme.FillRoundGradient(g, pr, c1, c2, 0f, 11f);
                Icons.Draw(g, IconKind.Play, new RectangleF(pr.X + 25f, pr.Y + 10f, 15f, 15f), Theme.AccentDark, 1.6f);
                Theme.Text(g, "Грати", Theme.Font(12.5f, FontStyle.Bold), Theme.AccentDark, new RectangleF(pr.X + 46f, pr.Y, pr.Width - 52f, pr.Height), StringAlignment.Center, StringAlignment.Center, false, false);
            }
        }
    }

    public class EmptyGamesView : Control
    {
        public bool Scanning;

        public EmptyGamesView()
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

            float cx = Width / 2f;
            RectangleF tile = new RectangleF(cx - 38f, 54f, 76f, 76f);
            Theme.FillRound(g, Theme.A(Theme.Accent, 24), tile, 22f);
            Theme.DrawRound(g, Theme.A(Theme.Accent, 80), tile, 22f, 1f);
            Icons.Draw(g, Scanning ? IconKind.Search : IconKind.Gamepad, new RectangleF(cx - 18f, 74f, 36f, 36f), Theme.Accent, 2f);

            Theme.Text(g, Scanning ? "Шукаємо ігри…" : "Ігрова бібліотека порожня", Theme.Display(21f, FontStyle.Bold), Theme.Ink, new RectangleF(20f, 148f, Width - 40f, 30f), StringAlignment.Center, StringAlignment.Center, false, false);
            string msg = Scanning
                ? "Перевіряємо бібліотеки Steam та Epic Games. Це займає кілька секунд."
                : "Автопошук не знайшов ігор на цьому ПК. Натисни «Додати .exe» і вибери виконуваний файл самої гри (не лаунчера) — FPS Forge запускатиме її з високим пріоритетом, 1 мс таймером і GPU-профілем.";
            Theme.Text(g, msg, Theme.Font(12.5f), Theme.TextDim, new RectangleF(cx - Math.Min(310f, Width / 2f - 30f), 188f, Math.Min(620f, Width - 60f), 64f), StringAlignment.Center, StringAlignment.Near, true, false);

            string hint = "STEAM   •   EPIC GAMES   •   БУДЬ-ЯКИЙ .EXE";
            Font hf = Theme.Font(9.5f, FontStyle.Bold);
            SizeF hs = g.MeasureString(hint, hf);
            RectangleF hr = new RectangleF(cx - (hs.Width + 28f) / 2f, 272f, hs.Width + 28f, 28f);
            Theme.FillRound(g, Color.FromArgb(23, 33, 48), hr, 14f);
            Theme.DrawRound(g, Theme.Border, hr, 14f, 1f);
            Theme.Text(g, hint, hf, Theme.Muted, hr, StringAlignment.Center, StringAlignment.Center, false, false);
        }
    }

    public class GamesPage : PageBase
    {
        private readonly NeonButton _btnAdd;
        private readonly NeonButton _btnScan;
        private readonly EmptyGamesView _empty = new EmptyGamesView();
        private readonly List<GameCard> _cards = new List<GameCard>();
        private GameStore _store;
        private volatile bool _scanning;
        private bool _autoScanStarted;
        private bool _announceScan;

        public override string PageTitle { get { return "Ігрова бібліотека"; } }
        public override string PageSubtitle { get { return "Запуск тут або зі Steam — FPS Forge автоматично застосує профіль, High і 1 мс таймер"; } }

        public GamesPage(MainForm shell) : base(shell)
        {
            _store = GameLibrary.LoadStore();
            _btnAdd = new NeonButton("Додати .exe", IconKind.Plus, ButtonStyle.Secondary, 142, 38);
            _btnScan = new NeonButton("Автопошук", IconKind.Search, ButtonStyle.AccentOutline, 142, 38);
            _btnAdd.Click += delegate { AddManualGame(); };
            _btnScan.Click += delegate { StartScan(true); };
            _empty.Scanning = false;
            Scroll.Content.Controls.Add(_empty);
            HookResize();
            RebuildList();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(_btnAdd, _btnScan); }

        public override void OnFirstActivate()
        {
            base.OnFirstActivate();
            if (!_autoScanStarted)
            {
                _autoScanStarted = true;
                if (_store.Games.Count == 0) StartScan(false);
                else { RebuildList(); }
            }
        }

        public override void OnShown()
        {
            base.OnShown();
            if (!_autoScanStarted) { _autoScanStarted = true; if (_store.Games.Count == 0) StartScan(false); }
        }

        private void UpdateButtons()
        {
            _btnScan.Enabled = !_scanning;
            _btnAdd.Enabled = !_scanning;
            _btnScan.Text = _scanning ? "Шукаємо…" : "Автопошук";
            _empty.Scanning = _scanning;
            _empty.Invalidate();
        }

        private void StartScan(bool manual)
        {
            if (_scanning) return;
            _scanning = true; _announceScan = manual || _store.Games.Count > 0;
            UpdateButtons();
            Thread t = new Thread(delegate()
            {
                string report = ""; int added = 0; string error = null;
                try
                {
                    GameStore fresh = GameLibrary.LoadStore();
                    added = GameLibrary.ScanAndMerge(fresh, out report);
                }
                catch (Exception ex) { error = ex.Message; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        _scanning = false;
                        _store = GameLibrary.LoadStore();
                        RebuildList();
                        UpdateButtons();
                        if (error != null)
                        {
                            Shell.ShowToast("Помилка автопошуку", error, ToastKind.Error, 5);
                            AppLog.Add("Автопошук: помилка " + error, "error");
                        }
                        else if (added > 0)
                        {
                            AppLog.Add("Автопошук: додано ігор " + added, "success");
                            Shell.ShowToast("Автопошук завершено", "Додано ігор: " + added + ". Запускай з бустом!", ToastKind.Success, 4);
                        }
                        else if (_announceScan)
                        {
                            Shell.ShowToast("Нових ігор не знайдено", "Усі знайдені ігри вже в бібліотеці або їх не виявлено.", ToastKind.Info, 4);
                        }
                    });
                }
                catch { }
            });
            t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal;
            t.Start();
        }

        private void AddManualGame()
        {
            if (_scanning) return;
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Вибери .exe гри (не лаунчера)";
                ofd.Filter = "Виконувані файли (*.exe)|*.exe";
                ofd.CheckFileExists = true;
                ofd.Multiselect = false;
                if (ofd.ShowDialog(FindForm()) != DialogResult.OK) return;
                string path = Path.GetFullPath(ofd.FileName);
                _store = GameLibrary.LoadStore();
                if (GameLibrary.ContainsPath(_store, path))
                {
                    Shell.ShowToast("Вже у бібліотеці", "Цей файл уже додано.", ToastKind.Info, 3);
                    return;
                }
                _store.RemovedPaths.RemoveAll(delegate(string p) { return string.Equals(p, path, StringComparison.OrdinalIgnoreCase); });
                GameEntry g = new GameEntry();
                g.Name = GameLibrary.DetectNameFromExe(path);
                g.Path = path; g.Source = "Вручну"; g.AddedAt = DateTime.Now.ToString("yyyy-MM-dd");
                _store.Games.Add(g);
                GameLibrary.SaveStore(_store);
                AppLog.Add("Додано гру вручну: " + g.Name, "info");
                RebuildList();
                Shell.ShowToast("Гру додано", g.Name + " • готова до запуску з бустом", ToastKind.Success, 3);
            }
        }

        private void RemoveGame(GameEntry g)
        {
            bool yes = AppDialog.Confirm(FindForm(), "Видалити гру з бібліотеки?",
                "«" + g.Name + "» зникне зі списку FPS Forge. Файли гри на диску не видаляються.",
                "Видалити", IconKind.Trash, Theme.Red, "Залишити");
            if (!yes) return;
            _store = GameLibrary.LoadStore();
            for (int i = _store.Games.Count - 1; i >= 0; i--)
                if (string.Equals(_store.Games[i].Path, g.Path, StringComparison.OrdinalIgnoreCase)) _store.Games.RemoveAt(i);
            bool removed = false;
            foreach (string rp in _store.RemovedPaths) if (string.Equals(rp, g.Path, StringComparison.OrdinalIgnoreCase)) { removed = true; break; }
            if (!removed) _store.RemovedPaths.Add(g.Path);
            GameLibrary.SaveStore(_store);
            AppLog.Add("Видалено гру з бібліотеки: " + g.Name, "info");
            RebuildList();
            Shell.ShowToast("Гру видалено", g.Name + " • файли на диску не змінені", ToastKind.Info, 3);
        }

        private void RebuildList()
        {
            foreach (GameCard c in _cards) { Scroll.Content.Controls.Remove(c); c.Dispose(); }
            _cards.Clear();
            _store = GameLibrary.LoadStore();
            _store.Games.Sort(delegate(GameEntry a, GameEntry b) { return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase); });
            foreach (GameEntry g in _store.Games)
            {
                GameCard c = new GameCard(g, Shell);
                c.RemoveRequested += delegate(object s, EventArgs e) { GameCard gc = s as GameCard; if (gc != null) RemoveGame(gc.Game); };
                c.ProfileRequested += delegate(object s, EventArgs e) { GameCard gc = s as GameCard; if (gc != null) OpenProfile(gc.Game); };
                Scroll.Content.Controls.Add(c);
                _cards.Add(c);
            }
            _empty.Visible = _cards.Count == 0;
            if (_empty.Visible) _empty.BringToFront();
            UpdateButtons();
            LayoutPage();
        }

        protected override void LayoutPage()
        {
            int W = Scroll.ContentWidth;
            int inner = W - 56;
            if (inner < 420) return;
            if (_cards.Count == 0)
            {
                _empty.SetBounds(28, 16, inner, 340);
                Scroll.SetContentHeight(380);
                return;
            }
            bool two = inner >= 760;
            float gap = 14f;
            float cw = two ? (inner - gap) / 2f : inner;
            for (int i = 0; i < _cards.Count; i++)
            {
                int col = two ? i % 2 : 0;
                int row = two ? i / 2 : i;
                _cards[i].SetBounds((int)(28 + col * (cw + gap)), 16 + row * 108, (int)cw, 96);
            }
            int rows = two ? (_cards.Count + 1) / 2 : _cards.Count;
            Scroll.SetContentHeight(16 + rows * 108 - 12 + 22);
        }

        public override void RefreshState()
        {
            foreach (GameCard c in _cards) c.Invalidate();
            _empty.Invalidate();
        }

        private void OpenProfile(GameEntry game)
        {
            _store = GameLibrary.LoadStore();
            GameEntry target = null;
            foreach (GameEntry e in _store.Games)
                if (string.Equals(e.Path, game.Path, StringComparison.OrdinalIgnoreCase)) { target = e; break; }
            if (target == null) return;
            if (!GameProfileDialog.Show(FindForm(), target)) return;
            GameLibrary.SaveStore(_store);
            AppLog.Add("Оновлено профіль гри «" + target.Name + "»: " + CpuAffinity.Summary(target)
                + (target.LowerApps != null && target.LowerApps.Count > 0 ? ", фон: " + target.LowerApps.Count : ""), "info");
            RebuildList();
            Shell.ShowToast("Профіль гри збережено", target.Name + " • " + CpuAffinity.Summary(target), ToastKind.Success, 3);
        }
    }
}
