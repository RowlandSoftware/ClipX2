using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using ClipX2.TextEngine.Export;
using ClipX2.TextEngine.Import;

namespace ClipX2.UI
{
    /// <summary>
    /// Builds what the Done button puts on the clipboard. In rich-text mode: RTF (for Word,
    /// LibreOffice, Outlook), HTML (for browsers and web apps such as Gmail and Google Docs, which
    /// don't read RTF) and plain text (for everything else). In plain-text mode: plain text only.
    /// The application you paste into chooses the richest format it understands.
    /// </summary>
    public static class ClipboardExport
    {
        /// <summary>The clipboard format LibreOffice copies its RTF as (alongside "Rich Text Format").</summary>
        private const string WriterRtfFormat = "Richtext Format";

        public static DataObject Create(RichTextBox rtb, bool richText)
        {
            var data = new DataObject();
            if (!richText)
            {
                // Plain text as it is; and, for programs that take formatting, the same text with
                // its typed lists and indents recognised: RTF with live lists, HTML lists. No fonts
                // in the HTML, so it takes the destination's; RTF has the rich-text font.
                string text = rtb.Text;
                data.SetData(DataFormats.UnicodeText, ToCrLf(text));
                AppSettings s = AppSettings.Current;
                FormattedDocument recognised = ClipX2.TextEngine.Import.PlainTextReader.Read(text, s.BulletList, s.NumList);
                data.SetData(DataFormats.Html, ToClipboardHtml(DocumentExport.ToHtml(recognised)));
                using (var temp = new ClipXRichTextBox())
                {
                    temp.CreateControl();
                    IntPtr unused = temp.Handle; // TOM needs the window
                    RichEditWriter.Write(temp, recognised, Form1.RichBaseFont());
                    data.SetData(DataFormats.Rtf, temp.Rtf);
                }
                return data;
            }

            FormattedDocument doc = RichEditReader.Read(rtb);
            string rtf = rtb.Rtf;
            // Tables: their columns and borders from the editor's RTF; heading rows, which the
            // editor forgets, marked again so they repeat on each page as they did
            var headings = (rtb as ClipXRichTextBox)?.HeadingRows();
            RtfTables.Describe(doc, rtf, headings);
            rtf = RtfTables.MarkHeadings(rtf, headings);
            string writerRtf = null;
            if (rtb is ClipXRichTextBox box && box.SourceStyles != null)
            {
                // Text from a word processor: name its styles again, so its own styles apply on pasting back
                try
                {
                    StyleMatcher.Apply(doc, box.SourceStyles);
                    rtf = RtfExport.ToRtf(doc, box.SourceStyles);
                    writerRtf = RtfExport.ToRtf(doc, box.SourceStyles, forWriter: true);
                }
                catch (Exception) { /* the editor's own RTF, as before */ }
            }
            data.SetData(DataFormats.Rtf, rtf);
            // LibreOffice's own RTF format, which Writer takes before "Rich Text Format" and Word
            // ignores: the styles named as Writer names them ("Text body" from Word is Writer's Body Text)
            if (writerRtf != null)
                data.SetData(WriterRtfFormat, new System.IO.MemoryStream(Encoding.Latin1.GetBytes(writerRtf + "\0")));
            RtfStyleSheet styles = (rtb as ClipXRichTextBox)?.SourceStyles;
            data.SetData(DataFormats.Html, ToClipboardHtml(DocumentExport.ToHtml(doc, styles), DocumentExport.HtmlStyleSheet(doc, styles)));
            data.SetData(DataFormats.UnicodeText, DocumentExport.ToPlainText(doc));
            return data;
        }

        private static string ToCrLf(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");

        /// <summary>
        /// Wraps an HTML fragment in the Windows "HTML Format" (CF_HTML) envelope: a header giving
        /// the byte offsets (in UTF-8) of the document and of the fragment between the
        /// StartFragment/EndFragment comments. <paramref name="head"/>: what goes in the HTML's head
        /// (the source styles' style sheet, from which Word takes the style names).
        /// </summary>
        public static string ToClipboardHtml(string fragment, string head = "")
        {
            const string header =
                "Version:0.9\r\nStartHTML:{0:D10}\r\nEndHTML:{1:D10}\r\nStartFragment:{2:D10}\r\nEndFragment:{3:D10}\r\n";
            string before = "<html><head><meta charset=\"utf-8\">" + (head ?? "") + "</head><body>\r\n<!--StartFragment-->";
            const string after = "<!--EndFragment-->\r\n</body></html>";

            int headerLength = string.Format(header, 0, 0, 0, 0).Length; // the header is ASCII
            int startHtml = headerLength;
            int startFragment = startHtml + Encoding.UTF8.GetByteCount(before);
            int endFragment = startFragment + Encoding.UTF8.GetByteCount(fragment);
            int endHtml = endFragment + Encoding.UTF8.GetByteCount(after);

            return string.Format(header, startHtml, endHtml, startFragment, endFragment) + before + fragment + after;
        }
    }

    /// <summary>
    /// Reads a RichTextBox's paragraphs and formatting runs into a <see cref="FormattedDocument"/>, via TOM.
    /// A table row (RichEdit keeps it as U+FFF9 and a paragraph mark, each cell's text ending in
    /// U+0007, then U+FFFB and a paragraph mark) becomes one paragraph, its cells separated by
    /// tabs, as RichEdit's own plain text and spreadsheets' do (Calc copies a range so).
    /// </summary>
    public static class RichEditReader
    {
        private const char RowStart = '\uFFF9', RowEnd = '\uFFFB', CellEnd = '\u0007';

        private const int tomParagraph = 4;
        private const int tomTrue = -1;
        private const int tomUndefined = -9999999;
        private const int tomAutoColor = -9999997;

        public static FormattedDocument Read(RichTextBox rtb)
        {
            ITextDocument tom = null;
            try { tom = RichEditTom.GetDocument(rtb); } catch (Exception) { /* TOM not available */ }
            if (tom == null) return ReadPlain(rtb.Text);

            var result = new FormattedDocument();
            ITextRange para = tom.Range(0, 0);
            ITextRange run = tom.Range(0, 0);
            FormattedParagraph row = null; // a table row being read: its cells so far
            bool rowHasCells = false;
            bool cellStarted = false; // a cell of it being read: more paragraphs may follow in it
            try
            {
                int storyLength = para.StoryLength;
                int pos = 0;
                while (pos < storyLength)
                {
                    para.SetRange(pos, pos);
                    para.Expand(tomParagraph);
                    int paraEnd = Math.Max(para.End, pos + 1);

                    string paraText = para.Text ?? "";
                    // A table row's start: its cells (paragraphs ending in U+0007) make one paragraph
                    if (paraText.Length > 0 && paraText[0] == RowStart)
                    {
                        bool nested = row != null; // a row inside a row: flattened, both as text with tabs
                        if (nested) { row.Row = null; result.Paragraphs.Add(row); }
                        row = new FormattedParagraph { Row = nested ? null : new FormattedTableRow() };
                        cellStarted = rowHasCells = false;
                        pos = paraEnd;
                        continue;
                    }
                    if (paraText.Length > 0 && paraText[0] == RowEnd)
                    {
                        if (row != null) result.Paragraphs.Add(row);
                        row = null;
                        pos = paraEnd;
                        continue;
                    }

                    var p = new FormattedParagraph();
                    ReadParagraphFormat(para, p);

                    // Runs, up to (not including) the paragraph mark (or the cell's end)
                    int contentEnd = paraEnd - 1;
                    int runPos = pos;
                    while (runPos < contentEnd)
                    {
                        run.SetRange(runPos, runPos);
                        run.MoveEnd(RichEditTom.tomCharFormat, 1);
                        int runEnd = Math.Min(Math.Max(run.End, runPos + 1), contentEnd);
                        run.SetRange(runPos, runEnd);

                        FormattedRun r = ReadRun(run);
                        if (r != null) p.Runs.Add(r);
                        runPos = runEnd;
                    }

                    if (row == null) result.Paragraphs.Add(p);
                    else
                    {
                        // The row as text: a tab between cells, a space between a cell's paragraphs
                        if (row.Runs.Count == 0 && !rowHasCells) CopyFormat(p, row);
                        if (cellStarted) { if (p.Runs.Count > 0) row.Runs.Add(new FormattedRun { Text = " " }); }
                        else if (rowHasCells) row.Runs.Add(new FormattedRun { Text = "\t" });
                        row.Runs.AddRange(p.Runs);
                        if (row.Row != null)
                        {
                            if (!cellStarted) row.Row.Cells.Add(new FormattedDocument());
                            if (paraText.Length > 0 && paraText[0] == ClipXRichTextBox.MergedUp) row.Row.MergedUp.Add(row.Row.Cells.Count - 1);
                            row.Row.Cells[row.Row.Cells.Count - 1].Paragraphs.Add(p);
                        }
                        rowHasCells = true;
                        cellStarted = paraText.Length == 0 || paraText[paraText.Length - 1] != CellEnd;
                    }
                    pos = paraEnd;
                }
            }
            finally
            {
                Marshal.ReleaseComObject(run);
                Marshal.ReleaseComObject(para);
                Marshal.ReleaseComObject(tom);
            }
            if (row != null) result.Paragraphs.Add(row); // a row without its end
            return result;
        }

        /// <summary>A row's own format, for its plain-text form: its first cell's.</summary>
        private static void CopyFormat(FormattedParagraph from, FormattedParagraph to)
        {
            to.ListKind = from.ListKind; to.ListNumberStyle = from.ListNumberStyle; to.BulletCharacter = from.BulletCharacter;
            to.ListStart = from.ListStart; to.ListLevel = from.ListLevel; to.HeadingLevel = from.HeadingLevel;
            to.Alignment = from.Alignment; to.LeftIndent = from.LeftIndent; to.FirstLineIndent = from.FirstLineIndent;
            to.SpaceBefore = from.SpaceBefore; to.SpaceAfter = from.SpaceAfter; to.LineSpacing = from.LineSpacing;
        }

        private static void ReadParagraphFormat(ITextRange para, FormattedParagraph p)
        {
            object pf = para.Para;
            try
            {
                dynamic d = pf;
                int listType = d.ListType;
                if (listType != tomUndefined)
                {
                    int kind = listType & 0xFFFF;
                    if (kind > 32) // a bullet given by its character (◦, ▪ on deeper levels)
                    {
                        p.ListKind = ListKind.Bullet;
                        p.BulletCharacter = char.ConvertFromUtf32(kind);
                    }
                    else
                    {
                        p.ListKind = ToListKind(kind);
                        p.ListNumberStyle = ToNumberStyle(listType & 0xF0000);
                    }
                }
                if (p.ListKind != ListKind.None)
                {
                    int start = d.ListStart;
                    p.ListStart = start > 0 ? start : 1;
                    int level = d.ListLevelIndex; // 0 = outermost (written to RTF as \ilvl)
                    p.ListLevel = Math.Max(0, level);
                }

                switch ((int)d.Alignment)
                {
                    case 1: p.Alignment = ParagraphAlignment.Centre; break;
                    case 2: p.Alignment = ParagraphAlignment.Right; break;
                    case 3: p.Alignment = ParagraphAlignment.Justify; break;
                }
                float left = d.LeftIndent, first = d.FirstLineIndent;
                if (left > tomUndefined) p.LeftIndent = left;
                if (first > tomUndefined) p.FirstLineIndent = first;
                float before = d.SpaceBefore, after = d.SpaceAfter;
                if (before > 0) p.SpaceBefore = before;
                if (after > 0) p.SpaceAfter = after;
                int rule = d.LineSpacingRule;
                float spacing = d.LineSpacing;
                if (rule == (int)LineSpacingRule.Multiple || rule == (int)LineSpacingRule.AtLeast || rule == (int)LineSpacingRule.Exactly)
                    p.LineSpacing = LineSpacing.Normalise(new LineSpacing((LineSpacingRule)rule, spacing));
                else if (rule == 1) p.LineSpacing = new LineSpacing(LineSpacingRule.Multiple, 1.5f); // tomLineSpace1pt5
                else if (rule == 2) p.LineSpacing = new LineSpacing(LineSpacingRule.Multiple, 2f);   // tomLineSpaceDouble
                // A built-in heading style (tomStyleHeading1 = -2 … Heading 9 = -10): its level
                int style = d.Style;
                if (style <= -2 && style >= -10) p.HeadingLevel = Math.Min(6, -style - 1);
            }
            catch (Exception) { /* keep whatever was read */ }
            finally
            {
                Marshal.ReleaseComObject(pf);
            }
        }

        private static FormattedRun ReadRun(ITextRange range)
        {
            string text = range.Text ?? "";
            text = text.Replace("￼", ""); // embedded objects (pictures) can't be exported as text
            text = text.Replace(CellEnd.ToString(), "").Replace(RowStart.ToString(), "").Replace(RowEnd.ToString(), "").Replace(ClipXRichTextBox.MergedUp.ToString(), ""); // table marks
            if (text.Length == 0) return null;

            var r = new FormattedRun { Text = text };
            object font = range.Font;
            try
            {
                dynamic f = font;
                if ((int)f.Hidden == tomTrue) return null;

                r.Bold = (int)f.Bold == tomTrue;
                r.Italic = (int)f.Italic == tomTrue;
                int underline = f.Underline;
                r.Underline = underline != 0 && underline != tomUndefined;
                r.Strikethrough = (int)f.StrikeThrough == tomTrue;
                r.Superscript = (int)f.Superscript == tomTrue;
                r.Subscript = (int)f.Subscript == tomTrue;
                r.FontName = f.Name;
                float size = f.Size;
                if (size > 0) r.FontSize = size;
                r.Colour = ToRgb(f.ForeColor);
                r.Highlight = ToRgb(f.BackColor);
                int language = f.LanguageID;
                if (language > 0) r.Language = language;
            }
            catch (Exception) { /* keep whatever was read */ }
            finally
            {
                Marshal.ReleaseComObject(font);
            }
            return r;
        }

        /// <summary>COLORREF (0x00BBGGRR) to 0xRRGGBB; null for automatic or undefined.</summary>
        private static int? ToRgb(int colorref)
        {
            if (colorref == tomAutoColor || colorref == tomUndefined || colorref < 0) return null;
            return ((colorref & 0xFF) << 16) | (colorref & 0xFF00) | ((colorref >> 16) & 0xFF);
        }

        private static ListKind ToListKind(int type)
        {
            switch (type)
            {
                case 0: return ListKind.None;
                case 1: return ListKind.Bullet;
                case 3: return ListKind.LowerLetter;
                case 4: return ListKind.UpperLetter;
                case 5: return ListKind.LowerRoman;
                case 6: return ListKind.UpperRoman;
                default: return ListKind.Arabic; // 2 = arabic; other numbering schemes fall back to 1, 2, 3
            }
        }

        private static ListNumberStyle ToNumberStyle(int style)
        {
            switch (style)
            {
                case 0x10000: return ListNumberStyle.Parentheses;
                case 0x20000: return ListNumberStyle.Period;
                case 0x30000: return ListNumberStyle.Plain;
                case 0x40000: return ListNumberStyle.NoNumber;
                default: return ListNumberStyle.RightParenthesis;
            }
        }

        private static FormattedDocument ReadPlain(string text)
        {
            var doc = new FormattedDocument();
            foreach (string line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
            {
                var p = new FormattedParagraph();
                p.Runs.Add(new FormattedRun { Text = line });
                doc.Paragraphs.Add(p);
            }
            return doc;
        }
    }
}
