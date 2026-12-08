using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace TappoHelper
{
    /// <summary>
    /// Palette and drawing helpers copied from the Wuwa Tappo panel look:
    /// warm brown sidebar, cream content area, amber/gold highlights.
    /// </summary>
    internal static class Theme
    {
        // ---- palette (Tappo panel) ----
        public static readonly Color WindowBg = Color.FromArgb(255, 247, 237, 220);
        public static readonly Color Cream = Color.FromArgb(255, 251, 241, 222);
        public static readonly Color Panel = Color.FromArgb(255, 255, 249, 236);
        public static readonly Color PanelBorder = Color.FromArgb(255, 232, 214, 178);
        public static readonly Color Card = Color.FromArgb(255, 255, 246, 228);
        public static readonly Color CardBorder = Color.FromArgb(255, 232, 212, 174);

        public static readonly Color SidebarTop = Color.FromArgb(255, 140, 92, 52);
        public static readonly Color SidebarBottom = Color.FromArgb(255, 104, 62, 31);
        public static readonly Color SidebarHill = Color.FromArgb(255, 88, 50, 23);
        public static readonly Color SidebarHover = Color.FromArgb(60, 255, 226, 180);

        public static readonly Color Brown = Color.FromArgb(255, 107, 68, 35);
        public static readonly Color BrownSub = Color.FromArgb(255, 151, 114, 75);
        public static readonly Color CreamText = Color.FromArgb(255, 255, 243, 218);
        public static readonly Color CreamSub = Color.FromArgb(255, 233, 207, 168);

        public static readonly Color Amber = Color.FromArgb(255, 240, 184, 92);
        public static readonly Color AmberDark = Color.FromArgb(255, 225, 154, 51);
        public static readonly Color AmberLight = Color.FromArgb(255, 255, 217, 142);
        public static readonly Color AmberPale = Color.FromArgb(255, 250, 233, 197);
        public static readonly Color AmberDeep = Color.FromArgb(255, 196, 128, 40);

        public static readonly Color FieldBg = Color.FromArgb(255, 255, 253, 244);
        public static readonly Color FieldBorder = Color.FromArgb(255, 220, 196, 156);
        public static readonly Color Success = Color.FromArgb(255, 94, 155, 98);
        public static readonly Color Danger = Color.FromArgb(255, 194, 91, 74);

        // keep old names used by the tray menu
        public static Color Text { get { return Brown; } }
        public static Color TextSub { get { return BrownSub; } }
        public static Color CardShadow { get { return Color.FromArgb(40, 120, 80, 40); } }
        public static Color ToggleOff { get { return Color.FromArgb(255, 226, 210, 178); } }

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
        }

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
