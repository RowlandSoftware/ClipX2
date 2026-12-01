using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClipX2.TextEngine;
using ClipX2.TextEngine.Spelling;
using ClipX2.TextEngine.Style;
using ClipX2.TextEngine.Synonyms;

namespace ClipX2.UI.Panels
{
    /// <summary>
    /// Style advice (chStyle), in the side panel: faults of style a writer may not see in their
    /// own writing (<see cref="StyleChecker"/>), not grammar (Spelling and Grammar's job). It
    /// checks the selection, or the whole text if nothing is selected. Two pages. First an
    /// overview: the overall figures (for a long enough text), and what they and the counts of
    /// findings say in words, so the writer knows what to look out for. Then (Continue) the
    /// checks, the kind clicked in the list highlighted throughout (adverbs at first, during the
    /// overview too). Next and Previous step through the findings of the kinds ticked, bringing into view as much as each needs:
    /// a word, a sentence, the starts of a run of sentences, or each occurrence of a repeat in
    /// turn when they are too far apart to see together. The text can be edited meanwhile; it
    /// is checked again and Next carries on from the cursor. Highlights are painted over the
    /// text (<see cref="ClipXRichTextBox.SetMarkers"/>), never formatting.
    /// </summary>
    public partial class StylePanel : SidePanelView
    {
        private ClipXRichTextBox _box;
        private Func<Task<SpellChecker>> _speller; // the spelling dictionary: tells -ly verbs and nouns (sully, belly) from adverbs
        private bool _listening, _oldHideSelection;

        private static readonly Dictionary<string, StyleRules> RulesByPath = new Dictionary<string, StyleRules>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Ignored while ClipX is open: finding keys (kind and words).</summary>
        private static readonly HashSet<string> Ignored = new HashSet<string>(StringComparer.Ordinal);

        private StyleRules _rules;
        private StyleReport _report;
        private string _checkedText;          // the text when last checked: a TextSettled with no change does nothing
        private int _scopeStart, _scopeLength;
        private bool _scopeIsSelection;

        private List<StyleFinding> _visible = new List<StyleFinding>(); // the findings of the kinds ticked, not ignored
        private int _index = -1;              // the finding shown, in _visible; -1 for none
        private int _span;                    // which of its stretches, when they are shown one at a time
        private bool _oneAtATime;             // its stretches too far apart to see together
        private bool _fromScopeStart;         // just checked: Next starts at the beginning, not the cursor
        private bool _filling;                // filling the list: its events are ours
        private Task<SynonymFinder> _synonyms; // the thesaurus, for other words for a repeated one (null result: none)
        private int _synonymSpan = -1;         // the occurrence of the repeated word the synonyms are for
        private IReadOnlyList<string> _synonymChoices = Array.Empty<string>();
        private readonly ContextMenuStrip _synonymMenu = new ContextMenuStrip();

        public StylePanel()
        {
            InitializeComponent();
            listViewFigures.Resize += (s, e) => FitColumns();
            checkBoxFiction.CheckedChanged += (s, e) => { if (_filling) return; Settings.Fiction = checkBoxFiction.Checked; Save(); Check(keepScope: true); };
            checkedListChecks.ItemCheck += ChecksItemCheck;
            checkedListChecks.SelectedIndexChanged += (s, e) => { if (!_filling) HighlightKind(bringIntoView: true); };
            checkedListChecks.MouseMove += ChecksMouseMove;
            buttonNext.Click += (s, e) => Step(forward: true);
            buttonPrevious.Click += (s, e) => Step(forward: false);
            buttonRecheck.Click += (s, e) => Begin();
            buttonContinue.Click += (s, e) => ShowPage(overview: false);
            buttonOverview.Click += (s, e) => ShowPage(overview: true);
            buttonReplace.Click += (s, e) => Replace();
            buttonIgnore.Click += (s, e) => Ignore();
        }

        private static StyleSettings Settings => AppSettings.Current.Style;

        private static void Save()
        {
            try { AppSettings.Current.Save(); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }

        /// <summary>Connects the panel to the editor; once, after creation.</summary>
        internal void Attach(ClipXRichTextBox box, Func<Task<SpellChecker>> speller = null)
        {
            _box = box;
            _speller = speller;
            OnActivated(); // the host activated the panel before it was attached
        }

        internal override bool IsAttached => _box != null;

        protected internal override void OnActivated()
        {
            if (_box == null) return;
            if (!_listening)
            {
                _box.TextSettled += TextChangedSettled;
                _oldHideSelection = _box.HideSelection;
                _box.HideSelection = false;
                _listening = true;
            }
        }

        protected internal override void OnDeactivated()
        {
            if (_box == null || !_listening) return;
            _box.TextSettled -= TextChangedSettled;
            _box.HideSelection = _oldHideSelection;
            _box.ClearMarker();
            _listening = false;
            _index = -1;
        }

        /************ Checking ************/

        /// <summary>Checks the selection, or the whole text if nothing is selected (the button, or Check again).</summary>
        internal void Begin()
        {
            if (_box == null) return;
            var (start, length) = _box.TextSelection();
            _scopeIsSelection = length > 0;
            _scopeStart = _scopeIsSelection ? start : 0;
            _scopeLength = _scopeIsSelection ? length : _box.TextLength;
            // The thesaurus, read in the background: other words for repeated ones
            if (SynonymService.Available(AppSettings.Current.Spelling.Language)) _synonyms = SynonymService.Get(AppSettings.Current.Spelling.Language, _speller);
            Check(keepScope: true);
            _fromScopeStart = true;
            // The overview first; a short text has no figures, so straight to the checks
            ShowPage(overview: _report == null || _report.HasFigures);
        }

        /// <summary>The overview (the figures and what they say) or the checks (choosing them, and going through the findings).</summary>
        private void ShowPage(bool overview)
        {
            tableOverview.Visible = overview;
            tableChecks.Visible = !overview;
            if (overview) buttonContinue.Focus();
            else if (buttonNext.Enabled) buttonNext.Focus();
        }

        /// <summary>Whether a word is in the spelling dictionary; null if there is none (it loads as ClipX starts).</summary>
        private Func<string, bool> IsWord()
        {
            Task<SpellChecker> loading = _speller?.Invoke();
            if (loading == null) return null;
            try
            {
                if (!loading.IsCompleted && !loading.Wait(3000)) return null;
                SpellingDictionary dictionary = loading.Status == TaskStatus.RanToCompletion ? loading.Result?.Dictionary : null;
                return dictionary == null ? null : (Func<string, bool>)dictionary.IsCorrect;
            }
            catch (AggregateException) { return null; } // no dictionary: -ly words are taken as adverbs, the lists aside
        }

        /// <summary>The rules for the spelling language (en_GB.style.json, else en.style.json); null if there are none.</summary>
        private StyleRules LoadRules(out string problem)
        {
            problem = null;
            string language = AppSettings.Current.Spelling.Language ?? "en_GB";
            string path = StyleRules.Find(language, DictionaryCatalogue.Folders);
            if (path == null)
            {
                problem = $"No style rules for {DictionaryCatalogue.DescribeLocale(language)}: Style advice needs a file such as {StyleRules.FileName(TextStatistics.LanguageCode(language))} in the Dictionaries folder.";
                return null;
            }
            if (RulesByPath.TryGetValue(path, out StyleRules known)) return known;
            try
            {
                StyleRules rules = StyleRules.Load(path);
                RulesByPath[path] = rules;
                return rules;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Text.Json.JsonException)
            {
                problem = $"The style rules ({Path.GetFileName(path)}) could not be read: {ex.Message}";
                return null;
            }
        }

        /// <summary>Checks the scope again (after a change of setting, or of the text).</summary>
        private void Check(bool keepScope)
        {
            if (_box == null) return;
            _rules = LoadRules(out string problem);
            _filling = true;
            checkBoxFiction.Checked = Settings.Fiction;
            _filling = false;
            if (_rules == null)
            {
                _report = null;
                _visible.Clear();
                _index = -1;
                labelScope.Text = problem;
                listViewFigures.Items.Clear();
                checkedListChecks.Items.Clear();
                labelAdvice.Text = problem;
                ShowNothing("", "");
                _box.ClearMarker();
                SetButtons();
                return;
            }

            string text = _box.Text;
            _checkedText = text;
            _scopeStart = Math.Max(0, Math.Min(_scopeStart, text.Length));
            _scopeLength = Math.Max(0, Math.Min(_scopeLength, text.Length - _scopeStart));
            _report = StyleChecker.Check(text, _scopeStart, _scopeLength, _rules, new StyleOptions { Fiction = Settings.Fiction, IsWord = IsWord() });
            _index = -1;

            labelScope.Text = $"{(_scopeIsSelection ? "Selection" : "Whole text")}: {_report.Words:N0} words, {_report.Sentences:N0} sentences";
            FillFigures();
            FillChecks();
            FillAdvice();
            Filter();
            HighlightKind();
            SetButtons();
        }

        /// <summary>The text has been edited: check again, and carry on from the cursor.</summary>
        private void TextChangedSettled(object sender, EventArgs e)
        {
            if (_box == null || _rules == null) return;
            string text = _box.Text;
            if (text == _checkedText) return; // nothing changed (or we have already checked it)
            int delta = text.Length - (_checkedText?.Length ?? 0);
            if (_scopeIsSelection) _scopeLength = Math.Max(0, _scopeLength + delta); // the edit was in it, most likely
            else { _scopeStart = 0; _scopeLength = text.Length; }
            bool wasShowing = _index >= 0;
            Check(keepScope: true);
            _fromScopeStart = false;
            if (wasShowing) ShowNothing("Text changed", "Checked again. Next carries on from the cursor.");
        }

        /************ The overview ************/

        private void FitColumns()
        {
            int width = listViewFigures.ClientSize.Width;
            columnValue.Width = Math.Max(50, width * 30 / 100);
            columnName.Width = Math.Max(60, width - columnValue.Width - 1);
        }

        private void FillFigures()
        {
            StyleReport r = _report;
            StyleRules.TargetRules aim = _rules.Targets;
            listViewFigures.BeginUpdate();
            try
            {
                listViewFigures.Items.Clear();
                void Row(string name, string value, string tip, bool outside = false)
                {
                    var item = new ListViewItem(new[] { name, value }) { ToolTipText = tip ?? "", UseItemStyleForSubItems = true };
                    if (outside) item.ForeColor = Color.Firebrick;
                    listViewFigures.Items.Add(item);
                }
                string P(double v) => v < 10 ? $"{v:0.0}%" : $"{v:0}%";
                if (!r.HasFigures)
                {
                    Row("Overall figures", "–", $"Need a text of at least {_rules.MinimumWords:N0} words and {_rules.MinimumSentences} sentences to mean anything. The findings below are shown whatever the length.");
                    return;
                }
                Row("Glue words", P(r.GluePercent), $"The commonest words (the, of, was, it…), which carry little meaning. Aim for under {aim.GlueMaxPercent:0}%.", r.GluePercent > aim.GlueMaxPercent);
                Row("Sticky sentences", r.VeryStickySentences > 0 ? $"{r.StickySentences} ({r.VeryStickySentences})" : $"{r.StickySentences}",
                    $"Sentences of at least {_rules.Sticky.MinimumWords} words, {_rules.Sticky.StickyPercent:0}% or more of them glue words; " +
                    $"very sticky (in brackets) at {_rules.Sticky.VeryStickyPercent:0}%. {r.StickySentences} of {r.Sentences} sentences; aim for under {aim.StickyMaxPercent:0}% of them.",
                    StickyPercent(r) > aim.StickyMaxPercent);
                Row("Pronouns", P(r.PronounPercent), $"I, you, he, she, it, we, they and their other forms, of all words. Usually between {aim.PronounMinPercent:0}% and {aim.PronounMaxPercent:0}%.",
                    r.PronounPercent < aim.PronounMinPercent || r.PronounPercent > aim.PronounMaxPercent);
                Row("Starting with a pronoun", P(r.InitialPronounPercent), $"Sentences that start with a pronoun. Aim for under {aim.InitialPronounMaxPercent:0}%.", r.InitialPronounPercent > aim.InitialPronounMaxPercent);
                Row("Adverbs", P(r.AdverbPercent), $"Adverbs, of all words. Aim for under {aim.AdverbMaxPercent:0}%.", r.AdverbPercent > aim.AdverbMaxPercent);
                Row("Passive sentences", P(r.PassivePercent), $"Sentences with a (possible) passive. Aim for under {aim.PassiveMaxPercent:0}%.", r.PassivePercent > aim.PassiveMaxPercent);
            }
            finally { listViewFigures.EndUpdate(); }
            FitColumns();
        }

        private static double StickyPercent(StyleReport r) => r.Sentences == 0 ? 0 : 100.0 * r.StickySentences / r.Sentences;

        /// <summary>
        /// What the figures and the counts say, in words: which figures are outside their
        /// targets, and the commonest findings, so the writer knows what to look out for.
        /// </summary>
        private void FillAdvice()
        {
            StyleReport r = _report;
            StyleRules.TargetRules aim = _rules.Targets;
            string what = _scopeIsSelection ? "The selection" : "The text";
            var lines = new List<string>();
            if (!r.HasFigures)
                lines.Add($"{what} is too short for the overall figures to mean much (they need {_rules.MinimumWords:N0} words and {_rules.MinimumSentences} sentences).");
            else
            {
                var share = new List<string>();  // "a high share of glue words and sticky sentences"
                if (r.GluePercent > aim.GlueMaxPercent) share.Add("glue words");
                if (StickyPercent(r) > aim.StickyMaxPercent) share.Add("sticky sentences");
                var many = new List<string>();   // "a lot of adverbs and passive sentences"
                if (r.PronounPercent > aim.PronounMaxPercent) many.Add("pronouns");
                if (r.AdverbPercent > aim.AdverbMaxPercent) many.Add("adverbs");
                if (r.PassivePercent > aim.PassiveMaxPercent) many.Add("passive sentences");
                var has = new List<string>();
                if (share.Count > 0) has.Add("a high share of " + JoinAnd(share));
                if (many.Count > 0) has.Add("a lot of " + JoinAnd(many));
                var said = new List<string>();
                if (has.Count > 0) said.Add("has " + string.Join(", and ", has));
                if (r.InitialPronounPercent > aim.InitialPronounMaxPercent) said.Add("starts too many sentences with a pronoun");
                if (r.PronounPercent < aim.PronounMinPercent) said.Add("has few pronouns (are names or nouns repeated where a pronoun would do?)");
                lines.Add(said.Count > 0
                    ? $"{what} {string.Join(said.Count > 1 && has.Count > 0 ? ", and " : " and ", said)}. Look out for these as you go through."
                    : "The overall figures are all within the usual ranges.");
            }

            var commonest = StyleChecker.Kinds(new StyleOptions { Fiction = Settings.Fiction })
                .Select(k => (Kind: k, Count: r.Findings.Count(f => f.Kind == k && !Ignored.Contains(f.Key))))
                .Where(k => k.Count > 0)
                .OrderByDescending(k => k.Count)
                .Take(3)
                .Select(k => $"{StyleChecker.Name(k.Kind).ToLowerInvariant()} ({k.Count})")
                .ToList();
            lines.Add(commonest.Count > 0 ? "Found most: " + JoinAnd(commonest) + "." : "Nothing found.");
            lines.Add("Continue to choose the checks and go through the findings one by one.");
            labelAdvice.Text = string.Join(Environment.NewLine + Environment.NewLine, lines);
        }

        private static string JoinAnd(IReadOnlyList<string> items) =>
            items.Count <= 1 ? string.Concat(items) : string.Join(", ", items.Take(items.Count - 1)) + " and " + items[items.Count - 1];

        private sealed class CheckItem
        {
            public StyleKind Kind;
            public int Count;
            public override string ToString() => $"{StyleChecker.Name(Kind)} ({Count})";
        }

        private void FillChecks()
        {
            StyleKind? selected = (checkedListChecks.SelectedItem as CheckItem)?.Kind;
            _filling = true;
            checkedListChecks.BeginUpdate();
            try
            {
                checkedListChecks.Items.Clear();
                foreach (StyleKind kind in StyleChecker.Kinds(new StyleOptions { Fiction = Settings.Fiction }))
                {
                    int count = _report.Findings.Count(f => f.Kind == kind && !Ignored.Contains(f.Key));
                    checkedListChecks.Items.Add(new CheckItem { Kind = kind, Count = count }, !Settings.SkippedChecks.Contains(kind.ToString()));
                }
                // Highlight adverbs to begin with (or the kind highlighted before)
                StyleKind show = selected ?? StyleKind.Adverb;
                for (int i = 0; i < checkedListChecks.Items.Count; i++)
                    if (((CheckItem)checkedListChecks.Items[i]).Kind == show) checkedListChecks.SelectedIndex = i;
            }
            finally
            {
                checkedListChecks.EndUpdate();
                _filling = false;
            }
        }

        private void ChecksItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (_filling || !(checkedListChecks.Items[e.Index] is CheckItem item)) return;
            string name = item.Kind.ToString();
            Settings.SkippedChecks.Remove(name);
            if (e.NewValue != CheckState.Checked) Settings.SkippedChecks.Add(name);
            Save();
            // After the check has changed: which findings Next and Previous go to
            BeginInvoke(new Action(() =>
            {
                StyleFinding shown = Current;
                Filter();
                _index = shown == null ? -1 : _visible.IndexOf(shown);
                if (shown != null && _index < 0) ShowNothing("", "");
                SetButtons();
            }));
        }

        private int _tipIndex = -1;

        /// <summary>What each check looks for, as the mouse passes over it.</summary>
        private void ChecksMouseMove(object sender, MouseEventArgs e)
        {
            int i = checkedListChecks.IndexFromPoint(e.Location);
            if (i == _tipIndex) return;
            _tipIndex = i;
            toolTip.SetToolTip(checkedListChecks, i >= 0 && checkedListChecks.Items[i] is CheckItem item ? StyleChecker.Describe(item.Kind) : "");
        }

        /// <summary>
        /// Every finding of the kind selected in the list, highlighted; none shown on its own. When
        /// the writer clicked the kind and none of them is in view, the next one below is brought
        /// into view (else the first), with the cursor at it, so Next carries on from there.
        /// </summary>
        private void HighlightKind(bool bringIntoView = false)
        {
            if (_report == null || !(checkedListChecks.SelectedItem is CheckItem item)) return;
            _index = -1;
            var findings = _report.Findings.Where(f => f.Kind == item.Kind && !Ignored.Contains(f.Key)).ToList();
            var spans = findings.SelectMany(f => f.Spans).OrderBy(s => s.Start).ToList();
            _box.SetMarkers(spans);
            if (bringIntoView && spans.Count > 0 && _box.IsHandleCreated)
            {
                // What is in view, in the editor's positions
                int top = _box.GetCharIndexFromPosition(new Point(1, 1));
                int bottom = _box.GetCharIndexFromPosition(new Point(_box.ClientSize.Width - 1, _box.ClientSize.Height - 1));
                bool InView((int Start, int Length) s) { int at = _box.EditorPosition(s.Start); return at >= top && at <= bottom; }
                if (!spans.Any(InView))
                {
                    var (start, length) = spans.FirstOrDefault(s => _box.EditorPosition(s.Start) > bottom);
                    if (length == 0) (start, length) = spans[0];
                    _box.SelectText(start, 0);
                    _box.ScrollToShow(start + length);
                    _box.ScrollToShow(start);
                    _fromScopeStart = false;
                }
            }
            ShowNothing(StyleChecker.Name(item.Kind) + $": {findings.Count}",
                StyleChecker.Describe(item.Kind) + (findings.Count > 0 ? ". Highlighted in the text; Next to go through the findings one by one." : "."));
            SetButtons();
        }

        /************ Going through the findings ************/

        private StyleFinding Current => _index >= 0 && _index < _visible.Count ? _visible[_index] : null;

        private void Filter()
        {
            var ticked = new HashSet<StyleKind>(checkedListChecks.CheckedItems.Cast<CheckItem>().Select(c => c.Kind));
            _visible = _report == null ? new List<StyleFinding>()
                : _report.Findings.Where(f => ticked.Contains(f.Kind) && !Ignored.Contains(f.Key)).ToList();
        }

        private void Step(bool forward)
        {
            if (_report == null) return;
            if (_visible.Count == 0) { ShowNothing("Nothing to show", "No findings for the checks ticked."); return; }

            StyleFinding current = Current;
            // A repeat whose occurrences are far apart: each in turn
            if (current != null && _oneAtATime)
            {
                int span = _span + (forward ? 1 : -1);
                if (span >= 0 && span < current.Spans.Count) { Show(_index, span); return; }
            }

            int next;
            if (current != null)
                next = _index + (forward ? 1 : -1);
            else
            {
                int from = _fromScopeStart ? _scopeStart : _box.TextSelection().Start;
                next = forward ? _visible.FindIndex(f => f.Start >= from) : _visible.FindLastIndex(f => f.Start < from);
            }
            _fromScopeStart = false;
            if (next < 0 || next >= _visible.Count)
            {
                // Round to the other end next time
                _index = -1;
                _box.ClearMarker();
                _box.SelectText(forward ? _scopeStart : _scopeStart + _scopeLength, 0);
                ShowNothing(forward ? "End reached" : "Start reached",
                    forward ? "No more findings after this. Next starts again at the beginning." : "No findings before this. Previous starts again at the end.");
                SetButtons();
                return;
            }
            Show(next, forward ? 0 : -1);
        }

        /// <summary>Shows a finding: highlighted, scrolled into view with as much text as it needs, and described.</summary>
        private void Show(int index, int span)
        {
            _index = index;
            StyleFinding f = _visible[index];
            int first = f.Start, last = f.End;
            _oneAtATime = f.Spans.Count > 1 && !FitsInView(first, last);
            _span = !_oneAtATime ? 0 : span < 0 ? f.Spans.Count - 1 : span;

            _box.SetMarkers(f.Spans);
            if (_oneAtATime)
            {
                var (s, l) = f.Spans[_span];
                _box.CurrentMark = _span;
                _box.SelectText(s, 0);
                _box.ScrollToShow(s + l);
                _box.ScrollToShow(s);
            }
            else
            {
                _box.CurrentMark = f.Spans.Count == 1 ? 0 : -1;
                _box.SelectText(first, 0);
                _box.ScrollToShow(last); // the end, then the start: both in view when they fit
                _box.ScrollToShow(first);
            }

            string where = _oneAtATime ? $" ({_span + 1} of {f.Spans.Count})" : "";
            labelKind.Text = StyleChecker.Name(f.Kind) + where;
            labelMessage.Text = f.Message;
            _synonymChoices = Array.Empty<string>();
            if (f.Suggestion != null)
            {
                buttonReplace.Text = f.Suggestion.Length == 0 ? "&Leave out" : $"C&hange to “{f.Suggestion}”";
                toolTip.SetToolTip(buttonReplace, f.Suggestion.Length == 0 ? $"Delete '{f.Text}'" : $"Replace '{f.Text}' with '{f.Suggestion}'");
                buttonReplace.Visible = true;
            }
            else if ((f.Kind == StyleKind.RepeatedWord || f.Kind == StyleKind.VagueWord) && SynonymsFor(f) is string word)
            {
                buttonReplace.Text = "C&hange to…";
                toolTip.SetToolTip(buttonReplace, f.Kind == StyleKind.VagueWord
                    ? $"A more definite word for '{word}', from the thesaurus"
                    : $"Another word for '{word}' (this one{(f.Spans.Count > 1 && !_oneAtATime ? ", the last highlighted" : "")}), from the thesaurus");
                buttonReplace.Visible = true;
            }
            else buttonReplace.Visible = false;
            buttonIgnore.Text = IgnoreText(f);
            toolTip.SetToolTip(buttonIgnore, IgnoreTip(f));
            SetButtons();
        }

        /// <summary>What Ignore says it ignores: the words, for this check (not the check: untick that in the list).</summary>
        private static string IgnoreText(StyleFinding f)
        {
            switch (f.Kind)
            {
                case StyleKind.StickySentence: return "&Ignore this sentence";
                case StyleKind.SentenceStarts: return "&Ignore openings like these";
                default:
                    string words = f.Text.Trim();
                    return words.Length <= 14 ? $"&Ignore “{words.Replace("&", "&&")}”" : "&Ignore these words";
            }
        }

        private static string IgnoreTip(StyleFinding f)
        {
            string what = f.Kind switch
            {
                StyleKind.StickySentence => "this sentence",
                StyleKind.SentenceStarts => "runs of openings like these",
                StyleKind.RepeatedWord => $"repeats of '{f.Text}' (in any form)",
                StyleKind.RepeatedPhrase => $"repeats of '{f.Text}' (and phrases like it)",
                _ => $"'{f.Text}' anywhere in the text",
            };
            return $"Not pointed out again as {StyleChecker.Name(f.Kind).ToLowerInvariant()} while ClipX is open: {what}. " +
                   $"To skip all {StyleChecker.Name(f.Kind).ToLowerInvariant()}, untick the check in the list.";
        }

        /// <summary>Whether the text from <paramref name="start"/> to <paramref name="end"/> (Text positions) fits in the editor's window.</summary>
        private bool FitsInView(int start, int end)
        {
            if (!_box.IsHandleCreated) return true;
            int a = _box.GetLineFromCharIndex(_box.EditorPosition(start));
            int b = _box.GetLineFromCharIndex(_box.EditorPosition(Math.Max(start, end - 1)));
            int top = _box.GetLineFromCharIndex(_box.GetCharIndexFromPosition(new Point(1, 1)));
            int bottom = _box.GetLineFromCharIndex(_box.GetCharIndexFromPosition(new Point(1, _box.ClientSize.Height - 1)));
            int visible = Math.Max(1, bottom - top);
            return b - a < visible * 2 / 3; // with room around it
        }

        private void ShowNothing(string kind, string message)
        {
            labelKind.Text = kind;
            labelMessage.Text = message;
            buttonReplace.Visible = false;
            buttonIgnore.Text = "&Ignore";
            toolTip.SetToolTip(buttonIgnore, "Not pointed out again while ClipX is open: the same words, for the same check");
            if (_index < 0) SetButtons();
        }

        private void SetButtons()
        {
            bool any = _report != null && _visible.Count > 0;
            buttonNext.Enabled = buttonPrevious.Enabled = any;
            buttonIgnore.Enabled = Current != null;
            buttonRecheck.Enabled = _box != null;
        }

        /// <summary>
        /// Other words from the thesaurus, in the same form (tied: knotted, bound): for a repeated
        /// word, for the occurrence shown (one at a time), else the last, the one to change; for a
        /// vague word in the rules' VagueWithSynonyms (nice, good, stuff), only true synonyms, and
        /// only if there are at least two (could, several: none). Returns the word, or null if
        /// there are none (or the thesaurus isn't loaded yet).
        /// </summary>
        private string SynonymsFor(StyleFinding f)
        {
            _synonymSpan = -1;
            if (_synonyms == null || !_synonyms.IsCompleted || _synonyms.Status != TaskStatus.RanToCompletion || _synonyms.Result == null) return null;
            bool vague = f.Kind == StyleKind.VagueWord;
            if (vague && !_rules.VagueWithSynonyms.Any(v => string.Equals(v, f.Text.Trim(), StringComparison.OrdinalIgnoreCase))) return null;
            int which = vague ? 0 : _oneAtATime ? _span : f.Spans.Count - 1;
            var (start, length) = f.Spans[which];
            string text = _box.Text;
            if (start + length > text.Length) return null;
            string word = text.Substring(start, length);
            _synonymChoices = _synonyms.Result.Suggest(word, WordBefore(text, start), vague ? 8 : 12, broaderIfFew: !vague,
                maxMeanings: vague ? 3 : int.MaxValue, keep: vague ? CommonWord() : null);
            if (_synonymChoices.Count < (vague ? 2 : 1)) { _synonymChoices = Array.Empty<string>(); return null; }
            _synonymSpan = which;
            return word;
        }

        /// <summary>
        /// Whether a word is common (in the spelling language's frequency list, en_GB.al, or a
        /// form of one): a vague word's replacements must be, so that nice gets pleasant and
        /// decent, good doesn't get bang-up or corking. With no list, any word will do.
        /// </summary>
        private Func<string, bool> CommonWord()
        {
            Task<SpellChecker> spelling = _speller?.Invoke();
            if (spelling == null || spelling.Status != TaskStatus.RanToCompletion) return null;
            WordFrequencies frequencies = spelling.Result?.Frequencies;
            if (frequencies == null || frequencies.Count == 0) return null;
            return w => frequencies.Bonus(w) > 0;
        }

        /// <summary>The word before position <paramref name="start"/> (was, has: tied is then a participle).</summary>
        private static string WordBefore(string text, int start)
        {
            int e = start;
            while (e > 0 && (text[e - 1] == ' ' || text[e - 1] == '\t' || text[e - 1] == (char)0x00A0)) e--;
            int s = e;
            while (s > 0 && (char.IsLetter(text[s - 1]) || text[s - 1] == '\'' || text[s - 1] == '’')) s--;
            return e > s ? text.Substring(s, e - s) : null;
        }

        /// <summary>The menu of other words under the Change button; the one clicked replaces the occurrence.</summary>
        private void ShowSynonymMenu(StyleFinding f)
        {
            int which = _synonymSpan;
            if (which < 0 || which >= f.Spans.Count) return;
            var (start, length) = f.Spans[which];
            _synonymMenu.Items.Clear();
            foreach (string choice in _synonymChoices)
            {
                string chosen = choice;
                _synonymMenu.Items.Add(chosen, null, (s, e) => ReplaceOccurrence(f, start, length, chosen));
            }
            _synonymMenu.Show(buttonReplace, new Point(0, buttonReplace.Height));
        }

        /// <summary>A repeated word's occurrence replaced by the word chosen (one Undo step); then on to the next finding.</summary>
        private void ReplaceOccurrence(StyleFinding f, int start, int length, string choice)
        {
            string text = _box.Text;
            if (text != _checkedText || start + length > text.Length) { Check(keepScope: true); return; } // changed meanwhile
            string old = text.Substring(start, length);
            var edit = new TextEdit(start, length, Inflections.MatchCase(old, choice));
            _box.ApplyEdits(new[] { edit });
            if (_scopeIsSelection) _scopeLength = Math.Max(0, _scopeLength + edit.Replacement.Length - edit.Length);
            Check(keepScope: true);
            _fromScopeStart = false;
            _box.SelectText(edit.Start + edit.Replacement.Length, 0);
            Step(forward: true);
        }

        /// <summary>The suggestion in place of the words (the first stretch); then on to the next finding.</summary>
        private void Replace()
        {
            StyleFinding f = Current;
            if (f != null && f.Suggestion == null && _synonymChoices.Count > 0) { ShowSynonymMenu(f); return; }
            if (f?.Suggestion == null) return;
            var (start, length) = f.Spans[0];
            string text = _box.Text;
            if (start + length > text.Length || text.Substring(start, length) != f.Text) { Check(keepScope: true); return; } // changed meanwhile
            TextEdit edit = f.Suggestion.Length > 0 ? new TextEdit(start, length, f.Suggestion) : DeleteWithSpace(text, start, start + length);
            _box.ApplyEdits(new[] { edit });
            if (_scopeIsSelection) _scopeLength = Math.Max(0, _scopeLength + edit.Replacement.Length - edit.Length);
            Check(keepScope: true);  // the text has changed: positions too
            _fromScopeStart = false;
            _box.SelectText(edit.Start + edit.Replacement.Length, 0);
            Step(forward: true);
        }

        /// <summary>Deletes the range with one space beside it, so no double space is left.</summary>
        private static TextEdit DeleteWithSpace(string text, int s, int e)
        {
            bool IsSpace(char c) => c == ' ' || c == '\t' || c == (char)0x00A0;
            if (s > 0 && IsSpace(text[s - 1])) while (s > 0 && IsSpace(text[s - 1])) s--;
            else while (e < text.Length && IsSpace(text[e])) e++;
            return new TextEdit(s, e - s, "");
        }

        /// <summary>Not shown again while ClipX is open: this finding, and the same words for the same check.</summary>
        private void Ignore()
        {
            StyleFinding f = Current;
            if (f == null) return;
            Ignored.Add(f.Key);
            int at = f.Start;
            Filter();
            FillChecks(); // the counts
            FillAdvice();
            _index = -1;
            int next = _visible.FindIndex(v => v.Start >= at);
            if (next >= 0) Show(next, 0);
            else { _box.ClearMarker(); ShowNothing("End reached", "No more findings after this. Next starts again at the beginning."); }
        }
    }
}
