using System;
using System.Windows.Forms;
using ClipX2.TextEngine.Expansion;

namespace ClipX2.UI
{
    /// <summary>
    /// Runs Auto-Expand on ClipX's text: the selection, or all of it, with the always-on set and
    /// a named one. A PowerButton's Auto-Expand task (pbEXP) names its set by Id, or one of
    /// <see cref="None"/>, <see cref="Ask"/> and <see cref="Last"/>.
    /// </summary>
    internal static class AutoExpandRunner
    {
        public const string Tag = "pbEXP";
        /// <summary>The help page (help.php?id=pbEXP).</summary>
        public const string HelpTag = Tag;

        /// <summary>A PowerButton's choice: the always-on set alone.</summary>
        public const string None = "none";
        /// <summary>A PowerButton's choice: ask which set each time.</summary>
        public const string Ask = "ask";
        /// <summary>A PowerButton's choice: the set last run.</summary>
        public const string Last = "last";

        /// <summary>Expands with the always-on set and <paramref name="set"/> (null: the always-on set alone). The status bar's message.</summary>
        public static string Run(ClipXRichTextBox box, ExpansionSet set)
        {
            AutoExpandSettings s = AppSettings.Current.AutoExpand;
            var expander = new Expander(set == null ? new[] { s.Always } : new[] { s.Always, set });
            if (expander.Count == 0)
                return "Auto-Expand has no abbreviations yet: add them in Settings, General, Auto-Expand…";
            int n = FormatTools.Expand(box, expander);
            string from = set == null ? "" : $" ({set.Name})";
            return n == 0 ? "No abbreviations to expand" + from
                : n == 1 ? "1 abbreviation expanded" + from
                : $"{n:N0} abbreviations expanded" + from;
        }

        /// <summary>A PowerButton's Auto-Expand task: its choice of set worked out, then run. The status bar's message.</summary>
        public static string RunChoice(ClipXRichTextBox box, string choice, IWin32Window owner)
        {
            AppSettings settings = AppSettings.Current;
            AutoExpandSettings s = settings.AutoExpand;
            ExpansionSet set;
            string note = "";
            switch (choice ?? Last)
            {
                case None: set = null; break;
                case Last: set = s.Find(s.LastSet); break;
                case Ask:
                    using (var dialog = new ChooseSetDialog(s))
                    {
                        if (dialog.ShowDialog(owner) != DialogResult.OK) return "Auto-Expand cancelled";
                        set = dialog.Chosen;
                    }
                    s.LastSet = set?.Id;
                    settings.Save();
                    break;
                default:
                    set = Guid.TryParse(choice, out Guid id) ? s.Find(id) : null;
                    if (set == null) note = " (its set has been deleted: the always-on set alone)";
                    break;
            }
            return Run(box, set) + note;
        }

        /// <summary>How a PowerButton's choice reads: "Board meeting", "None"…</summary>
        public static string Describe(string choice)
        {
            AutoExpandSettings s = AppSettings.Current.AutoExpand;
            return choice switch
            {
                None => "None (the always-on set only)",
                Ask => "Ask each time",
                Last => "The set last run",
                null => "The set last run",
                _ => Guid.TryParse(choice, out Guid id) && s.Find(id) is ExpansionSet set ? set.Name : "(a deleted set)",
            };
        }
    }
}
