using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ClipX2.TextEngine.Import
{
    /// <summary>
    /// Which table rows were made as heading rows, so that sorting can keep them at the top. Only
    /// what the author marked counts, never a guess from bold text or position:
    /// <para>
    /// RTF: a row with \trhdr (Word's "Repeat as header row"), or one whose cells are all in the
    /// "Table Heading" style (Writer's Heading option: Writer leaves \trhdr out of its RTF).
    /// Word's \tbllkhdrrows is ignored: Word writes it for nearly every table.
    /// HTML: a row in a thead, or one made only of th cells.
    /// </para>
    /// </summary>
    public static class TableHeadings
    {
        private const string HeadingStyle = "Table Heading";

        /// <summary>
        /// For each table row in the text, in order (tables one after another; a table inside a
        /// cell belongs to its row): whether it is a heading row. <paramref name="html"/>: the same
        /// text as HTML if there is any, used only if it has the same number of rows.
        /// </summary>
        public static List<bool> InRtf(string rtf, string html = null)
        {
            List<bool> rows = FromRtf(rtf);
            List<bool> fromHtml = FromHtml(html);
            if (fromHtml.Count == rows.Count)
                for (int i = 0; i < rows.Count; i++) rows[i] |= fromHtml[i];
            return rows;
        }

        private static List<bool> FromRtf(string rtf)
        {
            var rows = new List<bool>();
            if (string.IsNullOrEmpty(rtf)) return rows;
            int headingStyle = RtfReader.ParagraphStyleNumber(rtf, HeadingStyle) ?? -1;

            var lex = new RtfLexer(rtf);
            int depth = 0, skipFrom = 0; // skipFrom: the depth of a group left out (0: none)
            bool groupStart = false;
            int style = 0;
            bool marked = false;           // \trhdr in the current row's definition
            bool cellHasText = false;
            int filled = 0, headings = 0;  // this row's cells with text, and those all in the heading style
            bool cellIsHeading = true, inTable = false;
            while (lex.Next())
            {
                if (lex.Type == RtfLexer.Kind.Open) { depth++; groupStart = true; continue; }
                if (lex.Type == RtfLexer.Kind.Close)
                {
                    if (skipFrom == depth) skipFrom = 0;
                    depth--;
                    groupStart = false;
                    continue;
                }
                bool first = groupStart;
                groupStart = false;
                if (skipFrom > 0) continue;
                if (first && (lex.Type == RtfLexer.Kind.Symbol && lex.Char == '*' || lex.Type == RtfLexer.Kind.Word && LeftOut(lex.Word)))
                {
                    skipFrom = depth; // not body text: style sheet, headers (they can hold tables), unknown destinations
                    continue;
                }
                if (lex.Type == RtfLexer.Kind.Text || lex.Type == RtfLexer.Kind.Hex)
                {
                    if (char.IsWhiteSpace(lex.Char)) continue;
                    cellHasText = true;
                    if (style != headingStyle) cellIsHeading = false;
                    continue;
                }
                if (lex.Type != RtfLexer.Kind.Word) continue;
                switch (lex.Word)
                {
                    case "pard": style = 0; break;
                    case "s": style = lex.Param ?? 0; break;
                    case "trowd": marked = false; break;
                    case "intbl": if (!inTable) { inTable = true; cellHasText = false; cellIsHeading = true; } break; // text before the table isn't its first cell's
                    case "trhdr": marked = true; break;
                    case "u": // a Unicode character: text
                        cellHasText = true;
                        if (style != headingStyle) cellIsHeading = false;
                        break;
                    case "cell":
                        if (cellHasText) { filled++; if (cellIsHeading) headings++; }
                        cellHasText = false;
                        cellIsHeading = true;
                        break;
                    case "row":
                        inTable = false;
                        rows.Add(marked || filled > 0 && headings == filled);
                        filled = headings = 0;
                        cellHasText = false;
                        cellIsHeading = true;
                        break;
                }
            }
            return rows;
        }

        private static bool LeftOut(string word)
        {
            switch (word)
            {
                case "fonttbl": case "colortbl": case "stylesheet": case "info": case "pict": case "nonshppict": case "shprslt":
                case "header": case "headerl": case "headerr": case "headerf":
                case "footer": case "footerl": case "footerr": case "footerf": case "footnote":
                    return true;
                default: return false;
            }
        }

        private static readonly Regex HtmlTag = new Regex(@"<(/?)(table|thead|tr|td|th)\b[^>]*>", RegexOptions.IgnoreCase);

        private static List<bool> FromHtml(string html)
        {
            var rows = new List<bool>();
            if (string.IsNullOrEmpty(html)) return rows;
            int tables = 0, heads = 0, data = 0;
            bool inHead = false, inRow = false;
            void EndRow()
            {
                if (inRow) rows.Add(inHead || heads > 0 && data == 0);
                inRow = false;
                heads = data = 0;
            }
            foreach (Match m in HtmlTag.Matches(html))
            {
                bool closing = m.Groups[1].Length > 0;
                string tag = m.Groups[2].Value.ToLowerInvariant();
                if (tag == "table")
                {
                    if (!closing) { if (tables++ == 0) inHead = false; }
                    else if (tables > 0 && --tables == 0) { EndRow(); inHead = false; }
                    continue;
                }
                if (tables != 1) continue; // a table inside a cell belongs to its row
                switch (tag)
                {
                    case "thead": EndRow(); inHead = !closing; break;
                    case "tr": EndRow(); inRow = !closing; break;
                    case "th": if (!closing) heads++; break;
                    case "td": if (!closing) data++; break;
                }
            }
            return rows;
        }
    }
}
