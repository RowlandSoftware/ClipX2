using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using ClipX2.TextEngine.Import;

namespace ClipX2.TextEngine.Export
{
    /// <summary>
    /// The tables in the editor's own RTF: their rows' definitions (column edges and borders, which
    /// its object model doesn't give), and heading rows marked again, as the editor drops the mark.
    /// </summary>
    public static class RtfTables
    {
        private sealed class Row
        {
            public int Start;               // where the row begins: its definition, or just after the row before
            public int DefStart = -1, DefEnd; // its own definition; -1: it shares the one before
            public string Definition = "";
        }

        /// <summary>
        /// The RTF with \trhdr ("repeat as header row") on the rows that are heading rows. Unchanged
        /// if <paramref name="headings"/> doesn't match the rows there are.
        /// </summary>
        public static string MarkHeadings(string rtf, IReadOnlyList<bool> headings)
        {
            if (headings == null || string.IsNullOrEmpty(rtf)) return rtf;
            bool any = false;
            foreach (bool h in headings) any |= h;
            if (!any) return rtf;
            List<Row> rows = Rows(rtf);
            if (rows.Count != headings.Count) return rtf;

            var sb = new StringBuilder(rtf.Length + 256);
            int copied = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                Row r = rows[i];
                bool shares = r.DefStart < 0;
                // A row sharing its definition needs one of its own if it is a heading, or follows one (the mark would carry on)
                if (shares && !headings[i] && !(i > 0 && headings[i - 1])) continue;
                int from = shares ? r.Start : r.DefStart, to = shares ? r.Start : r.DefEnd;
                sb.Append(rtf, copied, from - copied);
                sb.Append(headings[i] ? WithHeading(r.Definition) : r.Definition);
                if (shares) sb.Append(' '); // ends the last control word
                copied = to;
            }
            sb.Append(rtf, copied, rtf.Length - copied);
            return sb.ToString();
        }

        /// <summary>
        /// Gives a document's table rows their column edges, borders and heading marks, from the
        /// editor's RTF for the same text. Left without them if the rows don't match.
        /// </summary>
        public static void Describe(FormattedDocument doc, string rtf, IReadOnlyList<bool> headings)
        {
            var rows = new List<FormattedTableRow>();
            foreach (FormattedParagraph p in doc.Paragraphs) if (p.Row != null) rows.Add(p.Row);
            if (rows.Count == 0) return;
            if (headings != null && headings.Count == rows.Count)
                for (int i = 0; i < rows.Count; i++) rows[i].IsHeading = headings[i];
            List<Row> defs = Rows(rtf);
            if (defs.Count != rows.Count) return;
            for (int i = 0; i < rows.Count; i++)
            {
                var edges = new List<int>();
                foreach (Match m in Regex.Matches(defs[i].Definition, @"\\cellx(-?\d+)")) edges.Add(int.Parse(m.Groups[1].Value));
                if (edges.Count != rows[i].Cells.Count) continue; // merged cells the editor counts differently
                rows[i].ColumnEdges = edges;
                Match left = Regex.Match(defs[i].Definition, @"\\trleft(-?\d+)");
                rows[i].LeftEdge = left.Success ? int.Parse(left.Groups[1].Value) : 0;
                Match border = Regex.Match(defs[i].Definition, @"\\clbrdr[tlbr]\\brdrw(\d+)");
                if (border.Success) rows[i].BorderWidth = int.Parse(border.Groups[1].Value) / 20f;
                rows[i].Definition = defs[i].Definition;
            }
        }

        /// <summary>
        /// A row's definition for <see cref="RtfExport"/>: the editor's (without its colours, whose
        /// numbers belong to another colour table), or a plain one of equal columns.
        /// </summary>
        internal static string DefinitionOf(FormattedTableRow row)
        {
            string def = row.Definition;
            if (string.IsNullOrEmpty(def))
            {
                var sb = new StringBuilder("\\trowd\\trgaph108");
                for (int i = 1; i <= row.Cells.Count; i++) sb.Append("\\cellx").Append(9000 * i / row.Cells.Count);
                def = sb.ToString();
            }
            def = Regex.Replace(def, @"\\(brdrcf|clcbpat|clcfpat|trcbpat|trcfpat)\d+ ?", "");
            return row.IsHeading ? WithHeading(def) : def;
        }

        private static string WithHeading(string definition) =>
            definition.Contains("\\trhdr") ? definition : "\\trowd\\trhdr" + definition.Substring("\\trowd".Length);

        /// <summary>The rows of the tables in the text itself (a table inside a cell belongs to its row), in order.</summary>
        private static List<Row> Rows(string rtf)
        {
            var rows = new List<Row>();
            var lex = new RtfLexer(rtf);
            int depth = 0, skip = 0, defStart = -1, defEnd = 0, rowStart = 0;
            bool groupStart = false;
            string definition = "";
            while (lex.Next())
            {
                if (lex.Type == RtfLexer.Kind.Open) { depth++; groupStart = true; continue; }
                if (lex.Type == RtfLexer.Kind.Close) { if (skip == depth) skip = 0; depth--; groupStart = false; continue; }
                if (skip == 0 && groupStart && lex.Type == RtfLexer.Kind.Symbol && lex.Char == '*') skip = depth;
                groupStart = false;
                if (skip > 0 || lex.Type != RtfLexer.Kind.Word) continue;
                switch (lex.Word)
                {
                    case "trowd": defStart = lex.Start; defEnd = lex.Position; break;
                    case "cellx": if (defStart >= 0) defEnd = lex.Position; break;
                    case "row":
                        var r = new Row { Start = rowStart, DefStart = defStart, DefEnd = defEnd };
                        if (defStart >= 0) definition = rtf.Substring(defStart, defEnd - defStart).TrimEnd();
                        r.Definition = definition;
                        rows.Add(r);
                        defStart = -1;
                        rowStart = lex.Position;
                        break;
                }
            }
            return rows;
        }
    }
}
