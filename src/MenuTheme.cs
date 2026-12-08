using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TappoHelper
{
    /// <summary>Tappo panel colors for the tray context menu (cream + amber + brown).</summary>
    internal sealed class PastelColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Color.FromArgb(255, 255, 249, 236); } }
        public override Color ImageMarginGradientBegin { get { return Color.FromArgb(255, 255, 249, 236); } }
        public override Color ImageMarginGradientMiddle { get { return Color.FromArgb(255, 255, 249, 236); } }
        public override Color ImageMarginGradientEnd { get { return Color.FromArgb(255, 255, 249, 236); } }
        public override Color MenuBorder { get { return Color.FromArgb(255, 224, 203, 159); } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Color.FromArgb(255, 250, 231, 188); } }
        public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(255, 250, 231, 188); } }
        public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(255, 250, 231, 188); } }
        public override Color SeparatorDark { get { return Color.FromArgb(255, 236, 220, 188); } }
        public override Color SeparatorLight { get { return Color.FromArgb(255, 255, 255, 255); } }
        public override Color CheckBackground { get { return Color.Transparent; } }
        public override Color CheckSelectedBackground { get { return Color.FromArgb(255, 250, 231, 188); } }
        public override Color CheckPressedBackground { get { return Color.FromArgb(255, 246, 222, 170); } }
    }

    /// <summary>Rounded amber-highlight menu renderer matching the Wuwa Tappo panel.</summary>
    internal sealed class PastelMenuRenderer : ToolStripProfessionalRenderer
    {
        public PastelMenuRenderer() : base(new PastelColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, 255, 249, 236)))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Color.FromArgb(255, 224, 203, 159)))
            {
                Rectangle rect = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
                using (GraphicsPath path = Theme.Rounded(rect, 8))
                    e.Graphics.DrawPath(pen, path);
            }
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected) return;
            Rectangle rect = new Rectangle(3, 1, e.Item.Width - 6, e.Item.Height - 2);
            using (GraphicsPath path = Theme.Rounded(rect, 8))
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(255, 250, 231, 188)))
                e.Graphics.FillPath(brush, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.FromArgb(255, 158, 100, 30) : Color.FromArgb(255, 107, 68, 35);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Color.FromArgb(255, 236, 220, 188)))
                e.Graphics.DrawLine(pen, 16, y, e.Item.Width - 16, y);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Color.FromArgb(255, 190, 140, 70);
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            using (Pen pen = new Pen(Color.FromArgb(255, 196, 128, 40), 2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                Point a = new Point(r.Left + r.Width / 5, r.Top + r.Height / 2);
                Point b = new Point(r.Left + r.Width / 2 - 1, r.Bottom - r.Height / 5);
                Point c = new Point(r.Right - r.Width / 5, r.Top + r.Height / 4);
                e.Graphics.DrawLines(pen, new Point[] { a, b, c });
            }
        }
    }
}
