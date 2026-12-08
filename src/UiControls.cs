using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace TappoHelper
{
    /// <summary>Controls that need to re-read the palette when the UI theme is switched.</summary>
    internal interface IThemeAware
    {
        void ApplyTheme();
    }

    /// <summary>
    /// Base control for the Tappo-styled settings window.
    /// Every control paints a solid background (matching the flat surface behind it),
    /// so we never rely on fake transparency (which caused paint leftovers).
    /// </summary>
    internal class FancyControl : Control, IThemeAware
    {
        public FancyControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint |
                     ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        public virtual void ApplyTheme()
        {
            BackColor = Theme.Card;
            Invalidate();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color back = BackColor;
            if (back.A == 255)
            {
                using (SolidBrush brush = new SolidBrush(back))
                    e.Graphics.FillRectangle(brush, ClientRectangle);
            }
            else if (Parent != null)
            {
                base.OnPaintBackground(e);
            }
        }
    }

    /// <summary>Rounded button. Primary = accent gradient; Secondary = pale surface.</summary>
    internal class RoundedButton : FancyControl
    {
        private bool _hover;
        private bool _pressed;
        private bool _primary = true;

        public bool Primary
        {
            get { return _primary; }
            set { _primary = value; Invalidate(); }
        }

        public RoundedButton()
        {
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            Font = Theme.FontButton;
            Size = new Size(140, 40);
            BackColor = Theme.Card;
        }

        public override string Text
        {
            get { return base.Text; }
            set
            {
                base.Text = value;
                if (!string.IsNullOrEmpty(value)) AccessibleName = value;
                Invalidate();
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { Focus(); _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
                return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle face = new Rectangle(0, 0, Width - 1, Height - 1);

            if (_primary)
            {
                Color top = _pressed ? Theme.AmberDark : (_hover ? Theme.AmberLight : Theme.Amber);
                Color bottom = _pressed ? Theme.AmberDark : (_hover ? Theme.AmberDark : Theme.ButtonFaceBottom);
                using (GraphicsPath path = Theme.Rounded(face, 12))
                using (LinearGradientBrush br = Theme.Gradient(face, top, bottom))
                    g.FillPath(br, path);
                using (GraphicsPath path = Theme.Rounded(face, 12))
                using (Pen pen = new Pen(Theme.ButtonEdge))
                    g.DrawPath(pen, path);
                TextRenderer.DrawText(g, Text, Font, face, Theme.Brown,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else
            {
                Color fill = _hover ? Theme.SecondaryBgHover : Theme.SecondaryBg;
                using (GraphicsPath path = Theme.Rounded(face, 12))
                using (SolidBrush br = new SolidBrush(fill))
                    g.FillPath(br, path);
                using (GraphicsPath path = Theme.Rounded(face, 12))
                using (Pen pen = new Pen(_hover ? Theme.Amber : Theme.SecondaryEdge))
                    g.DrawPath(pen, path);
                TextRenderer.DrawText(g, Text, Font, face, Theme.Brown,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            if (Focused)
            {
                using (GraphicsPath fp = Theme.Rounded(new Rectangle(2, 2, Width - 5, Height - 5), 10))
                using (Pen pen = new Pen(Theme.FocusRing, 1.6f))
                    g.DrawPath(pen, fp);
            }
        }
    }

    /// <summary>Accent toggle switch (amber for Tappo, crimson for Phrolova).</summary>
    internal class ToggleSwitch : FancyControl
    {
        private bool _checked;
        private bool _hover;

        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public ToggleSwitch()
        {
            Size = new Size(54, 30);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.CheckButton;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = Theme.Card;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                Checked = !Checked;
                return;
            }
            base.OnKeyDown(e);
        }
        protected override void OnClick(EventArgs e) { Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int w = Math.Min(54, Width);
            int h = Math.Min(30, Height);
            Rectangle track = new Rectangle(0, (Height - h) / 2, w, h);

            using (GraphicsPath path = Theme.Rounded(track, h / 2))
            {
                if (_checked)
                {
                    using (LinearGradientBrush br = Theme.Gradient(track, Theme.AmberLight, Theme.Amber))
                        g.FillPath(br, path);
                }
                else
                {
                    using (SolidBrush br = new SolidBrush(_hover ? Theme.ToggleOffHover : Theme.ToggleOff))
                        g.FillPath(br, path);
                }
                using (Pen pen = new Pen(Theme.ToggleTrackBorder))
                    g.DrawPath(pen, path);
            }

            int knob = h - 8;
            int knobX = _checked ? track.Right - 4 - knob : track.Left + 4;
            Rectangle knobRect = new Rectangle(knobX, track.Top + 4, knob, knob);
            using (SolidBrush br = new SolidBrush(Theme.ToggleKnob)) g.FillEllipse(br, knobRect);
            using (Pen pen = new Pen(Theme.ToggleKnobEdge)) g.DrawEllipse(pen, knobRect);
            if (Focused)
            {
                using (GraphicsPath fp = Theme.Rounded(new Rectangle(0, (Height - h) / 2 - 2, w + 4, h + 4), (h + 4) / 2))
                using (Pen fpen = new Pen(Theme.FocusRing, 1.4f))
                    g.DrawPath(fpen, fp);
            }
        }
    }

    internal class PillButton : FancyControl
    {
        private bool _selected;
        private bool _hover;

        public bool Selected
        {
            get { return _selected; }
            set { _selected = value; Invalidate(); }
        }

        public PillButton()
        {
            Size = new Size(64, 36);
            Cursor = Cursors.Hand;
            AccessibleRole = AccessibleRole.PushButton;
            Font = Theme.FontBody;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = Theme.Card;
        }

        public override string Text
        {
            get { return base.Text; }
            set { base.Text = value; AccessibleName = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.Handled = true;
                OnClick(EventArgs.Empty);
                return;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(rect, Height / 2))
            {
                if (_selected)
                {
                    using (LinearGradientBrush br = Theme.Gradient(rect, Theme.AmberLight, Theme.Amber))
                        g.FillPath(br, path);
                    using (Pen pen = new Pen(Theme.PillSelectedEdge)) g.DrawPath(pen, path);
                }
                else if (_hover)
                {
                    using (SolidBrush br = new SolidBrush(Theme.PillHoverBg)) g.FillPath(br, path);
                    using (Pen pen = new Pen(Theme.PillHoverEdge)) g.DrawPath(pen, path);
                }
                else
                {
                    using (SolidBrush br = new SolidBrush(Theme.PillBg)) g.FillPath(br, path);
                    using (Pen pen = new Pen(Theme.PillBgEdge)) g.DrawPath(pen, path);
                }
            }
            TextRenderer.DrawText(g, Text, Font, rect, _selected ? Theme.Brown : Theme.BrownSub,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            if (Focused)
            {
                using (GraphicsPath fp = Theme.Rounded(new Rectangle(1, 1, Width - 3, Height - 3), Height / 2))
                using (Pen pen = new Pen(Theme.FocusRing, 1.4f))
                    g.DrawPath(pen, fp);
            }
        }
    }

    /// <summary>Rounded stepper [ - ] value [ + ].</summary>
    internal class Stepper : FancyControl
    {
        private int _value = 1;
        private int _min = 1;
        private int _max = 100;
        private int _step = 1;
        private int _hoverPart;

        public event EventHandler ValueChanged;

        public int Value
        {
            get { return _value; }
            set
            {
                int v = value;
                if (v < _min) v = _min;
                if (v > _max) v = _max;
                if (v == _value) return;
                _value = v;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public int Minimum
        {
            get { return _min; }
            set { _min = value; if (_value < _min) _value = _min; Invalidate(); }
        }

        public int Maximum
        {
            get { return _max; }
            set { _max = value; if (_value > _max) _value = _max; Invalidate(); }
        }

        public int Step
        {
            get { return _step; }
            set { _step = value <= 0 ? 1 : value; }
        }

        public Stepper()
        {
            Size = new Size(150, 40);
            AccessibleRole = AccessibleRole.SpinButton;
            Font = Theme.FontNumber;
            SetStyle(ControlStyles.Selectable, true);
            TabStop = true;
            BackColor = Theme.Card;
        }

        public void SetValueSilent(int value)
        {
            if (value < _min) value = _min;
            if (value > _max) value = _max;
            _value = value;
            Invalidate();
        }

        private Rectangle MinusRect { get { return new Rectangle(0, 0, 40, Height); } }
        private Rectangle PlusRect { get { return new Rectangle(Width - 40, 0, 40, Height); } }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int part = 0;
            if (MinusRect.Contains(e.Location)) part = 1;
            else if (PlusRect.Contains(e.Location)) part = 2;
            if (part != _hoverPart) { _hoverPart = part; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e) { _hoverPart = 0; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                Focus();
                if (MinusRect.Contains(e.Location)) Value = _value - _step;
                else if (PlusRect.Contains(e.Location)) Value = _value + _step;
            }
            base.OnMouseDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Up:
                case Keys.Right:
                    e.Handled = true;
                    Value = _value + _step;
                    break;
                case Keys.Down:
                case Keys.Left:
                    e.Handled = true;
                    Value = _value - _step;
                    break;
                case Keys.PageUp:
                    e.Handled = true;
                    Value = _value + _step * 10;
                    break;
                case Keys.PageDown:
                    e.Handled = true;
                    Value = _value - _step * 10;
                    break;
                default:
                    base.OnKeyDown(e);
                    break;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            Value = _value + (e.Delta > 0 ? _step : -_step);
            base.OnMouseWheel(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(rect, 14))
            using (SolidBrush br = new SolidBrush(Theme.FieldBg))
                g.FillPath(br, path);
            using (GraphicsPath path = Theme.Rounded(rect, 14))
            using (Pen pen = new Pen(Theme.FieldBorder))
                g.DrawPath(pen, path);

            if (_hoverPart != 0)
            {
                Rectangle hr = _hoverPart == 1
                    ? new Rectangle(2, 2, 38, Height - 4)
                    : new Rectangle(Width - 40, 2, 38, Height - 4);
                using (GraphicsPath hp = Theme.Rounded(hr, 12))
                using (SolidBrush hb = new SolidBrush(Theme.PillHoverBg))
                    g.FillPath(hb, hp);
            }

            int cy = Height / 2;
            using (Pen pen = new Pen(Theme.Brown, 2f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                g.DrawLine(pen, 14, cy, 26, cy);
                g.DrawLine(pen, Width - 26, cy, Width - 14, cy);
                g.DrawLine(pen, Width - 20, cy - 6, Width - 20, cy + 6);
            }

            TextRenderer.DrawText(g, _value.ToString(), Font,
                new Rectangle(40, 0, Width - 80, Height), Theme.Brown,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (Focused)
            {
                using (GraphicsPath fp = Theme.Rounded(new Rectangle(1, 1, Width - 3, Height - 3), 13))
                using (Pen pen = new Pen(Theme.FocusRing, 1.6f))
                    g.DrawPath(pen, fp);
            }
        }
    }

    /// <summary>Rounded text input (hosts a borderless TextBox).</summary>
    internal class RoundedTextBox : FancyControl
    {
        private readonly TextBox _box;

        public RoundedTextBox()
        {
            Size = new Size(240, 40);
            SetStyle(ControlStyles.Selectable, false);
            BackColor = Theme.Card;
            _box = new TextBox();
            _box.BorderStyle = BorderStyle.None;
            _box.BackColor = Theme.FieldBg;
            _box.ForeColor = Theme.Brown;
            _box.Font = Theme.FontBody;
            Controls.Add(_box);
            _box.GotFocus += delegate { Invalidate(); };
            _box.LostFocus += delegate { Invalidate(); };
        }

        public TextBox InnerTextBox { get { return _box; } }

        public override void ApplyTheme()
        {
            BackColor = Theme.Card;
            if (_box != null)
            {
                _box.BackColor = Theme.FieldBg;
                _box.ForeColor = Theme.Brown;
            }
            Invalidate();
        }

        public override string Text
        {
            get { return _box.Text; }
            set { _box.Text = value; }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutBox();
        }

        private void LayoutBox()
        {
            if (_box == null) return;
            int h = _box.PreferredHeight;
            _box.SetBounds(14, Math.Max(0, (Height - h) / 2), Math.Max(10, Width - 28), h);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (GraphicsPath path = Theme.Rounded(rect, 12))
            using (SolidBrush br = new SolidBrush(Theme.FieldBg))
                g.FillPath(br, path);
            using (GraphicsPath path = Theme.Rounded(rect, 12))
            using (Pen pen = new Pen(_box.Focused ? Theme.Amber : Theme.FieldBorder))
                g.DrawPath(pen, path);
        }

        protected override void OnGotFocus(EventArgs e)
        {
            _box.Focus();
            base.OnGotFocus(e);
        }
    }
}
