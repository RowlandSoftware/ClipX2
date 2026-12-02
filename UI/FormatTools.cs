using System;
using System.Collections.Generic;
using System.Linq;
using ClipX2.TextEngine;

namespace ClipX2.UI
{
    /// <summary>
    /// The Format tools on the editor (see <see cref="LineFormatter"/>): the selected lines, or the
    /// whole text if nothing is selected. Edits go in place (formatting kept in rich text), as one
    /// Undo step, and the lines stay selected. Each returns a short message for the status bar.
    /// </summary>
    internal static class FormatTools
    {
        public static string TrimWhiteSpace(ClipXRichTextBox box) =>
            Removed(Run(box, (t, f, e) => LineFormatter.Trim(t, f, e, leading: true)));

        public static string TrimTrailing(ClipXRichTextBox box) =>
            Removed(Run(box, (t, f, e) => LineFormatter.Trim(t, f, e, leading: false)));

        public static string SingleSpace(ClipXRichTextBox box) =>
            Removed(Run(box, LineFormatter.SingleSpace));

        public static string Indent(ClipXRichTextBox box, IndentOptions o) =>
            Run(box, (t, f, e) => LineFormatter.Indent(t, f, e, o)).Edits > 0 ? "Indent increased" : "Nothing to indent";

        public static string Unindent(ClipXRichTextBox box, IndentOptions o) =>
            Run(box, (t, f, e) => LineFormatter.Unindent(t, f, e, o)).Edits > 0 ? "Indent reduced" : "No line starts with that indent";

        /// <summary>
        /// Increase / decrease indent in plain text (Styles tab, Tab, Shift+Tab): the selected
        /// lines, or the caret's line (not the whole text, unlike the Format tools). The caret
        /// stays with its text; selected lines stay selected.
        /// </summary>
        public static string IndentHere(ClipXRichTextBox box, IndentOptions o, bool increase,
            BulletOptions bullets = null, NumberOptions numbers = null)
        {
            string text = box.Text;
            (int start, int length) = box.TextSelection();
            List<TextEdit> edits = increase
                ? LineFormatter.Indent(text, start, start + length, o)
                : LineFormatter.Unindent(text, start, start + length, o);
            if (edits.Count == 0) return increase ? "Nothing to indent" : "No line starts with that indent";

            // Then, on the indented text, typed lists follow their new levels: bullets • ◦ ▪,
            // numbers 1 → a → i and renumbered
            string indented = ListFormatter.Apply(text, edits);
            int s1 = Map(edits, start), e1 = Map(edits, start + length);
            var follow = new List<TextEdit>();
            if (bullets != null) follow.AddRange(ListFormatter.RebulletEdits(indented, s1, e1, bullets));
            if (numbers != null) follow.AddRange(ListFormatter.RenumberEdits(indented, s1, e1, numbers));
            follow.Sort((a, b) => a.Start.CompareTo(b.Start));
            string result = ListFormatter.Apply(indented, follow);
            int s2 = Map(follow, s1), e2 = Map(follow, e1);

            // All of it as one change (one Undo step): the stretch between what is unchanged at either end
            int prefix = 0, max = Math.Min(text.Length, result.Length);
            while (prefix < max && text[prefix] == result[prefix]) prefix++;
            int suffix = 0;
            while (suffix < max - prefix && text[text.Length - 1 - suffix] == result[result.Length - 1 - suffix]) suffix++;
            using (box.BeginBulkEdit())
            {
                box.ApplyEdits(new[] { new TextEdit(prefix, text.Length - prefix - suffix, result.Substring(prefix, result.Length - prefix - suffix)) });
                if (length > 0)
                {
                    // The whole lines stay selected
                    int from = result.LastIndexOf('\n', Math.Max(0, s2 - 1)) + 1;
                    if (s2 == 0) from = 0;
                    int to = result.IndexOf('\n', Math.Max(s2, e2 - 1));
                    if (to < 0) to = result.Length;
                    box.SelectText(from, Math.Max(0, to - from));
                }
                else box.SelectText(s2, 0); // the caret stays with its text
            }
            return increase ? "Indent increased" : "Indent reduced";
        }

        /// <summary>
        /// Where a position goes when the edits are made: text inserted at it (an indent at the
        /// line start) goes before it; a marker replaced from it stays after it.
        /// </summary>
        private static int Map(List<TextEdit> edits, int position)
        {
            int delta = 0;
            foreach (TextEdit e in edits) // in text order
            {
                if (e.Start > position) break;
                if (e.Length == 0) { delta += e.Replacement.Length; continue; }                   // inserted at or before it
                if (e.Start == position) break;                                                    // replaced from it: it stays in front
                if (e.Start + e.Length <= position) { delta += e.Replacement.Length - e.Length; continue; } // all before it
                return e.Start + delta;                                                            // inside a replaced stretch: its start
            }
            return position + delta;
        }

        public static string TabsToSpaces(ClipXRichTextBox box) =>
            Run(box, LineFormatter.TabsToSpaces).Edits > 0 ? "Tabs converted to spaces" : "No tabs";

        public static string SpacesToTabs(ClipXRichTextBox box) =>
            Run(box, LineFormatter.SpacesToTabs).Edits > 0 ? "Spaces converted to tabs" : "No runs of spaces";

        public static string RemoveExtraLines(ClipXRichTextBox box, RemoveLinesOptions o) =>
            Removed(Run(box, (t, f, e) => LineFormatter.RemoveExtraLines(t, f, e, o)));

        /// <summary>Paragraph: lines rejoined; in rich text, headings (each level) stay apart from other lines.</summary>
        public static string Paragraph(ClipXRichTextBox box) =>
            Removed(Run(box, (t, f, e) =>
            {
                Dictionary<int, int> levels = box.HeadingLevels(f, e);
                return LineFormatter.Paragraph(t, f, e, start => levels.TryGetValue(start, out int level) ? level : 0);
            }));

        /// <summary>Strip email quote marks (edSTR): whole lines; "n characters removed", as ClipX 1.</summary>
        public static string StripEmail(ClipXRichTextBox box)
        {
            var result = Run(box, LineFormatter.StripQuoteMarks);
            return result.Edits == 0 ? "No quoted lines (starting with > or |)" : Removed(result);
        }

        /// <summary>Plain text only (as ClipX 1): rich text wraps to the window.</summary>
        public static string WordWrap(ClipXRichTextBox box, bool richText, WordWrapOptions o)
        {
            if (richText) return "Word wrap is for plain text (rich text wraps to the window)";
            ClipX2.TextEngine.Hyphenation.Hyphenator hyphenator = o.Hyphenate ? WordWrapHyphenator() : null;
            string message = Run(box, (t, f, e) => LineFormatter.WordWrap(t, f, e, o, "\n", hyphenator)).Edits > 0
                ? $"Wrapped at {o.Width} characters" : "Nothing to wrap";
            if (o.Hyphenate && hyphenator == null) message += $" (not hyphenated: no hyphenation patterns for {SpellingLanguage})";
            return message;
        }

        /// <summary>The text's language, taken to be the spelling language (as Statistics).</summary>
        public static string SpellingLanguage => AppSettings.Current.Spelling.Language ?? "en_GB";

        /// <summary>The hyphenation patterns for the spelling language (downloaded with its dictionary; English comes with ClipX); null if none.</summary>
        public static ClipX2.TextEngine.Hyphenation.Hyphenator WordWrapHyphenator() => HyphenationFiles.For(SpellingLanguage);

        /************ Lists: line numbers ************/

        public static string LineNumbers(ClipXRichTextBox box, LineNumberOptions o) =>
            Run(box, (t, f, e) => TextEngine.LineNumbers.Add(t, f, e, o)).Edits > 0 ? "Lines numbered" : "No lines to number";

        public static string RemoveLineNumbers(ClipXRichTextBox box) =>
            Run(box, TextEngine.LineNumbers.Remove).Edits > 0 ? "Line numbers removed" : "No line numbers found";

        /************ Edit group: decoding ************/

        public static string DecodeUrl(ClipXRichTextBox box) => Decode(box, TextDecoder.Url, "URL escape");
        public static string DecodeHtml(ClipXRichTextBox box) => Decode(box, TextDecoder.Html, "HTML entity", "HTML entities");
        public static string DecodeUtf8(ClipXRichTextBox box) => Decode(box, TextDecoder.Utf8, "UTF-8 character");
        public static string DecodeMime(ClipXRichTextBox box) => Decode(box, TextDecoder.Mime, "MIME code");

        private static string Decode(ClipXRichTextBox box, Func<string, int, int, List<TextEdit>> make, string one, string many = null)
        {
            int n = InPlace(box, make);
            return n == 0 ? $"Nothing to decode: no {many ?? one + "s"} found"
                : n == 1 ? $"Decoded 1 {one}" : $"Decoded {n:N0} {many ?? one + "s"}";
        }

        /************ Edit group: characters ************/

        public static string PlainCharacters(ClipXRichTextBox box)
        {
            int n = InPlace(box, Typography.PlainCharacters);
            return n == 0 ? "No special characters" : n == 1 ? "1 character made plain" : $"{n:N0} characters made plain";
        }

        /// <summary>Curly quotes; mentions paragraphs whose double quotes don't pair up (as ClipX 1 did).</summary>
        public static string CurlyQuotes(ClipXRichTextBox box)
        {
            Typography.CurlyResult result = null;
            int n = InPlace(box, (t, f, e) => (result = Typography.CurlyQuotes(t, f, e)).Edits);
            string done = n == 0 ? "No straight quotes, -- or ..." : n == 1 ? "1 change" : $"{n:N0} changes";
            int odd = result?.Unmatched.Count ?? 0;
            return odd == 0 ? done
                : done + (odd == 1 ? "; a paragraph has" : $"; {odd} paragraphs have") + " unpaired double quotes (fine if a quotation runs on)";
        }

        /// <summary>Auto-Expand: the abbreviations in the selection, or all the text, expanded. The number expanded.</summary>
        public static int Expand(ClipXRichTextBox box, ClipX2.TextEngine.Expansion.Expander expander) =>
            InPlace(box, (t, f, e) => expander.Expand(t, f, e, DateTime.Now));

        public static string RegulariseLineEnds(ClipXRichTextBox box)
        {
            int n = InPlace(box, (t, f, e) => Typography.RegulariseLineEnds(t, f, e));
            return n == 0 ? "Line ends are already regular" : n == 1 ? "1 line end regularised" : $"{n:N0} line ends regularised";
        }

        /// <summary>
        /// Applies edits to the selection exactly as selected (characters can sit anywhere in a
        /// line), or the whole text; what was selected stays selected. One Undo step, formatting
        /// kept. Returns the number of edits.
        /// </summary>
        private static int InPlace(ClipXRichTextBox box, Func<string, int, int, List<TextEdit>> make)
        {
            string text = box.Text;
            (int selStart, int selLength) = box.TextSelection(); // Text positions (a table's marks aren't in Text)
            bool hadSelection = selLength > 0;
            int from = hadSelection ? selStart : 0;
            int to = hadSelection ? from + selLength : text.Length;
            List<TextEdit> edits = make(text, from, to);
            if (edits.Count == 0) return 0;
            int delta = edits.Sum(e => e.Replacement.Length - e.Length);
            using (box.BeginBulkEdit())
            {
                box.ApplyEdits(edits);
                if (hadSelection) box.SelectText(from, Math.Max(0, to + delta - from));
                else box.Select(0, 0);
            }
            return edits.Count;
        }

        /// <summary>Applies a tool's edits to the scope and reselects the lines.</summary>
        private static (int Edits, int Delta) Run(ClipXRichTextBox box, Func<string, int, int, List<TextEdit>> make)
        {
            string text = box.Text;
            (int selStart, int selLength) = box.TextSelection(); // Text positions (a table's marks aren't in Text)
            bool hadSelection = selLength > 0;
            int from = hadSelection ? selStart : 0;
            int to = hadSelection ? from + selLength : text.Length;
            List<ListFormatter.Line> lines = ListFormatter.LinesIn(text, from, to);
            List<TextEdit> edits = make(text, from, to);
            if (edits.Count == 0) return (0, 0);

            int delta = edits.Sum(e => e.Replacement.Length - e.Length);
            using (box.BeginBulkEdit())
            {
                box.ApplyEdits(edits);
                if (hadSelection && lines.Count > 0)
                {
                    int length = box.Text.Length; // Text positions
                    int start = Math.Min(lines[0].Start, length);
                    int end = Math.Min(length, lines[lines.Count - 1].End + delta);
                    box.SelectText(start, Math.Max(0, end - start));
                }
                else box.Select(0, 0);
            }
            return (edits.Count, delta);
        }

        /// <summary>"n characters removed", as ClipX 1.</summary>
        private static string Removed((int Edits, int Delta) result)
        {
            if (result.Edits == 0) return "Nothing to change";
            int removed = -result.Delta;
            return removed == 1 ? "1 character removed"
                : removed >= 0 ? $"{removed:N0} characters removed"
                : $"{-removed:N0} characters added";
        }
    }
}
