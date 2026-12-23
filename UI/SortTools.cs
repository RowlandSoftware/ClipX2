using System;
using System.Collections.Generic;
using System.Linq;
using ClipX2.TextEngine;
using Line = ClipX2.TextEngine.ListFormatter.Line;

namespace ClipX2.UI
{
    /// <summary>
    /// The Sorting tools on the editor (see <see cref="LineSorter"/>): lines move whole, each with
    /// its own formatting, as one Undo step. The selected lines, or the whole text; Nudge moves the
    /// line with the caret (or the selected lines). Each returns a message for the status bar.
    /// </summary>
    internal static class SortTools
    {
        public static string Sort(ClipXRichTextBox box, SortKind kind, object options = null)
        {
            if (box.Tables() is var tables && tables.Count > 0)
                return SortParts(box, tables, (text, lines) => LineSorter.Order(text, lines, LineSorter.Comparer(kind, null, options), LineSorter.RemovesDuplicates(options), out _, LineSorter.DuplicatesIgnoreCase(options)), "sorted");
            string text = box.Text;
            (List<Line> lines, bool hadSelection) = Scope(box, text);
            if (lines.Count(l => l.Length > 0 && text.Substring(l.Start, l.Length).Trim().Length > 0) < 2)
                return "Select two or more lines to sort (or none, to sort the whole text)";
            int[] order = LineSorter.Order(text, lines, LineSorter.Comparer(kind, null, options), LineSorter.RemovesDuplicates(options), out int duplicates, LineSorter.DuplicatesIgnoreCase(options));
            if (order == null) return "Already in order";
            Reorder(box, lines, order, hadSelection);
            int blanks = lines.Count - order.Length - duplicates;
            return $"{order.Length:N0} lines sorted"
                + (duplicates == 0 ? "" : duplicates == 1 ? "; 1 duplicate removed" : $"; {duplicates:N0} duplicates removed")
                + (blanks == 0 ? "" : blanks == 1 ? "; 1 blank line removed" : $"; {blanks:N0} blank lines removed");
        }

        public static string Reverse(ClipXRichTextBox box)
        {
            if (box.Tables() is var tables && tables.Count > 0)
                return SortParts(box, tables, (text, lines) => LineSorter.ReverseOrder(lines), "reversed");
            string text = box.Text;
            (List<Line> lines, bool hadSelection) = Scope(box, text);
            int[] order = LineSorter.ReverseOrder(lines);
            if (order == null) return "Select more than one line";
            Reorder(box, lines, order, hadSelection);
            return "Line order reversed";
        }

        /// <summary>
        /// Nudge up / down (Alt+Up, Alt+Down): the line(s) swap with the one above / below; the
        /// selection goes with them. In a table, whole rows: the caret's, or every row the
        /// selection touches, as a group, past the row above / below (within the table).
        /// </summary>
        public static string Nudge(ClipXRichTextBox box, bool up)
        {
            if (box.HasTable) return NudgeWithTables(box, up);
            int start = box.SelectionStart, length = box.SelectionLength;
            var n = LineSorter.Nudge(box.Text, start, start + length, up);
            if (n == null) return up ? "Already at the top" : "Already at the bottom";
            using (box.BeginBulkEdit())
            {
                box.ReorderLines(n.Value.Block, n.Value.Order);
                box.Select(start + n.Value.Shift, length);
            }
            return "";
        }

        /// <summary>List sort: the comma separated items on each line (in a table, in each cell), alphabetically.</summary>
        public static string SortItems(ClipXRichTextBox box)
        {
            string text = box.Text;
            (int selStart, int selLength) = box.TextSelection(); // Text positions (a table's marks aren't in Text)
            bool hadSelection = selLength > 0;
            int from = hadSelection ? selStart : 0, to = hadSelection ? from + selLength : 0;
            List<TextEdit> edits = box.HasTable ? SortItemsByCell(box, text, from, to) : LineSorter.SortItems(text, from, to);
            if (edits.Count == 0)
                return text.IndexOf(',') < 0 ? "No lists to sort (items separated by commas)" : "Already in order";
            using (box.BeginBulkEdit())
            {
                box.ApplyEdits(edits);
                if (!hadSelection) box.Select(0, 0);
            }
            return edits.Count == 1 ? "1 list sorted" : $"{edits.Count:N0} lists sorted";
        }

        /************ Tables (rich text) ************/

        /// <summary>
        /// List sort with a table: a table row's line is its cells separated by tabs, so each
        /// cell is sorted on its own (a list belongs to its cell); other lines as usual.
        /// </summary>
        private static List<TextEdit> SortItemsByCell(ClipXRichTextBox box, string text, int from, int to)
        {
            var edits = new List<TextEdit>();
            foreach (Line line in LineSorter.Scope(text, from, to))
            {
                if (!box.InTableRow(line.Start))
                {
                    edits.AddRange(LineSorter.SortItems(text, line.Start, line.End).Where(e => e.Start >= line.Start && e.Start < Math.Max(line.End, line.Start + 1)));
                    continue;
                }
                int cell = line.Start;
                for (int i = line.Start; i <= line.End; i++)
                {
                    if (i < line.End && text[i] != '\t') continue;
                    string content = text.Substring(cell, i - cell);
                    foreach (TextEdit e in LineSorter.SortItems(content, 0, 0))
                        edits.Add(new TextEdit(cell + e.Start, e.Length, e.Replacement));
                    cell = i + 1;
                }
            }
            return edits;
        }

        /// <summary>Nudge in rich text with a table: whole rows in a table; lines outside tables by the editor's own positions.</summary>
        private static string NudgeWithTables(ClipXRichTextBox box, bool up)
        {
            (int from, int to) = box.EditorSelection();
            foreach (List<ClipXRichTextBox.TableRow> table in box.Tables())
            {
                // The caret's row, or every row the selection touches (part of a row is the row)
                List<ClipXRichTextBox.TableRow> chosen = table
                    .Where(r => from == to ? r.Start <= from && from < r.End : r.Start < to && r.End > from).ToList();
                if (chosen.Count == 0) continue;
                int first = table.IndexOf(chosen[0]), count = chosen.Count;
                List<ClipXRichTextBox.TableRow> block;
                int[] order;
                int shift;
                if (up)
                {
                    if (first == 0) return "Already at the top of the table";
                    block = table.GetRange(first - 1, count + 1);
                    order = Enumerable.Range(1, count).Concat(new[] { 0 }).ToArray();
                    shift = -(block[0].End - block[0].Start);
                }
                else
                {
                    if (first + count >= table.Count) return "Already at the bottom of the table";
                    block = table.GetRange(first, count + 1);
                    order = new[] { count }.Concat(Enumerable.Range(0, count)).ToArray();
                    shift = block[count].End - block[count].Start;
                }
                if (box.HasCellsMergedDown(table)) return "This table has cells merged over several rows, so its rows can't be moved";
                using (box.BeginBulkEdit())
                {
                    box.ReorderRows(block, order);
                    box.SelectEditor(from + shift, to + shift);
                }
                return "";
            }

            // Lines outside the tables: as in plain text, by the editor's own positions; not past a table
            string text = box.StoryText().Replace('\r', '\n');
            var n = LineSorter.Nudge(text, from, to, up);
            if (n == null) return up ? "Already at the top" : "Already at the bottom";
            if (n.Value.Block.Any(l => text.Substring(l.Start, l.Length).IndexOfAny(new[] { '\uFFF9', '\uFFFB', '\u0007' }) >= 0))
                return up ? "A table is above: lines don't move past a table (nudge its rows instead)" : "A table is below: lines don't move past a table (nudge its rows instead)";
            using (box.BeginBulkEdit())
            {
                box.ReorderLines(n.Value.Block, n.Value.Order);
                box.SelectEditor(from + n.Value.Shift, to + n.Value.Shift);
            }
            return "";
        }

        /// <summary>The rows' texts as lines of one text, for <see cref="LineSorter"/>.</summary>
        private static string RowsText(IReadOnlyList<ClipXRichTextBox.TableRow> rows, out List<Line> lines)
        {
            var text = new System.Text.StringBuilder();
            lines = new List<Line>();
            foreach (var row in rows)
            {
                if (text.Length > 0) text.Append('\n');
                int start = text.Length;
                text.Append(row.Text);
                lines.Add(new Line(start, text.Length));
            }
            return text.ToString();
        }

        /// <summary>
        /// Sorting rich text with a table: the text is a series of lists, each sorted on its own:
        /// the lines before the first table, each table (its rows, moved whole, cells and all), the
        /// lines between tables and the lines after the last. With a selection, only what it
        /// touches (a selection without a table is just one list of lines). Blank lines either
        /// side of a table stay, keeping it apart from the text. One Undo step.
        /// </summary>
        private static string SortParts(ClipXRichTextBox box, List<List<ClipXRichTextBox.TableRow>> tables,
            Func<string, List<Line>, int[]> orderOf, string done)
        {
            string story = box.StoryText();
            if (story == null) return "Can't sort here";
            string text = story.Replace('\r', '\n'); // the editor's own positions, as lines
            (int from, int to) = box.EditorSelection(); // the editor's own positions, as the parts'
            bool hadSelection = to > from;
            bool Touched(int start, int end) => !hadSelection || (start < to && end >= from);

            // The parts, in order: lines, a table, lines…
            var parts = new List<(List<ClipXRichTextBox.TableRow> Rows, int Start, int End)>();
            int pos = 0;
            foreach (var table in tables)
            {
                if (table[0].Start > pos) parts.Add((null, pos, table[0].Start));
                parts.Add((table, table[0].Start, table[table.Count - 1].End));
                pos = table[table.Count - 1].End;
            }
            if (pos < story.Length) parts.Add((null, pos, story.Length));

            int lines = 0, rows = 0, removed = 0, sorted = 0, headings = 0, mergedTables = 0;
            using (box.BeginBulkEdit())
            {
                for (int p = parts.Count - 1; p >= 0; p--) // last first: earlier positions stay right
                {
                    var part = parts[p];
                    if (part.Rows != null)
                    {
                        // Rows the author marked as headings stay at the top, selected or not
                        int heading = box.HeadingRowCount(part.Rows);
                        List<ClipXRichTextBox.TableRow> chosen = part.Rows.Skip(heading).Where(r => Touched(r.Start, r.End)).ToList();
                        if (chosen.Count < 2) continue;
                        if (box.HasCellsMergedDown(part.Rows)) { mergedTables++; continue; }
                        int[] order = orderOf(RowsText(chosen, out List<Line> rowLines), rowLines);
                        if (order == null) continue;
                        box.ReorderRows(chosen, order);
                        rows += order.Length; removed += chosen.Count - order.Length; sorted++; headings += heading;
                        continue;
                    }
                    // Its lines (paragraphs), less blank ones at either end
                    var block = new List<Line>();
                    int start = part.Start;
                    for (int i = part.Start; i < part.End; i++)
                        if (story[i] == '\r')
                        {
                            if (Touched(start, i)) block.Add(new Line(start, i));
                            start = i + 1;
                        }
                    if (start < part.End && Touched(start, part.End)) block.Add(new Line(start, part.End));
                    bool Blank(Line l) => text.Substring(l.Start, l.Length).Trim().Length == 0;
                    while (block.Count > 0 && Blank(block[0])) block.RemoveAt(0);
                    while (block.Count > 0 && Blank(block[block.Count - 1])) block.RemoveAt(block.Count - 1);
                    if (block.Count(l => !Blank(l)) < 2) continue;
                    int[] lineOrder = orderOf(text, block);
                    if (lineOrder == null) continue;
                    box.ReorderLines(block, lineOrder);
                    lines += lineOrder.Length; removed += block.Count - lineOrder.Length; sorted++;
                }
                box.SelectEditor(hadSelection ? from : 0, hadSelection ? from : 0);
            }
            string merged = mergedTables == 0 ? "" : mergedTables == 1 ? "A table has cells merged over several rows, so its rows can't be reordered"
                : $"{mergedTables} tables have cells merged over several rows, so their rows can't be reordered";
            if (sorted == 0 && merged.Length > 0) return merged;
            if (sorted == 0)
                return hadSelection ? "Select two or more lines or table rows to sort (or none, for the whole text)" : "Already in order";
            string what = lines > 0 && rows > 0 ? $"{lines:N0} lines and {rows:N0} table rows"
                : rows > 0 ? $"{rows:N0} table rows" : $"{lines:N0} lines";
            return $"{what} {done}" + (headings == 0 ? "" : headings == 1 ? ", heading row kept at the top" : $", {headings} heading rows kept at the top")
                + (sorted > 1 ? $", in {sorted} parts (each list around a table on its own)" : "")
                + (removed == 0 ? "" : removed == 1 ? "; 1 removed (blank or duplicate)" : $"; {removed:N0} removed (blank or duplicate)")
                + (merged.Length > 0 ? ". " + merged : "");
        }

        private static (List<Line> Lines, bool HadSelection) Scope(ClipXRichTextBox box, string text)
        {
            bool hadSelection = box.SelectionLength > 0;
            int from = hadSelection ? box.SelectionStart : 0;
            int to = hadSelection ? from + box.SelectionLength : 0;
            return (LineSorter.Scope(text, from, to), hadSelection);
        }

        /// <summary>Moves the lines and selects the result (or puts the caret at the start, for the whole text).</summary>
        private static void Reorder(ClipXRichTextBox box, List<Line> lines, int[] order, bool hadSelection)
        {
            int start = lines[0].Start;
            int newLength = order.Sum(i => lines[i].Length) + order.Length - 1;
            using (box.BeginBulkEdit())
            {
                box.ReorderLines(lines, order);
                if (hadSelection) box.Select(start, Math.Max(0, newLength));
                else box.Select(0, 0);
            }
        }
    }
}
