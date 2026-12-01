using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ClipX2.UI;

namespace ClipX2
{
    /// <summary>
    /// The Favourites toolbar: the tools the user uses most, at the size chosen in Settings
    /// (Display page: Large 5, Medium 6, Small 8, Very small 18 in two rows; <see cref="FavouriteSizes"/>).
    ///
    /// It starts with <see cref="DefaultFavourites"/>, as many as fit. A tool the user has used
    /// at least <see cref="CandidateUses"/> times themselves (not in a PowerButton) is a candidate:
    /// it takes the place of the shown button used least, if it has been used more. The one it
    /// replaces goes to the head of those not shown (it comes back if the bar grows). This is
    /// decided at startup and when the size changes, never while working, so nothing moves under
    /// the mouse. The order is kept in settings (<see cref="DisplaySettings.Favourites"/>).
    ///
    /// Two combined buttons (<see cref="Combinations"/>) run several tools in one click, as one
    /// Undo step. They aren't shown until earned: their own uses and their parts' add up to a
    /// candidate's.
    ///
    /// The first time (no order saved yet), if ClipX 1 kept usage statistics on this computer,
    /// its 18 most used tools come first, most used first (<see cref="ClipX1Favourites"/>).
    /// </summary>
    public partial class Form1
    {
        /// <summary>The Favourites to start with, in order (the combined ones only once earned).</summary>
        internal static readonly string[] DefaultFavourites =
        {
            "foTRM", "chSPE", "chPNC", "liBUL", "edSRC", "liNUM", "ccTIT", "stIIN", "stDIN",
            "fvTSS", "foPAR", "foREM", "soSMA", "chStyle", "ccCAP", "fvRML", "ccREV", "edCRL",
        };

        /// <summary>Own uses (not in PowerButtons) that make a tool a candidate for Favourites.</summary>
        internal const int CandidateUses = 5;

        /// <summary>The most Favourites any size shows (Very small).</summary>
        private static int MaxFavourites => FavouriteSizes.All.Max(s => s.Fits);

        /// <summary>A Favourites-only button that runs several tools, in order, as one Undo step.</summary>
        private sealed class Combination
        {
            public string Tag, Name, Short, Tip;
            public string[] Parts;
        }

        /// <summary>The combined buttons. Their icons, when made: icons\fvTSS.svg, icons\fvRML.svg.</summary>
        private static readonly Combination[] Combinations =
        {
            new Combination { Tag = "fvTSS", Name = "Trim trailing space and single space", Short = "Tr 1sp",
                Tip = "Trim trailing space, then single space: both in one click", Parts = new[] { "foTRA", "foSSP" } },
            new Combination { Tag = "fvRML", Name = "Remove bullets, numbering and line numbers", Short = "No •#",
                Tip = "Remove bullets, numbering and line numbers from the whole text", Parts = new[] { "liRMB", "liREM", "liRLN" } },
        };

        private static Combination CombinationFor(string tag) => Combinations.FirstOrDefault(c => c.Tag == tag);

        private int _favouritesIcon; // the size last laid out (0: not yet)
        private (DockStyle Dock, ToolStripLayoutStyle Layout, bool AutoSize, Point Location, Size Size)? _favouritesDesign;
        private bool _inCombination; // a combined button's parts: not counted as uses of their own

        /************ Usage ************/

        /// <summary>A tool's own uses: all its uses less those in PowerButtons.</summary>
        private static int OwnUses(string tag)
        {
            UsageStatistics u = UsageStatistics.Current;
            int all = u.Total.TryGetValue(tag, out int t) ? t : 0;
            int inButtons = u.PowerButtonTotal.TryGetValue(tag, out int p) ? p : 0;
            return Math.Max(0, all - inButtons);
        }

        /// <summary>A tool's claim to a place: its own uses (a combined button's, with its parts').</summary>
        private static int Score(string tag) =>
            OwnUses(tag) + (CombinationFor(tag)?.Parts.Sum(OwnUses) ?? 0);

        private static bool Earned(string tag) => Score(tag) >= CandidateUses;

        /// <summary>The toolbar button a Favourite copies (the first with its tag); null if none.</summary>
        private ToolStripButton SourceButton(string tag)
        {
            foreach (ToolStrip strip in ToolStrips)
            {
                if (strip == toolStripFavourites) continue;
                foreach (ToolStripItem item in strip.Items)
                    if (item is ToolStripButton b && item.Tag is string t && t == tag) return b;
            }
            return null;
        }

        private bool CanBeFavourite(string tag) => CombinationFor(tag) != null || SourceButton(tag) != null;

        /************ Which buttons ************/

        /// <summary>
        /// The Favourites in order (up to <see cref="MaxFavourites"/>; the first <paramref name="shown"/>
        /// are on the bar), with candidates in the places of the least-used shown buttons.
        /// </summary>
        private List<string> ArrangeFavourites(int shown)
        {
            var list = new List<string>();
            foreach (string tag in AppSettings.Current.Display.Favourites ?? ClipX1Favourites())
                if (!list.Contains(tag) && CanBeFavourite(tag)) list.Add(tag);
            // Up to the most any size shows, from the defaults (a combined button only once earned)
            foreach (string tag in DefaultFavourites)
            {
                if (list.Count >= MaxFavourites) break;
                if (!list.Contains(tag) && (CombinationFor(tag) == null || Earned(tag)) && CanBeFavourite(tag)) list.Add(tag);
            }

            // Candidates not on the bar, most used first
            IEnumerable<string> tools = UsageStatistics.Current.Total.Keys.Concat(Combinations.Select(c => c.Tag)).Distinct();
            List<string> candidates = tools
                .Where(t => Earned(t) && CanBeFavourite(t))
                .Where(t => { int i = list.IndexOf(t); return i < 0 || i >= shown; })
                .OrderByDescending(Score).ToList();
            foreach (string candidate in candidates)
            {
                if (list.Count < shown && !list.Contains(candidate)) { list.Add(candidate); continue; } // a free place on the bar
                // The least used on the bar (the later of equals, so the first places stay put)
                int weakest = 0;
                for (int i = 1; i < Math.Min(shown, list.Count); i++)
                    if (Score(list[i]) <= Score(list[weakest])) weakest = i;
                if (Score(candidate) <= Score(list[weakest])) break; // the rest are used less
                string displaced = list[weakest];
                list.Remove(candidate);                              // from among those not shown
                list[weakest] = candidate;
                list.Insert(Math.Min(shown, list.Count), displaced); // first in line to come back
            }
            if (list.Count > MaxFavourites) list.RemoveRange(MaxFavourites, list.Count - MaxFavourites);
            return list;
        }

        /// <summary>A Favourites button for a tool: a copy of its toolbar button, or a combined one.</summary>
        private ToolStripButton FavouriteButton(string tag)
        {
            var b = new ToolStripButton
            {
                Tag = tag,
                AutoSize = false,
                DisplayStyle = ToolStripItemDisplayStyle.Image,
                ImageScaling = ToolStripItemImageScaling.SizeToFit, // a PNG fits the button; an SVG is drawn to fit (ApplyIcons)
            };
            if (CombinationFor(tag) is Combination c)
            {
                b.Text = c.Short;
                b.ToolTipText = c.Tip;
                b.AccessibleName = c.Name;
                if (!SvgIcons.Has(tag)) // no icon yet: its short name
                {
                    b.DisplayStyle = ToolStripItemDisplayStyle.Text;
                    b.Font = new Font("Segoe UI", 8f);
                }
            }
            else
            {
                ToolStripButton source = SourceButton(tag);
                b.Text = source.Text;
                b.ToolTipText = source.ToolTipText;
                b.AccessibleName = source.AccessibleName;
                b.DisplayStyle = source.DisplayStyle;
                b.Font = source.Font;
                b.Image = source.Image;
                b.ImageTransparentColor = source.ImageTransparentColor;
            }
            WireToolButton(b, tag);
            return b;
        }

        /************ ClipX 1's usage ************/

        private const string ClipX1Stats = @"Software\VB and VBA Program Settings\ClipX-Stats";

        /// <summary>ClipX 1's tools that are one tool in ClipX 2 (their uses added together).</summary>
        private static string ClipX2Tag(string clipX1Tag) => clipX1Tag switch
        {
            "chGRA" => "chSPE", // Spelling & Grammar: one checker
            "foUNI" => "foIND", // Unindent: Indent and Unindent
            "edREP" => "edSRC", // Replace and Search: one Find & Replace (its button)
            _ => clipX1Tag,
        };

        /// <summary>
        /// ClipX 1's own uses of each tool, by ClipX 2 tag: its total uses (ClipX-Stats\TotUsage)
        /// less those in PowerButtons (TotPBUsage). Null if ClipX 1 kept none on this computer.
        /// </summary>
        private static Dictionary<string, int> ClipX1Uses()
        {
            try
            {
                using var total = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ClipX1Stats + @"\TotUsage");
                if (total == null) return null;
                using var inButtons = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ClipX1Stats + @"\TotPBUsage");
                int Count(Microsoft.Win32.RegistryKey key, string name) =>
                    key != null && int.TryParse(Convert.ToString(key.GetValue(name), System.Globalization.CultureInfo.InvariantCulture), out int n) ? n : 0;
                var uses = new Dictionary<string, int>(StringComparer.Ordinal);
                foreach (string name in total.GetValueNames())
                {
                    if (string.IsNullOrWhiteSpace(name)) continue;
                    string tag = ClipX2Tag(name.Trim());
                    int own = Math.Max(0, Count(total, name) - Count(inButtons, name));
                    uses[tag] = (uses.TryGetValue(tag, out int had) ? had : 0) + own;
                }
                return uses;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is System.IO.IOException)
            {
                return null;
            }
        }

        /// <summary>
        /// The first Favourites from ClipX 1's usage: its most used tools that ClipX 2 has buttons
        /// for, most used first (a combined button by its parts' uses, once they reach
        /// <see cref="CandidateUses"/>), up to <see cref="MaxFavourites"/>; equals in the defaults'
        /// order. Empty if ClipX 1 kept no statistics (then the defaults).
        /// </summary>
        private List<string> ClipX1Favourites()
        {
            Dictionary<string, int> uses = ClipX1Uses();
            if (uses == null) return new List<string>();
            int Uses(string tag) => uses.TryGetValue(tag, out int n) ? n : 0;
            int ScoreOf(string tag) => CombinationFor(tag) is Combination c ? c.Parts.Sum(Uses) : Uses(tag);
            int Order(string tag) { int i = Array.IndexOf(DefaultFavourites, tag); return i < 0 ? int.MaxValue : i; }
            return uses.Keys.Concat(Combinations.Select(c => c.Tag)).Distinct()
                .Where(t => CanBeFavourite(t) && (CombinationFor(t) == null ? ScoreOf(t) > 0 : ScoreOf(t) >= CandidateUses))
                .OrderByDescending(ScoreOf).ThenBy(Order).ThenBy(t => t, StringComparer.Ordinal)
                .Take(MaxFavourites).ToList();
        }

        /************ Layout ************/

        /// <summary>
        /// The Favourites at the chosen size: which buttons (<see cref="ArrangeFavourites"/>), then
        /// their layout. Only when the size changes (and at startup).
        /// </summary>
        private void ApplyFavouritesSize()
        {
            FavouriteSizes.Choice size = FavouriteSizes.For(AppSettings.Current.Display.FavouritesIcon);
            if (size.Icon == _favouritesIcon) return;
            _favouritesIcon = size.Icon;
            ToolStrip strip = toolStripFavourites;
            _favouritesDesign ??= (strip.Dock, strip.LayoutStyle, strip.AutoSize, strip.Location, strip.Size);
            var design = _favouritesDesign.Value;
            bool twoRows = size.Rows > 1;

            List<string> order = ArrangeFavourites(size.Fits);
            List<string> saved = AppSettings.Current.Display.Favourites;
            if (saved == null || !order.SequenceEqual(saved))
            {
                AppSettings.Current.Display.Favourites = order;
                AppSettings.Current.Save();
            }

            strip.SuspendLayout();
            foreach (ToolStripItem old in strip.Items.Cast<ToolStripItem>().ToList())
            {
                _iconSizes.Remove(old);
                old.Dispose();
            }
            strip.Items.Clear();
            strip.ImageScalingSize = new Size(size.Icon, size.Icon);
            foreach (string tag in order.Take(size.Fits))
            {
                ToolStripButton b = FavouriteButton(tag);
                b.Size = new Size(size.Button, size.Button);
                b.Margin = twoRows ? Padding.Empty : new Padding(0, 1, 0, 2); // two rows just fit the page's height
                strip.Items.Add(b);
            }
            if (twoRows)
            {
                // Docked, a toolbar is as wide as its page but won't wrap: undocked, it wraps at its width
                strip.Dock = DockStyle.None;
                strip.LayoutStyle = ToolStripLayoutStyle.Flow;
                if (strip.LayoutSettings is FlowLayoutSettings flow) { flow.FlowDirection = FlowDirection.LeftToRight; flow.WrapContents = true; }
                strip.AutoSize = false;
                strip.Location = new Point(design.Location.X, 0);
                strip.Size = new Size(design.Size.Width, size.Rows * size.Button + strip.Padding.Vertical);
            }
            else
            {
                strip.LayoutStyle = design.Layout;
                strip.Dock = design.Dock;
                strip.AutoSize = design.AutoSize;
                if (design.Dock == DockStyle.None) strip.Location = design.Location;
            }
            strip.ResumeLayout(true);
            // Not before InitIcons: ApplyIcons remembers each button's size the first time, and the
            // small Settings and About buttons only get theirs in InitAppButtons
            if (_iconsReady) ApplyIcons();
        }

        /************ Combined buttons ************/

        /// <summary>A combined button: its tools in turn, with their last-used options, as one Undo step.</summary>
        private void RunCombination(string tag)
        {
            Combination c = CombinationFor(tag);
            if (c == null) return;
            ClipXRichTextBox box = richTextBox1;
            var said = new List<string>();
            _inCombination = true;
            try
            {
                using (box.BeginBulkEdit())
                using (box.BeginUndoGroup())
                    foreach (string part in c.Parts)
                    {
                        RunTool(part, ToolTrigger.PowerButton); // at once, the whole text, last-used options
                        if (!string.IsNullOrEmpty(toolStripLabelStatus.Text)) said.Add(toolStripLabelStatus.Text);
                    }
            }
            finally { _inCombination = false; }
            _lastTool = tag; // Ctrl+R repeats the combination
            ShowStatus(c.Name + (said.Count > 0 ? ": " + string.Join("; ", said) : ""));
        }
    }
}
