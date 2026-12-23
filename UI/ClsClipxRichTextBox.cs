using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ClipX2.TextEngine;
using ClipX2.UI;

public enum CaseCycleState
{
    SentenceCase,
    InitCaps,
    AllCaps,
    Lower
}

[Flags]
public enum FontStyleFlags
{
    None = 0,
    Italics = 1 << 0,
    Bold = 1 << 1,
    Underline = 1 << 2
}
public class ClipXRichTextBox : RichTextBox
{
    /// <summary>
    /// The named styles the text came with (a word processor's RTF), or null. The editor can't
    /// keep style names itself; Done names them again from how each paragraph looks.
    /// </summary>
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public ClipX2.TextEngine.Import.RtfStyleSheet SourceStyles { get; set; }

    private static readonly CaseCycleState[] SentenceCycle = [
    CaseCycleState.SentenceCase,
    CaseCycleState.InitCaps,
    CaseCycleState.AllCaps,
    CaseCycleState.Lower ];

    private static readonly CaseCycleState[] PhraseCycle = [
    CaseCycleState.InitCaps,
    CaseCycleState.AllCaps,
    CaseCycleState.Lower ];

    /********** Settled-text notification (live word count etc.) **********/

    /// <summary>
    /// Raised once editing pauses (after <see cref="SettleDelay"/> ms with no change), or once at
    /// the end of a bulk edit. Use it for work that needn't run on every keystroke, such as the
    /// word count. It covers every kind of change: typing, deleting, pasting, drag and drop, undo,
    /// and tools.
    /// </summary>
    public event EventHandler TextSettled;

    /// <summary>
    /// Raised once the selection stops changing (after <see cref="SelectionSettleDelay"/> ms), e.g.
    /// when a mouse drag pauses, or at the end of a bulk edit. For the selection word count.
    /// </summary>
    public event EventHandler SelectionSettled;

    /// <summary>Pause in editing, in milliseconds, before <see cref="TextSettled"/> is raised.</summary>
    [DefaultValue(300)]
    public int SettleDelay
    {
        get => _textTimer.Interval;
        set => _textTimer.Interval = value;
    }

    /// <summary>Pause in selecting, in milliseconds, before <see cref="SelectionSettled"/> is raised.</summary>
    [DefaultValue(150)]
    public int SelectionSettleDelay
    {
        get => _selectionTimer.Interval;
        set => _selectionTimer.Interval = value;
    }

    private readonly Timer _textTimer = new Timer { Interval = 300 };
    private readonly Timer _selectionTimer = new Timer { Interval = 150 };
    private int _bulkEditDepth;
    private bool _textChangedDuringBulkEdit;
    private bool _selectionChangedDuringBulkEdit;

    public ClipXRichTextBox()
    {
        _textTimer.Tick += (s, e) => { _textTimer.Stop(); TextSettled?.Invoke(this, EventArgs.Empty); };
        _selectionTimer.Tick += (s, e) => { _selectionTimer.Stop(); SelectionSettled?.Invoke(this, EventArgs.Empty); };
    }

    /// <summary>
    /// Starts a bulk edit (a tool such as case change or global replace). Until the returned
    /// object is disposed, <see cref="TextSettled"/> and <see cref="SelectionSettled"/> are held
    /// back; each is then raised once if its text or selection changed. Nests safely.
    /// Usage: <c>using (textBox.BeginBulkEdit()) { ... }</c>
    /// </summary>
    public IDisposable BeginBulkEdit()
    {
        _bulkEditDepth++;
        return new BulkEdit(this);
    }

    private void EndBulkEdit()
    {
        if (--_bulkEditDepth > 0) return;

        bool text = _textChangedDuringBulkEdit, selection = _selectionChangedDuringBulkEdit;
        _textChangedDuringBulkEdit = _selectionChangedDuringBulkEdit = false;
        if (text) { _textTimer.Stop(); TextSettled?.Invoke(this, EventArgs.Empty); }
        if (selection) { _selectionTimer.Stop(); SelectionSettled?.Invoke(this, EventArgs.Empty); }
    }

    /// <summary>
    /// Makes everything done until the returned object is disposed one Undo step (a PowerButton's
    /// tools). Tools that group their own edits join this group instead. Nests; does nothing if
    /// TOM or edit collections aren't available.
    /// </summary>
    public IDisposable BeginUndoGroup()
    {
        if (_undoGroupDepth++ == 0)
        {
            try
            {
                _undoGroupDoc = RichEditTom.GetDocument(this);
                if (_undoGroupDoc != null && !TryBeginUndoGroup(_undoGroupDoc)) { Marshal.ReleaseComObject(_undoGroupDoc); _undoGroupDoc = null; }
            }
            catch (Exception) { _undoGroupDoc = null; }
        }
        return new UndoGroup(this);
    }

    private int _undoGroupDepth;
    private ITextDocument _undoGroupDoc;

    private void EndUndoGroup()
    {
        if (--_undoGroupDepth > 0 || _undoGroupDoc == null) return;
        try { _undoGroupDoc.EndEditCollection(); } catch (Exception) { /* nothing more to do */ }
        Marshal.ReleaseComObject(_undoGroupDoc);
        _undoGroupDoc = null;
    }

    private sealed class UndoGroup : IDisposable
    {
        private ClipXRichTextBox _owner;
        public UndoGroup(ClipXRichTextBox owner) => _owner = owner;
        public void Dispose() { _owner?.EndUndoGroup(); _owner = null; }
    }

    /// <summary>Paste as Ctrl+V does: rich text in rich-text mode, else plain (PowerButtons' Paste from clipboard).</summary>
    public void PasteForMode() => HandlePaste(forcePlain: false);

    private sealed class BulkEdit : IDisposable
    {
        private ClipXRichTextBox _owner;
        public BulkEdit(ClipXRichTextBox owner) => _owner = owner;
        public void Dispose() { _owner?.EndBulkEdit(); _owner = null; } // only once
    }

    /************ Marker: a highlight painted over the text, not part of it ************/

    // Used by the spelling panel to show the word in question. It is drawn after RichEdit has
    // painted, so it never touches the text or its formatting: nothing goes into Undo or into
    // what Done exports, and there is nothing to remove before a replacement. Any change to the
    // text clears it (its position would be stale).

    // Quick search's Find all marks every match the same way: several markers, in text order.
    private readonly List<(int Start, int Length)> _marks = new List<(int Start, int Length)>();

    /// <summary>The marker's colour; translucent, so the text shows through (a highlighter).</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color MarkerColor { get; set; } = Color.FromArgb(120, 255, 210, 0);

    /// <summary>Highlights the given characters until <see cref="ClearMarker"/> or the text changes.</summary>
    public void SetMarker(int start, int length) => SetMarkers(new[] { (start, length) });

    /// <summary>Highlights several stretches of text (in text order), replacing any marker.</summary>
    public void SetMarkers(IEnumerable<(int Start, int Length)> marks)
    {
        _marks.Clear();
        _currentMark = -1;
        int[] map = TextToStory(); // Text positions → the editor's, where a table puts them further on
        foreach (var m in marks)
            if (m.Start >= 0 && m.Length > 0)
            {
                if (map == null) _marks.Add(m);
                else if (m.Start + m.Length < map.Length)
                {
                    int s = map[m.Start];
                    _marks.Add((s, map[m.Start + m.Length - 1] + 1 - s));
                }
            }
        Invalidate();
    }

    public void ClearMarker()
    {
        _currentMark = -1;
        if (_marks.Count == 0) return;
        _marks.Clear();
        Invalidate();
    }

    private int _currentMark = -1;

    /// <summary>
    /// The marker shown as the current one (Find All's list: the match clicked), in a stronger
    /// colour with an outline; -1 for none. Not a selection: the cursor stays where it was.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int CurrentMark
    {
        get => _currentMark;
        set
        {
            int v = value >= 0 && value < _marks.Count ? value : -1;
            if (v == _currentMark) return;
            _currentMark = v;
            Invalidate();
        }
    }

    /// <summary>The current marker's colour and outline.</summary>
    private static readonly Color CurrentMarkColor = Color.FromArgb(150, 255, 140, 0), CurrentMarkOutline = Color.FromArgb(200, 90, 0);

    private const int EM_GETFIRSTVISIBLELINE = 0x00CE, EM_LINESCROLL = 0x00B6;

    [DllImport("user32.dll", EntryPoint = "SendMessage")]
    private static extern IntPtr SendMessageInt(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    /// <summary>
    /// Scrolls so the character at <paramref name="position"/> is in view, about a third of the
    /// way down if it has to move, without moving the cursor or the selection.
    /// </summary>
    public void ScrollToShow(int position)
    {
        if (!IsHandleCreated) return;
        position = Math.Max(0, Math.Min(EditorPosition(position), TextLength)); // given in Text positions
        int line = GetLineFromCharIndex(position);
        int first = (int)SendMessageInt(Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero);
        int last = GetLineFromCharIndex(GetCharIndexFromPosition(new Point(1, ClientSize.Height - 1)));
        if (line > first && line < last) { Invalidate(); return; } // already in view (not at the very edge)
        int visible = Math.Max(1, last - first);
        int scrollBy = line - first - visible / 3;
        SendMessageInt(Handle, EM_LINESCROLL, IntPtr.Zero, (IntPtr)scrollBy);
        Invalidate();
    }

    [Browsable(false)]
    public bool HasMarker => _marks.Count > 0;

    private const int WM_PAINT = 0x000F;

    private const int WM_HSCROLL = 0x0114, WM_VSCROLL = 0x0115, WM_MOUSEWHEEL = 0x020A, WM_MOUSEHWHEEL = 0x020E;

    protected override void OnVScroll(EventArgs e) { base.OnVScroll(e); if (HasMarker) Invalidate(); }
    protected override void OnHScroll(EventArgs e) { base.OnHScroll(e); if (HasMarker) Invalidate(); }

    /************ Zoom ************/

    private const int EM_GETZOOM = 0x04E0, EM_SETZOOM = 0x04E1;
    [DllImport("user32.dll", EntryPoint = "SendMessage")]
    private static extern IntPtr SendMessageRef(IntPtr hWnd, int msg, ref int wParam, ref int lParam);

    private int _zoom = 100;

    /// <summary>
    /// The zoom, as a percentage (display only). Kept: RichEdit drops its zoom when new text is
    /// loaded, so it is put back whenever the text changes or the window is made again.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int ZoomPercent
    {
        get => _zoom;
        set
        {
            _zoom = Math.Max(25, Math.Min(400, value));
            ApplyZoom();
        }
    }

    /// <summary>The zoom was changed in the editor itself (Ctrl+mouse wheel).</summary>
    public event EventHandler ZoomChangedInEditor;

    /// <summary>RichEdit's own zoom, as a percentage (100 when it has none).</summary>
    private int CurrentZoom()
    {
        if (!IsHandleCreated) return _zoom;
        int num = 0, den = 0;
        SendMessageRef(Handle, EM_GETZOOM, ref num, ref den);
        return num <= 0 || den <= 0 ? 100 : (int)Math.Round(num * 100.0 / den);
    }

    private void ApplyZoom()
    {
        if (!IsHandleCreated || CurrentZoom() == _zoom) return;
        // straight to RichEdit: WinForms' ZoomFactor skips a value it thinks is set already
        SendMessageInt(Handle, EM_SETZOOM, (IntPtr)(_zoom == 100 ? 0 : _zoom), (IntPtr)(_zoom == 100 ? 0 : 100));
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_PASTE && PasteRequested != null) // a paste from elsewhere (a program, accessibility tools): ClipX's way
        {
            if (!ReadOnly) HandlePaste(forcePlain: false);
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == WM_MOUSEWHEEL && (ModifierKeys & Keys.Control) != 0) // Ctrl+wheel: RichEdit zooms; follow it
        {
            base.WndProc(ref m);
            int raw = CurrentZoom(), now = Math.Max(25, Math.Min(400, raw));
            bool changed = now != _zoom;
            _zoom = now;
            if (raw != now) ApplyZoom(); // within ClipX's 25–400 %
            if (changed) ZoomChangedInEditor?.Invoke(this, EventArgs.Empty);
            if (HasMarker) Invalidate();
            return;
        }
        if (HasMarker && (m.Msg == WM_VSCROLL || m.Msg == WM_HSCROLL || m.Msg == WM_MOUSEWHEEL || m.Msg == WM_MOUSEHWHEEL))
        {
            base.WndProc(ref m);
            Invalidate(); // see the note below on scrolling
            return;
        }
        if (m.Msg != WM_PAINT || !HasMarker)
        {
            base.WndProc(ref m);
            return;
        }
        // Paint over only what RichEdit repaints, so the translucent colour is never laid twice
        IntPtr updateRgn = CreateRectRgn(0, 0, 0, 0);
        try
        {
            bool any = GetUpdateRgn(Handle, updateRgn, false) > 1; // > NULLREGION
            base.WndProc(ref m);
            if (any) PaintMarker(updateRgn);
        }
        finally { DeleteObject(updateRgn); }

        // Scrolling shifts the pixels already on screen, marker included, and repaints only the
        // strip uncovered, leaving stray copies of the marker. So after any scroll (bar, wheel,
        // smooth scrolling, keys, ScrollToCaret), repaint the whole box once.
        Point scroll = GetScrollPos();
        if (scroll != _markerScroll)
        {
            _markerScroll = scroll;
            Invalidate();
        }
    }

    private Point _markerScroll = new Point(int.MinValue, int.MinValue);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT { public int X, Y; }

    private const int EM_GETSCROLLPOS = 0x0400 + 221;

    [DllImport("user32.dll", EntryPoint = "SendMessage")]
    private static extern IntPtr SendMessagePoint(IntPtr hWnd, int msg, IntPtr wParam, ref POINT lParam);

    private Point GetScrollPos()
    {
        var p = new POINT();
        SendMessagePoint(Handle, EM_GETSCROLLPOS, IntPtr.Zero, ref p);
        return new Point(p.X, p.Y);
    }

    private void PaintMarker(IntPtr updateRgn)
    {
        List<(Rectangle Box, bool Current)> rects = MarkerRectangles();
        if (rects.Count == 0) return;
        using (Graphics g = CreateGraphics())
        using (Region clip = Region.FromHrgn(updateRgn))
        using (var brush = new SolidBrush(MarkerColor))
        using (var current = new SolidBrush(CurrentMarkColor))
        using (var outline = new Pen(CurrentMarkOutline))
        {
            g.Clip = clip;
            foreach (var (r, isCurrent) in rects)
            {
                g.FillRectangle(isCurrent ? current : brush, r);
                if (isCurrent) g.DrawRectangle(outline, r.X - 1, r.Y, r.Width + 1, r.Height - 1);
            }
        }
    }

    /// <summary>The markers' boxes in client coordinates, one per line each is on (usually one); which are the current marker's.</summary>
    private List<(Rectangle Box, bool Current)> MarkerRectangles()
    {
        var rects = new List<(Rectangle Box, bool Current)>();
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) return rects;
        try
        {
            // Only the characters on screen (Find all may mark thousands): from the first visible
            // character to the end of the last visible line
            int length = TextLength;
            int firstVisible = GetCharIndexFromPosition(Point.Empty);
            int lastLine = GetLineFromCharIndex(GetCharIndexFromPosition(new Point(ClientSize.Width - 1, ClientSize.Height - 1)));
            int afterVisible = GetFirstCharIndexFromLine(lastLine + 1);
            if (afterVisible < 0) afterVisible = length;
            for (int mi = 0; mi < _marks.Count; mi++)
            {
                var mark = _marks[mi];
                bool isCurrent = mi == _currentMark;
                int end = Math.Min(Math.Min(mark.Start + mark.Length, length), afterVisible);
                for (int k = Math.Max(mark.Start, firstVisible); k < end; k++)
                {
                    ITextRange ch = doc.Range(k, k + 1);
                    try
                    {
                        // Only points actually on screen (S_OK); otherwise the coordinates are junk
                        if (ch.GetPoint(RichEditTom.tomStart | RichEditTom.TA_TOP | RichEditTom.TA_LEFT, out int x1, out int y1) != 0) continue;
                        if (ch.GetPoint(RichEditTom.tomEnd | RichEditTom.TA_BOTTOM | RichEditTom.TA_LEFT, out int x2, out int y2) != 0) continue;
                        Point a = PointToClient(new Point(x1, y1)), b = PointToClient(new Point(x2, y2));
                        if (b.X <= a.X || b.Y <= a.Y) continue; // end wrapped to the next line: skip this character
                        var r = Rectangle.FromLTRB(a.X, a.Y, b.X, b.Y);
                        if (r.Width > ClientSize.Width / 2 || !ClientRectangle.IntersectsWith(r)) continue; // not plausible / not visible
                        int last = rects.Count - 1;
                        if (last >= 0 && rects[last].Current == isCurrent && rects[last].Box.Top == r.Top && rects[last].Box.Bottom == r.Bottom && Math.Abs(rects[last].Box.Right - r.Left) <= 1)
                            rects[last] = (Rectangle.Union(rects[last].Box, r), isCurrent); // same line: one box
                        else
                            rects.Add((r, isCurrent));
                    }
                    catch (COMException) { /* off screen */ }
                    finally { Marshal.ReleaseComObject(ch); }
                }
            }
        }
        finally { Marshal.ReleaseComObject(doc); }
        return rects;
    }

    [DllImport("gdi32.dll")] private static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(IntPtr hObject);
    [DllImport("user32.dll")] private static extern int GetUpdateRgn(IntPtr hWnd, IntPtr hRgn, bool bErase);

    protected override void OnTextChanged(EventArgs e)
    {
        ApplyZoom(); // new text drops RichEdit's zoom
        _hasTable = null; // look again when next asked
        ClearMarker(); // its position would be stale
        base.OnTextChanged(e);
        if (_bulkEditDepth > 0)
            _textChangedDuringBulkEdit = true;
        else
            Restart(_textTimer);
    }

    protected override void OnSelectionChanged(EventArgs e)
    {
        base.OnSelectionChanged(e);
        if (_bulkEditDepth > 0)
            _selectionChangedDuringBulkEdit = true;
        else
            Restart(_selectionTimer);
    }

    private static void Restart(Timer timer) { timer.Stop(); timer.Start(); }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _textTimer.Dispose(); _selectionTimer.Dispose(); }
        base.Dispose(disposing);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<bool> IsRtfModeGetter { get; set; } // delegate to query Form1

    private bool _wholeWordSelection;

    /// <summary>
    /// When selecting with the mouse, extend the selection to whole words (RichEdit's own
    /// ECO_AUTOWORDSELECTION). Off (the default): dragging selects exactly the characters passed
    /// over. RichEdit does the dragging itself either way, so the selection survives the pointer
    /// leaving the control (it scrolls) and can reach the very end of the text. Set directly with
    /// EM_SETOPTIONS, and again whenever the handle is made: WinForms' AutoWordSelection doesn't
    /// reliably turn the option off (RichEdit starts with it on).
    /// </summary>
    [DefaultValue(false)]
    public bool WholeWordSelection
    {
        get => _wholeWordSelection;
        set { _wholeWordSelection = value; if (IsHandleCreated) ApplyWordSelection(); }
    }

    private const int EM_SETOPTIONS = 0x0400 + 77, ECOOP_OR = 2, ECOOP_AND = 3, ECO_AUTOWORDSELECTION = 0x00000001;

    private void ApplyWordSelection() => SendMessage(Handle, EM_SETOPTIONS,
        (IntPtr)(_wholeWordSelection ? ECOOP_OR : ECOOP_AND),
        (IntPtr)(_wholeWordSelection ? ECO_AUTOWORDSELECTION : ~ECO_AUTOWORDSELECTION));

    protected override void OnKeyDown(KeyEventArgs e)
    {
        bool isRtfMode = IsRtfModeGetter?.Invoke() ?? false;

        // Shift+Insert pastes too (the editor would paste anything the clipboard holds itself)
        if (e.KeyCode == Keys.Insert && e.Modifiers == Keys.Shift)
        {
            HandlePaste(forcePlain: false);
            goto Handle;
        }

        // Plain text: Enter in a typed list item carries the list on (a live list does it itself)
        if (e.KeyCode == Keys.Enter && e.Modifiers == Keys.None && !isRtfMode && !ReadOnly && ContinueTypedList())
            goto Handle;

        /**** Ctrl+ keypresses ***/
        if (e.Control)
        {
            switch (e.KeyCode)
            {
                case Keys.M:
                    if (isRtfMode) ToggleStyle(FontStyleFlags.None);
                    goto Handle; // jump to shared
                case Keys.I:
                    if (isRtfMode) ToggleStyle(FontStyleFlags.Italics);
                    goto Handle; // jump to shared
                case Keys.B:
                    if (isRtfMode) ToggleStyle(FontStyleFlags.Bold);
                    goto Handle; // jump to shared
                case Keys.U:
                    if (isRtfMode) ToggleStyle(FontStyleFlags.Underline);
                    goto Handle; // jump to shared
                case Keys.V:
                    HandlePaste(e.Shift);
                    goto Handle; // jump to shared
                case Keys.L:
                    KeyCase(e.Shift ? CaseMode.Upper : CaseMode.Lower);
                    goto Handle; // jump to shared
                case Keys.K:
                    KeyCase(CaseMode.InitCaps);
                    goto Handle; // jump to shared
                case Keys.S:
                    KeyCase(CaseMode.Reverse);
                    goto Handle; // jump to shared
                case Keys.T:
                    if (e.Shift || e.Alt) break;
                    Transpose();
                    goto Handle; // jump to shared
                case Keys.W:
                    if (e.Shift || e.Alt) break;
                    SelectWord();
                    goto Handle; // jump to shared
            }
        }
        else if (e.KeyCode == Keys.F3 && e.Shift && !e.Alt && SelectionLength > 0)
        {
            CycleCase(); // replaces RichEdit's own Shift+F3, which is misled by a part-selected first word
            goto Handle;
        }
        base.OnKeyDown(e);
        return; // no match - exit

        Handle:
        e.SuppressKeyPress = true;
        e.Handled = true;
        return;
    }

    /// <summary>
    /// Plain text, Enter with nothing selected, the cursor after a typed bullet or number: the
    /// next line starts with the same indentation and marker (numbers carry on: 3. after 2., b)
    /// after a), 1.3. after 1.2.), as a word processor's list does. Enter on an item with nothing
    /// typed after its marker ends the list: the marker goes. Shift+Enter is a plain new line.
    /// False (Enter as usual) anywhere else. One Undo step.
    /// </summary>
    private bool ContinueTypedList()
    {
        if (SelectionLength > 0) return false;
        string text = Text;
        int caret = SelectionStart;
        var line = ListFormatter.LinesIn(text, caret, caret)[0];
        int indent = ListFormatter.IndentLength(text, line);
        int at = line.Start + indent;
        int bullet = ListFormatter.BulletLength(text, at, line.End);
        int number = bullet > 0 ? 0 : ListFormatter.NumberLength(text, at, line.End);
        int marker = bullet + number;
        if (marker == 0 || caret < at + marker) return false;

        using (BeginUndoGroup())
        {
            if (text.Substring(at + marker, line.End - at - marker).Trim().Length == 0)
            {
                // An empty item: the list ends here (the marker and indentation go)
                Select(line.Start, line.Length);
                SelectedText = "";
                return true;
            }
            string prefix = text.Substring(line.Start, indent + marker);
            SelectedText = "\n" + prefix;
            int newCaret = SelectionStart;
            if (number > 0)
            {
                // The new item numbered on, the rest of the list after it too
                var options = ClipX2.UI.AppSettings.Current.NumList;
                string now = Text;
                var newLine = ListFormatter.LinesIn(now, newCaret, newCaret)[0];
                List<TextEdit> edits = ListFormatter.RenumberEdits(now, newLine.Start, newLine.End, options);
                if (edits.Count > 0)
                {
                    ApplyEdits(edits);
                    newCaret += edits.Where(e => e.Start < newCaret).Sum(e => e.Replacement.Length - e.Length);
                }
            }
            Select(newCaret, 0);
            ScrollToCaret();
        }
        return true;
    }

    /// <summary>
    /// Applies a case conversion from the text engine to the current selection.
    /// In RTF mode only the characters that change are replaced, so formatting is preserved.
    /// </summary>
    public void ApplyCase(CaseMode mode)
    {
        (int selstart, int sellength) = TextSelection();
        if (sellength == 0) return;

        string text = Text;
        ReplaceSelection(text.Substring(selstart, sellength), CaseTransformer.Transform(text, selstart, sellength, mode));
    }

    /// <summary>
    /// Shift+F3: steps the selection through Sentence case → Init Caps → ALL CAPS → lower case. The current case is
    /// judged from the whole words in the selection: if it starts partway through a word, that
    /// fragment can't show Init Caps (its first letter is mid-word, so stays lower case), so it is
    /// judged from the next word on. Otherwise every press would see "lower" and repeat Init Caps.
    /// </summary>
    public void CycleCase()
    {
        (int selstart, int sellength) = TextSelection();
        if (sellength == 0) return;

        string text = Text;
        string selected = text.Substring(selstart, sellength);
        int skip = PartWordLength(text, selstart, sellength);

        bool withinWord = skip == 0 && selstart > 0 && IsWordChar(text[selstart - 1]) && IsWordChar(text[selstart]);

        // The current state is the first in the cycle that the selection already matches
        // (forced Init Caps, so a stray capital doesn't stop the cycle)
        CaseCycleState[] cycle = SentenceCycle;
        var results = new string[cycle.Length];
        int current = -1;
        for (int i = 0; i < cycle.Length; i++)
        {
            results[i] = cycle[i] == CaseCycleState.SentenceCase
                ? SentenceCase(text, selstart, sellength, skip, withinWord)
                : CaseTransformer.Transform(text, selstart, sellength, ToMode(cycle[i]), keepCapitals: false);
            if (current < 0 && string.CompareOrdinal(results[i], skip, selected, skip, sellength - skip) == 0) current = i;
        }

        // The next state that changes something (one word: Sentence case and Init Caps are the
        // same); none matched (mixed case): Sentence case first
        for (int step = 1; step <= cycle.Length; step++)
        {
            string result = results[(current + step + cycle.Length) % cycle.Length];
            if (result != selected) { ReplaceSelection(selected, result); return; }
        }
    }

    /// <summary>
    /// Sentence case for Shift+F3: a capital on the selection's first whole word, whether or not it
    /// starts a sentence, and at sentence starts within it; everything else lower case. A part-word
    /// at the start stays lower case.
    /// </summary>
    private static string SentenceCase(string text, int start, int length, int skip, bool withinWord)
    {
        string lower = text.Substring(start, length).ToLowerInvariant();
        if (withinWord) return lower;
        char[] chars = CaseTransformer.Transform(text, start, length, CaseMode.Sentence).ToCharArray();
        for (int i = 0; i < skip; i++) chars[i] = lower[i];
        for (int i = skip; i < chars.Length; i++)
            if (char.IsLetter(chars[i])) { chars[i] = char.ToUpperInvariant(chars[i]); break; }
        return new string(chars);
    }

    private static CaseMode ToMode(CaseCycleState state) => state switch
    {
        CaseCycleState.SentenceCase => CaseMode.Sentence,
        CaseCycleState.InitCaps => CaseMode.InitCaps,
        CaseCycleState.AllCaps => CaseMode.Upper,
        _ => CaseMode.Lower,
    };

    /// <summary>
    /// How much of the selection is the tail of a word begun before it: up to the first character
    /// that isn't part of a word. 0 if the selection starts at a word start, or lies within a single
    /// word (then there is nothing else to judge by).
    /// </summary>
    private static int PartWordLength(string text, int start, int length)
    {
        if (start == 0 || !IsWordChar(text[start - 1]) || !IsWordChar(text[start])) return 0;
        int i = start;
        while (i < start + length && IsWordChar(text[i])) i++;
        return i < start + length ? i - start : 0;
    }

    private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '\'' || c == '’';

    /// <summary>Writes a same-length case change over the selection (keeping formatting in RTF mode) and reselects it.</summary>
    private void ReplaceSelection(string selected, string transformed)
    {
        if (selected == transformed) return;
        int[] map = TextToStory();
        if (map != null)
        {
            // A table: each changed stretch in its place (a case change never touches the table's marks)
            (int editorStart, int editorEnd) = EditorSelection();
            (int textStart, _) = TextSelection();
            using (BeginBulkEdit())
            using (BeginUndoGroup())
            {
                for (int i = 0; i < selected.Length; )
                {
                    if (selected[i] == transformed[i]) { i++; continue; }
                    int j = i;
                    while (j < selected.Length && selected[j] != transformed[j]) j++;
                    int at = map[textStart + i];
                    if (map[textStart + j - 1] - at == j - 1 - i) // all in one cell or paragraph
                        ReplaceKeepingFormat(at, selected.Substring(i, j - i), transformed.Substring(i, j - i));
                    i = j;
                }
                SelectEditor(editorStart, editorEnd);
            }
            return;
        }
        int selstart = SelectionStart, sellength = SelectionLength;

        bool isRtfMode = IsRtfModeGetter?.Invoke() ?? false;
        using (BeginBulkEdit())
        {
            if (!isRtfMode)
                SelectedText = transformed;
            else
                ReplaceKeepingFormat(selstart, selected, transformed);

            Select(selstart, sellength);
        }
    }

    /// <summary>
    /// Replaces text starting at <paramref name="start"/> with a same-length replacement, keeping
    /// all character formatting (bold, italic, font, colour...). Uses the RichEdit Text Object Model
    /// with repainting and change notifications off, and groups the edits into one Undo step.
    /// </summary>
    internal void ReplaceKeepingFormat(int start, string original, string replacement)
    {
        if (original.Length != replacement.Length)
            throw new ArgumentException("Replacement must be the same length as the original.");

        if (!EditWithTom(doc => ReplaceWithinFormatRuns(doc, start, original, replacement)))
            ReplaceCharByChar(start, original, replacement);
    }

    /// <summary>
    /// Applies a tool's edits (e.g. from Check Punctuation) in place, so the formatting of
    /// everything else is kept. An inserted space takes the formatting of the character before it,
    /// as when typing. The edits are positions in the current text, in order, not overlapping;
    /// they are applied from last to first so earlier positions stay valid. One Undo step.
    /// </summary>
    public void ApplyEdits(IReadOnlyList<TextEdit> edits)
    {
        if (edits == null || edits.Count == 0) return;
        if (TextToStory() is int[] map) // a table: Text's positions are further on in the editor
        {
            edits = ToStory(edits, map);
            if (edits.Count == 0) return;
        }

        using (BeginBulkEdit())
        {
            bool done = EditWithTom(doc =>
            {
                ITextRange range = doc.Range(0, 0);
                try
                {
                    for (int k = edits.Count - 1; k >= 0; k--)
                    {
                        range.SetRange(edits[k].Start, edits[k].Start + edits[k].Length);
                        range.Text = edits[k].Replacement;
                    }
                }
                finally { Marshal.ReleaseComObject(range); }
            });

            if (!done) // TOM not available
            {
                for (int k = edits.Count - 1; k >= 0; k--)
                {
                    Select(edits[k].Start, edits[k].Length);
                    SelectedText = edits[k].Replacement;
                }
            }
        }
    }

    /// <summary>
    /// A table row in rich text: where it is in the editor's own text (TOM positions: the row's
    /// start mark U+FFF9 to just after its end mark U+FFFB and paragraph mark) and its text as
    /// plain text shows it, the cells separated by tabs.
    /// </summary>
    public sealed class TableRow
    {
        public int Start, End;
        public string Text;
    }

    /// <summary>What the editor has as the text of a cell merged into the one above it.</summary>
    internal const char MergedUp = '\uFFFF';

    /// <summary>
    /// Whether any of a table's cells is merged downwards over several rows: such rows can't be
    /// put in another order (the editor would make a tangle of them, and word processors refuse too).
    /// </summary>
    public bool HasCellsMergedDown(IReadOnlyList<TableRow> table)
    {
        string story = StoryText();
        return story != null && table.Any(r => story.IndexOf(MergedUp, r.Start, Math.Min(r.End, story.Length) - r.Start) >= 0);
    }

    /// <summary>
    /// The editor's own text (TOM positions): as <see cref="TextBoxBase.Text"/>, but with
    /// paragraph marks as \r and, in a table, each row's marks (U+FFF9 and \r at its start, U+0007
    /// after each cell, U+FFFB and \r at its end), where Text has only the cells, tabs between.
    /// Null if TOM isn't available.
    /// </summary>
    public string StoryText()
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) return null;
        ITextRange all = doc.Range(0, 0);
        try
        {
            all.SetRange(0, all.StoryLength);
            return all.Text ?? "";
        }
        finally
        {
            Marshal.ReleaseComObject(all);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>
    /// Where each position of <see cref="TextBoxBase.Text"/> is in the editor's own text (its
    /// TOM positions, which selections and edits use), one more than Text's length; null when
    /// they are the same (no table: plain text, and nearly all rich text). The tools work on Text;
    /// with a table its marks put the editor's positions further on (<see cref="StoryText"/>).
    /// </summary>
    public int[] TextToStory()
    {
        if (!HasTable) return null;
        string story = StoryText();
        if (story == null || story.IndexOf('\uFFF9') < 0) return null;
        string text = Text;
        var map = new int[text.Length + 1];
        int j = 0;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            // Skip the table's marks that Text leaves out
            while (j < story.Length && !(story[j] == c || (c == '\n' && story[j] == '\r') || (c == '\t' && story[j] == '\u0007'))) j++;
            map[i] = Math.Min(j, story.Length);
            j++;
        }
        map[text.Length] = Math.Min(j, story.Length);
        return map;
    }

    /// <summary>
    /// <see cref="TextBoxBase.Text"/> with each table cell on lines of its own: the tab between two
    /// cells is a line break (the same length, so positions are the same). For tools that work
    /// line by line (lists, indents), to which a row would otherwise be one line starting in its
    /// first cell. <paramref name="cellBreaks"/>: the line breaks that end a cell, a row or the
    /// paragraph above a table, across which nothing carries on. Text itself without a table.
    /// </summary>
    public string TextByCell(out HashSet<int> cellBreaks)
    {
        cellBreaks = new HashSet<int>();
        string text = Text;
        int[] map = TextToStory();
        if (map == null) return text;
        string story = StoryText();
        char[] byCell = text.ToCharArray();
        for (int i = 0; i < byCell.Length; i++)
        {
            int at = map[i];
            if (at >= story.Length || (byCell[i] != '\t' && byCell[i] != '\n')) continue;
            if (story[at] == '\u0007') { byCell[i] = '\n'; cellBreaks.Add(i); }
            else if (byCell[i] == '\n' && ((at > 0 && story[at - 1] == '\uFFFB') || (at + 1 < story.Length && story[at + 1] == '\uFFF9'))) cellBreaks.Add(i);
        }
        return new string(byCell);
    }

    /// <summary><see cref="TextByCell(out HashSet{int})"/>, only the text.</summary>
    public string TextByCell() => TextByCell(out _);

    /// <summary>
    /// The paragraphs touching the selection (the caret's if none), in the editor's own positions:
    /// in a table, those of the cells themselves. For formatting paragraphs through TOM.
    /// </summary>
    private List<ListFormatter.Line> SelectedParagraphs()
    {
        if (!HasTable) return ListFormatter.LinesIn(Text, SelectionStart, SelectionStart + SelectionLength);
        string story = StoryText();
        (int start, int end) = EditorSelection();
        var lines = ListFormatter.LinesIn(story.Replace('\r', '\n').Replace('\u0007', '\n'), start, end);
        lines.RemoveAll(l => l.Start < story.Length && (story[l.Start] == '\uFFF9' || story[l.Start] == '\uFFFB')); // a row's own marks
        return lines;
    }

    /// <summary>
    /// Every paragraph of text, in the editor's own positions without its mark: in a table, those
    /// of the cells. The same paragraphs, in the same order, as the document model's
    /// (<see cref="ClipX2.TextEngine.Export.FormattedDocument.TextParagraphs"/>).
    /// </summary>
    internal List<(int Start, int End)> EditorParagraphs()
    {
        var result = new List<(int, int)>();
        string story = StoryText() ?? "\r";
        int start = 0;
        for (int i = 0; i < story.Length; i++)
        {
            if (story[i] != '\r' && story[i] != '\u0007') continue;
            if (story[start] != '\uFFF9' && story[start] != '\uFFFB') result.Add((start, i)); // not a row's own marks
            start = i + 1;
        }
        return result;
    }

    private bool? _hasTable;

    /// <summary>Whether the text has a table (rich text only); kept until the text changes.</summary>
    [Browsable(false)]
    public bool HasTable => _hasTable ??= (StoryText()?.IndexOf('\uFFF9') ?? -1) >= 0;

    /// <summary>The selection's start in <see cref="TextBoxBase.Text"/> positions (with a table, SelectionStart isn't).</summary>
    [Browsable(false)]
    public int TextSelectionStart => TextSelection().Start;

    /// <summary>The selection's length in <see cref="TextBoxBase.Text"/> positions (with a table, SelectionLength isn't).</summary>
    [Browsable(false)]
    public int TextSelectionLength => TextSelection().Length;

    /// <summary>Whether a <see cref="TextBoxBase.Text"/> position is in a table row.</summary>
    public bool InTableRow(int textPosition)
    {
        if (!HasTable) return false;
        int at = EditorPosition(textPosition);
        return Tables().Any(t => t.Any(r => at > r.Start && at < r.End));
    }

    /// <summary>Where a <see cref="TextBoxBase.Text"/> position is in the editor's own text (the same, without a table).</summary>
    public int EditorPosition(int textPosition)
    {
        int[] map = TextToStory();
        return map == null ? textPosition : map[Math.Max(0, Math.Min(textPosition, map.Length - 1))];
    }

    /// <summary>Edits by <see cref="TextBoxBase.Text"/> positions, in the editor's own (any that would break a table left out).</summary>
    public List<TextEdit> ToEditorEdits(IReadOnlyList<TextEdit> edits)
    {
        int[] map = TextToStory();
        return map == null ? edits.ToList() : ToStory(edits, map);
    }

    /// <summary>A Text position from an editor position (the first Text position at or after it).</summary>
    private static int StoryToText(int[] map, int position)
    {
        int lo = 0, hi = map.Length - 1;
        while (lo < hi) { int mid = (lo + hi) / 2; if (map[mid] < position) lo = mid + 1; else hi = mid; }
        return lo;
    }

    /// <summary>
    /// The selection in the editor's own positions (TOM). With a table WinForms' SelectionStart
    /// and SelectionLength, and Select, don't match them (they reckon from Text), so code that
    /// works on the editor's positions selects through these.
    /// </summary>
    public (int Start, int End) EditorSelection()
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) return (SelectionStart, SelectionStart + SelectionLength);
        ITextRange selection = doc.Selection;
        try { return (selection.Start, selection.End); }
        finally
        {
            Marshal.ReleaseComObject(selection);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>Selects by the editor's own positions (TOM); see <see cref="EditorSelection"/>.</summary>
    public void SelectEditor(int start, int end)
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) { Select(start, Math.Max(0, end - start)); return; }
        ITextRange selection = doc.Selection;
        try { selection.SetRange(start, end); }
        finally
        {
            Marshal.ReleaseComObject(selection);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>The selection in <see cref="TextBoxBase.Text"/> positions (with a table, the editor's own differ).</summary>
    public (int Start, int Length) TextSelection()
    {
        int[] map = TextToStory();
        if (map == null) return (SelectionStart, SelectionLength);
        (int start, int end) = EditorSelection();
        int s = StoryToText(map, start), e = StoryToText(map, end);
        return (s, Math.Max(0, e - s));
    }

    /// <summary>Selects by <see cref="TextBoxBase.Text"/> positions.</summary>
    public void SelectText(int start, int length)
    {
        int[] map = TextToStory();
        if (map == null) { Select(start, length); return; }
        int s = map[Math.Max(0, Math.Min(start, map.Length - 1))];
        // Just after the last character, not at the next one: past a row's end mark, the editor would select the whole row
        int e = length > 0 ? map[Math.Max(0, Math.Min(start + length - 1, map.Length - 1))] + 1 : s;
        SelectEditor(s, Math.Max(s, e));
    }

    /// <summary>
    /// Edits by <see cref="TextBoxBase.Text"/> positions turned into the editor's own (with a
    /// table). An edit that would cross a table's cell or row marks, or put a tab or line break
    /// into a cell, is left out: it would break the table.
    /// </summary>
    private List<TextEdit> ToStory(IReadOnlyList<TextEdit> edits, int[] map)
    {
        var rows = Tables().SelectMany(t => t).ToList();
        bool InRow(int position) => rows.Any(r => position > r.Start && position < r.End);
        var result = new List<TextEdit>();
        foreach (TextEdit e in edits)
        {
            int start = map[Math.Min(e.Start, map.Length - 1)];
            int end = start;
            if (e.Length > 0)
            {
                int last = map[Math.Min(e.Start + e.Length - 1, map.Length - 1)];
                if (last - start != e.Length - 1) continue; // across a table's marks
                end = last + 1;
                for (int i = e.Start; i < e.Start + e.Length; i++)
                    if ((Text[i] == '\t' || Text[i] == '\n') && InRow(map[i])) { end = -1; break; } // a cell's or row's end
                if (end < 0) continue;
            }
            if ((e.Replacement.IndexOf('\n') >= 0 || e.Replacement.IndexOf('\t') >= 0) && InRow(start)) continue;
            result.Add(new TextEdit(start, end - start, e.Replacement));
        }
        return result;
    }

    /// <summary>
    /// The tables in the text, each a list of its rows, top to bottom (a table inside a cell is
    /// part of its row). Empty if there are none (plain text never has any).
    /// </summary>
    public List<List<TableRow>> Tables()
    {
        var tables = new List<List<TableRow>>();
        string s = StoryText();
        if (s == null || s.IndexOf('\uFFF9') < 0) return tables;

        List<TableRow> table = null;
        int depth = 0, rowStart = -1, lastEnd = -1;
        for (int i = 0; i < s.Length; i++)
        {
            if (s[i] == '\uFFF9') { if (depth++ == 0) rowStart = i; }
            else if (s[i] == '\uFFFB' && depth > 0 && --depth == 0)
            {
                int end = i + 1;
                if (end < s.Length && s[end] == '\r') end++;
                var text = new System.Text.StringBuilder();
                foreach (char c in s.Substring(rowStart, end - rowStart))
                {
                    if (c == '\u0007') text.Append('\t');
                    else if (c == '\r' || c == '\v') { if (text.Length > 0 && text[text.Length - 1] != '\t') text.Append(' '); }
                    else if (c != '\uFFF9' && c != '\uFFFB' && c != MergedUp) text.Append(c);
                }
                if (table == null || rowStart != lastEnd) tables.Add(table = new List<TableRow>()); // rows that don't touch: another table
                table.Add(new TableRow { Start = rowStart, End = end, Text = text.ToString().TrimEnd('\t') });
                lastEnd = end;
            }
        }
        return tables;
    }

    /************ Heading rows ************/

    // RichEdit forgets which rows a table was given as headings, so they are remembered here: a
    // range on each, which RichEdit moves along as the text is edited, and the row's text, for
    // when the range has gone (its text deleted and brought back by Undo).
    private sealed class HeadingRow
    {
        public ITextRange Range;
        public string Text;
    }

    private readonly List<HeadingRow> _headingRows = new List<HeadingRow>();

    /// <summary>No heading rows remembered (new text is coming in).</summary>
    public void ClearHeadingRows()
    {
        foreach (HeadingRow h in _headingRows)
            if (h.Range != null) Marshal.ReleaseComObject(h.Range);
        _headingRows.Clear();
    }

    /// <summary>
    /// Remembers the heading rows among the table rows between two of the editor's own positions
    /// (all of them by default). <paramref name="headings"/> says of each row whether it is one;
    /// if it doesn't match the rows there are, nothing is remembered rather than the wrong rows.
    /// </summary>
    public void MarkHeadingRows(IReadOnlyList<bool> headings, int start = 0, int end = int.MaxValue)
    {
        if (headings == null || !headings.Contains(true)) return;
        var rows = Tables().SelectMany(t => t).Where(r => r.Start >= start && r.Start < end).ToList();
        if (rows.Count != headings.Count) return;
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) return;
        try
        {
            for (int i = 0; i < rows.Count; i++)
                if (headings[i]) _headingRows.Add(new HeadingRow { Range = doc.Range(rows[i].Start, rows[i].End), Text = rows[i].Text });
        }
        finally { Marshal.ReleaseComObject(doc); }
    }

    /// <summary>How many rows at the top of a table are heading rows (0 if all are: then there's nothing under them).</summary>
    public int HeadingRowCount(IReadOnlyList<TableRow> table)
    {
        if (_headingRows.Count == 0) return 0;
        int n = 0;
        while (n < table.Count && IsHeadingRow(table[n])) n++;
        return n == table.Count ? 0 : n;
    }

    /// <summary>Of each table row in the text, whether it is a heading row (for <see cref="MarkHeadingRows"/> in another editor).</summary>
    public List<bool> HeadingRows() => Tables().SelectMany(t => { int n = HeadingRowCount(t); return t.Select((r, i) => i < n); }).ToList();

    private bool IsHeadingRow(TableRow row)
    {
        bool found = false;
        foreach (HeadingRow h in _headingRows)
        {
            bool live = false, here = false;
            try
            {
                int start = h.Range?.Start ?? 0, end = h.Range?.End ?? 0;
                live = end > start;
                here = live && start < row.End && end > row.Start;
            }
            catch (Exception ex) when (ex is COMException || ex is InvalidComObjectException) { /* the editor's window was made again */ }
            if (here) h.Text = row.Text; // as it reads now
            if (here || !live && row.Text.Length > 0 && h.Text == row.Text) found = true;
        }
        return found;
    }

    /// <summary>
    /// Rewrites consecutive table rows in a new order, each keeping its cells and formatting
    /// (sorting a table). <paramref name="order"/> lists indexes into <paramref name="rows"/>; a
    /// row left out goes. One Undo step.
    /// </summary>
    public void ReorderRows(IReadOnlyList<TableRow> rows, IReadOnlyList<int> order)
    {
        if (rows == null || rows.Count == 0 || order == null) return;
        // RichEdit won't take rows inserted at a row's start inside a table (it puts them into
        // that row), only after the table's last row. So the rows after the block go too: all of
        // them are copied after the table, the block's in the new order, and the originals go.
        List<TableRow> table = Tables().FirstOrDefault(t => t.Any(r => r.Start == rows[0].Start)) ?? rows.ToList();
        int after = table.FindIndex(r => r.Start == rows[rows.Count - 1].Start) + 1;
        var all = rows.ToList();
        var allOrder = order.ToList();
        for (int k = Math.Max(after, 1); k < table.Count; k++) { allOrder.Add(all.Count); all.Add(table[k]); }
        rows = all;
        order = allOrder;
        int start = rows[0].Start, end = rows[rows.Count - 1].End;
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                ITextRange r = doc.Range(end, end);
                try
                {
                    // Copies in the new order after the table (whole rows: RichEdit keeps them a table), then the originals go
                    int at = end;
                    foreach (int i in order)
                    {
                        ITextRange source = doc.Range(rows[i].Start, rows[i].End);
                        try
                        {
                            r.SetRange(at, at);
                            r.FormattedText = source.FormattedText;
                            at += rows[i].End - rows[i].Start;
                        }
                        finally { Marshal.ReleaseComObject(source); }
                    }
                    r.SetRange(start, end);
                    r.Text = "";
                }
                finally { Marshal.ReleaseComObject(r); }
            });
        }
    }

    /// <summary>
    /// Rewrites a block of consecutive lines (paragraphs) in a new order, each line keeping its
    /// own formatting, character and paragraph (Sorting tools). <paramref name="order"/> lists
    /// indexes into <paramref name="lines"/>; a line left out goes (blank lines when sorting).
    /// One Undo step. Positions are those of <see cref="TextBoxBase.Text"/>.
    /// </summary>
    public void ReorderLines(IReadOnlyList<ClipX2.TextEngine.ListFormatter.Line> lines, IReadOnlyList<int> order)
    {
        if (lines == null || lines.Count == 0 || order == null || order.Count == 0) return;
        int start = lines[0].Start, end = lines[lines.Count - 1].End;

        using (BeginBulkEdit())
        {
            bool done = EditWithTom(doc =>
            {
                // 1. A paragraph break at the end of the block, so every line ends with one and
                //    each copy carries its paragraph's formatting
                ITextRange r = doc.Range(end, end);
                try
                {
                    r.Text = "\r";
                    // 2. Copies, in the new order, after the block
                    int at = end + 1;
                    foreach (int i in order)
                    {
                        ITextRange source = doc.Range(lines[i].Start, lines[i].End + 1);
                        try
                        {
                            r.SetRange(at, at);
                            r.FormattedText = source.FormattedText;
                            at += lines[i].Length + 1;
                        }
                        finally { Marshal.ReleaseComObject(source); }
                    }
                    // 3. The originals go (with the break added in step 1); then the copies' last
                    //    break, which the line after the block already provides
                    r.SetRange(start, end + 1);
                    r.Text = "";
                    int copied = at - (end + 1);
                    r.SetRange(start + copied - 1, start + copied);
                    r.Text = "";
                }
                finally { Marshal.ReleaseComObject(r); }
            });

            if (!done) // TOM not available: plain text
            {
                string text = Text;
                string block = string.Join("\n", order.Select(i => text.Substring(lines[i].Start, lines[i].Length)));
                Select(start, end - start);
                SelectedText = block;
            }
        }
    }

    /// <summary>
    /// Ctrl+T (ClipX 1's doKBTranspose): swaps the characters either side of the caret and moves
    /// the caret one place right (ab|cd → acb|d), so repeated presses carry a character along.
    /// With a selection, its first character is the right-hand one, and the selection is
    /// cancelled. Each character keeps its own formatting, except that a letter swapped with a
    /// space takes the formatting of the word it joins; one Undo step. Does nothing at the
    /// start or end of the text, or next to a paragraph break (swapping those would merge or
    /// split paragraphs). A surrogate pair (e.g. an emoji) counts as one character.
    /// </summary>
    public void Transpose()
    {
        int pos = SelectionStart;
        int length = TextLength;
        if (pos <= 0 || pos >= length) return;

        // Read only the few characters needed (the text may be long): the pair, plus the
        // neighbours either side, for the formatting rule below
        int from = Math.Max(0, pos - 3), to = Math.Min(length, pos + 3);
        string near = GetTextRange(from, to);
        if (near == null) return;
        int p = pos - from;                  // the caret within 'near'
        if (p <= 0 || p >= near.Length) return;

        int rightLen = char.IsHighSurrogate(near[p]) && p + 1 < near.Length && char.IsLowSurrogate(near[p + 1]) ? 2 : 1;
        int leftLen = char.IsLowSurrogate(near[p - 1]) && p >= 2 && char.IsHighSurrogate(near[p - 2]) ? 2 : 1;
        if (IsParagraphBreak(near[p]) || IsParagraphBreak(near[p - 1])) return;
        int leftStart = pos - leftLen;

        // Formatting belongs to words: if a letter swaps with a space, it joins the word on its
        // far side, so it takes that word's formatting (thea *pple* → the *apple*;
        // *atet* he → *ate* the). The space keeps its own. -1: no change.
        bool rightIsWord = char.IsLetterOrDigit(near[p]), leftIsWord = char.IsLetterOrDigit(near[p - 1]);
        bool rightIsSpace = char.IsWhiteSpace(near[p]), leftIsSpace = char.IsWhiteSpace(near[p - 1]);
        int adoptAt = -1, adoptLen = 0, adoptFrom = -1;  // document positions after the swap
        string adoptText = null;
        if (rightIsWord && leftIsSpace)                  // the letter moves left, onto the end of the word before
        {
            int n = leftStart - 1 - from;
            if (n >= 0 && char.IsLetterOrDigit(near[n])) { adoptAt = leftStart; adoptLen = rightLen; adoptFrom = leftStart - 1; adoptText = near.Substring(p, rightLen); }
        }
        else if (leftIsWord && rightIsSpace)             // the letter moves right, onto the start of the word after
        {
            int n = pos + rightLen - from;
            if (n < near.Length && char.IsLetterOrDigit(near[n])) { adoptAt = leftStart + rightLen; adoptLen = leftLen; adoptFrom = pos + rightLen; adoptText = near.Substring(p - leftLen, leftLen); }
        }

        bool done = EditWithTom(doc =>
        {
            ITextRange right = doc.Range(pos, pos + rightLen);
            ITextRange target = doc.Range(leftStart, leftStart);
            try
            {
                target.FormattedText = right.FormattedText;            // a copy, with its formatting, before the left character
                ITextRange old = doc.Range(pos + rightLen, pos + 2 * rightLen); // the original, now shifted right
                try { old.Text = ""; }
                finally { Marshal.ReleaseComObject(old); }

                if (adoptAt >= 0)
                {
                    // Put a copy of the neighbour (with its formatting) in front of the letter,
                    // then replace copy + letter with the letter: replaced text takes the
                    // formatting of the first character it replaces
                    ITextRange word = doc.Range(adoptFrom, adoptFrom + 1);
                    ITextRange at = doc.Range(adoptAt, adoptAt);
                    try
                    {
                        at.FormattedText = word.FormattedText;
                        ITextRange both = doc.Range(adoptAt, adoptAt + 1 + adoptLen);
                        try { both.Text = adoptText; }
                        finally { Marshal.ReleaseComObject(both); }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(at);
                        Marshal.ReleaseComObject(word);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(target);
                Marshal.ReleaseComObject(right);
            }
        });

        if (!done) // TOM not available: plain swap (the moved character takes its neighbour's formatting)
        {
            Select(pos, rightLen);
            string moved = SelectedText;
            SelectedText = "";
            Select(leftStart, 0);
            SelectedText = moved;
        }
        Select(pos + rightLen, 0);
    }

    /// <summary>
    /// Ctrl+W: selects the word at the caret, or extends the selection over the next word
    /// (<see cref="WordSelection"/> has the rules). Reads only the text near the selection.
    /// </summary>
    public void SelectWord()
    {
        const int Reach = 2000; // characters either side: more than any word
        int start = SelectionStart, length = SelectionLength;
        int from = Math.Max(0, start - Reach), to = Math.Min(TextLength, start + length + Reach);
        string near = GetTextRange(from, to);
        if (near == null) return;
        var (s, l) = WordSelection.Next(near, start - from, length);
        if (s + from != start || l != length) Select(s + from, l);
    }

    private static bool IsParagraphBreak(char c) => c == '\n' || c == '\r' || c == '\v' || c == '\f';

    /// <summary>The text from <paramref name="start"/> to <paramref name="end"/>, without fetching the whole text.</summary>
    private string GetTextRange(int start, int end)
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null)
        {
            string all = Text;
            return end <= all.Length ? all.Substring(start, end - start) : null;
        }
        ITextRange range = doc.Range(start, end);
        try { return range.Text?.Replace('\r', '\n'); }
        finally
        {
            Marshal.ReleaseComObject(range);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>
    /// Runs a set of TOM edits with repainting and change notifications off, as one Undo step,
    /// then raises TextChanged once. Returns false (doing nothing) if TOM isn't available.
    /// </summary>
    internal bool EditDocument(Action<ITextDocument> edit) => EditWithTom(edit); // for tools outside the control (lists)

    private bool EditWithTom(Action<ITextDocument> edit)
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { /* TOM not available */ }
        if (doc == null) return false;

        int oldMask = SendMessage(Handle, EM_SETEVENTMASK, IntPtr.Zero, IntPtr.Zero); // stop change/selection notifications
        doc.Freeze(); // no repainting until we've finished
        bool grouped = _undoGroupDoc == null && TryBeginUndoGroup(doc); // inside a PowerButton's group: part of it
        try
        {
            edit(doc);
        }
        finally
        {
            if (grouped) doc.EndEditCollection();
            doc.Unfreeze();
            SendMessage(Handle, EM_SETEVENTMASK, IntPtr.Zero, (IntPtr)oldMask);
            Marshal.ReleaseComObject(doc);
        }
        OnTextChanged(EventArgs.Empty); // one notification for the whole change
        return true;
    }

    /// <summary>
    /// Makes one edit per formatting run that contains changes. Replaced text takes on the
    /// formatting of the first character it replaces, so an edit must never cross a change of
    /// formatting; within one formatting run, everything from the first to the last changed
    /// character is replaced in one go (unchanged characters in between are rewritten as they were).
    /// Each edit costs time in proportion to the document's size, so fewer edits is what matters.
    /// </summary>
    private static void ReplaceWithinFormatRuns(ITextDocument doc, int start, string original, string replacement)
    {
        ITextRange range = doc.Range(0, 0);
        try
        {
            int n = original.Length;
            int i = 0;
            while (i < n)
            {
                if (original[i] == replacement[i]) { i++; continue; }

                // i is the first changed character; find the end of its formatting run
                range.SetRange(start + i, start + i);
                range.MoveEnd(RichEditTom.tomCharFormat, 1);
                int runEnd = Math.Min(Math.Max(range.End - start, i + 1), n);

                // last changed character in this formatting run
                int last = runEnd - 1;
                while (original[last] == replacement[last]) last--;

                range.SetRange(start + i, start + last + 1);
                range.Text = replacement.Substring(i, last + 1 - i);
                i = runEnd;
            }
        }
        finally
        {
            Marshal.ReleaseComObject(range);
        }
    }

    /// <summary>Groups all the edits into a single Undo step where the RichEdit version supports it.</summary>
    private static bool TryBeginUndoGroup(ITextDocument doc)
    {
        try { doc.BeginEditCollection(); return true; }
        catch (Exception) { return false; } // E_NOTIMPL in older RichEdit versions
    }

    /// <summary>Fallback when TOM is unavailable: replace one character at a time.</summary>
    private void ReplaceCharByChar(int start, string original, string replacement)
    {
        for (int i = 0; i < original.Length; i++)
        {
            if (original[i] != replacement[i])
            {
                Select(start + i, 1);
                SelectedText = replacement[i].ToString();
            }
        }
    }

    private const int EM_SETEVENTMASK = 0x0400 + 69;

    [DllImport("user32.dll")]
    private static extern int SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private void ToggleStyle(FontStyleFlags flag)
    {
        switch (flag)
        {
            case FontStyleFlags.Italics: ToggleFontStyle(FontStyle.Italic); break;
            case FontStyleFlags.Bold: ToggleFontStyle(FontStyle.Bold); break;
            case FontStyleFlags.Underline: ToggleFontStyle(FontStyle.Underline); break;
            case FontStyleFlags.None: // plain: bold, italic and underline off
                var f = SelectionFont;
                if (SelectionLength == 0) { if (f != null) SelectionFont = new Font(f, FontStyle.Regular); }
                else SetFontProperties(font => { font.Bold = tomFalse; font.Italic = tomFalse; font.Underline = 0; });
                break;
        }
    }

    /************ Styles (the Styles tab): character formatting through TOM ************/

    // TOM ITextFont values: tomTrue = -1, tomFalse = 0, tomUndefined = -9999999 (mixed)
    private const int tomTrue = -1, tomFalse = 0, tomUndefined = -9999999;

    /// <summary>
    /// Bold, italic or underline on or off for the selection, leaving its other formatting alone
    /// (fonts and sizes may be mixed). On if any of it is off (as Word); with no selection, for
    /// what is typed next. One Undo step.
    /// </summary>
    public void ToggleFontStyle(FontStyle style)
    {
        if (SelectionLength == 0)
        {
            Font f = SelectionFont;
            if (f != null) SelectionFont = new Font(f, f.Style ^ style);
            return;
        }
        bool? on = SelectionHas(style);
        bool turnOn = on != true;
        SetFontProperties(font =>
        {
            if (style == FontStyle.Bold) font.Bold = turnOn ? tomTrue : tomFalse;
            else if (style == FontStyle.Italic) font.Italic = turnOn ? tomTrue : tomFalse;
            else if (style == FontStyle.Underline) font.Underline = turnOn ? 1 : 0; // tomSingle / tomNone
            else if (style == FontStyle.Strikeout) font.StrikeThrough = turnOn ? tomTrue : tomFalse;
        });
    }

    /// <summary>
    /// Superscript (or subscript) on or off for the selection, or for what is typed next. On if
    /// any of the selection isn't already; turning one on turns the other off. One Undo step.
    /// </summary>
    public void ToggleScript(bool superscript)
    {
        bool? on = null;
        ReadFont(font => on = Flag(superscript ? (int)font.Superscript : (int)font.Subscript));
        int value = on == true ? tomFalse : tomTrue;
        ChangeCharacterFormat(font =>
        {
            if (superscript) font.Superscript = value; else font.Subscript = value;
        });
    }

    /// <summary>Font colour (0xRRGGBB), or null for automatic (the default), of the selection or what is typed next.</summary>
    public void SetTextColour(int? rgb) => ChangeCharacterFormat(font => font.ForeColor = rgb.HasValue ? ToColorRef(rgb.Value) : tomAutoColor);

    /// <summary>Highlight (0xRRGGBB), or null for none, of the selection or what is typed next.</summary>
    public void SetHighlight(int? rgb) => ChangeCharacterFormat(font => font.BackColor = rgb.HasValue ? ToColorRef(rgb.Value) : tomAutoColor);

    /// <summary>
    /// Clear formatting: the selection's (or, with none, the whole text's) characters back to
    /// plain <paramref name="baseFont"/>: no bold, italic, underline, strikethrough, super- or
    /// subscript, colour or highlight. Paragraphs (lists, indents, alignment) are left as they are.
    /// </summary>
    public void ClearCharacterFormatting(Font baseFont)
    {
        int start = SelectionStart, length = SelectionLength;
        int from = length > 0 ? start : 0, to = length > 0 ? start + length : TextLength;
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                ITextRange range = doc.Range(from, to);
                object font = range.Font;
                try
                {
                    dynamic f = font;
                    f.Bold = tomFalse; f.Italic = tomFalse; f.Underline = 0; f.StrikeThrough = tomFalse;
                    f.Superscript = tomFalse; f.Subscript = tomFalse;
                    f.ForeColor = tomAutoColor; f.BackColor = tomAutoColor;
                    if (baseFont != null) { f.Name = baseFont.Name; f.Size = baseFont.SizeInPoints; }
                    range.Font = font;
                }
                finally
                {
                    Marshal.ReleaseComObject(font);
                    Marshal.ReleaseComObject(range);
                }
            });
            Select(start, length);
        }
    }

    /// <summary>
    /// Clear formatting for text from a word processor (<see cref="SourceStyles"/> set): the
    /// characters go back to their paragraph's style (its font, size, language and so on), not to
    /// the editor's font. The selection, or with none the whole text; or with
    /// <paramref name="typingOnly"/>, what is typed next at the caret. False if there are no styles.
    /// </summary>
    public bool ClearToSourceStyles(bool typingOnly = false)
    {
        var sheet = SourceStyles;
        if (sheet == null) return false;
        var doc = RichEditReader.Read(this);
        ClipX2.TextEngine.Export.StyleMatcher.Apply(doc, sheet);
        (int start, int selectionEnd) = EditorSelection();
        int length = selectionEnd - start;
        var paragraphs = doc.TextParagraphs().ToList();

        ClipX2.TextEngine.Import.RtfCharFormat StyleAt(int paragraph) =>
            (sheet.ParagraphNamed(paragraphs[paragraph].StyleName) ?? sheet.Paragraph(0))?.ResolvedChar;

        void Plain(dynamic f, ClipX2.TextEngine.Import.RtfCharFormat ch)
        {
            f.Bold = ch?.Bold == true ? tomTrue : tomFalse;
            f.Italic = ch?.Italic == true ? tomTrue : tomFalse;
            f.Underline = ch?.Underline == true ? 1 : 0;
            f.StrikeThrough = ch?.Strikethrough == true ? tomTrue : tomFalse;
            f.Superscript = tomFalse; f.Subscript = tomFalse;
            int? rgb = sheet.Rgb(ch?.Colour);
            f.ForeColor = rgb.HasValue && rgb.Value != 0 ? ToColorRef(rgb.Value) : tomAutoColor;
            f.BackColor = tomAutoColor;
            string name = sheet.FontName(ch?.Font);
            if (name != null) f.Name = name;
            f.Size = ch?.Size ?? 12f;
            if (ch?.Language is int lang && lang > 0) f.LanguageID = lang;
        }

        // Where each paragraph is in the editor (in a table, each cell's own)
        var places = EditorParagraphs();
        if (places.Count == 0 || places.Count != paragraphs.Count) return false;

        if (typingOnly)
        {
            int at = Math.Max(0, places.FindLastIndex(p => p.Start <= start));
            ChangeCharacterFormat(f => Plain(f, StyleAt(at)));
            return true;
        }

        int from = length > 0 ? start : 0, to = length > 0 ? start + length : int.MaxValue;
        using (BeginBulkEdit())
        {
            EditWithTom(tom =>
            {
                for (int i = 0; i < places.Count; i++)
                {
                    int a = Math.Max(from, places[i].Start), b = Math.Min(to, places[i].End);
                    if (b <= a) continue;
                    ITextRange range = tom.Range(a, b);
                    object font = range.Font;
                    try
                    {
                        Plain(font, StyleAt(i));
                        range.Font = font;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(font);
                        Marshal.ReleaseComObject(range);
                    }
                }
            });
            SelectEditor(start, selectionEnd);
        }
        return true;
    }

    /// <summary>The alignment of the paragraphs touching the selection (the caret's paragraph if none). One Undo step.</summary>
    public void SetParagraphAlignment(HorizontalAlignment? align, bool justify = false)
    {
        (int start, int end) = EditorSelection();
        var lines = SelectedParagraphs();
        int tomAlign = justify ? 3 : align == HorizontalAlignment.Center ? 1 : align == HorizontalAlignment.Right ? 2 : 0;
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                foreach (var line in lines)
                {
                    ITextRange range = doc.Range(line.Start, line.Start);
                    object para = range.Para;
                    try { ((dynamic)para).Alignment = tomAlign; range.Para = para; }
                    finally
                    {
                        Marshal.ReleaseComObject(para);
                        Marshal.ReleaseComObject(range);
                    }
                }
            });
            SelectEditor(start, end);
        }
    }

    /// <summary>A heading's look, as web pages show them: h1 24 pt bold … h6 9 pt bold (as the HTML import).</summary>
    public static float HeadingSize(int level) => level switch { 1 => 24, 2 => 18, 3 => 14, 4 => 12, 5 => 10, _ => 9 };

    /// <summary>
    /// Makes the paragraphs touching the selection headings of a level (1–6), or ordinary
    /// paragraphs (0): the editor's built-in heading tag (Word's Heading 1…, HTML's h1… on the way
    /// out) and the look to go with it, bold and larger. Back to 0, a heading's bold and size go
    /// back to <paramref name="baseFont"/>'s. One Undo step.
    /// </summary>
    public void SetHeadingLevel(int level, Font baseFont)
    {
        (int start, int end) = EditorSelection();
        var lines = SelectedParagraphs();
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                foreach (var line in lines)
                {
                    ITextRange para = doc.Range(line.Start, line.Start);
                    ITextRange content = doc.Range(line.Start, line.End);
                    object pf = para.Para, font = content.Font;
                    try
                    {
                        dynamic p = pf, f = font;
                        int old = p.Style;
                        bool wasHeading = old <= -2 && old >= -10;
                        p.Style = level >= 1 ? -1 - level : -1; // tomStyleHeading1 = -2 …; tomStyleNormal = -1
                        para.Para = pf;
                        if (level >= 1)
                        {
                            f.Bold = tomTrue;
                            f.Size = HeadingSize(level);
                        }
                        else if (wasHeading)
                        {
                            f.Bold = tomFalse;
                            if (baseFont != null) f.Size = baseFont.SizeInPoints;
                        }
                        if (line.Length > 0) content.Font = font;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(font);
                        Marshal.ReleaseComObject(pf);
                        Marshal.ReleaseComObject(content);
                        Marshal.ReleaseComObject(para);
                    }
                }
            });
            SelectEditor(start, end);
        }
    }

    /// <summary>The heading level of the paragraphs touching the selection (0 ordinary), or -1 if they differ.</summary>
    public int HeadingLevelAt()
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return 0;
        int result = int.MinValue;
        try
        {
            foreach (var line in SelectedParagraphs())
            {
                ITextRange range = doc.Range(line.Start, line.Start);
                object pf = range.Para;
                try
                {
                    int style = ((dynamic)pf).Style;
                    int level = style <= -2 && style >= -10 ? -1 - style : 0;
                    if (result == int.MinValue) result = level;
                    else if (result != level) return -1;
                }
                finally
                {
                    Marshal.ReleaseComObject(pf);
                    Marshal.ReleaseComObject(range);
                }
            }
        }
        catch (Exception) { return 0; }
        finally { Marshal.ReleaseComObject(doc); }
        return result == int.MinValue ? 0 : result;
    }

    /// <summary>
    /// The heading level (0 ordinary, 1–9) of each line from <paramref name="from"/> to
    /// <paramref name="to"/>, by the line's start; empty if the document can't be read (plain
    /// text: every line ordinary).
    /// </summary>
    public Dictionary<int, int> HeadingLevels(int from, int to)
    {
        var result = new Dictionary<int, int>();
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return result;
        try
        {
            int[] map = TextToStory();
            foreach (var line in ListFormatter.LinesIn(TextByCell(), from, to))
            {
                int at = map == null ? line.Start : map[Math.Min(line.Start, map.Length - 1)];
                ITextRange range = doc.Range(at, at);
                object pf = range.Para;
                try
                {
                    int style = ((dynamic)pf).Style;
                    result[line.Start] = style <= -2 && style >= -10 ? -1 - style : 0;
                }
                finally
                {
                    Marshal.ReleaseComObject(pf);
                    Marshal.ReleaseComObject(range);
                }
            }
        }
        catch (Exception) { result.Clear(); }
        finally { Marshal.ReleaseComObject(doc); }
        return result;
    }

    /// <summary>The caret's paragraph alignment: 0 left, 1 centre, 2 right, 3 justify.</summary>
    public int ParagraphAlignment()
    {
        int result = 0;
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return 0;
        int at = EditorSelection().Start;
        ITextRange range = doc.Range(at, at);
        object para = range.Para;
        try { result = ((dynamic)para).Alignment; }
        catch (Exception) { }
        finally
        {
            Marshal.ReleaseComObject(para);
            Marshal.ReleaseComObject(range);
            Marshal.ReleaseComObject(doc);
        }
        return result;
    }

    /// <summary>The selection's (or the caret's) underline, strikethrough, superscript, subscript: null where mixed.</summary>
    public (bool? Underline, bool? Strike, bool? Super, bool? Sub) SelectionEffects()
    {
        bool? u = null, s = null, sup = null, sub = null;
        ReadFont(font => // the selection's, or at the caret, the formatting for what is typed next
        {
            int under = font.Underline;
            u = under == tomUndefined ? (bool?)null : under != 0;
            s = Flag((int)font.StrikeThrough);
            sup = Flag((int)font.Superscript);
            sub = Flag((int)font.Subscript);
        });
        return (u, s, sup, sub);
    }

    private const int tomAutoColor = -9999997;

    // RichEdit shows justified paragraphs as left-aligned unless advanced typography is on
    private const int EM_SETTYPOGRAPHYOPTIONS = 0x0400 + 202, TO_ADVANCEDTYPOGRAPHY = 1;

    /// <summary>
    /// Undo steps the editor keeps (its default is 100). Each is the change only (typing merged
    /// into words, a tool's edits as one), not a copy of the text, so many cost little.
    /// </summary>
    public const int UndoLimit = 2000;

    private const int EM_SETUNDOLIMIT = 0x0400 + 82;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        SendMessage(Handle, EM_SETUNDOLIMIT, (IntPtr)UndoLimit, IntPtr.Zero);
        SendMessage(Handle, EM_SETTYPOGRAPHYOPTIONS, (IntPtr)TO_ADVANCEDTYPOGRAPHY, (IntPtr)TO_ADVANCEDTYPOGRAPHY);
        ApplyWordSelection();
        ApplyZoom();
    }

    /// <summary>0xRRGGBB to the editor's COLORREF (0x00BBGGRR).</summary>
    private static int ToColorRef(int rgb) => ((rgb & 0xFF) << 16) | (rgb & 0xFF00) | ((rgb >> 16) & 0xFF);

    /// <summary>
    /// Changes character formatting: the selection's, through a TOM range (one Undo step), or with
    /// no selection, what is typed next (the TOM selection's own formatting).
    /// </summary>
    private void ChangeCharacterFormat(Action<dynamic> change)
    {
        if (SelectionLength > 0) { SetFontProperties(change); return; }
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return;
        object selection = null, font = null;
        try
        {
            selection = ((dynamic)doc).Selection;
            font = ((dynamic)selection).Font;
            change(font);
            ((dynamic)selection).Font = font;
        }
        catch (Exception) { /* not available */ }
        finally
        {
            if (font != null) Marshal.ReleaseComObject(font);
            if (selection != null) Marshal.ReleaseComObject(selection);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>Sets the font of the selection (or of what is typed next), keeping sizes and styles.</summary>
    public void SetFontName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        if (SelectionLength == 0)
        {
            Font f = SelectionFont ?? Font;
            try { SelectionFont = new Font(name, f.Size, f.Style); } catch (ArgumentException) { }
            return;
        }
        SetFontProperties(font => font.Name = name);
    }

    /// <summary>Sets the size, in points, of the selection (or of what is typed next), keeping fonts and styles.</summary>
    public void SetFontSize(float points)
    {
        if (points <= 0) return;
        if (SelectionLength == 0)
        {
            Font f = SelectionFont ?? Font;
            SelectionFont = new Font(f.FontFamily, points, f.Style);
            return;
        }
        SetFontProperties(font => font.Size = points);
    }

    /// <summary>The selection's character formatting: null where it is mixed.</summary>
    public (string Name, float? Size, bool? Bold, bool? Italic) SelectionFormat()
    {
        string name = null; float? size = null; bool? bold = null, italic = null;
        // At the caret: the formatting for what is typed next (ReadFont); else null if the fonts differ
        string sameName = SelectionLength == 0 ? "" : SelectionFontNameIfSame();
        ReadFont(font =>
        {
            string n = font.Name;
            name = string.IsNullOrEmpty(n) || sameName == null ? null : n;
            float s = font.Size;
            size = s > 0 ? s : (float?)null;
            bold = Flag((int)font.Bold);
            italic = Flag((int)font.Italic);
        });
        return (name, size, bold, italic);
    }

    /// <summary>
    /// The font name if the whole selection has the same one, else null. (TOM gives the first
    /// run's name even when they differ, so the formatting runs are walked; there are few.)
    /// </summary>
    private string SelectionFontNameIfSame()
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return SelectionFont?.Name;
        int start = SelectionStart, end = start + SelectionLength;
        ITextRange run = doc.Range(start, start);
        string found = null;
        try
        {
            for (int pos = start, guard = 0; pos < end && guard < 10000; guard++)
            {
                run.SetRange(pos, pos);
                run.MoveEnd(RichEditTom.tomCharFormat, 1);
                object font = run.Font;
                try
                {
                    string n = ((dynamic)font).Name;
                    if (found == null) found = n;
                    else if (!string.Equals(found, n, StringComparison.OrdinalIgnoreCase)) return null;
                }
                finally { Marshal.ReleaseComObject(font); }
                if (run.End <= pos) break;
                pos = run.End;
            }
            return found;
        }
        catch (Exception) { return null; }
        finally
        {
            Marshal.ReleaseComObject(run);
            Marshal.ReleaseComObject(doc);
        }
    }

    private static bool? Flag(int value) => value == tomTrue ? true : value == tomFalse ? false : (bool?)null;

    /// <summary>Whether the whole selection has a style: true, false, or null if mixed.</summary>
    private bool? SelectionHas(FontStyle style)
    {
        bool? result = null;
        ReadFont(font =>
        {
            if (style == FontStyle.Bold) result = Flag((int)font.Bold);
            else if (style == FontStyle.Italic) result = Flag((int)font.Italic);
            else if (style == FontStyle.Underline) { int u = font.Underline; result = u == tomUndefined ? (bool?)null : u != 0; }
            else if (style == FontStyle.Strikeout) result = Flag((int)font.StrikeThrough);
        });
        return result;
    }

    /// <summary>
    /// Reads the selection's character formatting; with no selection, the formatting for what is
    /// typed next (TOM's selection), so the Styles buttons show a change made at the caret
    /// before anything is typed, rather than the character beside it.
    /// </summary>
    private void ReadFont(Action<dynamic> read)
    {
        ITextDocument doc = null;
        try { doc = RichEditTom.GetDocument(this); } catch (Exception) { }
        if (doc == null) return;
        object range = null, font = null;
        try
        {
            range = SelectionLength > 0 ? doc.Range(SelectionStart, SelectionStart + SelectionLength) : ((dynamic)doc).Selection;
            font = ((dynamic)range).Font;
            read(font);
        }
        catch (Exception) { /* not available */ }
        finally
        {
            if (font != null) Marshal.ReleaseComObject(font);
            if (range != null) Marshal.ReleaseComObject(range);
            Marshal.ReleaseComObject(doc);
        }
    }

    /// <summary>
    /// Ctrl+M with nothing selected: what is typed next is plain <paramref name="baseFont"/>
    /// (no bold, italic, underline, strikethrough, super- or subscript, colour or highlight);
    /// the text itself is left alone.
    /// </summary>
    public void ClearTypingFormat(Font baseFont) => ChangeCharacterFormat(f =>
    {
        f.Bold = tomFalse; f.Italic = tomFalse; f.Underline = 0; f.StrikeThrough = tomFalse;
        f.Superscript = tomFalse; f.Subscript = tomFalse;
        f.ForeColor = tomAutoColor; f.BackColor = tomAutoColor;
        if (baseFont != null) { f.Name = baseFont.Name; f.Size = baseFont.SizeInPoints; }
    });

    /// <summary>Changes the selection's character formatting through TOM, as one Undo step.</summary>
    private void SetFontProperties(Action<dynamic> change)
    {
        int start = SelectionStart, end = start + SelectionLength;
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                ITextRange range = doc.Range(start, end);
                object font = range.Font;
                try { change(font); range.Font = font; }
                finally
                {
                    Marshal.ReleaseComObject(font);
                    Marshal.ReleaseComObject(range);
                }
            });
            Select(start, end - start);
        }
    }

    /// <summary>
    /// Increase / decrease indent (rich text): each paragraph touching the selection moves its
    /// left indent by <paramref name="points"/>, keeping its first-line and right indents (so
    /// different indents stay different). Not below the margin. Returns false if nothing moved.
    /// </summary>
    public bool ChangeParagraphIndent(float points, bool skipListItems = false)
    {
        (int selStart, int selEnd) = EditorSelection();
        var lines = SelectedParagraphs();
        bool moved = false;
        using (BeginBulkEdit())
        {
            EditWithTom(doc =>
            {
                foreach (var line in lines)
                {
                    ITextRange range = doc.Range(line.Start, line.Start);
                    object para = range.Para;
                    try
                    {
                        dynamic p = para;
                        if (skipListItems && ((int)p.ListType & 0xFFFF) != 0) continue; // list items change level instead
                        float left = p.LeftIndent, first = p.FirstLineIndent, right = p.RightIndent;
                        if (left < 0 || left > 10000) left = 0; // undefined
                        float newLeft = Math.Max(0, left + points);
                        if (newLeft + first < 0) first = -newLeft; // a hanging first line can't go past the margin
                        if (Math.Abs(newLeft - left) < 0.01f) continue;
                        p.SetIndents(first, newLeft, right);
                        range.Para = para;
                        moved = true;
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(para);
                        Marshal.ReleaseComObject(range);
                    }
                }
            });
            SelectEditor(selStart, selEnd);
        }
        return moved;
    }
    /// <summary>
    /// A paste (Ctrl+V, Shift+Insert, Ctrl+Shift+V or a program's paste message): the argument is
    /// true for text only. ClipX handles it (Form1.Paste.cs, through its own readers); without a
    /// handler (a hidden editor) the editor pastes as before.
    /// </summary>
    public event EventHandler<bool> PasteRequested;

    private const int WM_PASTE = 0x0302;

    private void HandlePaste(bool forcePlain)
    {
        if (PasteRequested != null) { PasteRequested(this, forcePlain); return; }
        bool isRtfMode = IsRtfModeGetter?.Invoke() ?? false;

        if (!forcePlain && isRtfMode)
        {
            // Normal paste (RTF allowed); deeper bullets put back, as one Undo step (the editor's RTF reader drops ◦ and ▪)
            RichEditWriter.BulletsByLevel(this, Paste);
            return;
        }

        // Plain mode → the clipboard's Unicode text only (nothing else is pasted)
        if (Clipboard.ContainsText(TextDataFormat.UnicodeText))
            SelectedText = Clipboard.GetText(TextDataFormat.UnicodeText);
    }
    /// <summary>
    /// Keyboard case change (Ctrl+L, Ctrl+Shift+L, Ctrl+K, Ctrl+S), as in ClipX 1.
    /// With a selection it acts on the selection, like the toolstrip buttons. Without one it
    /// changes the character to the right of the caret and moves the caret past it, so holding
    /// the key down works along the text. (Toolstrip buttons act on the whole text instead.)
    /// </summary>
    private void KeyCase(CaseMode mode)
    {
        if (this.SelectionLength > 0)
        {
            ApplyCase(mode); // keeps formatting in RTF mode and restores the selection
            return;
        }

        int selstart = this.SelectionStart;
        if (selstart >= this.TextLength) return; // at end of text

        this.Select(selstart, 1);
        string original = this.SelectedText;

        // Initial caps depends on the surrounding word (capital at the start of a word, lower case
        // inside it), so it needs the text around the caret; the other modes need only the character
        // (and reading Text copies the whole document)
        string changed = (mode == CaseMode.InitCaps || mode == CaseMode.Title)
            ? CaseTransformer.Transform(this.Text, selstart, 1, mode, keepCapitals: false) // forced, as in ClipX 1
            : CaseTransformer.Transform(original, mode);
        if (changed != original)
            this.SelectedText = changed; // a one-character replacement keeps that character's formatting
        this.Select(selstart + 1, 0);
    }
}
