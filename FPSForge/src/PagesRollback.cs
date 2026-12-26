using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace FPSForge
{
    public class BackupCard : RoundPanel
    {
        public readonly NeonButton BtnRollback;

        public BackupCard(MainForm shell)
        {
            FillColor = Theme.Surface;
            BorderColor = Theme.BorderSoft;
            OuterColor = Theme.Bg;
            Radius = 16f;
            BackColor = Theme.Bg;

            BtnRollback = new NeonButton("Відкотити всі зміни", IconKind.History, ButtonStyle.Danger, 238, 46);
            BtnRollback.Radius = 12;
            BtnRollback.Backdrop = Theme.Surface;
            BtnRollback.Click += delegate { shell.OpenRollbackDialog(); };
            Controls.Add(BtnRollback);
        }

        protected override void OnResize(EventArgs eventargs)
        {
            base.OnResize(eventargs);
            if (BtnRollback != null) BtnRollback.Location = new Point(24, Height - 24 - BtnRollback.Height);
        }

        public void RefreshView()
        {
            BackupManager.EnsureLoaded();
            bool has = BackupManager.HasBackup;
            bool blocked = has && !SystemInfo.IsAdmin && (BackupManager.HasMachineEntries() || !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid));
            BtnRollback.Enabled = has && !blocked;
            Invalidate();
        }

        private static void AddUnique(List<string> list, string item)
        {
            if (string.IsNullOrEmpty(item)) return;
            foreach (string s in list) if (string.Equals(s, item, StringComparison.OrdinalIgnoreCase)) return;
            list.Add(item);
        }

        private static string EntryLabel(RegBackup b)
        {
            if (BackupManager.ScopeOf(b) == "startup") return "Автозавантаження (Run / StartupTask)";
            TweakId? inferred = null;
            if (!string.IsNullOrEmpty(b.TweakId))
            {
                try { inferred = (TweakId)Enum.Parse(typeof(TweakId), b.TweakId, true); } catch { }
            }
            if (!inferred.HasValue) inferred = TweakEngine.InferTweakId(b);
            if (inferred.HasValue)
            {
                Tweak t = TweakEngine.Find(inferred.Value);
                if (t != null) return t.Title;
            }
            string k = (b.Key ?? "").ToLowerInvariant();
            if (k.IndexOf("graphicsdrivers") >= 0) return "HAGS — апаратне планування GPU";
            if (k.IndexOf("prioritycontrol") >= 0) return "Пріоритет активних потоків";
            if (k.IndexOf("gameconfigstore") >= 0) return "Ігровий режим і Game DVR";
            if (k.IndexOf("gamedvr") >= 0) return "Захоплення гри (Game DVR)";
            if (k.IndexOf("control panel\\mouse") >= 0 || k.IndexOf("control panel/mouse") >= 0) return "Прискорення миші";
            if (k.IndexOf("visualeffects") >= 0) return "Візуальні ефекти Windows";
            if (k.IndexOf("explorer\\advanced") >= 0) return "Анімації Проводника";
            if (k.IndexOf("themes\\personalize") >= 0) return "Прозорість інтерфейсу";
            if (k.IndexOf("control panel\\desktop") >= 0) return "Ефекти інтерфейсу та меню";
            if (!string.IsNullOrEmpty(b.Name)) return b.Name;
            return "Параметр реєстру";
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            BackupManager.EnsureLoaded();
            bool has = BackupManager.HasBackup;
            bool blocked = has && !SystemInfo.IsAdmin && (BackupManager.HasMachineEntries() || !string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid));

            Theme.Text(g, "РЕЗЕРВНА КОПІЯ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(24f, 18f, Width - 160f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, has ? "значень: " + BackupManager.Count : "порожня", Theme.Font(9.8f, FontStyle.Bold), Theme.Muted, new RectangleF(Width - 150f, 18f, 126f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);

            // Shield tile
            RectangleF tile = new RectangleF(24f, 50f, 56f, 56f);
            if (!has) Theme.FillRound(g, Color.FromArgb(22, 32, 47), tile, 15f);
            else if (blocked) Theme.FillRound(g, Theme.A(Theme.Orange, 30), tile, 15f);
            else Theme.FillRoundGradient(g, tile, Theme.Accent, Theme.AccentEnd, 45f, 15f);
            if (!has) Icons.Draw(g, IconKind.History, new RectangleF(39f, 65f, 26f, 26f), Theme.Muted, 1.9f);
            else Icons.Draw(g, blocked ? IconKind.ShieldAlert : IconKind.Shield, new RectangleF(38f, 64f, 28f, 28f), blocked ? Theme.Orange : Theme.AccentDark, 1.9f);

            string head;
            if (!has) head = "Змін ще не було";
            else if (blocked) head = "Потрібні права адміністратора";
            else head = "Усе під контролем";
            Theme.Text(g, head, Theme.Display(blocked ? 17.5f : 20f, FontStyle.Bold), Theme.Ink, new RectangleF(94f, 48f, Width - 94f - 20f, 28f), StringAlignment.Near, StringAlignment.Center, false, false);

            string text;
            if (!has) text = "FPS Forge ще не змінював систему. Як тільки ти увімкнеш оптимізації чи зміниш автозапуск, оригінальні значення автоматично збережуться тут.";
            else if (blocked) text = "Резервна копія містить системні зміни: HAGS, схему живлення, пріоритет потоків, політики або автозапуск. Щоб відкотити їх, перезапусти FPS Forge від імені адміністратора.";
            else text = "Перед кожною зміною FPS Forge зберіг оригінал. Можна відкотити окремий твік чи групу на сторінці «Оптимізації» або все одразу — реєстр, схему живлення й автозапуск.";
            Theme.Text(g, text, Theme.Font(11.6f), Theme.TextDim, new RectangleF(94f, 78f, Width - 94f - 24f, 54f), StringAlignment.Near, StringAlignment.Near, true, false);

            // Summary box
            RectangleF box = new RectangleF(24f, 146f, Width - 48f, 142f);
            Theme.FillRound(g, Color.FromArgb(13, 19, 30), box, 13f);
            Theme.DrawRound(g, Color.FromArgb(27, 39, 55), box, 13f, 1f);
            Theme.Text(g, "ЩО БУДЕ ВІДНОВЛЕНО", Theme.Font(9.4f, FontStyle.Bold), Theme.Muted, new RectangleF(box.X + 16f, box.Y + 11f, box.Width - 32f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);

            if (!has)
            {
                Theme.Text(g, "Резервна копія порожня — відкочувати нічого.", Theme.Font(11.8f), Theme.TextDim, new RectangleF(box.X + 16f, box.Y + 34f, box.Width - 32f, box.Height - 42f), StringAlignment.Center, StringAlignment.Center);
            }
            else
            {
                List<string> labels = new List<string>();
                if (!string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanGuid))
                    AddUnique(labels, "Схема живлення: " + (string.IsNullOrEmpty(BackupManager.State.OriginalPowerPlanName) ? "початкова" : BackupManager.State.OriginalPowerPlanName));
                foreach (RegBackup b in BackupManager.State.Entries) AddUnique(labels, EntryLabel(b));

                int maxRows = 4;
                int shown = labels.Count > maxRows ? maxRows - 1 : labels.Count;
                float ry = box.Y + 36f;
                for (int i = 0; i < shown; i++)
                {
                    float y = ry + i * 24f;
                    using (SolidBrush dot = new SolidBrush(blocked ? Theme.Orange : Theme.Green)) g.FillEllipse(dot, box.X + 18f, y + 7f, 6f, 6f);
                    Theme.Text(g, labels[i], Theme.Font(11.6f, FontStyle.Bold), Color.FromArgb(216, 226, 240), new RectangleF(box.X + 32f, y, box.Width - 46f, 20f), StringAlignment.Near, StringAlignment.Center);
                }
                if (labels.Count > shown)
                {
                    float y = ry + shown * 24f;
                    Theme.Text(g, "+ ще " + (labels.Count - shown) + " " + Plural(labels.Count - shown, "пункт", "пункти", "пунктів"), Theme.Font(10.8f, FontStyle.Bold), Theme.Muted, new RectangleF(box.X + 32f, y, box.Width - 46f, 20f), StringAlignment.Near, StringAlignment.Center);
                }
            }

            string note;
            if (!has) note = "Спочатку застосуй оптимізації —\nтоді відкат стане доступним.";
            else if (blocked) note = "Потрібні права адміністратора —\nперезапусти програму з підвищенням прав.";
            else note = "Повертає оригінальні значення реєстру,\nсхему живлення та автозапуск.";
            float bx = 24f + BtnRollback.Width + 16f;
            Theme.Text(g, note, Theme.Font(10.4f), Theme.Muted, new RectangleF(bx, BtnRollback.Top, Width - bx - 18f, BtnRollback.Height), StringAlignment.Near, StringAlignment.Center, true, false);
        }

        public static string Plural(int n, string one, string few, string many)
        {
            int m100 = n % 100, m10 = n % 10;
            if (m100 >= 11 && m100 <= 14) return many;
            if (m10 == 1) return one;
            if (m10 >= 2 && m10 <= 4) return few;
            return many;
        }
    }

    public class LogCard : Control
    {
        public LogCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        private static Color KindColor(string kind)
        {
            switch ((kind ?? "").ToLowerInvariant())
            {
                case "success": return Theme.Green;
                case "warn": case "warning": return Theme.Orange;
                case "error": return Theme.Red;
                case "rollback": return Theme.Purple;
                case "info": return Theme.Cyan;
                default: return Theme.Muted;
            }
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

            Theme.Text(g, "ЖУРНАЛ ДІЙ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(20f, 18f, Width - 130f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            AppLog.EnsureLoaded();
            Theme.Text(g, AppLog.Entries.Count > 0 ? "подій: " + AppLog.Entries.Count : "", Theme.Font(9.8f, FontStyle.Bold), Theme.Muted, new RectangleF(Width - 120f, 18f, 100f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);

            if (AppLog.Entries.Count == 0)
            {
                float cy = Height / 2f + 8f;
                Theme.FillRound(g, Color.FromArgb(13, 19, 30), new RectangleF(20f, cy - 46f, Width - 40f, 92f), 13f);
                Icons.Draw(g, IconKind.History, new RectangleF(Width / 2f - 12f, cy - 34f, 24f, 24f), Theme.Muted, 1.8f);
                Theme.Text(g, "Журнал порожній", Theme.Font(12.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(24f, cy - 6f, Width - 48f, 20f), StringAlignment.Center, StringAlignment.Center);
                Theme.Text(g, "Тут з'являтимуться дії FPS Forge.", Theme.Font(10.8f), Theme.Muted, new RectangleF(24f, cy + 13f, Width - 48f, 18f), StringAlignment.Center, StringAlignment.Center);
                return;
            }

            int maxRows = 8;
            float top = 46f;
            float avail = Height - top - 10f;
            float rowH = avail / maxRows;
            Theme.FillRound(g, Color.FromArgb(13, 19, 30), new RectangleF(14f, top - 2f, Width - 28f, avail - 4f), 12f);
            int shown = Math.Min(maxRows, AppLog.Entries.Count);
            for (int i = 0; i < shown; i++)
            {
                LogEntry it = AppLog.Entries[i];
                float y = top + i * rowH;
                if (i > 0)
                {
                    using (Pen p = new Pen(Color.FromArgb(24, 35, 50), 1f)) g.DrawLine(p, 26f, y, Width - 26f, y);
                }
                Color c = KindColor(it.Kind);
                using (SolidBrush db = new SolidBrush(c)) g.FillEllipse(db, 26f, y + rowH / 2f - 3f, 6f, 6f);
                Theme.Text(g, it.Time ?? "", Theme.Font(9.6f, FontStyle.Bold), Theme.Muted, new RectangleF(38f, y, 76f, rowH), StringAlignment.Near, StringAlignment.Center, false, false);
                Color tc = string.Equals(it.Kind, "error", StringComparison.OrdinalIgnoreCase) ? Color.FromArgb(255, 150, 168) : Color.FromArgb(214, 224, 238);
                Theme.Text(g, it.Message ?? "", Theme.Font(11.3f), tc, new RectangleF(118f, y, Width - 118f - 24f, rowH), StringAlignment.Near, StringAlignment.Center);
            }
        }
    }

    public class HonestyCard : Control
    {
        public HonestyCard()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg;
        }

        private static readonly string[] Titles = { "FPS вирішує залізо", "Без шкідливих твіків", "Усе оборотне" };
        private static readonly string[] Bodies = {
            "Оптимізації прибирають фонові гальма й розкривають потенціал ПК, але не додають сотні кадрів там, де не тягне відеокарта чи процесор. Найбільший приріст дають залізо, драйвери та налаштування самої гри.",
            "FPS Forge не вимикає антивірус, Defender, оновлення Windows чи системні служби й не чіпає файли гри. Лише безпечні, задокументовані параметри Windows із резервною копією.",
            "Перед кожною зміною зберігається оригінальне значення реєстру, схема живлення чи StartupApproved. Можна відкотити один твік, групу чи все одразу; HAGS і пріоритет потоків потребують перезавантаження."
        };
        private static readonly IconKind[] IconsArr = { IconKind.Gauge, IconKind.Shield, IconKind.History };
        private static readonly Color[] Colors = { Theme.Accent, Theme.Cyan, Theme.Purple };

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bb = new SolidBrush(Theme.Bg)) g.FillRectangle(bb, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1f, Height - 1f);
            Theme.FillRound(g, Theme.Surface, r, 16f);
            Theme.DrawRound(g, Theme.BorderSoft, r, 16f, 1f);
            Theme.Text(g, "ЧЕСНІСТЬ ЗАМІСТЬ МІФІВ", Theme.Font(10.5f, FontStyle.Bold), Theme.TextDim, new RectangleF(24f, 18f, Width - 240f, 16f), StringAlignment.Near, StringAlignment.Center, false, false);
            Theme.Text(g, "FPS FORGE • ПРИНЦИПИ", Theme.Font(9.4f, FontStyle.Bold), Theme.Muted, new RectangleF(Width - 220f, 18f, 196f, 16f), StringAlignment.Far, StringAlignment.Center, false, false);

            float pad = 24f, gap = 14f;
            float cw = (Width - pad * 2f - gap * 2f) / 3f;
            float top = 46f;
            float ch = Height - top - 18f;
            for (int i = 0; i < 3; i++)
            {
                float x = pad + i * (cw + gap);
                RectangleF col = new RectangleF(x, top, cw, ch);
                Theme.FillRound(g, Color.FromArgb(14, 21, 32), col, 13f);
                Theme.DrawRound(g, Color.FromArgb(26, 38, 54), col, 13f, 1f);
                Color c = Colors[i];
                Theme.FillRound(g, Theme.A(c, 26), new RectangleF(x + 14f, top + 14f, 40f, 40f), 12f);
                Icons.Draw(g, IconsArr[i], new RectangleF(x + 24f, top + 24f, 20f, 20f), c, 1.9f);
                Theme.Text(g, Titles[i], Theme.Display(15.5f, FontStyle.Bold), Theme.Ink, new RectangleF(x + 64f, top + 14f, cw - 76f, 40f), StringAlignment.Near, StringAlignment.Center, false, false);
                Theme.Text(g, Bodies[i], Theme.Font(11.3f), Theme.TextDim, new RectangleF(x + 16f, top + 64f, cw - 32f, ch - 72f), StringAlignment.Near, StringAlignment.Near, true, false);
            }
        }
    }

    public class RollbackPage : PageBase
    {
        private readonly BackupCard _backup;
        private readonly LogCard _log = new LogCard();
        private readonly HonestyCard _honesty = new HonestyCard();
        private string _stamp = "";
        private int _count = -1;
        private bool _admin;

        public override string PageTitle { get { return "Відкат і журнал"; } }
        public override string PageSubtitle { get { return "Поверни окремий твік, групу або все одразу — оригінальні значення збережені"; } }

        public RollbackPage(MainForm shell) : base(shell)
        {
            _backup = new BackupCard(shell);
            Scroll.Content.Controls.Add(_backup);
            Scroll.Content.Controls.Add(_log);
            Scroll.Content.Controls.Add(_honesty);
            HookResize();
        }

        public override void ActivateHeader(HeaderBar header) { header.SetActions(); }

        private static string MakeStamp()
        {
            AppLog.EnsureLoaded();
            if (AppLog.Entries.Count == 0) return "0";
            LogEntry e = AppLog.Entries[0];
            return AppLog.Entries.Count + "|" + e.Time + "|" + e.Message;
        }

        protected override void LayoutPage()
        {
            int W = Scroll.ContentWidth;
            int inner = W - 56;
            if (inner < 420) return;
            int x = 28, y = 14;
            int h1 = 376, h2 = 252;
            if (inner >= 880)
            {
                int rightW = 306, gap = 16;
                int leftW = inner - rightW - gap;
                _backup.SetBounds(x, y, leftW, h1);
                _log.SetBounds(x + leftW + gap, y, rightW, h1);
                _honesty.SetBounds(x, y + h1 + 14, inner, h2);
                Scroll.SetContentHeight(y + h1 + 14 + h2 + 14);
            }
            else
            {
                _backup.SetBounds(x, y, inner, h1);
                _log.SetBounds(x, y + h1 + 14, inner, h1);
                _honesty.SetBounds(x, y + (h1 + 14) * 2, inner, h2);
                Scroll.SetContentHeight(y + (h1 + 14) * 2 + h2 + 14);
            }
        }

        public override void RefreshState()
        {
            BackupManager.EnsureLoaded();
            AppLog.EnsureLoaded();
            _backup.RefreshView();
            _log.Invalidate();
            _stamp = MakeStamp();
            _count = BackupManager.Count;
            _admin = SystemInfo.IsAdmin;
        }

        public override void OnUiTick()
        {
            string s = MakeStamp();
            if (!string.Equals(s, _stamp, StringComparison.Ordinal)) { _stamp = s; _log.Invalidate(); }
            if (_count != BackupManager.Count || _admin != SystemInfo.IsAdmin)
            {
                _count = BackupManager.Count; _admin = SystemInfo.IsAdmin;
                _backup.RefreshView();
            }
        }
    }
}
