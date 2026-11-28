using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ClipX2.UI;

namespace ClipX2
{
    /// <summary>
    /// The toolbar icons, drawn from SVG (<see cref="SvgIcons"/>): every button with a tag and an
    /// image gets the SVG named after its tag, if there is one, at the size its picture had in the
    /// designer (the PNG stays where there is no SVG; buttons showing text are left alone). Drawn
    /// again when the icon style changes (<see cref="SvgIcons.Changed"/>), and by
    /// <see cref="ApplyIcons"/> with a new scale when the toolbars change size.
    /// </summary>
    public partial class Form1
    {
        /// <summary>Each button's icon size at scale 1 (its picture's size in the designer).</summary>
        private readonly Dictionary<ToolStripItem, Size> _iconSizes = new Dictionary<ToolStripItem, Size>();
        private float _iconScale = 1f;

        private void InitIcons()
        {
            ApplyIcons();
            SvgIcons.Changed += IconStyleChanged;
            Disposed += (s, e) => SvgIcons.Changed -= IconStyleChanged;
        }

        private void IconStyleChanged(object sender, EventArgs e)
        {
            if (IsDisposed) return;
            if (IsHandleCreated) BeginInvoke(new Action(() => ApplyIcons()));
            else ApplyIcons();
        }

        /// <summary>
        /// Draws the toolbar icons at <paramref name="scale"/> times their designed size (null:
        /// the scale last used). For bigger or smaller toolbars, and after a style change.
        /// </summary>
        internal void ApplyIcons(float? scale = null)
        {
            _iconScale = scale ?? _iconScale;
            foreach (ToolStrip strip in AllToolStrips(this))
            {
                strip.SuspendLayout();
                foreach (ToolStripItem item in strip.Items)
                {
                    if (!(item.Tag is string tag) || tag.Length == 0) continue;
                    if (item.DisplayStyle != ToolStripItemDisplayStyle.Image && item.DisplayStyle != ToolStripItemDisplayStyle.ImageAndText) continue;
                    if (!SvgIcons.Has(tag)) continue;
                    if (!_iconSizes.TryGetValue(item, out Size size))
                        _iconSizes[item] = size = item.ImageScaling == ToolStripItemImageScaling.None && item.Image != null ? item.Image.Size : strip.ImageScalingSize;
                    Size wanted = new Size(Math.Max(1, (int)Math.Round(size.Width * _iconScale)), Math.Max(1, (int)Math.Round(size.Height * _iconScale)));
                    Image icon = SvgIcons.Get(tag, wanted);
                    if (icon != null) item.Image = icon;
                }
                strip.ResumeLayout();
            }
        }

        /// <summary>Every toolbar on the form, on any tab or panel.</summary>
        private static IEnumerable<ToolStrip> AllToolStrips(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is ToolStrip strip) yield return strip;
                foreach (ToolStrip inner in AllToolStrips(c)) yield return inner;
            }
        }
    }
}
