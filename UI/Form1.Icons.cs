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
        private bool _iconsReady; // InitIcons has run: the buttons have their final sizes

        private void InitIcons()
        {
            _iconsReady = true;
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
                    // The tool groups' toolbars: the size for the window's width (Form1.Toolbars.cs)
                    bool group = IsGroupStrip(strip);
                    if (!SvgIcons.Has(tag))
                    {
                        if (group && ScaledPng(item, StageOf(strip)) is Image png) item.Image = png; // no SVG: the PNG, scaled
                        continue;
                    }
                    if (!_iconSizes.TryGetValue(item, out Size size))
                        _iconSizes[item] = size = item.ImageScaling != ToolStripItemImageScaling.None ? strip.ImageScalingSize
                            : item.Image != null ? item.Image.Size
                            : new Size(DesignedIcon, DesignedIcon); // SVG only, shown at its own size: a full-size icon
                    float itemScale = group ? GroupIconPixels(strip) / (float)DesignedIcon : _iconScale;
                    Size wanted = new Size(Math.Max(1, (int)Math.Round(size.Width * itemScale)), Math.Max(1, (int)Math.Round(size.Height * itemScale)));
                    // Favourites: the icon fills its button (as sized in the designer), whatever the PNG's size
                    if (strip == toolStripFavourites && !item.AutoSize)
                        wanted = new Size(Math.Max(1, item.Width - ButtonBorder), Math.Max(1, item.Height - ButtonBorder));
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
