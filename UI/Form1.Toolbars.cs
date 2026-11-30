using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ClipX2.UI;

namespace ClipX2
{
    /// <summary>
    /// The tool groups' toolbars (Case, Edit, Format, Lists, Sorting, Language tools: the tabs in
    /// tabControl1, not Styles) make room for themselves as the window narrows, in stages, before
    /// tabControl3 ("What do you want to do?") would cover them:
    ///   0. as designed: icons 48 pixels, the What-to-do box full width;
    ///   1. the What-to-do box (and its label) about half as wide, tabControl3 with it;
    ///   2. icons 36 pixels;
    ///   3. icons 24 pixels;
    ///   4. two rows of icons, as big as two rows fit in the tab's height (24 pixels if the tab
    ///      is 56 pixels high; 20 in today's 48): nothing moves down.
    /// The What-to-do box is shared: it halves when the widest group no longer fits beside it at
    /// full size, so tabControl3 never moves when you change tab. Then each group takes the
    /// largest size that fits the room left, so a short group (Language) keeps big icons after a
    /// long one (Edit) has shrunk. Every stage depends only on the window's width (the first that
    /// fits), so it can't flicker at a boundary; the window can't be made narrower than the widest
    /// group's two rows need.
    /// Favourites, Styles and tabControl3's own buttons keep their size.
    /// </summary>
    public partial class Form1
    {
        private const int DesignedIcon = 48;
        private static readonly int[] StageIcon = { 48, 48, 36, 24 };
        private const int ButtonBorder = 4; // a button is its icon plus 2 pixels each side
        private const int TwoRowStage = 4;
        private const int Gap = 4; // between the last button and tabControl3

        private readonly List<ToolStrip> _groupStrips = new List<ToolStrip>();
        /// <summary>A group button as designed: its size, whether it sizes itself, its picture's size (0: none), margin, shown.</summary>
        private readonly Dictionary<ToolStripItem, (Size Size, bool AutoSize, int Image, Padding Margin, bool Available)> _groupItems = new Dictionary<ToolStripItem, (Size, bool, int, Padding, bool)>();
        private readonly Dictionary<ToolStrip, (Point Location, Size Size, bool AutoSize, DockStyle Dock, ToolStripLayoutStyle Layout)> _stripDesign = new Dictionary<ToolStrip, (Point, Size, bool, DockStyle, ToolStripLayoutStyle)>();
        private readonly Dictionary<ToolStripItem, Image> _pngOriginals = new Dictionary<ToolStripItem, Image>();
        private readonly Dictionary<(ToolStripItem, int), Image> _pngScaled = new Dictionary<(ToolStripItem, int), Image>();
        private int _boxStage = -1;                                  // 0 the box full width; 1 half
        private readonly Dictionary<ToolStrip, int> _stripStage = new Dictionary<ToolStrip, int>(); // each group's stage
        private bool _staging;
        private int _boxDesignWidth, _boxHalfWidth, _tabs3DesignWidth, _tabs1Overlap;
        private string _labelDesignText;

        /// <summary>A group toolbar's stage now (0 before the first sizing).</summary>
        private int StageOf(ToolStrip strip) => _stripStage.TryGetValue(strip, out int stage) ? stage : 0;

        /// <summary>A group toolbar's icon size now (<see cref="ApplyIcons"/> uses it).</summary>
        private int GroupIconPixels(ToolStrip strip) => IconFor(StageOf(strip));

        /// <summary>The icon size at a stage; for two rows, what fits twice in the tab page's height (at most 24).</summary>
        private int IconFor(int stage)
        {
            if (stage < TwoRowStage) return StageIcon[stage];
            int height = tabControl1.DisplayRectangle.Height;
            return Math.Max(16, Math.Min(StageIcon[TwoRowStage - 1], height / 2 - ButtonBorder));
        }

        private bool IsGroupStrip(ToolStrip strip) => _groupStrips.Contains(strip);

        private void InitToolbarSizing()
        {
            foreach (TabPage page in tabControl1.TabPages)
            {
                if (page == tabStyles) continue; // Styles keeps its size (for now)
                foreach (ToolStrip strip in page.Controls.OfType<ToolStrip>())
                {
                    _groupStrips.Add(strip);
                    _stripDesign[strip] = (strip.Location, strip.Size, strip.AutoSize, strip.Dock, strip.LayoutStyle);
                    foreach (ToolStripItem item in strip.Items)
                    {
                        // A picture: a PNG from the designer, or (some buttons have none) an SVG named after the tag
                        bool picture = item.DisplayStyle == ToolStripItemDisplayStyle.Image
                            && (item.Image != null || (item.Tag is string tag && SvgIcons.Has(tag)));
                        int image = !picture ? 0
                            : item.ImageScaling != ToolStripItemImageScaling.None ? strip.ImageScalingSize.Width
                            : item.Image != null ? item.Image.Width : DesignedIcon; // SVG only, shown at its own size: a full-size icon
                        _groupItems[item] = (item.Size, item.AutoSize, image, item.Margin, item.Available);
                        if (item.Image != null && image > 0) _pngOriginals[item] = item.Image;
                    }
                }
            }
            _boxDesignWidth = textBoxWhatToDo.Width;
            _boxHalfWidth = Math.Max(150, _boxDesignWidth / 2);
            _tabs3DesignWidth = tabControl3.Width;
            _tabs1Overlap = tabControl1.Right - tabControl3.Left; // as designed (tabControl3 sits a little over it)
            _labelDesignText = labelWhatToDo.Text;

            Resize += (s, e) => UpdateToolbarStage();
            // A toolbar on a tab not showing when it was laid out in two rows is laid out when shown
            tabControl1.SelectedIndexChanged += (s, e) =>
            {
                if (tabControl1.SelectedTab == null) return;
                foreach (ToolStrip strip in tabControl1.SelectedTab.Controls.OfType<ToolStrip>().Where(IsGroupStrip)) strip.PerformLayout();
            };
            Shown += (s, e) => { SetMinimumWidth(); UpdateToolbarStage(); };
        }

        /// <summary>The width a group's buttons need at <paramref name="stage"/> (two rows at the last).</summary>
        private int StripWidth(ToolStrip strip, int stage)
        {
            int icon = IconFor(stage);
            var widths = new List<int>();
            foreach (ToolStripItem item in strip.Items)
            {
                if (!_groupItems.TryGetValue(item, out var design) || !design.Available) continue;
                if (stage == TwoRowStage && item is ToolStripSeparator) continue; // not in two rows
                widths.Add(ItemWidth(item, stage));
            }
            int total = widths.Sum() + strip.Padding.Horizontal;
            if (stage != TwoRowStage || widths.Count == 0) return total;
            // The narrowest width that wraps into two rows
            for (int w = widths.Max(); ; w++)
            {
                int rows = 1, x = 0;
                foreach (int iw in widths)
                {
                    if (x + iw > w) { rows++; x = 0; }
                    x += iw;
                }
                if (rows <= 2) return w + strip.Padding.Horizontal;
            }
        }

        /// <summary>A button's picture size at a stage (its designed size, scaled as a 48-pixel icon is).</summary>
        private int ItemImage(ToolStripItem item, int stage) =>
            _groupItems.TryGetValue(item, out var d) && d.Image > 0 ? Math.Max(1, (int)Math.Round(d.Image * IconFor(stage) / (double)DesignedIcon)) : 0;

        /// <summary>A button's width at a stage: as designed at stage 0; then its picture plus the border.</summary>
        private int ItemWidth(ToolStripItem item, int stage)
        {
            var d = _groupItems[item];
            if (stage == 0 || d.Image == 0) return d.Size.Width;
            return ItemImage(item, stage) + ButtonBorder;
        }

        /// <summary>A group's need at a stage, from tabControl1's left edge.</summary>
        private int StripNeed(ToolStrip strip, int stage) =>
            tabControl1.DisplayRectangle.Left + Math.Max(0, _stripDesign[strip].Location.X) + StripWidth(strip, stage) + Gap;

        /// <summary>The widest group's need at a stage.</summary>
        private int GroupsNeed(int stage) => _groupStrips.Max(s => StripNeed(s, stage));

        /// <summary>tabControl3's width at a stage (the What-to-do box half as wide from stage 1).</summary>
        private int Tabs3Width(int stage) => stage == 0 ? _tabs3DesignWidth : _tabs3DesignWidth - (_boxDesignWidth - _boxHalfWidth);

        /// <summary>The room for the groups at a stage: from tabControl1's left to where tabControl3 would start.</summary>
        private int GroupsRoom(int stage) => tabControl3.Right - Tabs3Width(stage) - tabControl1.Left;

        private void UpdateToolbarStage()
        {
            if (_staging || _groupStrips.Count == 0 || WindowState == FormWindowState.Minimized) return;
            // Shared: the box halves when the widest group doesn't fit beside it at full size
            int box = GroupsNeed(0) <= GroupsRoom(0) ? 0 : 1;
            // Each group: the first stage that fits the room left (all at 0 while the box is full width)
            int room = GroupsRoom(box);
            var stages = new Dictionary<ToolStrip, int>();
            foreach (ToolStrip strip in _groupStrips)
            {
                int stage = TwoRowStage;
                if (box == 0) stage = 0;
                else for (int s = 0; s < TwoRowStage; s++)
                        if (StripNeed(strip, s) <= room) { stage = s; break; }
                stages[strip] = stage;
            }
            List<ToolStrip> changed = _groupStrips.Where(s => !_stripStage.TryGetValue(s, out int was) || was != stages[s]).ToList();
            if (box == _boxStage && changed.Count == 0) { PlaceTabs(); return; }
            _staging = true;
            try
            {
                SuspendLayout();
                if (box != _boxStage)
                {
                    _boxStage = box;
                    // The What-to-do box, its label and tabControl3 (anchored right: its right edge stays)
                    int right = tabControl3.Right;
                    textBoxWhatToDo.Width = box == 0 ? _boxDesignWidth : _boxHalfWidth;
                    labelWhatToDo.Text = box == 0 ? _labelDesignText : "What to do?";
                    tabControl3.SetBounds(right - Tabs3Width(box), tabControl3.Top, Tabs3Width(box), tabControl3.Height);
                }
                PlaceTabs();
                foreach (ToolStrip strip in changed)
                {
                    _stripStage[strip] = stages[strip];
                    LayOut(strip, stages[strip]);
                }
                if (changed.Count > 0) ApplyIcons();
                ResumeLayout(true);
            }
            finally { _staging = false; }
        }

        /// <summary>tabControl1 reaches to tabControl3 (as designed, a little under it).</summary>
        private void PlaceTabs()
        {
            int width = tabControl3.Left + _tabs1Overlap - tabControl1.Left;
            if (width > 0 && width != tabControl1.Width) tabControl1.Width = width;
        }

        private void LayOut(ToolStrip strip, int stage)
        {
            var design = _stripDesign[strip];
            bool twoRows = stage == TwoRowStage;
            strip.SuspendLayout();
            foreach (ToolStripItem item in strip.Items)
            {
                if (!_groupItems.TryGetValue(item, out var d)) continue;
                item.Margin = twoRows ? Padding.Empty : d.Margin;
                if (item is ToolStripSeparator) item.Available = d.Available && !twoRows;
                if (d.Image == 0) continue;
                // Smaller: exactly the picture plus its border (sizing itself, a button with a big
                // font, as Lists' indent buttons, would stay tall); as designed at stage 0
                if (stage == 0) { item.AutoSize = d.AutoSize; if (!d.AutoSize) item.Size = d.Size; }
                else
                {
                    int side = ItemImage(item, stage) + ButtonBorder;
                    item.AutoSize = false;
                    item.Size = new Size(side, Math.Max(side, IconFor(stage) + ButtonBorder));
                }
            }
            if (twoRows)
            {
                // Docked, a toolbar is as wide as its tab: undocked, it wraps at the width given
                strip.Dock = DockStyle.None;
                strip.LayoutStyle = ToolStripLayoutStyle.Flow;
                if (strip.LayoutSettings is FlowLayoutSettings flow) { flow.FlowDirection = FlowDirection.LeftToRight; flow.WrapContents = true; }
                strip.AutoSize = false;
                int rowHeight = IconFor(stage) + ButtonBorder;
                strip.Location = new Point(Math.Max(0, design.Location.X), 0);
                strip.Size = new Size(StripWidth(strip, stage), 2 * rowHeight + strip.Padding.Vertical);
            }
            else
            {
                strip.LayoutStyle = design.Layout;
                strip.Dock = design.Dock;
                strip.AutoSize = design.AutoSize;
                if (design.Dock == DockStyle.None) strip.Location = design.Location;
                if (!design.AutoSize) strip.Size = design.Size;
            }
            strip.ResumeLayout(true);
        }

        /// <summary>
        /// A group button's picture at the stage's size when it has no SVG: its PNG, scaled once
        /// (smoothly) and kept. Null if it isn't a group button with a PNG.
        /// </summary>
        private Image ScaledPng(ToolStripItem item, int stage)
        {
            if (!_pngOriginals.TryGetValue(item, out Image original)) return null;
            int pixels = ItemImage(item, stage);
            if (pixels == original.Width) return original;
            if (_pngScaled.TryGetValue((item, pixels), out Image known)) return known;
            var b = new Bitmap(pixels, pixels);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(original, new Rectangle(0, 0, pixels, pixels));
            }
            return _pngScaled[(item, pixels)] = b;
        }

        /// <summary>The window can't be narrower than the widest group's two rows need.</summary>
        private void SetMinimumWidth()
        {
            int spare = GroupsRoom(TwoRowStage) - GroupsNeed(TwoRowStage);
            int minWidth = Width - spare;
            if (minWidth > MinimumSize.Width) MinimumSize = new Size(minWidth, MinimumSize.Height);
        }
    }
}
