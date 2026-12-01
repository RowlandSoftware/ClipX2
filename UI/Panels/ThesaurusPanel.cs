using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClipX2.TextEngine;
using ClipX2.TextEngine.Spelling;
using ClipX2.TextEngine.Synonyms;

namespace ClipX2.UI.Panels
{
    /// <summary>
    /// Thesaurus (chTHE), in the side panel: the meanings of the word at the cursor (or the word
    /// selected), each with its synonyms, in the same form as the word in the text (tied:
    /// knotted, bound, fastened; slave's: drudge's). Replace (or a double-click) puts the one
    /// chosen in place of the word, as one Undo step; Look up that goes on to the one chosen,
    /// Back returns, and Replace still replaces the word in the text. A word typed in the box
    /// (other than the one at the cursor) is a new word: Insert puts the one chosen at the
    /// cursor instead, unless text was selected, which it replaces. It follows the cursor while open. The words come from WordNet, as LibreOffice's English thesaurus
    /// (<see cref="SynonymService"/>).
    /// </summary>
    public partial class ThesaurusPanel : SidePanelView
    {
        private ClipXRichTextBox _box;
        private Func<Task<SpellChecker>> _speller;
        private bool _listening, _oldHideSelection;

        private int _targetStart = -1, _targetLength;   // the word in the text that Replace replaces (Text positions)
        private string _targetWord;
        private bool _fromSelection;                    // the word came from a selection: a word typed still replaces it
        private bool _insert;                           // a word typed with nothing selected: Insert at the cursor, not Replace
        private int _caret;                             // where the cursor was (Text position), for Insert
        private string _looked;                         // the word whose meanings are shown
        private readonly Stack<string> _history = new Stack<string>();
        private (int Start, int Length)? _ownSelection; // a selection we made: not a move of the cursor to follow
        private int _lookups;                           // the latest look-up: an older one finishing late is dropped

        public ThesaurusPanel()
        {
            InitializeComponent();
            listViewSynonyms.Resize += (s, e) => FitColumns();
            listViewSynonyms.DoubleClick += (s, e) => Replace();
            listViewSynonyms.SelectedIndexChanged += (s, e) => SetButtons();
            listViewSynonyms.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Replace(); } };
            textBoxWord.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; LookUpTyped(); } };
            buttonLookUp.Click += (s, e) => LookUpTyped();
            buttonReplace.Click += (s, e) => Replace();
            buttonLookUpSelected.Click += (s, e) => LookUpSelected();
            buttonBack.Click += (s, e) => Back();
            checkBoxBroader.CheckedChanged += (s, e) =>
            {
                Settings.ShowBroader = checkBoxBroader.Checked;
                Save();
                if (_looked != null) _ = LookUp(_looked, keepHistory: true);
            };
            SetButtons();
        }

        private static ThesaurusSettings Settings => AppSettings.Current.Thesaurus;

        private static void Save()
        {
            try { AppSettings.Current.Save(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        /// <summary>Connects the panel to the editor; once, after creation.</summary>
        internal void Attach(ClipXRichTextBox box, Func<Task<SpellChecker>> speller = null)
        {
            _box = box;
            _speller = speller;
            checkBoxBroader.Checked = Settings.ShowBroader;
            OnActivated(); // the host activated the panel before it was attached
        }

        internal override bool IsAttached => _box != null;

        protected internal override void OnActivated()
        {
            if (_box == null || _listening) return;
            _box.SelectionSettled += SelectionSettled;
            _oldHideSelection = _box.HideSelection;
            _box.HideSelection = false;
            _listening = true;
        }

        protected internal override void OnDeactivated()
        {
            if (_box == null || !_listening) return;
            _box.SelectionSettled -= SelectionSettled;
            _box.HideSelection = _oldHideSelection;
            _listening = false;
        }

        /// <summary>The button (or the key): look up the word at the cursor.</summary>
        internal void Begin() => LookAtCursor();

        private void SelectionSettled(object sender, EventArgs e)
        {
            var now = _box.TextSelection();
            if (_ownSelection.HasValue && _ownSelection.Value == now) return;
            _ownSelection = null;
            LookAtCursor();
        }

        /************ The word in the text ************/

        private static bool IsWordChar(char c) => char.IsLetter(c) || c == '\'' || c == '’' || c == '-';

        /// <summary>
        /// The word to look up: from a selection, the longest phrase from its start that the
        /// thesaurus has in some form (up to six words, trimmed a word at a time: looked up at me
        /// gives looked up), else its first word; with nothing selected, the word at the cursor.
        /// False if none.
        /// </summary>
        private bool WordAtCursor(out int start, out int length)
        {
            string text = _box.Text;
            var (s, l) = _box.TextSelection();
            if (l > 0)
            {
                string chosen = text.Substring(s, Math.Min(l, text.Length - s));
                int lead = chosen.Length - chosen.TrimStart().Length;
                chosen = chosen.Trim();
                // The longest phrase the thesaurus has (in any form) from the start of the selection:
                // looked up at me → looked up (look up)
                Task<SynonymFinder> loaded = SynonymService.Get(AppSettings.Current.Spelling.Language);
                if (loaded.Status == TaskStatus.RanToCompletion && loaded.Result != null)
                {
                    var words = WordsFrom(text, s + lead, s + l, MaxPhraseWords);
                    for (int n = words.Count; n >= 2; n--)
                    {
                        string phrase = string.Join(" ", words.Take(n).Select(w => text.Substring(w.Start, w.End - w.Start)));
                        if (loaded.Result.Knows(phrase))
                        {
                            start = words[0].Start; length = words[n - 1].End - words[0].Start;
                            return true;
                        }
                    }
                }
                if (chosen.Length > 0 && !chosen.Any(c => char.IsWhiteSpace(c) || char.IsPunctuation(c) && c != '\'' && c != '’' && c != '-'))
                {
                    start = s + lead; length = chosen.Length;
                    return true;
                }
                // The first word of the selection
                int f = s;
                while (f < s + l && f < text.Length && !char.IsLetter(text[f])) f++;
                s = f;
            }
            int a = Math.Min(s, text.Length), b = a;
            while (a > 0 && IsWordChar(text[a - 1])) a--;
            while (b < text.Length && IsWordChar(text[b])) b++;
            while (a < b && !char.IsLetter(text[a])) a++;      // 'quoted' or -dashed
            // A closing apostrophe after s is a plural possessive (slaves'), unless the word is in single quotes
            bool quoted = a > 0 && (text[a - 1] == '\'' || text[a - 1] == '‘');
            int letters = b;
            while (letters > a && !char.IsLetter(text[letters - 1])) letters--;
            b = !quoted && letters < b && (text[letters] == '\'' || text[letters] == '’') && letters > a && char.ToLowerInvariant(text[letters - 1]) == 's'
                ? letters + 1 : letters;
            start = a; length = b - a;
            return length > 0;
        }

        /// <summary>The most words of a selection tried as a phrase (the thesaurus has a few longer, but rarely).</summary>
        private const int MaxPhraseWords = 6;

        /// <summary>
        /// The words from <paramref name="from"/> (Text positions), up to <paramref name="max"/>,
        /// separated by spaces only: they stop at punctuation, a line end or <paramref name="to"/>.
        /// </summary>
        private static List<(int Start, int End)> WordsFrom(string text, int from, int to, int max)
        {
            var words = new List<(int, int)>();
            int i = from;
            to = Math.Min(to, text.Length);
            while (i < to && words.Count < max)
            {
                if (!char.IsLetter(text[i])) break;
                int e = i;
                while (e < to && IsWordChar(text[e])) e++;
                int end = e;
                while (end > i && !char.IsLetter(text[end - 1]) && !(text[end - 1] == '\'' || text[end - 1] == '’')) end--; // a trailing hyphen
                words.Add((i, end));
                if (e >= to || (text[e] != ' ' && text[e] != (char)0x00A0)) break;
                while (e < to && (text[e] == ' ' || text[e] == (char)0x00A0)) e++;
                i = e;
            }
            return words;
        }

        /// <summary>The word before the one at <paramref name="start"/> (has, was: tied is then a participle).</summary>
        private static string WordBefore(string text, int start)
        {
            int e = start;
            while (e > 0 && (text[e - 1] == ' ' || text[e - 1] == '\t' || text[e - 1] == (char)0x00A0)) e--;
            int s = e;
            while (s > 0 && IsWordChar(text[s - 1])) s--;
            return e > s ? text.Substring(s, e - s) : null;
        }

        private void LookAtCursor()
        {
            if (_box == null) return;
            var (selStart, selLength) = _box.TextSelection();
            _fromSelection = selLength > 0;
            _caret = selStart;
            _insert = false;
            if (!WordAtCursor(out int start, out int length))
            {
                _targetStart = -1;
                _targetWord = null;
                _insert = !_fromSelection; // a word typed goes in at the cursor
                labelInfo.Text = "Put the cursor in a word, or type one above and press Enter.";
                SetButtons();
                return;
            }
            _targetStart = start;
            _targetLength = length;
            _targetWord = _box.Text.Substring(start, length);
            // A selection narrowed to the word looked up, so it is clear what Replace replaces
            if (_fromSelection && (start != selStart || length != selLength))
            {
                _box.SelectText(start, length);
                _ownSelection = _box.TextSelection();
            }
            _history.Clear();
            textBoxWord.Text = _targetWord;
            _ = LookUp(_targetWord, keepHistory: true);
        }

        /************ Looking up ************/

        private void LookUpTyped()
        {
            string word = textBoxWord.Text.Trim();
            if (word.Length == 0) return;
            // A word of the writer's own, with nothing selected: the one chosen goes in at the cursor
            if (!_fromSelection) _insert = _targetWord == null || !string.Equals(word, _targetWord, StringComparison.OrdinalIgnoreCase);
            if (_looked != null && !string.Equals(word, _looked, StringComparison.OrdinalIgnoreCase)) _history.Push(_looked);
            _ = LookUp(word, keepHistory: true);
        }

        private void LookUpSelected()
        {
            if (!(SelectedSynonym is Synonym s)) return;
            if (_looked != null) _history.Push(_looked);
            textBoxWord.Text = s.BaseText;
            _ = LookUp(s.BaseText, keepHistory: true);
        }

        private void Back()
        {
            if (_history.Count == 0) return;
            string word = _history.Pop();
            textBoxWord.Text = word;
            if (!_fromSelection && _targetWord != null && string.Equals(word, _targetWord, StringComparison.OrdinalIgnoreCase)) _insert = false;
            _ = LookUp(word, keepHistory: true);
        }

        private async Task LookUp(string word, bool keepHistory)
        {
            int mine = ++_lookups;
            _looked = word;
            labelInfo.Text = "Looking up…";
            string locale = AppSettings.Current.Spelling.Language ?? "en_GB";
            SynonymFinder finder;
            try { finder = await SynonymService.Get(locale, _speller); }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { finder = null; }
            if (mine != _lookups || IsDisposed) return;
            if (finder == null)
            {
                listViewSynonyms.Items.Clear();
                listViewSynonyms.Groups.Clear();
                labelInfo.Text = $"No thesaurus for {DictionaryCatalogue.DescribeLocale(locale)}: the Thesaurus needs a file such as th_en_US_v2.dat in the Dictionaries folder.";
                SetButtons();
                return;
            }
            // The word before it in the text tells has tied (participle) from tied (past)
            string before = _targetWord != null && string.Equals(word, _targetWord, StringComparison.OrdinalIgnoreCase) && _targetStart >= 0
                ? WordBefore(_box.Text, _targetStart) : null;
            IReadOnlyList<SynonymGroup> groups = finder.Look(word, before);
            Fill(word, groups);
        }

        private Synonym SelectedSynonym => listViewSynonyms.SelectedItems.Count > 0 ? listViewSynonyms.SelectedItems[0].Tag as Synonym : null;

        private static string RelationName(TermRelation relation) => relation switch
        {
            TermRelation.Similar => "similar",
            TermRelation.Related => "related",
            TermRelation.Broader => "broader",
            TermRelation.Opposite => "opposite",
            TermRelation.Narrower => "more exact",
            _ => "",
        };

        private void Fill(string word, IReadOnlyList<SynonymGroup> groups)
        {
            bool broader = Settings.ShowBroader;
            listViewSynonyms.BeginUpdate();
            try
            {
                listViewSynonyms.Items.Clear();
                listViewSynonyms.Groups.Clear();
                foreach (SynonymGroup g in groups)
                {
                    var shown = g.Synonyms.Where(s => broader || (s.Relation != TermRelation.Broader && s.Relation != TermRelation.Opposite)).ToList();
                    if (shown.Count == 0) continue;
                    var group = new ListViewGroup(g.Describe() + "  (" + string.Join(", ", shown.Take(2).Select(s => s.BaseText)) + ")");
                    listViewSynonyms.Groups.Add(group);
                    foreach (Synonym s in shown)
                    {
                        var item = new ListViewItem(new[] { s.Text, RelationName(s.Relation) }, group) { Tag = s };
                        if (s.Relation != TermRelation.Synonym && s.Relation != TermRelation.Narrower) item.ForeColor = SystemColors.GrayText;
                        if (!s.InForm) item.ToolTipText = $"Only as '{s.BaseText}': its {Describe(g.Form)} couldn't be made";
                        else if (s.Text != s.BaseText) item.ToolTipText = $"{s.BaseText}, {Describe(g.Form)}";
                        listViewSynonyms.Items.Add(item);
                    }
                }
            }
            finally { listViewSynonyms.EndUpdate(); }
            FitColumns();

            if (listViewSynonyms.Items.Count == 0)
                labelInfo.Text = groups.Count == 0 ? $"'{word}' isn't in the thesaurus." : $"'{word}': only broader words and opposites (tick Show broader to see them).";
            else
            {
                string replaces = _insert ? " Insert puts the one chosen at the cursor."
                    : _targetWord != null ? $" Replace puts the one chosen in place of '{_targetWord}'." : "";
                labelInfo.Text = $"'{word}': {listViewSynonyms.Groups.Count} meaning{(listViewSynonyms.Groups.Count == 1 ? "" : "s")}.{replaces}";
            }
            SetButtons();
        }

        private static string Describe(WordFormKind form) => form switch
        {
            WordFormKind.Plural => "-s form",
            WordFormKind.Past or WordFormKind.PastOrParticiple => "past",
            WordFormKind.Participle => "past participle",
            WordFormKind.Ing => "-ing form",
            WordFormKind.Comparative => "comparative",
            WordFormKind.Superlative => "superlative",
            _ => "form",
        };

        private void FitColumns()
        {
            int width = listViewSynonyms.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            columnRelation.Width = Math.Max(50, width * 30 / 100);
            columnWord.Width = Math.Max(60, width - columnRelation.Width);
        }

        private void SetButtons()
        {
            bool chosen = SelectedSynonym != null;
            buttonReplace.Text = _insert ? "&Insert" : "&Replace";
            toolTip.SetToolTip(buttonReplace, _insert
                ? "Put the word chosen in at the cursor (double-click a word does the same)"
                : "Put the word chosen in place of the word in the text (double-click a word does the same)");
            buttonReplace.Enabled = chosen && (_insert || _targetWord != null);
            buttonLookUpSelected.Enabled = chosen;
            buttonBack.Enabled = _history.Count > 0;
        }

        /************ Replacing ************/

        /// <summary>The word chosen in place of the word in the text, or in at the cursor (one Undo step); it then stands as the word to replace.</summary>
        private void Replace()
        {
            Synonym s = SelectedSynonym;
            if (s == null || _box == null) return;
            if (_insert) { Insert(s.Text); return; }
            if (_targetWord == null || _targetStart < 0) return;
            string text = _box.Text;
            if (_targetStart + _targetLength > text.Length || text.Substring(_targetStart, _targetLength) != _targetWord)
            {
                LookAtCursor(); // the text has changed meanwhile
                return;
            }
            string replacement = Inflections.MatchCase(_targetWord, s.Text);
            _box.ApplyEdits(new[] { new TextEdit(_targetStart, _targetLength, replacement) });
            string old = _targetWord;
            _targetLength = replacement.Length;
            _targetWord = replacement;
            _box.SelectText(_targetStart, _targetLength);
            _ownSelection = _box.TextSelection();
            labelInfo.Text = $"'{old}' replaced with '{replacement}' (Ctrl+Z undoes it).";
            SetButtons();
        }

        /// <summary>
        /// The word chosen put in at the cursor (after the word the cursor is in, if it is in one),
        /// with a space either side where needed; it then stands as the word to replace.
        /// </summary>
        private void Insert(string word)
        {
            string text = _box.Text;
            int at = Math.Max(0, Math.Min(_caret, text.Length));
            while (at > 0 && at < text.Length && char.IsLetter(text[at - 1]) && IsWordChar(text[at])) at++; // not in the middle of a word
            bool spaceBefore = at > 0 && !char.IsWhiteSpace(text[at - 1]) && "([{\"'“‘".IndexOf(text[at - 1]) < 0;
            bool spaceAfter = at < text.Length && char.IsLetterOrDigit(text[at]);
            string inserted = (spaceBefore ? " " : "") + word + (spaceAfter ? " " : "");
            _box.ApplyEdits(new[] { new TextEdit(at, 0, inserted) });
            _targetStart = at + (spaceBefore ? 1 : 0);
            _targetLength = word.Length;
            _targetWord = word;
            _insert = false; // another choice now replaces the word put in
            _box.SelectText(_targetStart, _targetLength);
            _ownSelection = _box.TextSelection();
            labelInfo.Text = $"'{word}' put in (Ctrl+Z undoes it). Another word chosen now replaces it.";
            SetButtons();
        }
    }
}
