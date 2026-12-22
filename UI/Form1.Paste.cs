using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using ClipX2.TextEngine.Export;
using ClipX2.TextEngine.Import;
using ClipX2.UI;

namespace ClipX2
{
    /// <summary>
    /// Pasting and dropping: one way in for both, through the readers ClipX uses at startup, so a
    /// paste or a drop is read as copying and starting ClipX would read it. Text, RTF and HTML
    /// (from the clipboard, or dragged from another program), and .txt and .rtf files dropped;
    /// anything else (other files, pictures on their own, objects) is refused with a message.
    /// Plain text mode takes the text only; rich text mode keeps the formatting, with a small chip
    /// afterwards to make it Text only instead (PasteOptionsChip).
    /// </summary>
    public partial class Form1
    {
        /// <summary>Something to insert: its RTF, plain text and HTML, whichever it has.</summary>
        internal sealed class Incoming
        {
            public string Rtf, Text, Html;
            /// <summary>The HTML came from a web page (its plain text lacks list numbers: the HTML is read instead).</summary>
            public bool HtmlFromWebPage;
        }

        /// <summary>File types that can be dropped in (more, such as .odt and .docx, may follow).</summary>
        private static readonly string[] TextFileTypes = { ".txt" }, RtfFileTypes = { ".rtf" };

        /// <summary>Larger files are refused (ClipX is for text being edited, not for whole books).</summary>
        private const long MaxFileBytes = 20L * 1024 * 1024;

        private void InitPaste()
        {
            richTextBox1.PasteRequested += (s, plain) => PasteFromClipboard(plain);
            richTextBox1.DragEnter += (s, e) => e.Effect = DropEffect(e);
            richTextBox1.DragOver += (s, e) => e.Effect = DropEffect(e);
            richTextBox1.DragDrop += Box_DragDrop;
            richTextBox1.MouseDown += (s, e) => _pressedInSelection = e.Button == MouseButtons.Left && InSelection(e.Location);
            richTextBox1.MouseUp += (s, e) => _pressedInSelection = false;
            // Files dropped anywhere else on the window go in at the cursor
            AllowDrop = true;
            DragEnter += (s, e) => e.Effect = e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            DragDrop += (s, e) => { if (e.Data?.GetData(DataFormats.FileDrop) is string[] files) InsertFiles(files); };
        }

        /************ Reading what comes in ************/

        /// <summary>What a data object (the clipboard, or a drag) holds; null, with the reason, if nothing ClipX can take.</summary>
        internal static Incoming FromData(IDataObject data, out string refusal)
        {
            refusal = null;
            if (data == null) { refusal = "There's nothing to insert"; return null; }
            string rtf = Get(data, DataFormats.Rtf);
            string text = Get(data, DataFormats.UnicodeText) ?? Get(data, DataFormats.Text);
            string rawHtml = GetHtml(data);
            string html = rawHtml != null ? ExtractHtmlFragment(rawHtml)
                : rtf == null && text != null && HtmlReader.LooksLikeHtml(text) ? text : null;
            if (rtf == null && text == null && html == null)
            {
                bool picture = data.GetDataPresent(DataFormats.Bitmap) || data.GetDataPresent(DataFormats.Dib) || data.GetDataPresent(DataFormats.EnhancedMetafile);
                refusal = picture ? "ClipX can't paste pictures: it handles text only"
                    : "There's nothing here ClipX can insert: only text, formatted text and .txt and .rtf files";
                return null;
            }
            return new Incoming { Rtf = rtf, Text = text, Html = html, HtmlFromWebPage = rawHtml != null && IsFromWebPage(rawHtml) };
        }

        private static string Get(IDataObject data, string format)
        {
            try { return data.GetDataPresent(format) ? data.GetData(format) as string : null; }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is OutOfMemoryException) { return null; }
        }

        /// <summary>The HTML format's text (a string, or UTF-8 bytes in a stream, depending on where it came from).</summary>
        private static string GetHtml(IDataObject data)
        {
            try
            {
                if (!data.GetDataPresent(DataFormats.Html)) return null;
                object o = data.GetData(DataFormats.Html);
                if (o is string s) return s;
                if (o is MemoryStream ms) return Encoding.UTF8.GetString(ms.ToArray()).TrimEnd('\0');
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.ExternalException || ex is OutOfMemoryException) { }
            return null;
        }

        /// <summary>A browser gives the page's address as SourceURL in the HTML format's header; word processors don't.</summary>
        private static bool IsFromWebPage(string rawHtml)
        {
            int body = rawHtml.IndexOf('<');
            string header = body > 0 ? rawHtml.Substring(0, body) : rawHtml;
            return System.Text.RegularExpressions.Regex.IsMatch(header, @"^SourceURL:\s*https?:",
                System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        }

        /// <summary>A file's content: .txt as text (its encoding found), .rtf as RTF; null, with the reason, if it can't be taken.</summary>
        internal static Incoming FromFile(string path, out string refusal)
        {
            refusal = null;
            string name = Path.GetFileName(path);
            string type = Path.GetExtension(path).ToLowerInvariant();
            bool text = TextFileTypes.Contains(type), rtf = RtfFileTypes.Contains(type);
            if (Directory.Exists(path)) { refusal = $"“{name}” is a folder"; return null; }
            if (!text && !rtf) { refusal = $"ClipX can't insert {(type.Length > 0 ? type : "these")} files, only .txt and .rtf"; return null; }
            try
            {
                var info = new FileInfo(path);
                if (info.Length > MaxFileBytes) { refusal = $"“{name}” is too large ({info.Length / (1024 * 1024)} MB)"; return null; }
                byte[] bytes = File.ReadAllBytes(path);
                return rtf ? new Incoming { Rtf = Encoding.Latin1.GetString(bytes) } // RTF is 7-bit, with escapes
                           : new Incoming { Text = DecodeText(bytes) };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                refusal = $"“{name}” couldn't be read ({ex.Message})";
                return null;
            }
        }

        /// <summary>
        /// A text file's text: its byte-order mark if it has one (UTF-8, UTF-16, UTF-32); else
        /// UTF-8 if it is valid UTF-8; else Windows' ANSI code page (1252 in western Europe).
        /// </summary>
        internal static string DecodeText(byte[] bytes)
        {
            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF) return Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3);
            if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0 && bytes[3] == 0) return Encoding.UTF32.GetString(bytes, 4, bytes.Length - 4);
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE) return Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2);
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF) return Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2);
            try { return new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(bytes); }
            catch (DecoderFallbackException) { }
            try
            {
                Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
                return Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.ANSICodePage).GetString(bytes);
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException) { return Encoding.Latin1.GetString(bytes); }
        }

        /// <summary>
        /// Into <paramref name="target"/>, as startup reads the clipboard: rich, RTF as it is, else
        /// HTML with its formatting, else plain text with its lists made live; plain, the text,
        /// or a web page's HTML converted (lists typed), or the RTF's text.
        /// </summary>
        private static void LoadIncoming(ClipXRichTextBox target, Incoming src, bool rich)
        {
            AppSettings s = AppSettings.Current;
            target.SourceStyles = null;
            if (rich)
            {
                if (src.Rtf != null) LoadRtf(target, src.Rtf, src.Html);
                else if (src.Html != null) RichEditWriter.Write(target, HtmlReader.Read(src.Html, s.BulletList, s.NumList), RichBaseFont());
                else if (src.Text != null) RichEditWriter.Write(target, PlainTextReader.Read(src.Text, s.BulletList, s.NumList), RichBaseFont());
                return;
            }
            if (src.Html != null && (src.Text == null || src.HtmlFromWebPage)) SetPlainText(target, DocumentExport.ToPlainText(HtmlReader.Read(src.Html, s.BulletList, s.NumList), "\n"));
            else if (src.Text != null) SetPlainText(target, src.Text);
            else if (src.Rtf != null)
            {
                target.Rtf = src.Rtf;
                RichEditWriter.BulletsByLevel(target);
                SetPlainText(target, DocumentExport.ToPlainText(RichEditReader.Read(target), "\n"));
            }
        }

        /************ Pictures: not taken, but counted ************/

        private static readonly System.Text.RegularExpressions.Regex HtmlPicture = new System.Text.RegularExpressions.Regex(@"<img\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>
        /// The pictures in RTF: every \pict, except the copies Word and Writer add for programs
        /// that don't know shapes (in \nonshppict, beside the \shppict one) or that stand in for a
        /// shape (in \shprslt). Pictures anchored as characters and floating ones (shapes) alike.
        /// </summary>
        internal static int CountPictures(string rtf)
        {
            if (string.IsNullOrEmpty(rtf)) return 0;
            int count = 0;
            var copies = new Stack<bool>(); // per open group: inside a copy?
            copies.Push(false);
            for (int k = 0; k < rtf.Length; k++)
            {
                char c = rtf[k];
                if (c == '{') copies.Push(copies.Peek());
                else if (c == '}') { if (copies.Count > 1) copies.Pop(); }
                else if (c == '\\' && k + 1 < rtf.Length)
                {
                    if (!char.IsLetter(rtf[k + 1])) { k++; continue; } // \{ \} \\ \' and the like
                    int start = k + 1, end = start;
                    while (end < rtf.Length && char.IsLetter(rtf[end])) end++;
                    string word = rtf.Substring(start, end - start);
                    if (word == "nonshppict" || word == "shprslt") { copies.Pop(); copies.Push(true); }
                    else if (word == "pict" && !copies.Peek()) count++;
                    else if (word == "bin") // raw bytes follow: skip them
                    {
                        int n = 0, d = end;
                        while (d < rtf.Length && char.IsDigit(rtf[d])) n = n * 10 + (rtf[d++] - '0');
                        end = d + (d < rtf.Length && rtf[d] == ' ' ? 1 : 0) + n;
                    }
                    k = end - 1;
                }
            }
            return count;
        }

        /// <summary>The pictures in what comes in: its RTF's, else its HTML's.</summary>
        private static int PicturesIn(Incoming src) =>
            src.Rtf != null ? CountPictures(src.Rtf) : src.Html != null ? HtmlPicture.Matches(src.Html).Count : 0;

        /// <summary>The status-bar note for pictures left out, or null if none were.</summary>
        internal static string PicturesNote(int ignored) =>
            ignored <= 0 ? null : ignored == 1 ? "1 picture was ignored (ClipX handles text only)" : $"{ignored} pictures were ignored (ClipX handles text only)";

        /// <summary>Pictures in the clipboard's text that didn't reach <paramref name="target"/> (startup, Refresh).</summary>
        private static int ClipboardPicturesIgnored(ClipXRichTextBox target, bool rich)
        {
            try
            {
                int there = Clipboard.ContainsData(DataFormats.Rtf) ? CountPictures(Clipboard.GetText(TextDataFormat.Rtf))
                    : Clipboard.ContainsData(DataFormats.Html) ? HtmlPicture.Matches(Clipboard.GetText(TextDataFormat.Html)).Count : 0;
                return Math.Max(0, there - (rich ? CountPictures(target.Rtf) : 0));
            }
            catch (System.Runtime.InteropServices.ExternalException) { return 0; }
        }

        /// <summary>What comes in, made ready in a hidden editor: its RTF (rich) and its plain text.</summary>
        private static (string Rtf, string Plain, List<bool> Headings) Prepare(Incoming src, bool rich)
        {
            using var temp = new ClipXRichTextBox();
            temp.CreateControl();
            IntPtr unused = temp.Handle; // TOM needs the window
            string rtf = null;
            var headings = new List<bool>(); // of its table rows, which are heading rows
            LastReadKeptTable = false;
            if (rich)
            {
                LoadIncoming(temp, src, rich: true);
                rtf = temp.Rtf;
                headings = temp.HeadingRows();
                _preparedKeptTable |= LastReadKeptTable;
            }
            LoadIncoming(temp, src, rich: false);
            return (rtf, temp.Text.Replace("\r\n", "\n"), headings);
        }

        /************ Pasting ************/

        /// <summary>Ctrl+V, Shift+Insert (rich text kept in rich text mode) and Ctrl+Shift+V (<paramref name="plain"/>: text only).</summary>
        private void PasteFromClipboard(bool plain)
        {
            if (richTextBox1.ReadOnly) return;
            ShowStatus(""); // an earlier message doesn't belong to this paste
            Incoming src;
            string refusal;
            try { src = FromData(Clipboard.GetDataObject(), out refusal); }
            catch (System.Runtime.InteropServices.ExternalException) { ShowStatus("The clipboard couldn't be read: another program is using it"); return; }
            if (src == null) { NoteUntilNextAction(refusal); return; }
            int ignored = Insert(new[] { src }, plain);
            NoteUntilNextAction(string.Join("; ", new[] { _preparedKeptTable ? TableNoteText : null, PicturesNote(ignored) }.Where(m => m != null)));
        }

        private const string TableNoteText = "Tables kept as tables; the text's paragraph style names can't be kept with them yet";

        /************ Dropping ************/

        private bool _pressedInSelection; // a drag starting in the selection: the editor's own move or copy

        private bool InSelection(Point p)
        {
            if (richTextBox1.SelectionLength == 0) return false;
            int at = richTextBox1.GetCharIndexFromPosition(p);
            return at >= richTextBox1.SelectionStart && at < richTextBox1.SelectionStart + richTextBox1.SelectionLength;
        }

        /// <summary>What a drag over the text may do: text and accepted files, copy; the text's own selection, as the editor does it; anything else, nothing.</summary>
        private DragDropEffects DropEffect(DragEventArgs e)
        {
            if (_pressedInSelection) return e.AllowedEffect & ((e.KeyState & 8) != 0 ? DragDropEffects.Copy : DragDropEffects.Move); // Ctrl: copy
            if (richTextBox1.ReadOnly || e.Data == null) return DragDropEffects.None;
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
                return files.Any(f => TextFileTypes.Concat(RtfFileTypes).Contains(Path.GetExtension(f).ToLowerInvariant())) ? DragDropEffects.Copy : DragDropEffects.None;
            bool text = e.Data.GetDataPresent(DataFormats.UnicodeText) || e.Data.GetDataPresent(DataFormats.Text)
                || e.Data.GetDataPresent(DataFormats.Rtf) || e.Data.GetDataPresent(DataFormats.Html);
            return text ? e.AllowedEffect & DragDropEffects.Copy : DragDropEffects.None;
        }

        /// <summary>
        /// A drop on the text: the editor's own drag of its selection is left to it; anything else
        /// goes in through ClipX's readers at the drop point, and the editor is told not to take it
        /// (it would embed files as objects).
        /// </summary>
        private void Box_DragDrop(object sender, DragEventArgs e)
        {
            if (_pressedInSelection) return; // moving or copying the text's own selection
            DragDropEffects effect = e.Effect;
            e.Effect = DragDropEffects.None; // the editor inserts nothing itself
            ShowStatus("");
            if (effect == DragDropEffects.None || e.Data == null) return;
            int at = richTextBox1.GetCharIndexFromPosition(richTextBox1.PointToClient(new Point(e.X, e.Y)));
            richTextBox1.SelectEditor(at, at);
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files) { InsertFiles(files); return; }
            Incoming src = FromData(e.Data, out string refusal);
            if (src == null) { NoteUntilNextAction(refusal); return; }
            int ignored = Insert(new[] { src }, plain: false);
            NoteUntilNextAction(string.Join("; ", new[] { _preparedKeptTable ? TableNoteText : null, PicturesNote(ignored) }.Where(m => m != null)));
        }

        /// <summary>Files dropped: the ones ClipX can take, in order, at the cursor; the others named in the status bar.</summary>
        private void InsertFiles(string[] files)
        {
            if (richTextBox1.ReadOnly) return;
            ShowStatus("");
            var taken = new List<Incoming>();
            var refused = new List<string>();
            foreach (string f in files)
            {
                Incoming src = FromFile(f, out string why);
                if (src != null) taken.Add(src); else refused.Add(why);
            }
            int ignored = taken.Count > 0 ? Insert(taken, plain: false) : 0;
            string pictures = PicturesNote(ignored);
            string files_ = refused.Count > 0 ? (refused.Count == 1 ? refused[0] : $"{refused.Count} files left out: {refused[0]}…")
                : taken.Count > 1 ? $"{taken.Count} files inserted" : null;
            string message = string.Join("; ", new[] { files_, _preparedKeptTable ? TableNoteText : null, pictures }.Where(m => m != null));
            NoteUntilNextAction(message);
        }

        /// <summary>
        /// A message about what was just pasted or dropped, in the status bar until the next key
        /// or click in the text (or the next tool, which clears it anyway).
        /// </summary>
        private void NoteUntilNextAction(string message)
        {
            ShowStatus(message ?? "");
            if (string.IsNullOrEmpty(message)) return;
            KeyEventHandler onKey = null;
            MouseEventHandler onClick = null;
            void Clear()
            {
                richTextBox1.KeyDown -= onKey;
                richTextBox1.MouseDown -= onClick;
                if (_statusHint?.Text == message) ShowStatus("");
            }
            onKey = (s, e) => Clear();
            onClick = (s, e) => Clear();
            richTextBox1.KeyDown += onKey;
            richTextBox1.MouseDown += onClick;
        }

        /************ Inserting ************/

        /// <summary>
        /// Inserts at the cursor (in place of any selection), one after another with a blank line
        /// between: plain text in plain text mode or when <paramref name="plain"/>; else formatted,
        /// in one Undo step, then the chip offering Text only.
        /// </summary>
        /// <returns>How many pictures were left out (ClipX takes text only).</returns>
        [ThreadStatic] private static bool _preparedKeptTable;

        private int Insert(IReadOnlyList<Incoming> sources, bool plain)
        {
            bool rich = _isRtfMode && !plain;
            _preparedKeptTable = false;
            var prepared = sources.Select(s => Prepare(s, rich)).ToList();
            int ignored = sources.Select((s, i) => Math.Max(0, PicturesIn(s) - (rich ? CountPictures(prepared[i].Rtf) : 0))).Sum();
            string allPlain = string.Join("", prepared.Select((p, i) => i == 0 ? p.Plain : Separator(prepared[i - 1].Plain) + p.Plain));
            ClipXRichTextBox box = richTextBox1;
            if (!rich)
            {
                box.SelectedText = allPlain;
                box.Focus();
                return ignored;
            }

            int start = box.EditorSelection().Start, end;
            using (box.BeginUndoGroup())
            using (box.BeginBulkEdit())
            {
                for (int i = 0; i < prepared.Count; i++)
                {
                    if (i > 0) box.SelectedText = Separator(prepared[i - 1].Plain);
                    string rtf = prepared[i].Rtf;
                    RichEditWriter.BulletsByLevel(box, () => box.SelectedRtf = rtf);
                    // The editor ends what it inserts with a paragraph mark: not wanted unless the text had one
                    int after = box.EditorSelection().Start;
                    if (!prepared[i].Plain.EndsWith("\n") && after > start)
                    {
                        box.SelectEditor(after - 1, after);
                        if (box.SelectedText == "\n" || box.SelectedText == "\r") box.SelectedText = "";
                        else box.SelectEditor(after, after);
                    }
                }
                end = box.EditorSelection().Start;
            }
            box.MarkHeadingRows(prepared.SelectMany(p => p.Headings).ToList(), start, end);
            box.Focus();
            ShowStyles();
            if (end > start) ShowPasteChip(start, end, allPlain);
            return ignored;
        }

        /// <summary>Between two inserted texts: a blank line (one line end more if the first ended with one).</summary>
        private static string Separator(string before) => before.EndsWith("\n") ? "\n" : "\n\n";

        /************ The chip: Keep formatting / Text only ************/

        private PasteOptionsChip _chip;

        private void ShowPasteChip(int start, int end, string plain)
        {
            _chip?.Close();
            _chip = new PasteOptionsChip();
            PasteOptionsChip chip = _chip;
            chip.TextOnly += (s, e) =>
            {
                chip.Close();
                ClipXRichTextBox box = richTextBox1;
                using (box.BeginUndoGroup())
                {
                    box.SelectEditor(start, end);
                    box.SelectedText = plain; // takes the formatting at the cursor
                }
                box.Focus();
                ShowStyles();
                ShowStatus("Pasted as text only");
            };
            chip.FormClosed += (s, e) => { if (_chip == chip) _chip = null; };

            // Under the end of what went in, kept on the screen
            Point at = richTextBox1.GetPositionFromCharIndex(Math.Max(0, end - 1));
            int lineHeight = (int)Math.Ceiling(richTextBox1.SelectionFont?.GetHeight() ?? richTextBox1.Font.GetHeight());
            Point screen = richTextBox1.PointToScreen(new Point(Math.Max(0, at.X), at.Y + lineHeight + 4));
            Rectangle area = Screen.FromControl(this).WorkingArea;
            screen.X = Math.Max(area.Left, Math.Min(screen.X, area.Right - chip.Width));
            screen.Y = Math.Max(area.Top, Math.Min(screen.Y, area.Bottom - chip.Height));
            if (!richTextBox1.ClientRectangle.Contains(richTextBox1.PointToClient(screen)))
                screen = richTextBox1.PointToScreen(new Point(richTextBox1.ClientSize.Width - chip.Width - 8, richTextBox1.ClientSize.Height - chip.Height - 8));
            chip.ShowNear(this, screen);

            // Gone at the next key or click in the text, or when the text scrolls
            void Dismiss(object s, EventArgs e) => chip.Close();
            richTextBox1.KeyDown += Dismiss;
            richTextBox1.MouseDown += Dismiss;
            richTextBox1.VScroll += Dismiss;
            chip.FormClosed += (s, e) =>
            {
                richTextBox1.KeyDown -= Dismiss;
                richTextBox1.MouseDown -= Dismiss;
                richTextBox1.VScroll -= Dismiss;
            };
        }
    }
}
