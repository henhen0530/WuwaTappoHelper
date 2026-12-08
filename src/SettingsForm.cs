using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Windows.Forms;

namespace TappoHelper
{
    /// <summary>
    /// Settings window styled after the official Wuwa Tappo panel:
    /// warm brown sidebar with amber nav pills, cream content panel with cloud edge,
    /// big rounded card and amber buttons.
    /// </summary>
    internal sealed class SettingsForm : Form
    {
        private const int W = 920;
        private const int H = 640;
        private const int SidebarW = 224;

        private static readonly Rectangle ContentRect = new Rectangle(248, 24, 648, 592);
        private static readonly Rectangle CardRect = new Rectangle(276, 128, 592, 348);
        private static readonly Rectangle CloseRect = new Rectangle(840, 40, 40, 40);
        private static readonly Rectangle SaveRect = new Rectangle(20, 498, 184, 46);
        private static readonly Rectangle CancelRect = new Rectangle(20, 554, 184, 34);

        private static readonly string[] NavTitles = new string[] { "F15 连按", "Tappo 连接", "通用设置" };
        private static readonly string[] PageTitles = new string[] { "F15 自动连按", "Tappo 连接", "通用设置" };
        private static readonly string[] PageSubs = new string[]
        {
            "模拟键盘输入，让桌宠持续累计字符数",
            "程序路径、调试端口与连接状态",
            "开机自启、配置文件与版本信息"
        };
        private static readonly string[] CardTitles = new string[] { "连按设置", "连接设置", "启动与信息" };

        private readonly AppConfig _config;
        private readonly TappoManager _tappo;

        private int _activePage;
        private int _hoverNav = -1;
        private bool _hoverSave;
        private bool _hoverCancel;
        private bool _hoverClose;
        private Rectangle[] _navRects;
        private bool _busy;

        private ToggleSwitch _f15Toggle;
        private Stepper _speedStepper;
        private PillButton[] _speedPills;
        private ToggleSwitch _pauseToggle;

        private RoundedTextBox _pathBox;
        private RoundedTextBox _portBox;
        private RoundedButton _browseButton;
        private RoundedButton _fixButton;
        private RoundedButton _restoreButton;
        private ToggleSwitch _autoStartToggle;
        private ToggleSwitch _synthToggle;
        private PillButton _themeTappoPill;
        private PillButton _themePhrolovaPill;

        private string _patchText = "补丁状态：检查中...";
        private Color _patchColor = Theme.BrownSub;
        private string _connText = "连接状态：检查中...";
        private Color _connColor = Theme.BrownSub;
        private string _detectedExe = "";

        public SettingsForm(AppConfig config, TappoManager tappo)
        {
            _config = config;
            _tappo = tappo;
            Theme.SetTheme(config.ui_theme);
            _patchColor = Theme.BrownSub;
            _connColor = Theme.BrownSub;
            BuildWindow();
            BuildControls();
            LoadValues();
            SetPage(0);
        }

        // ---------------- window ----------------

        private void BuildWindow()
        {
            Text = "鸣潮桌宠助手 - 设置";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            ShowInTaskbar = false;
            TopMost = false;
            BackColor = Theme.WindowBg;
            KeyPreview = true;
            DoubleBuffered = true;
            AutoScaleMode = AutoScaleMode.None;
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);

            KeyDown += OnFormKeyDown;
            MouseMove += OnFormMouseMove;
            MouseDown += OnFormMouseDown;
            MouseLeave += delegate
            {
                if (_hoverNav != -1 || _hoverSave || _hoverCancel || _hoverClose)
                {
                    _hoverNav = -1;
                    _hoverSave = _hoverCancel = _hoverClose = false;
                    Cursor = Cursors.Default;
                    Invalidate();
                }
            };
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            NativeMethods.TryRoundCorners(Handle);
            NativeMethods.RemoveWindowBorder(Handle);
            if (Environment.OSVersion.Version.Build < 22000) ApplyWindowRegion();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            ApplyWindowRegion();
        }

        private void ApplyWindowRegion()
        {
            // Windows 11：交给 DWM 圆角（平滑无锯齿）；旧系统才用 Region 兜底
            if (Environment.OSVersion.Version.Build >= 22000) return;
            if (Width <= 0 || Height <= 0) return;
            using (GraphicsPath path = Theme.Rounded(new Rectangle(0, 0, Width, Height), 22))
            {
                Region old = Region;
                Region = new Region(path);
                if (old != null) old.Dispose();
            }
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            NativeMethods.ForceForeground(Handle);
            Activate();
            BringToFront();
            try
            {
                _pathBox.InnerTextBox.Select(0, 0);
                _portBox.InnerTextBox.Select(0, 0);
            }
            catch { }
            ActiveControl = null;
            BeginInvoke((MethodInvoker)delegate { RefreshStatus(); });
        }

        // ---------------- painting ----------------

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            using (SolidBrush bg = new SolidBrush(Theme.Cream))
                g.FillRectangle(bg, ClientRectangle);

            // ---- sidebar ----
            Rectangle sidebar = new Rectangle(0, 0, SidebarW + 2, H);
            using (LinearGradientBrush sb = Theme.Gradient(sidebar, Theme.SidebarTop, Theme.SidebarBottom))
                g.FillRectangle(sb, sidebar);

            Region oldClip = g.Clip;
            g.SetClip(new Rectangle(0, 0, SidebarW + 2, H));
            using (SolidBrush hill = new SolidBrush(Theme.SidebarHill))
            {
                g.FillEllipse(hill, -80, H - 130, 230, 180);
                g.FillEllipse(hill, 70, H - 180, 240, 230);
            }
            using (SolidBrush hillLight = new SolidBrush(Theme.SidebarHillGlow))
            {
                g.FillEllipse(hillLight, -40, H - 210, 190, 150);
            }
            g.Clip = oldClip;
            if (Theme.IsPhrolova)
            {
                // 弗洛洛主题侧栏：彼岸花水印 + 低透明度五线谱/音符（她的“音乐连接生死”意象）
                Theme.DrawLily(g, new RectangleF(-18, H - 205, 200, 200), Theme.LilyColor, 30);
                Theme.DrawMusicStaff(g, new Rectangle(18, H - 305, SidebarW - 44, 74), Theme.LilyColor, 34);
                Theme.DrawSparkle(g, 28, 108, 3.2f, Color.FromArgb(120, 226, 75, 101));
                Theme.DrawSparkle(g, 196, 132, 2.2f, Color.FromArgb(90, 226, 75, 101));
            }

            // ---- content panel with soft scalloped edge ----
            using (SolidBrush panelBrush = new SolidBrush(Theme.Panel))
            using (GraphicsPath path = Theme.Rounded(ContentRect, 28))
                g.FillPath(panelBrush, path);
            if (Theme.IsPhrolova)
            {
                // 彼岸花水印 + 细茎
                using (GraphicsPath clip = Theme.Rounded(ContentRect, 28))
                {
                    Region wmClip = g.Clip;
                    g.SetClip(clip, CombineMode.Intersect);
                    Theme.DrawLily(g, new RectangleF(ContentRect.Right - 250, ContentRect.Bottom - 250, 300, 300), Theme.LilyColor, 22);
                    using (SolidBrush stem = new SolidBrush(Color.FromArgb(26, 226, 75, 101)))
                    {
                        g.FillRectangle(stem, ContentRect.Left + 18, ContentRect.Top + 80, 2, ContentRect.Height - 120);
                        g.FillRectangle(stem, ContentRect.Right - 20, ContentRect.Top + 60, 2, ContentRect.Height - 140);
                    }
                    g.Clip = wmClip;
                }
                // 哥特荆棘边
                Theme.DrawThornEdge(g, ContentRect, Theme.Panel, 64);
            }
            else
            {
                // 云朵波浪边
                Theme.DrawCloudEdge(g, ContentRect, Theme.Panel, 31);
                using (SolidBrush panelBrush2 = new SolidBrush(Theme.Panel))
                {
                    for (int x = ContentRect.Left + 34; x < ContentRect.Right - 34; x += 62)
                        g.FillEllipse(panelBrush2, x - 31, ContentRect.Top - 17, 62, 62);
                    for (int y = ContentRect.Top + 62; y < ContentRect.Bottom - 40; y += 58)
                        g.FillEllipse(panelBrush2, ContentRect.Left - 22, y - 29, 58, 58);
                    using (GraphicsPath path = Theme.Rounded(ContentRect, 28))
                        g.FillPath(panelBrush2, path);
                }
            }
            using (GraphicsPath border = Theme.Rounded(ContentRect, 28))
            using (Pen pen = new Pen(Theme.PanelBorder))
                g.DrawPath(pen, border);


            // ---- inner card ----
            using (SolidBrush cardBrush = new SolidBrush(Theme.Card))
                Theme.FillRounded(g, CardRect, 22, cardBrush);
            using (Pen cardPen = new Pen(Theme.CardBorder))
                Theme.DrawRounded(g, CardRect, 22, cardPen);

            g.SmoothingMode = old;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            DrawSidebar(g);
            DrawContent(g);

            g.SmoothingMode = old;
        }

        private void DrawSidebar(Graphics g)
        {
            // logo
            Theme.DrawBrandBadge(g, new Rectangle(22, 24, 52, 52));
            if (Theme.IsPhrolova)
            {
                TextRenderer.DrawText(g, "Wuwa", Theme.FontLogoSmall, new Rectangle(84, 18, 120, 22),
                    Theme.BrandSmall, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "Phrolova", Theme.FontLogoBig, new Rectangle(82, 36, 150, 38),
                    Theme.BrandBig, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "彼岸花 · 暗夜序曲", Theme.FontSubtitle, new Rectangle(85, 76, 150, 18),
                    Theme.BrandSub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else
            {
                TextRenderer.DrawText(g, "Wuwa", Theme.FontLogoSmall, new Rectangle(84, 18, 120, 22),
                    Theme.BrandSmall, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "Tappo", Theme.FontLogoBig, new Rectangle(82, 36, 130, 38),
                    Theme.BrandBig, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, "桌宠助手", Theme.FontSubtitle, new Rectangle(85, 76, 120, 18),
                    Theme.BrandSub, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            // nav pills
            for (int i = 0; i < _navRects.Length; i++)
            {
                Rectangle rect = _navRects[i];
                bool active = i == _activePage;
                bool hover = i == _hoverNav;
                if (active)
                {
                    Rectangle shadow = new Rectangle(rect.X, rect.Y + 3, rect.Width, rect.Height);
                    using (GraphicsPath sp = Theme.Rounded(shadow, 15))
                    using (SolidBrush sc = new SolidBrush(Theme.NavShadow))
                        g.FillPath(sc, sp);
                    using (GraphicsPath path = Theme.Rounded(rect, 15))
                    using (LinearGradientBrush br = Theme.Gradient(rect, Theme.AmberLight, Theme.Amber))
                        g.FillPath(br, path);
                }
                else if (hover)
                {
                    using (GraphicsPath path = Theme.Rounded(rect, 15))
                    using (SolidBrush br = new SolidBrush(Theme.SidebarHover))
                        g.FillPath(br, path);
                }

                Color iconColor = active ? Theme.Brown : Theme.CreamSub;
                Color textColor = active ? Theme.Brown : Theme.CreamText;
                Theme.DrawNavIcon(g, new Rectangle(rect.X + 20, rect.Y + (rect.Height - 22) / 2, 22, 22), i, iconColor);
                TextRenderer.DrawText(g, NavTitles[i], active ? Theme.FontButton : Theme.FontBody,
                    new Rectangle(rect.X + 56, rect.Y, rect.Width - 70, rect.Height), textColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            // save button
            if (_hoverSave)
            {
                Rectangle glow = new Rectangle(SaveRect.X, SaveRect.Y + 3, SaveRect.Width, SaveRect.Height);
                using (GraphicsPath gp = Theme.Rounded(glow, 15))
                using (SolidBrush gb = new SolidBrush(Theme.ButtonGlow))
                    g.FillPath(gb, gp);
            }
            using (GraphicsPath path = Theme.Rounded(SaveRect, 15))
            using (LinearGradientBrush br = Theme.Gradient(SaveRect,
                _hoverSave ? Theme.AmberLight : Theme.Amber,
                _hoverSave ? Theme.Amber : Theme.ButtonFaceBottom))
                g.FillPath(br, path);
            using (GraphicsPath path = Theme.Rounded(SaveRect, 15))
            using (Pen pen = new Pen(Theme.ButtonEdge))
                g.DrawPath(pen, path);
            TextRenderer.DrawText(g, "保存", Theme.FontButton, SaveRect, Theme.Brown,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // cancel
            if (_hoverCancel)
            {
                using (GraphicsPath path = Theme.Rounded(CancelRect, 12))
                using (SolidBrush br = new SolidBrush(Theme.SidebarHover))
                    g.FillPath(br, path);
            }
            TextRenderer.DrawText(g, "取消", Theme.FontBody, CancelRect, _hoverCancel ? Theme.CreamText : Theme.CreamSub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // version
            TextRenderer.DrawText(g, "v" + VersionText(), Theme.FontSmall,
                new Rectangle(20, H - 26, 184, 18), Theme.VersionText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawContent(Graphics g)
        {
            // page title
            TextRenderer.DrawText(g, PageTitles[_activePage], Theme.FontPageTitle,
                new Rectangle(ContentRect.Left + 36, 44, 430, 32), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, PageSubs[_activePage], Theme.FontSubtitle,
                new Rectangle(ContentRect.Left + 36, 76, 470, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // decorative ornaments in the title area
            if (Theme.IsPhrolova)
            {
                Theme.DrawLily(g, new RectangleF(ContentRect.Right - 168, 30, 66, 66), Theme.LilyColor, 70);
                Theme.DrawSparkle(g, ContentRect.Right - 120, 58, 5, Theme.Sparkle);
                Theme.DrawSparkle(g, ContentRect.Right - 96, 76, 3.2f, Theme.Sparkle);
            }
            else
            {
                Theme.DrawSparkle(g, ContentRect.Right - 120, 58, 5, Theme.Sparkle);
                Theme.DrawSparkle(g, ContentRect.Right - 96, 76, 3.2f, Theme.Sparkle);
            }

            // close button (rounded square with themed X)
            using (GraphicsPath path = Theme.Rounded(CloseRect, 12))
            using (SolidBrush br = new SolidBrush(_hoverClose ? Theme.CloseHover : Theme.CloseFill))
                g.FillPath(br, path);
            using (Pen pen = new Pen(Theme.CloseGlyph, 2.2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                int pad = 13;
                g.DrawLine(pen, CloseRect.Left + pad, CloseRect.Top + pad, CloseRect.Right - pad, CloseRect.Bottom - pad);
                g.DrawLine(pen, CloseRect.Right - pad, CloseRect.Top + pad, CloseRect.Left + pad, CloseRect.Bottom - pad);
            }

            // card title
            TextRenderer.DrawText(g, CardTitles[_activePage], Theme.FontCardTitle,
                new Rectangle(CardRect.Left + 32, CardRect.Top + 22, 320, 28), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            switch (_activePage)
            {
                case 0: DrawF15Page(g); break;
                case 1: DrawConnPage(g); break;
                default: DrawGeneralPage(g); break;
            }

            DrawFooterTip(g);
        }

        private void DrawFooterTip(Graphics g)
        {
            Rectangle tip = new Rectangle(CardRect.Left, CardRect.Bottom + 26, CardRect.Width, 58);
            using (GraphicsPath path = Theme.Rounded(tip, 16))
            using (SolidBrush br = new SolidBrush(Theme.FooterTipBg))
                g.FillPath(br, path);
            using (GraphicsPath path = Theme.Rounded(tip, 16))
            using (Pen pen = new Pen(Theme.FooterTipBorder))
                g.DrawPath(pen, path);

            Theme.DrawBrandBadge(g, new Rectangle(tip.Left + 18, tip.Top + 13, 32, 32));
            if (Theme.IsPhrolova)
                Theme.DrawLily(g, new RectangleF(tip.Right - 58, tip.Top + 6, 48, 48), Theme.LilyColor, 60);
            TextRenderer.DrawText(g, "助手常驻托盘即可自动工作", Theme.FontBody,
                new Rectangle(tip.Left + 64, tip.Top + 8, 480, 22), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "F15 持续累计字符数 · 宝箱到期自动点击领取", Theme.FontSmall,
                new Rectangle(tip.Left + 64, tip.Top + 30, 480, 20), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawF15Page(Graphics g)
        {
            int left = CardRect.Left + 32;
            int top = CardRect.Top;
            TextRenderer.DrawText(g, "模拟按下 F15，让桌宠持续累计字符数，不影响你正常打字",
                Theme.FontBody, new Rectangle(left, top + 62, 520, 24), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "点击速度", Theme.FontBody, new Rectangle(left, top + 118, 90, 28), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "次/秒", Theme.FontBody, new Rectangle(left + 312, top + 118, 46, 28), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            int speed = (int)_speedStepper.Value;
            int ms = (int)Math.Round(1000.0 / Math.Max(1, speed));
            string speedLine = string.Format(CultureInfo.InvariantCulture, "≈ {0} ms/次（最高 100 次/秒）", ms);
            TextRenderer.DrawText(g, speedLine, Theme.FontSmall, new Rectangle(left + 368, top + 120, 230, 24), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            Rectangle stat = new Rectangle(left, top + 228, 528, 38);
            using (GraphicsPath sp = Theme.Rounded(stat, 12))
            using (SolidBrush sb = new SolidBrush(Theme.StatBg))
                g.FillPath(sb, sp);
            using (Pen spen = new Pen(Theme.StatBorder))
            using (GraphicsPath sp2 = Theme.Rounded(stat, 12))
                g.DrawPath(spen, sp2);
            int hourly = speed * 3600;
            int needMinutes = Math.Max(1, (int)Math.Ceiling(1000.0 / Math.Max(1, speed) / 60.0));
            string statLine = string.Format(CultureInfo.InvariantCulture,
                "按当前速度：每小时约 +{0:N0} 字符，攒够 1000 字符约需 {1} 分钟", hourly, needMinutes);
            TextRenderer.DrawText(g, statLine, Theme.FontSmall,
                new Rectangle(stat.Left + 16, stat.Top, stat.Width - 28, stat.Height), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "安全连按：键鼠活动时自动降速（建议开启）",
                Theme.FontBody, new Rectangle(left, top + 278, 440, 30), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "提示：F15 是键盘保留功能键，正常打字和游戏都不会响应它；速度越高字符数涨得越快。",
                Theme.FontSmall, new Rectangle(left, top + 316, 540, 22), Theme.HintText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawConnPage(Graphics g)
        {
            int left = CardRect.Left + 32;
            int top = CardRect.Top;

            TextRenderer.DrawText(g, "程序路径", Theme.FontBody, new Rectangle(left, top + 66, 80, 26), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "调试端口", Theme.FontBody, new Rectangle(left, top + 122, 80, 26), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "修改端口会重新打补丁并重启 Tappo", Theme.FontSmall,
                new Rectangle(left + 258, top + 122, 300, 26), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            DrawStatusLine(g, new Point(left, top + 182), _patchText, _patchColor);
            DrawStatusLine(g, new Point(left, top + 210), _connText, _connColor);

            TextRenderer.DrawText(g, "连接异常时点「修复 / 重启连接」，会自动重启 Tappo 并重连。",
                Theme.FontSmall, new Rectangle(left, top + 246, 540, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private void DrawGeneralPage(Graphics g)
        {
            int left = CardRect.Left + 32;
            int top = CardRect.Top;
            TextRenderer.DrawText(g, "开机自动启动（管理员计划任务）", Theme.FontBody,
                new Rectangle(left, top + 54, 360, 26), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "登录 Windows 后自动在托盘启动本助手；会创建计划任务，需要管理员权限。",
                Theme.FontSmall, new Rectangle(left, top + 82, 540, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "自动合成（十合一）", Theme.FontBody,
                new Rectangle(left, top + 120, 260, 26), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "每次领取宝箱成功后检测：10 个相同稀有度、同品类收集物自动合成 1 个更高一级的",
                Theme.FontSmall, new Rectangle(left, top + 148, 540, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            TextRenderer.DrawText(g, "界面风格", Theme.FontBody,
                new Rectangle(left, top + 186, 120, 26), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "随时切换，功能不变", Theme.FontSmall,
                new Rectangle(left + 92, top + 188, 180, 24), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            string exe = string.IsNullOrEmpty(_detectedExe) ? "（未检测到）" : _detectedExe;
            TextRenderer.DrawText(g, "版本：" + VersionText(), Theme.FontSmall,
                new Rectangle(left, top + 242, 540, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "Tappo 路径：" + exe, Theme.FontSmall,
                new Rectangle(left, top + 266, 540, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, "配置文件：" + _config.ConfigPath, Theme.FontSmall,
                new Rectangle(left, top + 290, 522, 22), Theme.BrownSub,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);

            TextRenderer.DrawText(g, "本工具是第三方本地自动化工具，与库洛游戏官方无关，请自行评估使用风险。",
                Theme.FontSmall, new Rectangle(left, top + 318, 540, 22), Theme.HintText,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        private static void DrawStatusLine(Graphics g, Point origin, string text, Color dotColor)
        {
            using (SolidBrush br = new SolidBrush(dotColor))
                g.FillEllipse(br, origin.X, origin.Y + 6, 10, 10);
            TextRenderer.DrawText(g, text, Theme.FontSmall,
                new Rectangle(origin.X + 20, origin.Y, 520, 24), Theme.Brown,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }

        private static string VersionText()
        {
            string version = Application.ProductVersion;
            int cut = version.LastIndexOf(".0", StringComparison.Ordinal);
            if (cut > 0) version = version.Substring(0, cut);
            return version;
        }

        // ---------------- controls ----------------

        private void BuildControls()
        {
            _navRects = new Rectangle[NavTitles.Length];
            for (int i = 0; i < _navRects.Length; i++)
                _navRects[i] = new Rectangle(20, 120 + i * 58, 184, 46);

            // page 0: F15
            _f15Toggle = new ToggleSwitch();
            _f15Toggle.AccessibleName = "启用 F15 自动连按";
            _f15Toggle.Bounds = new Rectangle(782, 150, 54, 30);
            Controls.Add(_f15Toggle);

            _speedStepper = new Stepper();
            _speedStepper.AccessibleName = "点击速度（次每秒）";
            _speedStepper.Bounds = new Rectangle(426, 236, 150, 40);
            _speedStepper.Minimum = 1;
            _speedStepper.Maximum = 100;
            _speedStepper.Step = 1;
            _speedStepper.ValueChanged += delegate { UpdateSpeedPills(); Invalidate(); };
            Controls.Add(_speedStepper);

            int[] presets = new int[] { 1, 2, 5, 10, 20, 50, 100 };
            _speedPills = new PillButton[presets.Length];
            for (int i = 0; i < presets.Length; i++)
            {
                int speed = presets[i];
                PillButton pill = new PillButton();
                pill.Text = speed.ToString(CultureInfo.InvariantCulture);
                pill.Bounds = new Rectangle(308 + i * 76, 308, 64, 36);
                pill.Click += delegate { _speedStepper.Value = speed; };
                _speedPills[i] = pill;
                Controls.Add(pill);
            }

            _pauseToggle = new ToggleSwitch();
            _pauseToggle.AccessibleName = "安全连按（键鼠活动时自动降速）";
            _pauseToggle.Bounds = new Rectangle(782, 400, 54, 30);
            Controls.Add(_pauseToggle);

            // page 1: connection
            _pathBox = new RoundedTextBox();
            _pathBox.Bounds = new Rectangle(396, 188, 330, 40);
            _pathBox.InnerTextBox.AccessibleName = "Tappo 程序路径";
            Controls.Add(_pathBox);

            _browseButton = new RoundedButton();
            _browseButton.Text = "浏览";
            _browseButton.Primary = false;
            _browseButton.Bounds = new Rectangle(742, 188, 116, 40);
            _browseButton.Click += delegate { BrowseExe(); };
            Controls.Add(_browseButton);

            _portBox = new RoundedTextBox();
            _portBox.Bounds = new Rectangle(396, 244, 130, 40);
            _portBox.InnerTextBox.AccessibleName = "调试端口";
            Controls.Add(_portBox);

            _fixButton = new RoundedButton();
            _fixButton.Text = "修复 / 重启连接";
            _fixButton.Primary = true;
            _fixButton.Bounds = new Rectangle(308, 404, 176, 44);
            _fixButton.Click += delegate { FixConnection(); };
            Controls.Add(_fixButton);

            _restoreButton = new RoundedButton();
            _restoreButton.Text = "还原 Tappo 原文件";
            _restoreButton.Primary = false;
            _restoreButton.Bounds = new Rectangle(500, 404, 190, 44);
            _restoreButton.Click += delegate { RestoreTappo(); };
            Controls.Add(_restoreButton);

            // page 3: general
            _autoStartToggle = new ToggleSwitch();
            _autoStartToggle.AccessibleName = "开机自动启动本助手";
            _autoStartToggle.Bounds = new Rectangle(782, 186, 54, 30);
            Controls.Add(_autoStartToggle);

            _synthToggle = new ToggleSwitch();
            _synthToggle.AccessibleName = "自动合成（十合一）";
            _synthToggle.Bounds = new Rectangle(782, 250, 54, 30);
            Controls.Add(_synthToggle);

            // page 2: UI theme switch (旧版 Tappo / 新版 弗洛洛)
            _themeTappoPill = new PillButton();
            _themeTappoPill.Text = "旧版 · 暖棕";
            _themeTappoPill.Bounds = new Rectangle(592, 308, 112, 36);
            _themeTappoPill.Click += delegate { PreviewTheme(UiTheme.Tappo); };
            Controls.Add(_themeTappoPill);

            _themePhrolovaPill = new PillButton();
            _themePhrolovaPill.Text = "新版 · 彼岸花";
            _themePhrolovaPill.Bounds = new Rectangle(712, 308, 128, 36);
            _themePhrolovaPill.Click += delegate { PreviewTheme(UiTheme.Phrolova); };
            Controls.Add(_themePhrolovaPill);
        }

        private void SetPage(int page)
        {
            _activePage = page;
            bool p0 = page == 0, p1 = page == 1, p2 = page == 2;
            _f15Toggle.Visible = p0;
            _speedStepper.Visible = p0;
            _pauseToggle.Visible = p0;
            foreach (PillButton pill in _speedPills) pill.Visible = p0;
            _pathBox.Visible = p1;
            _portBox.Visible = p1;
            _browseButton.Visible = p1;
            _fixButton.Visible = p1;
            _restoreButton.Visible = p1;
            _autoStartToggle.Visible = p2;
            if (_synthToggle != null) _synthToggle.Visible = p2;
            if (_themeTappoPill != null) _themeTappoPill.Visible = p2;
            if (_themePhrolovaPill != null) _themePhrolovaPill.Visible = p2;
            ActiveControl = null;
            if (page == 1) RefreshStatus();
            Invalidate();
        }

        // ---------------- data ----------------

        private void LoadValues()
        {
            _f15Toggle.Checked = _config.f15_enabled;
            int speed = (int)Math.Round(1000.0 / Math.Max(10, _config.f15_interval_ms));
            if (speed < 1) speed = 1;
            if (speed > 100) speed = 100;
            _speedStepper.SetValueSilent(speed);
            UpdateSpeedPills();


            _pauseToggle.Checked = _config.pause_while_typing;
            string storedPath = _config.tappo_exe_path ?? "";
            if (storedPath.Length > 0 && !File.Exists(storedPath)) storedPath = "";
            if (storedPath.Length == 0) storedPath = _tappo.ResolveExePath() ?? "";
            _pathBox.Text = storedPath;
            _portBox.Text = _config.debug_port.ToString(CultureInfo.InvariantCulture);

            try { _autoStartToggle.Checked = AutostartManager.IsEnabled(); }
            catch { _autoStartToggle.Checked = _config.autostart; }
            _synthToggle.Checked = _config.auto_synthesize_enabled;
            UpdateThemePills();
        }

        private void UpdateSpeedPills()
        {
            int speed = (int)_speedStepper.Value;
            foreach (PillButton pill in _speedPills)
            {
                int pillSpeed;
                if (int.TryParse(pill.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out pillSpeed))
                    pill.Selected = (pillSpeed == speed);
            }
        }

        private int GetSpeedIntervalMs()
        {
            int speed = (int)_speedStepper.Value;
            if (speed < 1) speed = 1;
            if (speed > 100) speed = 100;
            int ms = (int)Math.Round(1000.0 / speed);
            if (ms < 10) ms = 10;
            if (ms > 1000) ms = 1000;
            return ms;
        }

        private void ApplyToConfig()
        {
            _config.f15_enabled = _f15Toggle.Checked;
            _config.f15_interval_ms = GetSpeedIntervalMs();
            _config.pause_while_typing = _pauseToggle.Checked;

            _config.tappo_exe_path = _pathBox.Text.Trim();
            int port;
            if (int.TryParse(_portBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port))
                _config.debug_port = port;
            _config.autostart = _autoStartToggle.Checked;
            _config.auto_synthesize_enabled = _synthToggle.Checked;
            _config.ui_theme = Theme.ThemeId;
            _config.Normalize();
        }

        private void RefreshStatus()
        {
            string exe = _pathBox.Text.Trim();
            if (string.IsNullOrEmpty(exe) || !File.Exists(exe)) exe = _tappo.ResolveExePath();
            _detectedExe = exe ?? "";
            if (string.IsNullOrEmpty(exe))
            {
                _patchText = "补丁状态：未找到 WuwaTappo.exe";
                _patchColor = Theme.Danger;
            }
            else
            {
                int patchedPort;
                PatchState state = _tappo.InspectPatch(exe, out patchedPort);
                if (state == PatchState.Patched)
                {
                    _patchText = "补丁状态：已打补丁（调试端口 " + patchedPort + "）";
                    _patchColor = Theme.Success;
                }
                else if (state == PatchState.Unpatched)
                {
                    _patchText = "补丁状态：未打补丁（启用自动领取时会提示打补丁）";
                    _patchColor = Theme.AmberDeep;
                }
                else
                {
                    _patchText = "补丁状态：无法识别的程序版本";
                    _patchColor = Theme.Danger;
                }
            }

            int port = _config.debug_port;
            int parsed;
            if (int.TryParse(_portBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out parsed)) port = parsed;
            bool connected;
            try { connected = Cdp.FindPage(port, TappoManager.MainPageUrl, null, 1200) != null; }
            catch { connected = false; }
            if (connected)
            {
                _connText = "连接状态：已连接 Tappo（调试端口 " + port + "）";
                _connColor = Theme.Success;
            }
            else
            {
                _connText = "连接状态：未连接（点「修复 / 重启连接」）";
                _connColor = Theme.BrownSub;
            }
            Invalidate();
        }

        // ---------------- actions ----------------

        private void BrowseExe()
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = "选择 WuwaTappo.exe";
                dialog.Filter = "WuwaTappo.exe|WuwaTappo.exe|可执行文件|*.exe";
                string current = _pathBox.Text.Trim();
                if (!string.IsNullOrEmpty(current))
                {
                    try { dialog.InitialDirectory = Path.GetDirectoryName(current); }
                    catch { }
                }
                if (dialog.ShowDialog(this) == DialogResult.OK)
                {
                    _pathBox.Text = dialog.FileName;
                    RefreshStatus();
                }
            }
        }

        private void FixConnection()
        {
            if (_busy) return;
            _busy = true;
            Cursor previous = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                _fixButton.Enabled = false;
                ApplyToConfig();
                _config.Save();
                string error;
                int port = _tappo.EnsureReady(out error);
                if (port > 0)
                    MessageBox.Show(this, "连接成功，调试端口 " + port + "。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    MessageBox.Show(this, "连接失败：" + error, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "操作异常：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _busy = false;
                Cursor = previous;
                _fixButton.Enabled = true;
                RefreshStatus();
            }
        }

        private void RestoreTappo()
        {
            if (_busy) return;
            if (MessageBox.Show(this,
                "将关闭 Tappo 并还原 WuwaTappo.exe 原始文件，随后重新启动 Tappo。\n\n还原后自动领取宝箱将不可用。是否继续？",
                "还原 Tappo 原文件", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            _busy = true;
            Cursor previous = Cursor;
            try
            {
                Cursor = Cursors.WaitCursor;
                ApplyToConfig();
                string error;
                if (_tappo.RestoreOriginal(out error))
                {
                    _config.Save();
                    MessageBox.Show(this, "已还原 Tappo 原文件。重新打补丁后会自动恢复宝箱领取。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show(this, "还原失败：" + error, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "操作异常：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _busy = false;
                Cursor = previous;
                RefreshStatus();
            }
        }

        private void SaveAndClose()
        {
            if (_busy) return;

            string path = _pathBox.Text.Trim();
            if (path.Length > 0 && !File.Exists(path))
            {
                MessageBox.Show(this, "Tappo 路径不存在，请重新选择。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int port;
            if (!int.TryParse(_portBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out port)
                || port < 1024 || port > 65535)
            {
                MessageBox.Show(this, "调试端口必须是 1024 ~ 65535 之间的数字。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ApplyToConfig();
                SyncAutostart();
                _config.Save();
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存失败：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SyncAutostart()
        {
            try
            {
                bool running = AutostartManager.IsEnabled();
                if (_config.autostart == running) return;
                string message;
                if (_config.autostart)
                {
                    AutostartManager.Enable(out message);
                    if (!AutostartManager.IsEnabled())
                    {
                        _config.autostart = false;
                        _autoStartToggle.Checked = false;
                        MessageBox.Show(this, message, "开机自启", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    AutostartManager.Disable(out message);
                    if (AutostartManager.IsEnabled())
                    {
                        _config.autostart = true;
                        _autoStartToggle.Checked = true;
                        MessageBox.Show(this, message, "开机自启", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warn("同步开机自启失败: " + ex.Message);
            }
        }

        private void CloseWithResult(DialogResult result)
        {
            if (_busy) return;
            DialogResult = result;
            Close();
        }

        // ---------------- theme ----------------

        private void PreviewTheme(UiTheme theme)
        {
            if (Theme.Current == theme) return;
            Theme.SetTheme(theme);
            ApplyThemeToControls();
            RefreshStatus();
            Log.Info("界面风格预览: " + (Theme.IsPhrolova ? "弗洛洛 · 彼岸花" : "Tappo · 暖棕"));
        }

        private void ApplyThemeToControls()
        {
            BackColor = Theme.WindowBg;
            if (Handle != IntPtr.Zero) NativeMethods.RemoveWindowBorder(Handle);
            foreach (Control c in Controls)
            {
                IThemeAware aware = c as IThemeAware;
                if (aware != null) aware.ApplyTheme();
            }
            UpdateThemePills();
            Invalidate(true);
        }

        private void UpdateThemePills()
        {
            if (_themeTappoPill == null || _themePhrolovaPill == null) return;
            _themeTappoPill.Selected = !Theme.IsPhrolova;
            _themePhrolovaPill.Selected = Theme.IsPhrolova;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult != DialogResult.OK)
            {
                // 取消 / 关闭时撤销主题预览
                Theme.SetTheme(_config.ui_theme);
            }
            base.OnFormClosing(e);
        }

        // ---------------- mouse / keyboard ----------------

        private void OnFormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                e.Handled = true;
                CloseWithResult(DialogResult.Cancel);
                return;
            }
            bool formFocused = ActiveControl == null;
            if (e.KeyCode == Keys.Enter)
            {
                if (formFocused)
                {
                    e.Handled = true;
                    SaveAndClose();
                }
                return;
            }
            if (!formFocused) return;
            if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Left)
            {
                e.Handled = true;
                SetPage((_activePage + NavTitles.Length - 1) % NavTitles.Length);
            }
            else if (e.KeyCode == Keys.Down || e.KeyCode == Keys.Right)
            {
                e.Handled = true;
                SetPage((_activePage + 1) % NavTitles.Length);
            }
        }

        private void OnFormMouseMove(object sender, MouseEventArgs e)
        {
            int nav = -1;
            for (int i = 0; i < _navRects.Length; i++)
            {
                if (_navRects[i].Contains(e.Location)) { nav = i; break; }
            }
            bool save = SaveRect.Contains(e.Location);
            bool cancel = CancelRect.Contains(e.Location);
            bool close = CloseRect.Contains(e.Location);
            if (nav != _hoverNav || save != _hoverSave || cancel != _hoverCancel || close != _hoverClose)
            {
                _hoverNav = nav;
                _hoverSave = save;
                _hoverCancel = cancel;
                _hoverClose = close;
                Cursor = (nav >= 0 || save || cancel || close) ? Cursors.Hand : Cursors.Default;
                Invalidate();
            }
        }

        private void OnFormMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            if (CloseRect.Contains(e.Location) || CancelRect.Contains(e.Location))
            {
                CloseWithResult(DialogResult.Cancel);
                return;
            }
            if (SaveRect.Contains(e.Location))
            {
                SaveAndClose();
                return;
            }
            for (int i = 0; i < _navRects.Length; i++)
            {
                if (_navRects[i].Contains(e.Location))
                {
                    SetPage(i);
                    return;
                }
            }
            // drag window from empty space
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(Handle, NativeMethods.WM_NCLBUTTONDOWN,
                (IntPtr)NativeMethods.HTCAPTION, IntPtr.Zero);
        }
    }
}
