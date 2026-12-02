using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace ClipX2.UI
{
    /// <summary>
    /// The text's zoom, a thin strip under the PowerButtons that shows more as it widens: narrow,
    /// the percentage and ▾ (a menu of sizes); wider, − 125% +; wider still, − slider + 125%.
    /// The mouse wheel steps through the sizes; a double-click on the percentage goes back to
    /// 100%. Display only: the text itself is unchanged.
    /// </summary>
    internal sealed class ZoomStrip : Control
    {
        public const int MinZoom = 25, MaxZoom = 400;
        /// <summary>The sizes the menu, the buttons and the wheel step through.</summary>
        public static readonly int[] Steps = { 25, 50, 67, 75, 90, 100, 110, 125, 150, 175, 200, 250, 300, 400 };

        private const int ButtonSize = 16, Gap = 4;
        private const int ButtonsFrom = 116, SliderFrom = 158; // widths at which − + and then the slider appear

        private int _zoom = 100;
        private bool _dragging;
        private Rectangle _minus, _plus, _label, _track;
        private enum Part { None, Minus, Plus, Label, Track }
        private Part _hot;

        /// <summary>The user changed the zoom (not raised when <see cref="Zoom"/> is set by code).</summary>
        public event EventHandler ZoomChanged;

        public ZoomStrip()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.Selectable, false);
            Height = 26;
            AccessibleRole = AccessibleRole.Slider;
            AccessibleName = "Zoom";
        }

        /// <summary>The zoom, as a percentage (25 to 400).</summary>
        [System.ComponentModel.DefaultValue(100)]
        public int Zoom
        {
            get => _zoom;
            set
            {
                value = Math.Max(MinZoom, Math.Min(MaxZoom, value));
                if (value == _zoom) return;
                _zoom = value;
                AccessibleDescription = value + "%";
                Invalidate();
            }
        }

        private void SetByUser(int zoom)
        {
            int before = _zoom;
            Zoom = zoom;
            if (_zoom != before) ZoomChanged?.Invoke(this, EventArgs.Empty);
        }

        private static int StepUp(int z) => Steps.FirstOrDefault(s => s > z) is int s && s > 0 ? s : MaxZoom;
        private static int StepDown(int z) => Steps.LastOrDefault(s => s < z) is int s && s > 0 ? s : MinZoom;

        /************ Layout ************/

        private bool HasButtons => Width >= ButtonsFrom;
        private bool HasSlider => Width >= SliderFrom;

        private void Arrange()
        {
            int mid = Height / 2;
            Size text = TextRenderer.MeasureText("400%", Font);
            int labelWidth = text.Width + 2;
            _minus = _plus = _track = Rectangle.Empty;
            if (!HasButtons)
            {
                _label = new Rectangle(0, 0, Width, Height); // "125% ▾", centred: click for the menu
                return;
            }
            _minus = new Rectangle(Gap, mid - ButtonSize / 2, ButtonSize, ButtonSize);
            if (!HasSlider)
            {
                _plus = new Rectangle(Width - Gap - ButtonSize, _minus.Y, ButtonSize, ButtonSize);
                _label = Rectangle.FromLTRB(_minus.Right, 0, _plus.Left, Height);
                return;
            }
            _label = new Rectangle(Width - Gap - labelWidth, 0, labelWidth, Height);
            _plus = new Rectangle(_label.Left - 2 - ButtonSize, _minus.Y, ButtonSize, ButtonSize);
            _track = Rectangle.FromLTRB(_minus.Right + 6, mid - 7, _plus.Left - 6, mid + 7);
        }

        /// <summary>Where a zoom is on the slider: 25 % at the left, 100 % in the middle, 400 % at the right (equal steps of ratio).</summary>
        private float Fraction(int zoom) => (float)(Math.Log(zoom / (double)MinZoom) / Math.Log(MaxZoom / (double)MinZoom));

        private int ZoomAt(int x)
        {
            if (_track.Width <= 0) return _zoom;
            double f = Math.Max(0, Math.Min(1, (x - _track.Left) / (double)_track.Width));
            int z = (int)Math.Round(MinZoom * Math.Pow(MaxZoom / (double)MinZoom, f));
            int near = Steps.OrderBy(s => Math.Abs(s - z)).First(); // snap to a step when close (100 % especially)
            return Math.Abs(near - z) <= Math.Max(2, z / 25) ? near : z;
        }

        /************ Drawing ************/

        protected override void OnPaint(PaintEventArgs e)
        {
            Arrange();
            Graphics g = e.Graphics;
            g.Clear(Parent?.BackColor ?? SystemColors.Control);
            using (var line = new Pen(SystemColors.ControlDark)) g.DrawLine(line, 0, 0, Width, 0); // a rule above, as between bars
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Color ink = Enabled ? SystemColors.ControlText : SystemColors.GrayText;

            string text = HasButtons ? _zoom + "%" : _zoom + "% ▾";
            if (_hot == Part.Label && !HasSlider)
                using (var hover = new SolidBrush(Color.FromArgb(40, SystemColors.Highlight))) g.FillRectangle(hover, Rectangle.Inflate(_label, -2, -3));
            TextRenderer.DrawText(g, text, Font, _label, ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            if (HasButtons)
            {
                DrawRoundButton(g, _minus, plus: false, _hot == Part.Minus, ink);
                DrawRoundButton(g, _plus, plus: true, _hot == Part.Plus, ink);
            }
            if (HasSlider)
            {
                int mid = _track.Top + _track.Height / 2;
                using var pen = new Pen(SystemColors.ControlDarkDark, 1.2f);
                g.DrawLine(pen, _track.Left, mid, _track.Right, mid);
                float x100 = _track.Left + Fraction(100) * _track.Width;
                g.DrawLine(pen, x100, mid - 4, x100, mid + 4);
                float x = _track.Left + Fraction(_zoom) * _track.Width;
                var thumb = new RectangleF(x - 5, mid - 7, 10, 14);
                using var path = new GraphicsPath();
                path.AddLines(new[] { new PointF(thumb.Left, thumb.Top), new PointF(thumb.Right, thumb.Top), new PointF(thumb.Right, thumb.Bottom - 4),
                    new PointF(x, thumb.Bottom), new PointF(thumb.Left, thumb.Bottom - 4) });
                path.CloseFigure();
                using var fill = new SolidBrush(_hot == Part.Track || _dragging ? SystemColors.ControlLightLight : SystemColors.Window);
                g.FillPath(fill, path);
                using var edge = new Pen(_hot == Part.Track || _dragging ? SystemColors.Highlight : SystemColors.ControlDarkDark);
                g.DrawPath(edge, path);
            }
        }

        private static void DrawRoundButton(Graphics g, Rectangle r, bool plus, bool hot, Color ink)
        {
            RectangleF c = new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1);
            if (hot) using (var b = new SolidBrush(Color.FromArgb(40, SystemColors.Highlight))) g.FillEllipse(b, c);
            using var pen = new Pen(hot ? SystemColors.Highlight : ink, 1.2f);
            g.DrawEllipse(pen, c);
            float cx = c.X + c.Width / 2, cy = c.Y + c.Height / 2, arm = c.Width * 0.28f;
            g.DrawLine(pen, cx - arm, cy, cx + arm, cy);
            if (plus) g.DrawLine(pen, cx, cy - arm, cx, cy + arm);
        }

        /************ Mouse ************/

        private Part PartAt(Point p)
        {
            Arrange();
            if (_minus.Contains(p)) return Part.Minus;
            if (_plus.Contains(p)) return Part.Plus;
            if (_track.Contains(p)) return Part.Track;
            if (_label.Contains(p)) return Part.Label;
            return Part.None;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_dragging) { SetByUser(ZoomAt(e.X)); return; }
            Part p = PartAt(e.Location);
            if (p != _hot) { _hot = p; Invalidate(); }
            Cursor = p == Part.None ? Cursors.Default : Cursors.Hand;
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_hot != Part.None) { _hot = Part.None; Invalidate(); }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            switch (PartAt(e.Location))
            {
                case Part.Minus: SetByUser(StepDown(_zoom)); break;
                case Part.Plus: SetByUser(StepUp(_zoom)); break;
                case Part.Track: _dragging = true; Capture = true; SetByUser(ZoomAt(e.X)); break;
                case Part.Label: if (!HasSlider && e.Clicks == 1) ShowMenu(); break;
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (_dragging) { _dragging = false; Capture = false; Invalidate(); }
        }

        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (PartAt(e.Location) == Part.Label && HasButtons) SetByUser(100); // back to 100 %
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            SetByUser(e.Delta > 0 ? StepUp(_zoom) : StepDown(_zoom));
        }

        /// <summary>The sizes, ticked at the one in use; Reset goes back to 100 %.</summary>
        private void ShowMenu()
        {
            var menu = new ContextMenuStrip();
            foreach (int s in Steps.Where(s => s >= 50))
            {
                int size = s;
                var item = new ToolStripMenuItem(size + "%") { Checked = size == _zoom };
                item.Click += (o, a) => SetByUser(size);
                menu.Items.Add(item);
            }
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Reset (100%)", null, (o, a) => SetByUser(100));
            menu.Closed += (o, a) => BeginInvoke(new Action(menu.Dispose));
            menu.Show(this, new Point(0, 0), ToolStripDropDownDirection.AboveRight);
        }
    }
}
