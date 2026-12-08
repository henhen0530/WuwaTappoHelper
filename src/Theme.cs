using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TappoHelper
{
    internal enum UiTheme
    {
        Tappo = 0,
        Phrolova = 1
    }

    /// <summary>
    /// Palette and drawing helpers for the settings window.
    /// Two looks are supported:
    ///   Tappo    - warm brown sidebar + cream content + amber highlights (official panel style)
    ///   Phrolova - black/red gothic look inspired by Phrolova (Fractsidus): dark crimson,
    ///              pale ivory text, red spider lily / thorn decorations.
    /// </summary>
    internal static class Theme
    {
        // ---- current theme ----
        public static UiTheme Current { get; private set; }

        public static bool IsPhrolova
        {
            get { return Current == UiTheme.Phrolova; }
        }

        public static string ThemeId
        {
            get { return IsPhrolova ? "phrolova" : "tappo"; }
        }

        public static void SetTheme(string id)
        {
            SetTheme(!string.IsNullOrEmpty(id) && id.Trim().ToLowerInvariant() == "phrolova"
                ? UiTheme.Phrolova : UiTheme.Tappo);
        }

        public static void SetTheme(UiTheme theme)
        {
            Current = theme;
            if (theme == UiTheme.Phrolova)
            {
                // “彼岸花 · 暗夜序曲” — 黑红哥特配色，取自弗洛洛红黑长裙 / 银白发 / 彼岸花
                WindowBg = Color.FromArgb(255, 12, 6, 9);
                Cream = Color.FromArgb(255, 12, 6, 9);
                Panel = Color.FromArgb(255, 21, 11, 17);
                PanelBorder = Color.FromArgb(255, 58, 22, 34);
                Card = Color.FromArgb(255, 28, 15, 22);
                CardBorder = Color.FromArgb(255, 66, 32, 45);

                SidebarTop = Color.FromArgb(255, 42, 9, 20);
                SidebarBottom = Color.FromArgb(255, 18, 6, 12);
                SidebarHill = Color.FromArgb(255, 31, 10, 18);
                SidebarHover = Color.FromArgb(255, 69, 23, 42);

                Brown = Color.FromArgb(255, 242, 230, 231);
                BrownSub = Color.FromArgb(255, 198, 163, 171);
                CreamText = Color.FromArgb(255, 244, 233, 234);
                CreamSub = Color.FromArgb(255, 201, 166, 174);

                Amber = Color.FromArgb(255, 196, 31, 60);
                AmberDark = Color.FromArgb(255, 158, 20, 48);
                AmberLight = Color.FromArgb(255, 226, 75, 101);
                AmberPale = Color.FromArgb(255, 53, 18, 31);
                AmberDeep = Color.FromArgb(255, 140, 16, 40);

                FieldBg = Color.FromArgb(255, 36, 17, 25);
                FieldBorder = Color.FromArgb(255, 74, 36, 52);
                Success = Color.FromArgb(255, 111, 192, 138);
                Danger = Color.FromArgb(255, 224, 103, 127);

                CardShadow = Color.FromArgb(90, 0, 0, 0);
                ToggleOff = Color.FromArgb(255, 74, 35, 52);

                MenuBg = Color.FromArgb(255, 28, 15, 22);
                MenuBorder = Color.FromArgb(255, 74, 36, 52);
                MenuSelected = Color.FromArgb(255, 53, 18, 31);
                MenuText = Color.FromArgb(255, 242, 230, 231);
                MenuTextSelected = Color.FromArgb(255, 226, 75, 101);
                MenuSeparator = Color.FromArgb(255, 66, 32, 45);
                MenuArrow = Color.FromArgb(255, 198, 163, 171);
                MenuCheck = Color.FromArgb(255, 226, 75, 101);

                BrandSmall = Color.FromArgb(255, 217, 138, 155);
                BrandBig = Color.FromArgb(255, 244, 233, 234);
                BrandSub = Color.FromArgb(255, 198, 163, 171);
                SidebarHillGlow = Color.FromArgb(30, 226, 75, 101);
                NavShadow = Color.FromArgb(90, 0, 0, 0);

                ButtonFaceBottom = Color.FromArgb(255, 128, 15, 39);
                ButtonGlow = Color.FromArgb(70, 226, 75, 101);
                ButtonEdge = Color.FromArgb(90, 255, 220, 226);
                SecondaryBg = Color.FromArgb(255, 36, 17, 25);
                SecondaryBgHover = Color.FromArgb(255, 46, 22, 34);
                SecondaryEdge = Color.FromArgb(255, 74, 36, 52);

                ToggleTrackBorder = Color.FromArgb(140, 226, 120, 140);
                ToggleOffHover = Color.FromArgb(255, 92, 44, 64);
                ToggleKnob = Color.FromArgb(255, 244, 233, 234);
                ToggleKnobEdge = Color.FromArgb(70, 0, 0, 0);
                FocusRing = Color.FromArgb(200, 226, 75, 101);

                PillSelectedEdge = Color.FromArgb(255, 140, 16, 40);
                PillHoverBg = Color.FromArgb(255, 46, 22, 34);
                PillHoverEdge = Color.FromArgb(255, 196, 31, 60);
                PillBg = Color.FromArgb(255, 36, 17, 25);
                PillBgEdge = Color.FromArgb(255, 74, 36, 52);

                Sparkle = Color.FromArgb(150, 226, 75, 101);
                StatBg = Color.FromArgb(255, 41, 18, 32);
                StatBorder = Color.FromArgb(255, 74, 36, 52);
                HintText = Color.FromArgb(255, 185, 138, 149);
                CloseFill = Color.FromArgb(255, 58, 10, 22);
                CloseHover = Color.FromArgb(255, 92, 15, 34);
                CloseGlyph = Color.FromArgb(255, 226, 75, 101);
                FooterTipBg = Color.FromArgb(255, 36, 16, 25);
                FooterTipBorder = Color.FromArgb(255, 66, 32, 45);
                VersionText = Color.FromArgb(170, 198, 163, 171);
                LilyColor = Color.FromArgb(255, 226, 45, 70);
            }
            else
            {
                // “暖棕 · 奶油” — 官方 Tappo 面板配色
                WindowBg = Color.FromArgb(255, 247, 237, 220);
                Cream = Color.FromArgb(255, 251, 241, 222);
                Panel = Color.FromArgb(255, 255, 249, 236);
                PanelBorder = Color.FromArgb(255, 232, 214, 178);
                Card = Color.FromArgb(255, 255, 246, 228);
                CardBorder = Color.FromArgb(255, 232, 212, 174);

                SidebarTop = Color.FromArgb(255, 140, 92, 52);
                SidebarBottom = Color.FromArgb(255, 104, 62, 31);
                SidebarHill = Color.FromArgb(255, 88, 50, 23);
                SidebarHover = Color.FromArgb(60, 255, 226, 180);

                Brown = Color.FromArgb(255, 107, 68, 35);
                BrownSub = Color.FromArgb(255, 151, 114, 75);
                CreamText = Color.FromArgb(255, 255, 243, 218);
                CreamSub = Color.FromArgb(255, 233, 207, 168);

                Amber = Color.FromArgb(255, 240, 184, 92);
                AmberDark = Color.FromArgb(255, 225, 154, 51);
                AmberLight = Color.FromArgb(255, 255, 217, 142);
                AmberPale = Color.FromArgb(255, 250, 233, 197);
                AmberDeep = Color.FromArgb(255, 196, 128, 40);

                FieldBg = Color.FromArgb(255, 255, 253, 244);
                FieldBorder = Color.FromArgb(255, 220, 196, 156);
                Success = Color.FromArgb(255, 94, 155, 98);
                Danger = Color.FromArgb(255, 194, 91, 74);

                CardShadow = Color.FromArgb(40, 120, 80, 40);
                ToggleOff = Color.FromArgb(255, 226, 210, 178);

                MenuBg = Color.FromArgb(255, 255, 249, 236);
                MenuBorder = Color.FromArgb(255, 224, 203, 159);
                MenuSelected = Color.FromArgb(255, 250, 231, 188);
                MenuText = Color.FromArgb(255, 107, 68, 35);
                MenuTextSelected = Color.FromArgb(255, 158, 100, 30);
                MenuSeparator = Color.FromArgb(255, 236, 220, 188);
                MenuArrow = Color.FromArgb(255, 190, 140, 70);
                MenuCheck = Color.FromArgb(255, 196, 128, 40);

                BrandSmall = Color.FromArgb(255, 255, 228, 180);
                BrandBig = Color.FromArgb(255, 255, 243, 218);
                BrandSub = Color.FromArgb(255, 242, 201, 140);
                SidebarHillGlow = Color.FromArgb(28, 255, 230, 180);
                NavShadow = Color.FromArgb(50, 60, 34, 14);

                ButtonFaceBottom = Color.FromArgb(255, 231, 168, 66);
                ButtonGlow = Color.FromArgb(60, 255, 210, 140);
                ButtonEdge = Color.FromArgb(90, 255, 255, 255);
                SecondaryBg = Color.FromArgb(255, 251, 238, 208);
                SecondaryBgHover = Color.FromArgb(255, 252, 231, 190);
                SecondaryEdge = Color.FromArgb(255, 235, 214, 172);

                ToggleTrackBorder = Color.FromArgb(70, 120, 80, 40);
                ToggleOffHover = Color.FromArgb(255, 216, 200, 168);
                ToggleKnob = Color.FromArgb(255, 255, 252, 240);
                ToggleKnobEdge = Color.FromArgb(60, 120, 80, 40);
                FocusRing = Color.FromArgb(200, 196, 128, 40);

                PillSelectedEdge = Color.FromArgb(255, 196, 128, 40);
                PillHoverBg = Color.FromArgb(255, 253, 238, 205);
                PillHoverEdge = Color.FromArgb(255, 240, 184, 92);
                PillBg = Color.FromArgb(255, 255, 253, 244);
                PillBgEdge = Color.FromArgb(255, 232, 212, 174);

                Sparkle = Color.FromArgb(150, 240, 190, 110);
                StatBg = Color.FromArgb(255, 250, 235, 199);
                StatBorder = Color.FromArgb(255, 236, 214, 172);
                HintText = Color.FromArgb(255, 173, 120, 62);
                CloseFill = Color.FromArgb(255, 106, 61, 28);
                CloseHover = Color.FromArgb(255, 128, 78, 40);
                CloseGlyph = Color.FromArgb(255, 244, 196, 116);
                FooterTipBg = Color.FromArgb(255, 249, 233, 196);
                FooterTipBorder = Color.FromArgb(255, 235, 214, 172);
                VersionText = Color.FromArgb(170, 233, 207, 168);
                LilyColor = Color.FromArgb(255, 196, 44, 62);
            }
        }

        // ---- palette fields (mutable: switched by SetTheme) ----
        public static Color WindowBg;
        public static Color Cream;
        public static Color Panel;
        public static Color PanelBorder;
        public static Color Card;
        public static Color CardBorder;

        public static Color SidebarTop;
        public static Color SidebarBottom;
        public static Color SidebarHill;
        public static Color SidebarHover;
        public static Color SidebarHillGlow;

        public static Color Brown;
        public static Color BrownSub;
        public static Color CreamText;
        public static Color CreamSub;

        public static Color Amber;
        public static Color AmberDark;
        public static Color AmberLight;
        public static Color AmberPale;
        public static Color AmberDeep;

        public static Color FieldBg;
        public static Color FieldBorder;
        public static Color Success;
        public static Color Danger;

        public static Color CardShadow;
        public static Color ToggleOff;

        // menu
        public static Color MenuBg;
        public static Color MenuBorder;
        public static Color MenuSelected;
        public static Color MenuText;
        public static Color MenuTextSelected;
        public static Color MenuSeparator;
        public static Color MenuArrow;
        public static Color MenuCheck;

        // themed pieces used by controls / settings painting
        public static Color BrandSmall;
        public static Color BrandBig;
        public static Color BrandSub;
        public static Color NavShadow;
        public static Color ButtonFaceBottom;
        public static Color ButtonGlow;
        public static Color ButtonEdge;
        public static Color SecondaryBg;
        public static Color SecondaryBgHover;
        public static Color SecondaryEdge;
        public static Color ToggleTrackBorder;
        public static Color ToggleOffHover;
        public static Color ToggleKnob;
        public static Color ToggleKnobEdge;
        public static Color FocusRing;
        public static Color PillSelectedEdge;
        public static Color PillHoverBg;
        public static Color PillHoverEdge;
        public static Color PillBg;
        public static Color PillBgEdge;
        public static Color Sparkle;
        public static Color StatBg;
        public static Color StatBorder;
        public static Color HintText;
        public static Color CloseFill;
        public static Color CloseHover;
        public static Color CloseGlyph;
        public static Color FooterTipBg;
        public static Color FooterTipBorder;
        public static Color VersionText;
        public static Color LilyColor;

        // keep old names used by the tray menu
        public static Color Text { get { return Brown; } }
        public static Color TextSub { get { return BrownSub; } }

        static Theme()
        {
            _logo = CreateFont(16.5f, FontStyle.Bold);
            _logoSmall = CreateFont(11.5f, FontStyle.Bold);
            _logoBig = CreateFont(23f, FontStyle.Bold);
            _title = CreateFont(15f, FontStyle.Bold);
            _subtitle = CreateFont(9f, FontStyle.Regular);
            _pageTitle = CreateFont(14f, FontStyle.Bold);
            _cardTitle = CreateFont(11.5f, FontStyle.Bold);
            _body = CreateFont(9.5f, FontStyle.Regular);
            _small = CreateFont(8.5f, FontStyle.Regular);
            _button = CreateFont(10f, FontStyle.Bold);
            _num = CreateFont(12f, FontStyle.Bold);
            SetTheme(UiTheme.Tappo);
        }

        // ---- fonts ----
        private static readonly Font _logo;
        private static readonly Font _logoSmall;
        private static readonly Font _logoBig;
        private static readonly Font _title;
        private static readonly Font _subtitle;
        private static readonly Font _pageTitle;
        private static readonly Font _cardTitle;
        private static readonly Font _body;
        private static readonly Font _small;
        private static readonly Font _button;
        private static readonly Font _num;

        public static Font FontLogo { get { return _logo; } }
        public static Font FontLogoSmall { get { return _logoSmall; } }
        public static Font FontLogoBig { get { return _logoBig; } }
        public static Font FontTitle { get { return _title; } }
        public static Font FontSubtitle { get { return _subtitle; } }
        public static Font FontPageTitle { get { return _pageTitle; } }
        public static Font FontCardTitle { get { return _cardTitle; } }
        public static Font FontBody { get { return _body; } }
        public static Font FontSmall { get { return _small; } }
        public static Font FontButton { get { return _button; } }
        public static Font FontNumber { get { return _num; } }

        private static Font CreateFont(float size, FontStyle style)
        {
            string[] families = new string[] { "Microsoft YaHei UI", "Microsoft YaHei", "微软雅黑", "Segoe UI" };
            foreach (string family in families)
            {
                try
                {
                    Font f = new Font(family, size, style, GraphicsUnit.Point);
                    if (f != null) return f;
                }
                catch { }
            }
            return new Font(FontFamily.GenericSansSerif, size, style, GraphicsUnit.Point);
        }

        // ---- generic drawing ----

        public static GraphicsPath Rounded(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            if (radius < 1) radius = 1;
            int d = radius * 2;
            if (d > rect.Width) d = rect.Width;
            if (d > rect.Height) d = rect.Height;
            if (d <= 0) d = 2;
            path.AddArc(rect.Left, rect.Top, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Top, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.Left, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static void FillRounded(Graphics g, Rectangle rect, int radius, Brush brush)
        {
            using (GraphicsPath p = Rounded(rect, radius)) g.FillPath(brush, p);
        }

        public static void DrawRounded(Graphics g, Rectangle rect, int radius, Pen pen)
        {
            using (GraphicsPath p = Rounded(rect, radius)) g.DrawPath(pen, p);
        }

        public static LinearGradientBrush Gradient(Rectangle rect, Color top, Color bottom)
        {
            return new LinearGradientBrush(rect, top, bottom, LinearGradientMode.Vertical);
        }

        /// <summary>Draws cloud-like bumps along the top edge of a panel (Tappo style).</summary>
        public static void DrawCloudEdge(Graphics g, Rectangle panel, Color fill, int bump)
        {
            if (bump < 6) bump = 6;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(fill))
            {
                for (int x = panel.Left + bump; x < panel.Right - bump; x += bump * 2)
                    g.FillEllipse(brush, x - bump, panel.Top - bump + 3, bump * 2, bump * 2);
            }
            g.SmoothingMode = old;
        }

        /// <summary>
        /// Very subtle thorn accents along the top edge only (Phrolova style).
        /// Corners are left clean so the rounded panel edge stays smooth.
        /// </summary>
        public static void DrawThornEdge(Graphics g, Rectangle panel, Color fill, int step)
        {
            if (step < 24) step = 24;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int spike = 5;
            int r = fill.R + 7, gr = fill.G + 5, b = fill.B + 6;
            if (r > 255) r = 255; if (gr > 255) gr = 255; if (b > 255) b = 255;
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, r, gr, b)))
            {
                int start = panel.Left + 88;
                int end = panel.Right - 88;
                for (int x = start; x < end - step / 2; x += step)
                {
                    Point[] pts = new Point[]
                    {
                        new Point(x, panel.Top + 3),
                        new Point(x + step / 2, panel.Top - spike),
                        new Point(x + step, panel.Top + 3)
                    };
                    g.FillPolygon(brush, pts);
                }
            }
            g.SmoothingMode = old;
        }

        /// <summary>Faint music staff + notes (Phrolova conducts through music).</summary>
        public static void DrawMusicStaff(Graphics g, Rectangle rect, Color color, int alpha)
        {
            if (alpha < 1) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen line = new Pen(Color.FromArgb(alpha, color), 1.2f))
            {
                for (int i = 0; i < 5; i++)
                {
                    int y = rect.Top + i * 9;
                    g.DrawLine(line, rect.Left, y, rect.Right, y);
                }
            }
            using (SolidBrush note = new SolidBrush(Color.FromArgb(Math.Min(255, alpha + 20), color)))
            using (Pen stem = new Pen(Color.FromArgb(Math.Min(255, alpha + 20), color), 1.2f))
            {
                int[][] notes = new int[][]
                {
                    new int[] { rect.Left + 26, rect.Top + 18 },
                    new int[] { rect.Left + 62, rect.Top + 32 },
                    new int[] { rect.Left + 104, rect.Top + 14 },
                    new int[] { rect.Left + 138, rect.Top + 28 }
                };
                for (int i = 0; i < notes.Length; i++)
                {
                    float nx = notes[i][0], ny = notes[i][1];
                    g.FillEllipse(note, nx - 5, ny - 4, 10, 8);
                    g.DrawLine(stem, nx + 4.5f, ny - 1, nx + 4.5f, ny - 26);
                }
            }
            // 简单的高音谱号轮廓（用曲线近似，低透明度装饰）
            using (Pen clef = new Pen(Color.FromArgb(alpha, color), 1.6f))
            {
                clef.StartCap = LineCap.Round;
                clef.EndCap = LineCap.Round;
                float cx = rect.Left + rect.Width - 46;
                float cy = rect.Top + 20;
                using (GraphicsPath path = new GraphicsPath())
                {
                    path.AddBezier(cx, cy + 26, cx - 16, cy + 10, cx + 14, cy - 4, cx, cy - 22);
                    path.AddBezier(cx, cy - 22, cx - 14, cy - 36, cx - 18, cy - 2, cx, cy + 6);
                    path.AddBezier(cx, cy + 6, cx + 16, cy + 14, cx - 10, cy + 30, cx - 6, cy + 18);
                    g.DrawPath(clef, path);
                }
            }
            g.SmoothingMode = old;
        }

        public static void DrawSparkle(Graphics g, float cx, float cy, float size, Color color)
        {
            using (Pen pen = new Pen(color, Math.Max(1f, size * 0.2f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, cx - size, cy, cx + size, cy);
                g.DrawLine(pen, cx, cy - size, cx, cy + size);
            }
        }

        /// <summary>Red spider lily (彼岸花) silhouette — used for the Phrolova decor.</summary>
        public static void DrawLily(Graphics g, RectangleF rect, Color color, int alpha)
        {
            if (alpha < 1) return;
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float cx = rect.Left + rect.Width / 2f;
            float cy = rect.Top + rect.Height / 2f;
            float len = Math.Min(rect.Width, rect.Height) * 0.5f;
            float wid = len * 0.34f;
            using (SolidBrush petal = new SolidBrush(Color.FromArgb(alpha, color)))
            {
                for (int i = 0; i < 6; i++)
                {
                    using (GraphicsPath path = new GraphicsPath())
                    {
                        // petal pointing up; rotate by 60° around the flower center
                        path.AddBezier(0, 0, -wid * 0.55f, -len * 0.30f, -wid * 0.60f, -len * 0.72f, 0, -len);
                        path.AddBezier(0, -len, wid * 0.60f, -len * 0.72f, wid * 0.55f, -len * 0.30f, 0, 0);
                        path.CloseFigure();
                        using (Matrix m = new Matrix())
                        {
                            m.RotateAt(i * 60f, new PointF(0, 0));
                            m.Translate(cx, cy, MatrixOrder.Append);
                            path.Transform(m);
                        }
                        g.FillPath(petal, path);
                    }
                }
                using (Pen stamen = new Pen(Color.FromArgb(Math.Min(255, alpha + 20), color), Math.Max(1f, len * 0.03f)))
                {
                    stamen.StartCap = LineCap.Round;
                    stamen.EndCap = LineCap.Round;
                    for (int i = 0; i < 6; i++)
                    {
                        double ang = (30 + i * 60) * Math.PI / 180.0;
                        float ex = cx + (float)Math.Cos(ang) * len * 0.62f;
                        float ey = cy + (float)Math.Sin(ang) * len * 0.62f;
                        g.DrawLine(stamen, cx, cy, ex, ey);
                        g.FillEllipse(petal, ex - len * 0.045f, ey - len * 0.045f, len * 0.09f, len * 0.09f);
                    }
                }
            }
            g.SmoothingMode = old;
        }

        /// <summary>Brand badge: gold chest for Tappo, dark lily tile for Phrolova.</summary>
        public static void DrawBrandBadge(Graphics g, Rectangle rect)
        {
            if (IsPhrolova)
            {
                SmoothingMode oldMode = g.SmoothingMode;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath bg = Rounded(rect, Math.Max(3, rect.Width / 4)))
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect,
                    Color.FromArgb(255, 46, 12, 24), Color.FromArgb(255, 22, 7, 14), LinearGradientMode.ForwardDiagonal))
                {
                    g.FillPath(bgBrush, bg);
                    using (Pen border = new Pen(Color.FromArgb(220, 196, 31, 60), Math.Max(1f, rect.Width / 30f)))
                        g.DrawPath(border, bg);
                }
                RectangleF lily = new RectangleF(rect.Left + rect.Width * 0.12f, rect.Top + rect.Height * 0.10f,
                    rect.Width * 0.76f, rect.Height * 0.80f);
                DrawLily(g, lily, Color.FromArgb(255, 226, 60, 84), 235);
                g.SmoothingMode = oldMode;
            }
            else
            {
                DrawChestBadge(g, rect);
            }
        }

        /// <summary>Small line icons used by the sidebar navigation / rows.</summary>
        public static void DrawNavIcon(Graphics g, Rectangle rect, int kind, Color color)
        {
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen pen = new Pen(color, Math.Max(1.6f, rect.Width / 12f)))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                int cx = rect.Left + rect.Width / 2;
                int cy = rect.Top + rect.Height / 2;
                int s = rect.Width / 2;
                if (kind == 0)
                {
                    // keyboard
                    g.DrawRectangle(pen, cx - s + 2, cy - s / 2 + 1, s * 2 - 4, s - 2);
                    g.DrawLine(pen, cx - s + 5, cy + 2, cx + s - 5, cy + 2);
                    g.DrawLine(pen, cx - s + 5, cy + 5, cx + s - 8, cy + 5);
                }
                else if (kind == 1)
                {
                    // chest
                    g.DrawRectangle(pen, cx - s + 2, cy - 2, s * 2 - 4, s / 2 + 3);
                    g.DrawLine(pen, cx - s + 2, cy + 1, cx + s - 2, cy + 1);
                    g.DrawLine(pen, cx, cy + 2, cx, cy + s / 2 + 1);
                }
                else if (kind == 2)
                {
                    // link
                    g.DrawEllipse(pen, cx - s - 1, cy - s / 2, s + 2, s);
                    g.DrawEllipse(pen, cx - s / 2, cy - s / 2, s + 2, s);
                }
                else
                {
                    // gear-ish
                    g.DrawEllipse(pen, cx - s / 2, cy - s / 2, s, s);
                    g.DrawLine(pen, cx - s, cy, cx - s / 2, cy);
                    g.DrawLine(pen, cx + s / 2, cy, cx + s, cy);
                    g.DrawLine(pen, cx, cy - s, cx, cy - s / 2);
                    g.DrawLine(pen, cx, cy + s / 2, cx, cy + s);
                }
            }
            g.SmoothingMode = old;
        }

        /// <summary>Pastel-gold chest badge used as logo / window icon.</summary>
        public static void DrawChestBadge(Graphics g, Rectangle rect)
        {
            SmoothingMode oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = rect.Width / 44f;
            int radius = Math.Max(3, (int)(13 * u));

            using (GraphicsPath bg = Rounded(rect, radius))
            using (LinearGradientBrush bgBrush = new LinearGradientBrush(rect,
                Color.FromArgb(255, 255, 236, 196), Color.FromArgb(255, 246, 206, 132), LinearGradientMode.ForwardDiagonal))
            {
                g.FillPath(bgBrush, bg);
                using (Pen border = new Pen(Color.FromArgb(160, 255, 255, 255), Math.Max(1f, u)))
                    g.DrawPath(border, bg);
            }

            Rectangle body = new Rectangle(
                rect.Left + (int)(9 * u), rect.Top + (int)(17 * u),
                (int)(26 * u), (int)(16 * u));
            using (GraphicsPath bodyPath = Rounded(body, Math.Max(2, (int)(3 * u))))
            using (LinearGradientBrush goldBrush = new LinearGradientBrush(body,
                Color.FromArgb(255, 255, 217, 143), Color.FromArgb(255, 222, 156, 62), LinearGradientMode.Vertical))
            {
                g.FillPath(goldBrush, bodyPath);
                using (Pen edge = new Pen(Color.FromArgb(255, 150, 96, 30), Math.Max(1f, u)))
                    g.DrawPath(edge, bodyPath);
            }

            Rectangle lid = new Rectangle(
                rect.Left + (int)(9 * u), rect.Top + (int)(12 * u),
                (int)(26 * u), (int)(7 * u));
            using (GraphicsPath lidPath = Rounded(lid, Math.Max(2, (int)(3 * u))))
            using (LinearGradientBrush lidBrush = new LinearGradientBrush(lid,
                Color.FromArgb(255, 255, 226, 168), Color.FromArgb(255, 214, 144, 52), LinearGradientMode.Vertical))
            {
                g.FillPath(lidBrush, lidPath);
                using (Pen edge = new Pen(Color.FromArgb(255, 150, 96, 30), Math.Max(1f, u)))
                    g.DrawPath(edge, lidPath);
            }

            Rectangle lockRect = new Rectangle(
                rect.Left + (int)(19 * u), rect.Top + (int)(19 * u),
                (int)(6 * u), (int)(8 * u));
            using (SolidBrush lockBrush = new SolidBrush(Color.FromArgb(255, 112, 68, 24))) g.FillRectangle(lockBrush, lockRect);
            using (SolidBrush holeBrush = new SolidBrush(Color.FromArgb(255, 255, 226, 160)))
                g.FillEllipse(holeBrush, lockRect.Left + (int)(1.5 * u), lockRect.Top + (int)(2 * u), Math.Max(2, (int)(3 * u)), Math.Max(2, (int)(3 * u)));

            DrawSparkle(g, rect.Left + 34 * u, rect.Top + 9 * u, Math.Max(1.5f, 4 * u), Color.FromArgb(230, 255, 255, 255));
            g.SmoothingMode = oldMode;
        }
    }
}
