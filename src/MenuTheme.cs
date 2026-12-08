using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TappoHelper
{
    /// <summary>Tray menu colors, following the current UI theme (Tappo cream / Phrolova dark).</summary>
    internal sealed class PastelColorTable : ProfessionalColorTable
    {
        public override Color ToolStripDropDownBackground { get { return Theme.MenuBg; } }
        public override Color ImageMarginGradientBegin { get { return Theme.MenuBg; } }
        public override Color ImageMarginGradientMiddle { get { return Theme.MenuBg; } }
        public override Color ImageMarginGradientEnd { get { return Theme.MenuBg; } }
        public override Color MenuBorder { get { return Theme.MenuBorder; } }
        public override Color MenuItemBorder { get { return Color.Transparent; } }
        public override Color MenuItemSelected { get { return Theme.MenuSelected; } }
        public override Color MenuItemSelectedGradientBegin { get { return Theme.MenuSelected; } }
        public override Color MenuItemSelectedGradientEnd { get { return Theme.MenuSelected; } }
        public override Color SeparatorDark { get { return Theme.MenuSeparator; } }
        public override Color SeparatorLight { get { return Theme.MenuSeparator; } }
        public override Color CheckBackground { get { return Color.Transparent; } }
        public override Color CheckSelectedBackground { get { return Theme.MenuSelected; } }
        public override Color CheckPressedBackground { get { return Theme.MenuSelected; } }
    }

    /// <summary>Rounded accent-highlight menu renderer matching the active UI theme.</summary>
    internal sealed class PastelMenuRenderer : ToolStripProfessionalRenderer
    {
        public PastelMenuRenderer() : base(new PastelColorTable())
        {
            RoundedEdges = true;
        }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            using (SolidBrush brush = new SolidBrush(Theme.MenuBg))
                e.Graphics.FillRectangle(brush, e.AffectedBounds);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using (Pen pen = new Pen(Theme.MenuBorder))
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
            using (SolidBrush brush = new SolidBrush(Theme.MenuSelected))
                e.Graphics.FillPath(brush, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Theme.MenuTextSelected : Theme.MenuText;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int y = e.Item.Height / 2;
            using (Pen pen = new Pen(Theme.MenuSeparator))
                e.Graphics.DrawLine(pen, 16, y, e.Item.Width - 16, y);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.MenuArrow;
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Rectangle r = e.ImageRectangle;
            using (Pen pen = new Pen(Theme.MenuCheck, 2f))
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
