using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Svg;

namespace ClipX2.UI
{
    /// <summary>
    /// ClipX's icons, drawn from the SVG files in the icons folder (built into the program as
    /// ClipX2.Icons.&lt;name&gt;.svg) at exactly the size wanted, so they stay sharp at any size.
    ///
    /// An icon is found by name (a toolbar button's tag: foTRM): first the version for the UI
    /// language (ccTIT_en), then the plain one (ccTIT); names ignore capitals. Each drawing is kept
    /// in memory, by name and size, for the session. When the style changes (the UI language, and
    /// later an icon set such as Classic or Fluent, or dark mode), <see cref="SetStyle"/> drops them
    /// and raises <see cref="Changed"/>, so whatever shows icons draws them again; a toolbar that
    /// changes size just asks for the new size.
    /// </summary>
    internal static class SvgIcons
    {
        private const string Prefix = "ClipX2.Icons.";

        private static readonly object _lock = new object();
        private static Dictionary<string, string> _resources;  // lower-case name → resource name
        private static readonly Dictionary<string, SvgDocument> _documents = new Dictionary<string, SvgDocument>(StringComparer.Ordinal);
        private static readonly Dictionary<(string, int, int), Bitmap> _drawn = new Dictionary<(string, int, int), Bitmap>();

        /// <summary>The UI language (two letters): icons with words in them have a version for each.</summary>
        public static string Language { get; private set; } = "en";

        /// <summary>
        /// The icon set: "" for the standard icons. For the future (Classic, Fluent…): a set's
        /// icons would be named &lt;name&gt;.&lt;set&gt;.svg, falling back to the standard ones.
        /// </summary>
        public static string IconSet { get; private set; } = "";

        /// <summary>For the future: icons drawn for a dark background (a set of their own, or recoloured).</summary>
        public static bool Dark { get; private set; }

        /// <summary>The style changed: icons should be drawn again (toolbars, panels, the PowerButton editor).</summary>
        public static event EventHandler Changed;

        /// <summary>Changes the language, icon set or dark mode; drawings made in the old style go.</summary>
        public static void SetStyle(string language = null, string iconSet = null, bool? dark = null)
        {
            lock (_lock)
            {
                Language = language ?? Language;
                IconSet = iconSet ?? IconSet;
                Dark = dark ?? Dark;
                foreach (Bitmap b in _drawn.Values) b.Dispose();
                _drawn.Clear();
            }
            Changed?.Invoke(null, EventArgs.Empty);
        }

        /// <summary>Whether there is an icon of that name (in the language, or plain).</summary>
        public static bool Has(string name) => Resolve(name) != null;

        /// <summary>
        /// The icon drawn at <paramref name="size"/> (in pixels; the picture fitted in, its shape
        /// kept, centred); null if there is none or it can't be drawn. The image is shared: don't
        /// dispose of it.
        /// </summary>
        public static Image Get(string name, Size size)
        {
            if (size.Width <= 0 || size.Height <= 0) return null;
            string resource = Resolve(name);
            if (resource == null) return null;
            lock (_lock)
            {
                var key = (resource, size.Width, size.Height);
                if (_drawn.TryGetValue(key, out Bitmap known)) return known;
                Bitmap drawn = Draw(resource, size);
                if (drawn != null) _drawn[key] = drawn;
                return drawn;
            }
        }

        /// <summary>The icon at <paramref name="pixels"/> × <paramref name="pixels"/>.</summary>
        public static Image Get(string name, int pixels) => Get(name, new Size(pixels, pixels));

        /// <summary>Windows' own close-button red, behind Close_active (a white cross) under the mouse.</summary>
        public static readonly Color CloseRed = Color.FromArgb(196, 43, 28);

        /// <summary>
        /// Makes <paramref name="button"/> a close cross for places without Windows' own (side
        /// panels, popups): Close_inactive, and under the mouse Close_active on Windows' close red,
        /// as a window's own close button, drawn at <paramref name="pixels"/>. Left as it is if
        /// the icons aren't there.
        /// </summary>
        public static void MakeCloseButton(System.Windows.Forms.ButtonBase button, int pixels)
        {
            if (!Has("Close_inactive")) return;
            bool over = false;
            void Show() => button.Image = Get(over ? (Has("Close_active") ? "Close_active" : "Close_inactive") : "Close_inactive", pixels);
            button.Text = "";
            button.ImageAlign = ContentAlignment.MiddleCenter;
            if (button is System.Windows.Forms.Button b && b.FlatStyle == System.Windows.Forms.FlatStyle.Flat && Has("Close_active"))
            {
                b.FlatAppearance.MouseOverBackColor = CloseRed;
                b.FlatAppearance.MouseDownBackColor = Color.FromArgb(148, 32, 21);
            }
            button.MouseEnter += (s, e) => { over = true; Show(); };
            button.MouseLeave += (s, e) => { over = false; Show(); };
            EventHandler restyled = (s, e) => { if (button.IsDisposed) return; if (button.IsHandleCreated) button.BeginInvoke(new Action(Show)); else Show(); };
            Changed += restyled;
            button.Disposed += (s, e) => Changed -= restyled;
            Show();
        }

        /************ Finding and drawing ************/

        private static string Resolve(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Dictionary<string, string> all = Resources();
            foreach (string candidate in Candidates(name))
                if (all.TryGetValue(candidate.ToLowerInvariant(), out string resource)) return resource;
            return null;
        }

        /// <summary>The names to try, best first: the set's in the language, the set's, then the standard ones.</summary>
        private static IEnumerable<string> Candidates(string name)
        {
            if (IconSet.Length > 0)
            {
                yield return $"{name}_{Language}.{IconSet}";
                yield return $"{name}.{IconSet}";
            }
            yield return $"{name}_{Language}";
            yield return name;
        }

        private static Dictionary<string, string> Resources()
        {
            lock (_lock)
            {
                if (_resources != null) return _resources;
                _resources = Assembly.GetExecutingAssembly().GetManifestResourceNames()
                    .Where(r => r.StartsWith(Prefix, StringComparison.Ordinal) && r.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
                    .ToDictionary(r => r.Substring(Prefix.Length, r.Length - Prefix.Length - 4).ToLowerInvariant(), r => r);
                return _resources;
            }
        }

        /// <summary>How many times bigger an icon is drawn before it is scaled down to size.</summary>
        private const int Supersample = 4;

        /// <summary>The largest drawing made for scaling down (big icons are drawn less oversized).</summary>
        private const int MaxDrawn = 1024;

        /// <summary>
        /// The picture <paramref name="factor"/> times smaller: each block of factor × factor
        /// pixels averaged (colours weighted by how opaque they are, so edges don't darken).
        /// </summary>
        private static Bitmap Average(Bitmap big, int factor)
        {
            if (factor == 1) return (Bitmap)big.Clone();
            int w = big.Width / factor, h = big.Height / factor;
            var small = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            BitmapData src = big.LockBits(new Rectangle(0, 0, w * factor, h * factor), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            BitmapData dst = small.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                var inRow = new byte[src.Stride * factor];
                var outRow = new byte[dst.Stride];
                int n = factor * factor;
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(src.Scan0 + y * factor * src.Stride, inRow, 0, src.Stride * factor);
                    for (int x = 0; x < w; x++)
                    {
                        long a = 0, r = 0, g = 0, b = 0;
                        for (int j = 0; j < factor; j++)
                            for (int i = 0; i < factor; i++)
                            {
                                int k = j * src.Stride + (x * factor + i) * 4; // B, G, R, A
                                int alpha = inRow[k + 3];
                                a += alpha; b += inRow[k] * alpha; g += inRow[k + 1] * alpha; r += inRow[k + 2] * alpha;
                            }
                        int o = x * 4;
                        if (a == 0) { outRow[o] = outRow[o + 1] = outRow[o + 2] = outRow[o + 3] = 0; continue; }
                        outRow[o] = (byte)((b + a / 2) / a);
                        outRow[o + 1] = (byte)((g + a / 2) / a);
                        outRow[o + 2] = (byte)((r + a / 2) / a);
                        outRow[o + 3] = (byte)((a + n / 2) / n);
                    }
                    Marshal.Copy(outRow, 0, dst.Scan0 + y * dst.Stride, dst.Stride);
                }
            }
            finally
            {
                big.UnlockBits(src);
                small.UnlockBits(dst);
            }
            return small;
        }

        private static Bitmap Draw(string resource, Size size)
        {
            try
            {
                if (!_documents.TryGetValue(resource, out SvgDocument doc))
                {
                    using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
                    doc = stream == null ? null : SvgDocument.Open<SvgDocument>(stream);
                    _documents[resource] = doc;
                }
                if (doc == null) return null;

                // Fitted in, its shape kept, centred
                SizeF natural = doc.GetDimensions();
                if (natural.Width <= 0 || natural.Height <= 0) natural = new SizeF(size.Width, size.Height);
                float scale = Math.Min(size.Width / natural.Width, size.Height / natural.Height);
                int w = Math.Max(1, (int)Math.Round(natural.Width * scale)), h = Math.Max(1, (int)Math.Round(natural.Height * scale));
                // Drawn at four times the size, then each 4 × 4 block of pixels averaged into one:
                // SVG.NET draws text without anti-aliasing, and averaging (unlike smooth scaling,
                // which blurs) gives edges as crisp as Inkscape's own export
                int factor = Math.Max(1, Math.Min(Supersample, MaxDrawn / Math.Max(w, h)));
                var bitmap = new Bitmap(size.Width, size.Height, PixelFormat.Format32bppArgb);
                using (Bitmap picture = doc.Draw(w * factor, h * factor))
                using (Bitmap small = Average(picture, factor))
                using (Graphics g = Graphics.FromImage(bitmap))
                    g.DrawImageUnscaled(small, (size.Width - w) / 2, (size.Height - h) / 2);
                return bitmap;
            }
            catch (Exception ex) // a faulty file: no icon, rather than no ClipX
            {
                Debug.WriteLine($"SvgIcons: {resource} couldn't be drawn: {ex.Message}");
                return null;
            }
        }
    }
}
