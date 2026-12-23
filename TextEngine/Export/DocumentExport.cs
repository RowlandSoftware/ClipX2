using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using ClipX2.TextEngine.Import;

namespace ClipX2.TextEngine.Export
{
    /// <summary>Turns a <see cref="FormattedDocument"/> into HTML or plain text for the clipboard.</summary>
    public static partial class DocumentExport
    {
        /// <summary>One level of indentation in rich text (points): a tab in plain text.</summary>
        private const float IndentStep = 36f;

        /// <summary>
        /// Plain text, one line per paragraph. List numbers and bullets are written out as plain
        /// characters, each followed by a tab ("1.\t", "•\t"), as ClipX 1 typed them, with a tab per nesting level.
        /// </summary>
        public static string ToPlainText(FormattedDocument doc, string newLine = "\r\n")
        {
            var labels = GetListLabels(doc);
            var sb = new StringBuilder();
            for (int i = 0; i < doc.Paragraphs.Count; i++)
            {
                if (i > 0) sb.Append(newLine);
                FormattedParagraph p = doc.Paragraphs[i];

                // (an empty item, such as a blank line kept inside a numbered list, stays an empty line)
                if (p.ListKind != ListKind.None && !p.Runs.TrueForAll(r => r.Text.Length == 0))
                {
                    sb.Append('\t', p.ListLevel);
                    if (labels[i].Label.Length > 0) sb.Append(labels[i].Label).Append('\t'); // as a typed list (ClipX 1's default: a tab)
                }
                else if (p.ListKind == ListKind.None && p.LeftIndent >= IndentStep / 2 && !p.Runs.TrueForAll(r => r.Text.Length == 0))
                    sb.Append('\t', (int)System.Math.Round(p.LeftIndent / IndentStep)); // an indented paragraph: a tab per half inch
                foreach (FormattedRun run in p.Runs)
                    sb.Append(run.Text.Replace("\v", newLine));
            }
            return sb.ToString();
        }

        /// <summary>
        /// An HTML fragment (no &lt;html&gt; or &lt;body&gt;): paragraphs, lists (&lt;ol&gt;/&lt;ul&gt;,
        /// so they renumber when edited after pasting) and inline formatting. Spacing is preserved
        /// (white-space: pre-wrap), since ClipX text often lines things up with spaces.
        /// </summary>
        public static string ToHtml(FormattedDocument doc, RtfStyleSheet sheet = null)
        {
            bool styled = IsStyled(doc, sheet); // from a word processor: its styles named (see DocumentExport.Styles)
            var sb = new StringBuilder();

            // The document's main font goes on a wrapper once; runs only state a font that differs.
            // (Styled: no wrapper, the styles give the fonts.)
            var (mainFont, mainSize) = MainFont(doc);
            if (!styled)
            {
                sb.Append("<div style=\"");
                if (mainFont != null) sb.Append("font-family:").Append(CssFontName(mainFont)).Append(';');
                if (mainSize > 0) sb.Append("font-size:").Append(Pt(mainSize)).Append(';');
                sb.Append("\">");
            }

            WriteBlocks(doc);
            if (!styled) sb.Append("</div>");
            return sb.ToString();

            // The paragraphs, lists and tables of a document, or of a table cell
            void WriteBlocks(FormattedDocument part)
            {
                var labels = GetListLabels(part);
                var open = new Stack<(int Level, string Tag)>(); // open lists, innermost on top
                for (int i = 0; i < part.Paragraphs.Count; i++)
                {
                    FormattedParagraph p = part.Paragraphs[i];
                    if (p.Row != null)
                    {
                        while (open.Count > 0) sb.Append("</li></").Append(open.Pop().Tag).Append('>');
                        var rows = new List<FormattedTableRow>();
                        for (; i < part.Paragraphs.Count && part.Paragraphs[i].Row != null; i++) rows.Add(part.Paragraphs[i].Row);
                        i--;
                        WriteTable(rows);
                        continue;
                    }
                    RtfStyle style = styled && p.StyleName != null ? sheet.ParagraphNamed(p.StyleName) : null;
                    // A Separator's I (numbered by its style, no text): a paragraph of that style, as in the RTF
                    bool styleNumbered = style != null && sheet.IsStyleNumbered(p.StyleName) && p.Runs.TrueForAll(r => r.Text.Trim().Length == 0);

                    if (p.ListKind == ListKind.None || styleNumbered)
                    {
                        while (open.Count > 0) sb.Append("</li></").Append(open.Pop().Tag).Append('>');
                        // Styled: never h1–h6. With an h tag anywhere, Word's Keep Source Formatting drops
                        // every paragraph's style; a heading is a p of its style (p class=heading1 gives
                        // Heading 1). A level the source has no style for: Word's / Writer's own "heading N".
                        string tag = !styled && p.HeadingLevel >= 1 && p.HeadingLevel <= 6 ? "h" + p.HeadingLevel : "p"; // a heading: h1–h6
                        bool builtInHeading = style != null && IsBuiltInHeading(p, style);
                        sb.Append('<').Append(tag);
                        if (style != null) sb.Append(" class=").Append(builtInHeading ? CssClass("heading " + p.HeadingLevel) : CssClass(style.Name));
                        sb.Append(" style=\"").Append(builtInHeading ? "white-space:pre-wrap;" : style != null ? StyledParagraphStyle(p, style, !styleNumbered) : ParagraphStyle(p, true)).Append("\">");
                        WriteRuns(sb, p);
                        sb.Append("</").Append(tag).Append('>');
                        continue;
                    }

                    // Close lists nested deeper than this item
                    while (open.Count > 0 && open.Peek().Level > p.ListLevel)
                        sb.Append("</li></").Append(open.Pop().Tag).Append('>');

                    if (open.Count > 0 && open.Peek().Level == p.ListLevel)
                    {
                        if (labels[i].StartsList)
                            sb.Append("</li></").Append(open.Pop().Tag).Append('>');
                        else
                            sb.Append("</li>"); // next item of the same list
                    }

                    if (open.Count == 0 || open.Peek().Level < p.ListLevel)
                    {
                        string tag = p.ListKind == ListKind.Bullet ? "ul" : "ol";
                        sb.Append('<').Append(tag).Append(" style=\"margin-top:0;margin-bottom:0");
                        if (tag == "ul" && p.BulletCharacter != null) // ◦ and ▪ as HTML's own circle and square
                            sb.Append(p.BulletCharacter == "◦" || p.BulletCharacter == "○" ? ";list-style-type:circle"
                                : p.BulletCharacter == "▪" || p.BulletCharacter == "■" ? ";list-style-type:square" : "");
                        sb.Append('"');
                        if (tag == "ol")
                        {
                            sb.Append(" type=\"").Append(HtmlListType(p.ListKind)).Append('"');
                            if (labels[i].Number != 1) sb.Append(" start=\"").Append(labels[i].Number).Append('"');
                        }
                        sb.Append('>');
                        open.Push((p.ListLevel, tag));
                    }

                    sb.Append("<li");
                    if (style != null) sb.Append(" class=").Append(CssClass(style.Name));
                    sb.Append(" style=\"").Append(style != null ? StyledParagraphStyle(p, style, false) : ParagraphStyle(p, false));
                    if (p.ListNumberStyle == ListNumberStyle.NoNumber) sb.Append("list-style-type:none;");
                    sb.Append("\">");
                    WriteRuns(sb, p);
                }
                while (open.Count > 0) sb.Append("</li></").Append(open.Pop().Tag).Append('>');
            }

            void WriteTable(List<FormattedTableRow> rows)
            {
                sb.Append("<table cellspacing=\"0\" style=\"border-collapse:collapse\">");
                List<int> grid = Grid(rows); // the edges any row has: a cell across several takes a colspan
                int headings = 0;
                while (headings < rows.Count && rows[headings].IsHeading) headings++;
                for (int r = 0; r < rows.Count; r++)
                {
                    FormattedTableRow row = rows[r];
                    if (r == 0) sb.Append(headings > 0 ? "<thead>" : "<tbody>");
                    else if (r == headings) sb.Append("</thead><tbody>");
                    sb.Append("<tr>");
                    // A heading cell looks as it did in the editor, not bold and centred as browsers show a th
                    string cellTag = r < headings ? "th" : "td";
                    int left = 0;
                    for (int c = 0; c < row.Cells.Count; c++)
                    {
                        if (row.MergedUp.Contains(c) && r > 0)
                        {
                            if (row.ColumnEdges != null) left = Math.Max(left, Nearest(grid, row.ColumnEdges[c])); // part of the cell above
                            continue;
                        }
                        sb.Append('<').Append(cellTag);
                        int down = 1;
                        while (r + down < (r < headings ? headings : rows.Count) && MergedInto(row, c, rows[r + down], grid)) down++;
                        if (down > 1) sb.Append(" rowspan=\"").Append(down).Append('"');
                        if (row.ColumnEdges != null)
                        {
                            int from = c == 0 ? row.LeftEdge : row.ColumnEdges[c - 1];
                            int right = Nearest(grid, row.ColumnEdges[c]);
                            if (right - left > 1) sb.Append(" colspan=\"").Append(right - left).Append('"');
                            left = Math.Max(left, right);
                            int points = (int)Math.Round((row.ColumnEdges[c] - from) / 20.0);
                            if (points > 0) sb.Append(" width=\"").Append((int)Math.Round(points * 96 / 72.0)).Append('"'); // pixels
                        }
                        sb.Append(" valign=\"top\" style=\"vertical-align:top;padding:0 5.4pt;");
                        if (r < headings) sb.Append("font-weight:normal;text-align:left;");
                        if (row.BorderWidth > 0) sb.Append("border:").Append(Pt(row.BorderWidth)).Append(" solid ").Append(Hex(row.BorderColour ?? 0)).Append(';');
                        if (row.Backgrounds != null && c < row.Backgrounds.Count && row.Backgrounds[c].HasValue)
                            sb.Append("background-color:").Append(Hex(row.Backgrounds[c].Value)).Append(';');
                        sb.Append("\">");
                        WriteBlocks(row.Cells[c]);
                        sb.Append("</").Append(cellTag).Append('>');
                    }
                    sb.Append("</tr>");
                }
                sb.Append(headings == rows.Count ? "</thead></table>" : "</tbody></table>");
            }

            void WriteRuns(StringBuilder s, FormattedParagraph para)
            {
                RtfStyle ps = styled && para.StyleName != null ? sheet.ParagraphNamed(para.StyleName) : null;
                if (ps == null) { AppendRuns(s, para, styled ? null : mainFont, styled ? 0 : mainSize); return; }
                if (para.Runs.TrueForAll(r => r.Text.Length == 0)) { s.Append("<br>"); return; }
                foreach (FormattedRun run in para.Runs)
                    if (run.Text.Length > 0) AppendStyledRun(s, run, ps, sheet);
            }
        }

        /// <summary>The right edges of a table's columns, those within 2 points of each other as one.</summary>
        private static List<int> Grid(List<FormattedTableRow> rows)
        {
            var edges = new SortedSet<int>();
            foreach (FormattedTableRow row in rows) if (row.ColumnEdges != null) foreach (int e in row.ColumnEdges) edges.Add(e);
            var grid = new List<int>();
            foreach (int e in edges) if (grid.Count == 0 || e - grid[grid.Count - 1] > 40) grid.Add(e);
            return grid;
        }

        /// <summary>Whether the cell under a row's cell is merged into it.</summary>
        private static bool MergedInto(FormattedTableRow row, int cell, FormattedTableRow below, List<int> grid)
        {
            if (below.MergedUp.Count == 0) return false;
            if (row.ColumnEdges == null || below.ColumnEdges == null) return below.MergedUp.Contains(cell);
            int column = Nearest(grid, row.ColumnEdges[cell]);
            foreach (int c in below.MergedUp) if (c < below.ColumnEdges.Count && Nearest(grid, below.ColumnEdges[c]) == column) return true;
            return false;
        }

        /// <summary>Which column (from 1) ends at an edge.</summary>
        private static int Nearest(List<int> grid, int edge)
        {
            int best = 0;
            for (int i = 1; i < grid.Count; i++) if (Math.Abs(grid[i] - edge) < Math.Abs(grid[best] - edge)) best = i;
            return best + 1;
        }

        /// <summary>The font name and size covering the most characters.</summary>
        private static (string Name, float Size) MainFont(FormattedDocument doc)
        {
            var names = new Dictionary<string, int>();
            var sizes = new Dictionary<float, int>();
            foreach (FormattedParagraph p in doc.TextParagraphs())
                foreach (FormattedRun r in p.Runs)
                {
                    if (!string.IsNullOrEmpty(r.FontName))
                        names[r.FontName] = (names.TryGetValue(r.FontName, out int n) ? n : 0) + r.Text.Length;
                    if (r.FontSize > 0)
                        sizes[r.FontSize] = (sizes.TryGetValue(r.FontSize, out int s) ? s : 0) + r.Text.Length;
                }

            string name = null; float size = 0; int best = -1;
            foreach (var kv in names) if (kv.Value > best) { best = kv.Value; name = kv.Key; }
            best = -1;
            foreach (var kv in sizes) if (kv.Value > best) { best = kv.Value; size = kv.Key; }
            return (name, size);
        }

        private static string CssFontName(string name) => "'" + Escape(name).Replace("'", "\\'") + "'";

        private static string ParagraphStyle(FormattedParagraph p, bool indents)
        {
            var sb = new StringBuilder("margin-top:0;margin-bottom:0;white-space:pre-wrap;");
            switch (p.Alignment)
            {
                case ParagraphAlignment.Centre: sb.Append("text-align:center;"); break;
                case ParagraphAlignment.Right: sb.Append("text-align:right;"); break;
                case ParagraphAlignment.Justify: sb.Append("text-align:justify;"); break;
            }
            if (indents)
            {
                if (p.LeftIndent != 0) sb.Append("margin-left:").Append(Pt(p.LeftIndent)).Append(';');
                if (p.FirstLineIndent != 0) sb.Append("text-indent:").Append(Pt(p.FirstLineIndent)).Append(';');
            }
            return sb.ToString();
        }

        private static void AppendRuns(StringBuilder sb, FormattedParagraph p, string mainFont, float mainSize)
        {
            if (p.Runs.TrueForAll(r => r.Text.Length == 0))
            {
                sb.Append("<br>"); // keep empty lines
                return;
            }

            foreach (FormattedRun run in p.Runs)
            {
                if (run.Text.Length == 0) continue;

                var style = new StringBuilder();
                if (!string.IsNullOrEmpty(run.FontName) && run.FontName != mainFont)
                    style.Append("font-family:").Append(CssFontName(run.FontName)).Append(';');
                if (run.FontSize > 0 && run.FontSize != mainSize) style.Append("font-size:").Append(Pt(run.FontSize)).Append(';');
                if (run.Colour.HasValue) style.Append("color:").Append(Hex(run.Colour.Value)).Append(';');
                if (run.Highlight.HasValue) style.Append("background-color:").Append(Hex(run.Highlight.Value)).Append(';');

                var closing = new Stack<string>();
                void Open(bool on, string tag) { if (on) { sb.Append('<').Append(tag).Append('>'); closing.Push(tag); } }

                if (style.Length > 0) { sb.Append("<span style=\"").Append(style).Append("\">"); closing.Push("span"); }
                // A word processor's Strong / Emphasis character styles as their HTML equivalents (which it maps back)
                bool strong = run.CharacterStyle == "Strong" || run.CharacterStyle == "Strong Emphasis";
                bool emphasis = run.CharacterStyle == "Emphasis";
                Open(run.Bold, strong ? "strong" : "b");
                Open(run.Italic, emphasis ? "em" : "i");
                Open(run.Underline, "u");
                Open(run.Strikethrough, "s");
                Open(run.Superscript, "sup");
                Open(run.Subscript && !run.Superscript, "sub");

                sb.Append(Escape(run.Text).Replace("\v", "<br>"));

                while (closing.Count > 0) sb.Append("</").Append(closing.Pop()).Append('>');
            }
        }

        private static string HtmlListType(ListKind kind)
        {
            switch (kind)
            {
                case ListKind.LowerLetter: return "a";
                case ListKind.UpperLetter: return "A";
                case ListKind.LowerRoman: return "i";
                case ListKind.UpperRoman: return "I";
                default: return "1";
            }
        }

        private static string Escape(string s) =>
            s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

        private static string Pt(float points) => points.ToString("0.##", CultureInfo.InvariantCulture) + "pt";

        private static string Hex(int rgb) => "#" + (rgb & 0xFFFFFF).ToString("x6", CultureInfo.InvariantCulture);

        /**************** List numbering ****************/

        internal struct ListLabel
        {
            public string Label;     // "3.", "c)", "•", "" for an unnumbered item, null if not a list item
            public int Number;       // this item's number
            public bool StartsList;  // first item of a new list at its level
        }

        /// <summary>
        /// Works out each list item's number, as the editor displays it: consecutive items of the
        /// same kind and level form one list, counting on from its start number; a paragraph that
        /// isn't a list item ends all lists; a deeper level restarts each time it is entered.
        /// </summary>
        internal static ListLabel[] GetListLabels(FormattedDocument doc)
        {
            var result = new ListLabel[doc.Paragraphs.Count];
            var levels = new List<(FormattedParagraph First, int Count)>(); // the current list at each level

            for (int i = 0; i < doc.Paragraphs.Count; i++)
            {
                FormattedParagraph p = doc.Paragraphs[i];
                if (p.ListKind == ListKind.None)
                {
                    levels.Clear();
                    continue;
                }

                int level = p.ListLevel < 0 ? 0 : p.ListLevel;
                if (levels.Count > level + 1) levels.RemoveRange(level + 1, levels.Count - level - 1);

                bool continues = levels.Count == level + 1 && levels[level].First != null &&
                    levels[level].First.ListKind == p.ListKind &&
                    levels[level].First.ListStart == p.ListStart;

                int number;
                if (continues)
                {
                    number = levels[level].Count + (p.ListNumberStyle == ListNumberStyle.NoNumber ? 0 : 1);
                    levels[level] = (levels[level].First, number);
                }
                else
                {
                    number = p.ListStart;
                    while (levels.Count <= level) levels.Add((null, 0));
                    levels[level] = (p, number);
                }

                result[i] = new ListLabel
                {
                    Label = p.ListNumberStyle == ListNumberStyle.NoNumber ? "" : FormatLabel(p, number),
                    Number = number,
                    StartsList = !continues
                };
            }
            return result;
        }

        /// <summary>
        /// Each paragraph's list label as the editor shows it ("•", "3.", "c)"; "" for an item
        /// without a number), or null if it isn't a list item.
        /// </summary>
        public static string[] ListLabels(FormattedDocument doc)
        {
            ListLabel[] labels = GetListLabels(doc);
            var result = new string[labels.Length];
            for (int i = 0; i < labels.Length; i++) result[i] = labels[i].Label;
            return result;
        }

        private static string FormatLabel(FormattedParagraph p, int number)
        {
            if (p.ListKind == ListKind.Bullet) return p.BulletCharacter ?? "•";

            string n;
            switch (p.ListKind)
            {
                case ListKind.LowerLetter: n = ToLetters(number).ToLowerInvariant(); break;
                case ListKind.UpperLetter: n = ToLetters(number); break;
                case ListKind.LowerRoman: n = ToRoman(number).ToLowerInvariant(); break;
                case ListKind.UpperRoman: n = ToRoman(number); break;
                default: n = number.ToString(CultureInfo.InvariantCulture); break;
            }

            switch (p.ListNumberStyle)
            {
                case ListNumberStyle.Parentheses: return "(" + n + ")";
                case ListNumberStyle.Period: return n + ".";
                case ListNumberStyle.Plain: return n;
                default: return n + ")";
            }
        }

        /// <summary>1 = A, 26 = Z, 27 = AA ...</summary>
        internal static string ToLetters(int number)
        {
            if (number < 1) return number.ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            while (number > 0)
            {
                number--;
                sb.Insert(0, (char)('A' + number % 26));
                number /= 26;
            }
            return sb.ToString();
        }

        internal static string ToRoman(int number)
        {
            if (number < 1 || number > 3999) return number.ToString(CultureInfo.InvariantCulture);
            int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
            string[] numerals = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
            var sb = new StringBuilder();
            for (int i = 0; i < values.Length; i++)
                while (number >= values[i]) { sb.Append(numerals[i]); number -= values[i]; }
            return sb.ToString();
        }
    }
}
