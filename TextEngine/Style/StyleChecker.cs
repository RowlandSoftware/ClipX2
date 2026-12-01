using System;
using System.Collections.Generic;
using System.Linq;

namespace ClipX2.TextEngine.Style
{
    /// <summary>The kinds of thing Style Advice points out, in the order its panel lists them.</summary>
    public enum StyleKind
    {
        StickySentence,
        Adverb,
        Passive,
        Intensifier,
        VagueWord,
        WordyPhrase,
        HiddenVerb,
        SentenceStarts,
        RepeatedWord,
        RepeatedPhrase,
        /// <summary>Fiction only.</summary>
        TellingWord,
        /// <summary>Fiction only.</summary>
        DialogueTag,
    }

    /// <summary>One thing found: where (one or more stretches of text), what, and perhaps a better word.</summary>
    public sealed class StyleFinding
    {
        public StyleKind Kind { get; internal set; }

        /// <summary>The stretches to show, in text order (Text positions): a word, a sentence, the starts of a run of sentences, each occurrence of a repeat.</summary>
        public IReadOnlyList<(int Start, int Length)> Spans { get; internal set; }

        /// <summary>The words in question, as in the text (the first stretch).</summary>
        public string Text { get; internal set; }

        /// <summary>What is wrong with it, in a sentence or two.</summary>
        public string Message { get; internal set; }

        /// <summary>A replacement for the first stretch, if the lists give one; "" to leave it out; null for none.</summary>
        public string Suggestion { get; internal set; }

        /// <summary>Same kind and same words: for "ignore" (the same words aren't shown again for this check).</summary>
        public string Key { get; internal set; }

        public int Start => Spans[0].Start;
        public int End => Spans.Max(s => s.Start + s.Length);

        public override string ToString() => $"{Kind} {Start}: {Text}";
    }

    /// <summary>What kind of writing it is, which decides some of the checks.</summary>
    public sealed class StyleOptions
    {
        /// <summary>Fiction: dialogue is the characters' own voice (not checked), and dialogue tags and telling words are.</summary>
        public bool Fiction { get; set; }

        /// <summary>
        /// Whether a word is in the spelling dictionary (lower case); null if there is none. Used
        /// to tell -ly verbs, nouns and adjectives (sully, belly, lovely) from adverbs, by the
        /// other forms they take (<see cref="StyleRules.AdverbRules.NotIfForms"/>).
        /// </summary>
        public Func<string, bool> IsWord { get; set; }
    }

    /// <summary>The overall figures and the findings for the text checked.</summary>
    public sealed class StyleReport
    {
        public StyleRules Rules { get; internal set; }
        public int Start { get; internal set; }
        public int Length { get; internal set; }
        public int Words { get; internal set; }
        public int Sentences { get; internal set; }
        public int GlueWords { get; internal set; }
        public int Pronouns { get; internal set; }
        public int SentencesStartingWithPronoun { get; internal set; }
        public int Adverbs { get; internal set; }
        public int PassiveSentences { get; internal set; }
        public int StickySentences { get; internal set; }
        public int VeryStickySentences { get; internal set; }

        /// <summary>Long enough for the overall figures to mean anything (the rules' minimum words and sentences).</summary>
        public bool HasFigures => Words >= Rules.MinimumWords && Sentences >= Rules.MinimumSentences;

        public double Percent(int count, int of) => of == 0 ? 0 : 100.0 * count / of;
        public double GluePercent => Percent(GlueWords, Words);
        public double PronounPercent => Percent(Pronouns, Words);
        public double InitialPronounPercent => Percent(SentencesStartingWithPronoun, Sentences);
        public double AdverbPercent => Percent(Adverbs, Words);
        public double PassivePercent => Percent(PassiveSentences, Sentences);

        public IReadOnlyList<StyleFinding> Findings { get; internal set; } = Array.Empty<StyleFinding>();

        public int Count(StyleKind kind) => Findings.Count(f => f.Kind == kind);
    }

    /// <summary>
    /// Style Advice (chStyle): points out what a writer may not see in their own writing, using
    /// one language's lists (<see cref="StyleRules"/>). Overall figures (glue words, pronouns,
    /// adverbs, passives) for a long enough text; then the findings, each a word, a sentence,
    /// the starts of a run of sentences or the occurrences of a repeat. No grammar: that is
    /// LanguageTool's job in Spelling and Grammar. Heuristics, not parsing, so findings are
    /// suggestions to consider, and the lists can be adjusted.
    /// </summary>
    public static class StyleChecker
    {
        /// <summary>The kind's name, as the panel lists it.</summary>
        public static string Name(StyleKind kind) => kind switch
        {
            StyleKind.StickySentence => "Sticky sentences",
            StyleKind.Adverb => "Adverbs",
            StyleKind.Passive => "Passive voice",
            StyleKind.Intensifier => "Intensifiers",
            StyleKind.VagueWord => "Vague words",
            StyleKind.WordyPhrase => "Wordy phrases",
            StyleKind.HiddenVerb => "Hidden verbs",
            StyleKind.SentenceStarts => "Sentence starts",
            StyleKind.RepeatedWord => "Repeated words",
            StyleKind.RepeatedPhrase => "Repeated phrases",
            StyleKind.TellingWord => "Telling words",
            StyleKind.DialogueTag => "Dialogue tags",
            _ => kind.ToString(),
        };

        /// <summary>What the check looks for, for a tooltip.</summary>
        public static string Describe(StyleKind kind) => kind switch
        {
            StyleKind.StickySentence => "Sentences mostly of glue words (the, of, was, it…), which carry little meaning",
            StyleKind.Adverb => "Adverbs propping up a verb: a stronger verb may say it better (ran quickly → sprinted)",
            StyleKind.Passive => "A form of 'to be' and a past participle (was taken): who did it? The active is usually clearer",
            StyleKind.Intensifier => "very, really, extremely…: a stronger word on its own is often better (very tired → exhausted)",
            StyleKind.VagueWord => "Words that commit to nothing (could, some, good, various): a definite word or a figure is clearer",
            StyleKind.WordyPhrase => "Phrases with a shorter, plainer way to say them (in the near future → soon)",
            StyleKind.HiddenVerb => "A weak verb and a noun made from a stronger verb (make a decision → decide)",
            StyleKind.SentenceStarts => "Sentences close together that start the same way: the same word, a pronoun, or an -ing word",
            StyleKind.RepeatedWord => "The same word (in any form) again within a few lines",
            StyleKind.RepeatedPhrase => "The same phrase more than once in the text, allowing for different pronouns and word forms",
            StyleKind.TellingWord => "Fiction: felt, saw, knew… may tell the reader what to think rather than show it",
            StyleKind.DialogueTag => "Fiction: tags other than said and asked, an action used as a tag, said with an adverb",
            _ => "",
        };

        /// <summary>The kinds that apply to this kind of writing.</summary>
        public static IEnumerable<StyleKind> Kinds(StyleOptions options) =>
            Enum.GetValues(typeof(StyleKind)).Cast<StyleKind>()
                .Where(k => options?.Fiction == true || (k != StyleKind.TellingWord && k != StyleKind.DialogueTag));

        /************ Words and sentences ************/

        private sealed class Token
        {
            public int Start, Length, Sentence, Paragraph;
            public string Lower, Stem;
            public bool Glue, Capital, InDialogue, SentenceFirst;
            public int End => Start + Length;
        }

        private sealed class Sentence
        {
            public int First, Count; // tokens
            public int Start, End;   // characters, terminator included
        }

        /// <summary>A closing quote: the token after it, and the character before it (the speech's last).</summary>
        private struct QuoteClose { public int NextToken; public char Before; }

        private static bool IsWordChar(char c) => char.IsLetter(c) || c == '\'' || c == '’' || c == '-';
        private static bool IsParagraphBreak(char c) => c == '\n' || c == '\r' || c == '\v' || c == '\f' || c == (char)0x2028 || c == (char)0x2029;

        /// <summary>Checks <paramref name="length"/> characters of <paramref name="text"/> from <paramref name="start"/>.</summary>
        public static StyleReport Check(string text, int start, int length, StyleRules rules, StyleOptions options = null)
        {
            if (rules == null) throw new ArgumentNullException(nameof(rules));
            options ??= new StyleOptions();
            text ??= "";
            start = Math.Max(0, Math.Min(start, text.Length));
            int end = Math.Min(text.Length, start + Math.Max(0, length));
            var report = new StyleReport { Rules = rules, Start = start, Length = end - start };

            var tokens = new List<Token>();
            var sentences = new List<Sentence>();
            var closes = new List<QuoteClose>();
            Split(text, start, end, rules, tokens, sentences, closes);

            report.Words = tokens.Count;
            report.Sentences = sentences.Count;
            report.GlueWords = tokens.Count(t => t.Glue);
            report.Pronouns = tokens.Count(t => rules.PronounSet.Contains(t.Lower));
            report.SentencesStartingWithPronoun = sentences.Count(s => rules.PronounSet.Contains(tokens[s.First].Lower));

            var c = new Checker(text, rules, options, tokens, sentences, closes, report);
            c.Run();
            report.Findings = c.Findings.OrderBy(f => f.Start).ThenBy(f => f.Kind).ToList();
            return report;
        }

        /// <summary>Words (letters, apostrophes and hyphens, as Statistics counts them), sentences and dialogue.</summary>
        private static void Split(string text, int start, int end, StyleRules rules, List<Token> tokens, List<Sentence> sentences, List<QuoteClose> closes)
        {
            int paragraph = 0;
            bool inDouble = false, inSingle = false;
            Sentence current = null;

            void EndSentence(int at)
            {
                if (current == null) return;
                current.End = Math.Max(current.End, at);
                current.Count = tokens.Count - current.First;
                sentences.Add(current);
                current = null;
            }

            int i = start;
            while (i < end)
            {
                char ch = text[i];
                if (IsParagraphBreak(ch))
                {
                    EndSentence(tokens.Count > 0 ? tokens[tokens.Count - 1].End : i);
                    paragraph++;
                    inDouble = inSingle = false;
                    i++;
                    continue;
                }
                if (char.IsLetter(ch))
                {
                    int w = i;
                    while (i < end && IsWordChar(text[i])) i++;
                    int e = i;
                    while (e > w + 1 && (text[e - 1] == '\'' || text[e - 1] == '’' || text[e - 1] == '-')) e--; // a closing quote, not part of the word
                    i = e;
                    string word = text.Substring(w, e - w);
                    string lower = word.ToLowerInvariant();
                    bool first = current == null;
                    if (first) current = new Sentence { First = tokens.Count, Start = w };
                    tokens.Add(new Token
                    {
                        Start = w,
                        Length = e - w,
                        Lower = lower,
                        Stem = rules.Stem(lower),
                        Glue = rules.Glue.Contains(lower),
                        Capital = char.IsUpper(word[0]),
                        InDialogue = inDouble || inSingle,
                        Sentence = sentences.Count,
                        Paragraph = paragraph,
                        SentenceFirst = first,
                    });
                    current.End = e;
                    continue;
                }

                // Quotation marks: what is inside is dialogue (or quoted)
                bool before = i == start || char.IsWhiteSpace(text[i - 1]) || "([{—–".IndexOf(text[i - 1]) >= 0;
                switch (ch)
                {
                    case '“': inDouble = true; break;
                    case '”': if (inDouble) Close(); inDouble = false; break;
                    case '"': if (inDouble) Close(); inDouble = !inDouble; break;
                    case '‘': inSingle = true; break;
                    case '’': if (inSingle) { Close(); inSingle = false; } break;
                    case '\'':
                        if (inSingle && !before) { Close(); inSingle = false; }
                        else if (before) inSingle = true;
                        break;
                }

                if ((ch == '.' || ch == '!' || ch == '?' || ch == '…') && current != null && TextStatistics.EndsSentence(text, i, end)
                    && !SpeechCarriesOn(text, i, end))
                {
                    int stop = i + 1;
                    while (stop < end && ".!?…\"'”’)]".IndexOf(text[stop]) >= 0) stop++;
                    // The closing quotes after the stop belong to the sentence; deal with them as quotes
                    int j = i + 1;
                    for (; j < stop; j++)
                    {
                        char q = text[j];
                        if ((q == '”' || q == '"') && inDouble) { CloseAt(text[j - 1]); inDouble = false; }
                        else if ((q == '’' || q == '\'') && inSingle) { CloseAt(text[j - 1]); inSingle = false; }
                    }
                    EndSentence(stop);
                    i = stop;
                    continue;
                }
                i++;

                void Close() => CloseAt(i > start ? text[i - 1] : ' ');
            }
            EndSentence(tokens.Count > 0 ? tokens[tokens.Count - 1].End : end);

            void CloseAt(char last) => closes.Add(new QuoteClose { NextToken = tokens.Count, Before = last });
        }

        /// <summary>
        /// "Stop!" he cried: the speech's own stop, with the sentence carrying on in lower case
        /// after the quote, doesn't end the sentence.
        /// </summary>
        private static bool SpeechCarriesOn(string text, int i, int end)
        {
            int j = i + 1;
            bool quote = false;
            while (j < end && ".!?…\"'”’".IndexOf(text[j]) >= 0) { if ("\"'”’".IndexOf(text[j]) >= 0) quote = true; j++; }
            if (!quote) return false;
            while (j < end && (text[j] == ' ' || text[j] == '\t')) j++;
            return j < end && char.IsLower(text[j]);
        }

        /************ The checks ************/

        private sealed class Checker
        {
            private readonly string _text;
            private readonly StyleRules _r;
            private readonly StyleOptions _o;
            private readonly List<Token> _t;
            private readonly List<Sentence> _s;
            private readonly List<QuoteClose> _closes;
            private readonly StyleReport _report;
            public readonly List<StyleFinding> Findings = new List<StyleFinding>();

            public Checker(string text, StyleRules rules, StyleOptions options, List<Token> tokens, List<Sentence> sentences, List<QuoteClose> closes, StyleReport report)
            {
                _text = text; _r = rules; _o = options; _t = tokens; _s = sentences; _closes = closes; _report = report;
            }

            public void Run()
            {
                Sticky();
                Words();
                DialogueTags();
                SentenceStarts();
                var covered = RepeatedPhrases();
                RepeatedWords(covered);
            }

            /// <summary>Fiction: what is inside quotes is the character's voice, not checked.</summary>
            private bool Skip(Token t) => _o.Fiction && t.InDialogue;

            private string Slice(int start, int end) => _text.Substring(start, end - start);

            private void Add(StyleKind kind, IReadOnlyList<(int, int)> spans, string message, string suggestion = null, string key = null)
            {
                var (s, l) = spans[0];
                string text = Slice(s, s + l);
                Findings.Add(new StyleFinding
                {
                    Kind = kind,
                    Spans = spans,
                    Text = text,
                    Message = message,
                    Suggestion = suggestion,
                    Key = kind + ":" + (key ?? text.ToLowerInvariant()),
                });
            }

            private void Add(StyleKind kind, int startToken, int endToken, string message, string suggestion = null, string key = null) =>
                Add(kind, new[] { (_t[startToken].Start, _t[endToken].End - _t[startToken].Start) }, message, suggestion, key);

            /// <summary>The token after <paramref name="i"/> in the same sentence, or -1.</summary>
            private int Next(int i) => i + 1 < _t.Count && _t[i + 1].Sentence == _t[i].Sentence ? i + 1 : -1;
            private int Prev(int i) => i > 0 && _t[i - 1].Sentence == _t[i].Sentence ? i - 1 : -1;

            /// <summary>Punctuation (or a quote) between two tokens: they are in different phrases.</summary>
            private bool Break(int a, int b)
            {
                for (int k = _t[a].End; k < _t[b].Start; k++)
                    if (!char.IsWhiteSpace(_text[k])) return true;
                return false;
            }

            /// <summary>The longest phrase in <paramref name="index"/> starting at token <paramref name="i"/> (words in one sentence, no punctuation between): its length in words, or 0.</summary>
            private int Match(Dictionary<string, List<string[]>> index, int i)
            {
                if (!index.TryGetValue(_t[i].Lower, out var phrases)) return 0;
                foreach (string[] p in phrases)
                {
                    int k = i, n = 1;
                    for (; n < p.Length; n++)
                    {
                        int next = Next(k);
                        if (next < 0 || Break(k, next) || _t[next].Lower != p[n]) break;
                        k = next;
                    }
                    if (n == p.Length) return p.Length;
                }
                return 0;
            }

            private string Phrase(int i, int n) => string.Join(" ", Enumerable.Range(i, n).Select(k => _t[k].Lower));

            /// <summary>A replacement in the case of the words replaced (a capital at the start of a sentence).</summary>
            private static string MatchCase(string replacement, string original) =>
                replacement.Length > 0 && original.Length > 0 && char.IsUpper(original[0])
                    ? char.ToUpper(replacement[0]) + replacement.Substring(1) : replacement;

            /************ Sticky sentences ************/

            private void Sticky()
            {
                StyleRules.StickyRules rule = _r.Sticky;
                foreach (Sentence s in _s)
                {
                    if (s.Count < rule.MinimumWords) continue;
                    if (Skip(_t[s.First]) && Skip(_t[s.First + s.Count - 1])) continue; // all speech
                    int glue = 0;
                    for (int k = s.First; k < s.First + s.Count; k++) if (_t[k].Glue) glue++;
                    double percent = 100.0 * glue / s.Count;
                    if (percent < rule.StickyPercent) continue;
                    bool very = percent >= rule.VeryStickyPercent;
                    _report.StickySentences++;
                    if (very) _report.VeryStickySentences++;
                    Add(StyleKind.StickySentence, new[] { (s.Start, s.End - s.Start) },
                        $"{(very ? "Very sticky" : "Sticky")} sentence: {percent:0}% of its {s.Count} words are glue words (the, of, was, it…). " +
                        "Fewer, more specific words make it easier to read.",
                        key: Slice(s.Start, s.End).ToLowerInvariant());
                }
            }

            /************ Word by word: adverbs, passive, intensifiers, vague and telling words, wordy phrases, hidden verbs ************/

            private void Words()
            {
                var claimed = new HashSet<int>(); // tokens already an intensifier (or a dialogue tag's adverb): not adverbs too
                var passiveSentences = new HashSet<int>();
                int wordyUntil = -1;
                for (int i = 0; i < _t.Count; i++)
                {
                    Token t = _t[i];
                    if (Skip(t)) continue;

                    // Wordy phrases
                    if (i > wordyUntil)
                    {
                        int n = Match(_r.WordyIndex, i);
                        if (n > 0)
                        {
                            string phrase = Phrase(i, n);
                            string plain = _r.WordyReplacements.TryGetValue(phrase, out string p) ? p : null;
                            string original = Slice(t.Start, _t[i + n - 1].End);
                            Add(StyleKind.WordyPhrase, i, i + n - 1,
                                plain == null ? "A wordy phrase." : plain.Length == 0 ? $"'{original}' can usually be left out." : $"'{original}' can be put more simply: '{plain}'.",
                                plain == null ? null : MatchCase(plain, original), phrase);
                            wordyUntil = i + n - 1;
                        }
                    }

                    // Intensifiers ("very tired" → "exhausted")
                    int m = Match(_r.IntensifierIndex, i);
                    if (m > 0)
                    {
                        int last = i + m - 1;
                        int next = Next(last);
                        string very = next >= 0 && !Break(last, next) ? Phrase(i, m) + " " + _t[next].Lower : null;
                        if (very != null && _r.VeryReplacements.TryGetValue(very, out string strong))
                        {
                            string original = Slice(t.Start, _t[next].End);
                            Add(StyleKind.Intensifier, i, next, $"'{original}': one stronger word says it better: '{strong}'.", MatchCase(strong, original), very);
                        }
                        else
                            Add(StyleKind.Intensifier, i, last, $"'{Slice(t.Start, _t[last].End)}' adds little: a stronger word on its own, or nothing, is often better.", null, Phrase(i, m));
                        for (int k = i; k <= last; k++) claimed.Add(k);
                    }

                    // Vague words
                    int v = Match(_r.VagueIndex, i);
                    if (v > 0)
                    {
                        Add(StyleKind.VagueWord, i, i + v - 1, $"'{Slice(t.Start, _t[i + v - 1].End)}' is vague: can you be definite, or give a figure?", null, Phrase(i, v));
                        for (int k = i; k < i + v; k++) claimed.Add(k); // basically, fairly: not adverbs as well
                    }

                    // Telling words (fiction, outside dialogue)
                    if (_o.Fiction && !t.InDialogue)
                    {
                        int tw = Match(_r.TellingIndex, i);
                        if (tw > 0)
                            Add(StyleKind.TellingWord, i, i + tw - 1, $"'{Slice(t.Start, _t[i + tw - 1].End)}' tells the reader what was perceived or felt: could you show it instead?", null, Phrase(i, tw));
                    }

                    // Hidden verbs: weak verb, perhaps a determiner and one more word, a noun made from a verb
                    if (_r.WeakVerbSet.Contains(t.Lower))
                    {
                        int k = i, between = 0, other = 0;
                        while ((k = Next(k)) >= 0 && between <= 2 && !Break(k - 1, k))
                        {
                            string w = _t[k].Lower;
                            if (_r.NounVerbs.TryGetValue(w, out string verb) || (w.EndsWith("s") && _r.NounVerbs.TryGetValue(w.Substring(0, w.Length - 1), out verb)))
                            {
                                Add(StyleKind.HiddenVerb, i, k, $"'{Slice(t.Start, _t[k].End)}' hides a verb: '{verb}' (in the right form) is shorter and stronger.", null, t.Lower + " " + w);
                                break;
                            }
                            between++;
                            if (!_r.DeterminerSet.Contains(w) && !_r.ArticleSet.Contains(w) && ++other > 1) break;
                        }
                    }

                    // Passive: be, perhaps not / an adverb, a past participle
                    if (_r.BeSet.Contains(t.Lower))
                    {
                        int k = Next(i), skipped = 0;
                        while (k >= 0 && skipped < 2 && (_r.BetweenSet.Contains(_t[k].Lower) || IsLyAdverb(k)) && !_r.BeSet.Contains(_t[k].Lower))
                        { k = Next(k); skipped++; }
                        if (k >= 0 && IsParticiple(_t[k].Lower))
                        {
                            Add(StyleKind.Passive, i, k, $"Possibly passive: '{Slice(t.Start, _t[k].End)}'. Who or what did it? The active voice is usually clearer and shorter.", null, Slice(t.Start, _t[k].End).ToLowerInvariant());
                            passiveSentences.Add(t.Sentence);
                        }
                    }
                }
                _report.PassiveSentences = passiveSentences.Count;

                // Adverbs (after intensifiers, which claim their own)
                for (int i = 0; i < _t.Count; i++)
                {
                    Token t = _t[i];
                    if (Skip(t) || claimed.Contains(i) || !IsAdverb(i)) continue;
                    _report.Adverbs++;
                    int p = Prev(i), n = Next(i);
                    bool afterSpeech = p >= 0 && IsSpeechVerb(_t[p].Lower), beforeSpeech = n >= 0 && IsSpeechVerb(_t[n].Lower);
                    if (_o.Fiction && (afterSpeech || beforeSpeech))
                    {
                        int a = afterSpeech ? p : i, b = afterSpeech ? i : n;
                        Add(StyleKind.DialogueTag, a, b, $"'{Slice(_t[a].Start, _t[b].End)}': an adverb in a dialogue tag. Let the words spoken (or an action) show how they were said.", null, "adverb:" + t.Lower);
                        continue;
                    }
                    Add(StyleKind.Adverb, i, i, $"'{Slice(t.Start, t.End)}': an adverb. Is there a stronger verb that says it on its own?", null, t.Lower);
                }
            }

            private bool IsSpeechVerb(string w) => _r.SpeechSet.Contains(w) || _r.AlternativeSet.Contains(w);

            private bool IsLyAdverb(int i)
            {
                Token t = _t[i];
                string suffix = _r.Adverbs.Suffix;
                if (string.IsNullOrEmpty(suffix) || t.Lower.Length < _r.Adverbs.MinimumLength || !t.Lower.EndsWith(suffix, StringComparison.Ordinal)) return false;
                if (_r.NotAdverbSet.Contains(t.Lower) || t.Lower.Contains("-")) return false;
                if (t.Capital && !t.SentenceFirst) return false; // a name: Emily, Kelly
                return !HasOtherForms(t.Lower);
            }

            private readonly Dictionary<string, bool> _otherForms = new Dictionary<string, bool>(StringComparer.Ordinal);

            /// <summary>Whether the dictionary knows a form of the word an adverb doesn't have (sullying, bellies, lovelier).</summary>
            private bool HasOtherForms(string lower)
            {
                if (_o.IsWord == null || _r.Adverbs.NotIfForms.Count == 0) return false;
                if (_otherForms.TryGetValue(lower, out bool known)) return known;
                bool found = false;
                foreach (string rule in _r.Adverbs.NotIfForms)
                {
                    int gt = rule.IndexOf('>');
                    if (gt < 0) continue;
                    string drop = rule.Substring(0, gt), add = rule.Substring(gt + 1);
                    if (!lower.EndsWith(drop, StringComparison.Ordinal)) continue;
                    if (_o.IsWord(lower.Substring(0, lower.Length - drop.Length) + add)) { found = true; break; }
                }
                _otherForms[lower] = found;
                return found;
            }

            /// <summary>An adverb: an -ly one, or a flat one (fast, quick) where an adverb can be.</summary>
            private bool IsAdverb(int i)
            {
                if (IsLyAdverb(i)) return true;
                if (!_r.FlatAdverbSet.Contains(_t[i].Lower)) return false;
                // At the end of its phrase: nothing after in the sentence, punctuation, or a preposition / conjunction
                int n = Next(i);
                if (n >= 0 && !Break(i, n) && !_r.FollowerSet.Contains(_t[n].Lower)) return false;
                if (n >= 0 && !Break(i, n) && _r.PrepositionSet.Contains(_t[i].Lower + " " + _t[n].Lower)) return false; // close to the edge
                // After a verb: look past "too", "so", "very"…; not after a linking verb ("was quick") or a determiner ("the hard part")
                int p = Prev(i);
                while (p >= 0 && _r.ModifierSet.Contains(_t[p].Lower)) p = Prev(p);
                if (p < 0) return false;
                for (int k = p; k < i; k++) if (Break(k, k + 1)) return false;
                string w = _t[p].Lower;
                if (_r.LinkingSet.Contains(w) || _r.DeterminerSet.Contains(w) || _r.ArticleSet.Contains(w) || _r.PronounSet.Contains(w)) return false;
                return true;
            }

            private bool IsParticiple(string w)
            {
                if (_r.NotParticipleSet.Contains(w)) return false;
                if (_r.IrregularSet.Contains(w)) return true;
                if (w.Length < 4) return false;
                foreach (string e in _r.Passive.ParticipleEndings)
                    if (w.EndsWith(e, StringComparison.Ordinal)) return true;
                return false;
            }

            /************ Dialogue tags (fiction) ************/

            private void DialogueTags()
            {
                if (!_o.Fiction) return;
                foreach (QuoteClose q in _closes)
                {
                    int k = q.NextToken;
                    if (k >= _t.Count || _t[k].InDialogue) continue;
                    // A tag carries on the speech's sentence ("…," he said); after a full stop ("…." He smiled.) an action is right
                    if (k == 0 || _t[k].Sentence != _t[k - 1].Sentence) continue;
                    int k2 = k + 1 < _t.Count && _t[k + 1].Paragraph == _t[k].Paragraph ? k + 1 : -1;
                    if (k2 < 0) continue;
                    bool Speaker(Token t) => _r.PronounSet.Contains(t.Lower) || t.Capital;
                    int verb;
                    if (Speaker(_t[k]) && !Break(k, k2)) verb = k2;               // "…," he barked
                    else if (Speaker(_t[k2]) && !Break(k, k2)) verb = k;          // "…," barked John
                    else continue;
                    string w = _t[verb].Lower;
                    int a = Math.Min(k, verb), b = Math.Max(k, verb);
                    string tag = Slice(_t[a].Start, _t[b].End);
                    if (_r.AlternativeSet.Contains(w))
                        Add(StyleKind.DialogueTag, a, b,
                            $"'{tag}': said and asked go unnoticed; other verbs draw the eye from what was said" +
                            (q.Before == ',' ? ", and an action (smiled, nodded) can't speak: make it a sentence of its own." : "."), null, "tag:" + w);
                    else if (q.Before == ',' && !_r.SpeechSet.Contains(w) && _r.Passive.ParticipleEndings.Any(e => w.EndsWith(e, StringComparison.Ordinal)))
                        Add(StyleKind.DialogueTag, a, b,
                            $"'{tag}' after a comma reads as a dialogue tag, but it's an action: end the speech with a full stop and make it a sentence of its own, or use said.", null, "tag:" + w);
                }
            }

            /************ Sentence starts ************/

            private void SentenceStarts()
            {
                StyleRules.SentenceStartRules rules = _r.SentenceStarts;
                var firsts = _s.Select(s => _t[s.First]).ToList();
                bool Usable(Token t) => !Skip(t);

                // The same word
                var sameWord = Runs(firsts.Select(t => Usable(t) ? t.Lower : null).ToList(), rules.SameWord);
                var covered = new HashSet<int>();
                foreach (var (key, run) in sameWord)
                {
                    foreach (int s in run) covered.Add(s);
                    AddStarts(run, $"{run.Count} sentences close together start with '{Word(run[0])}'. Vary the openings.", "word:" + key);
                }

                // -ing words (Walking…, Turning…)
                string ing = rules.IngEnding;
                if (!string.IsNullOrEmpty(ing))
                {
                    bool IsIng(Token t) => t.Lower.EndsWith(ing, StringComparison.Ordinal) && t.Lower.Length > ing.Length + 2 && !_r.NotIngSet.Contains(t.Lower) && !_r.Glue.Contains(t.Lower);
                    foreach (var (_, run) in Runs(firsts.Select(t => Usable(t) && IsIng(t) ? "ing" : null).ToList(), rules.IngWord))
                        if (!run.All(covered.Contains))
                            AddStarts(run, $"{run.Count} sentences close together start with an -{ing} word ({string.Join(", ", run.Select(Word).Distinct())}). Such openings stand out when repeated.", "ing");
                }

                // Pronouns (he, she, they… as one)
                foreach (var (_, run) in Runs(firsts.Select(t => Usable(t) && _r.PronounSet.Contains(t.Lower) ? "pronoun" : null).ToList(), rules.Pronoun))
                    if (!run.All(covered.Contains))
                        AddStarts(run, $"{run.Count} sentences close together start with a pronoun ({string.Join(", ", run.Select(Word).Distinct())}). Vary the openings, or join some sentences.", "pronoun");

                string Word(int sentence) => Slice(_t[_s[sentence].First].Start, _t[_s[sentence].First].End);
            }

            private void AddStarts(List<int> run, string message, string key) =>
                Add(StyleKind.SentenceStarts, run.Select(s => (_t[_s[s].First].Start, _t[_s[s].First].Length)).ToList(), message, null, key);

            /// <summary>
            /// Runs of sentences with the same key: wherever <c>Count</c> of <c>Window</c>
            /// sentences in a row share it. Overlapping windows join into one run.
            /// </summary>
            private static List<(string Key, List<int> Run)> Runs(List<string> keys, StyleRules.RunRule rule)
            {
                var result = new List<(string, List<int>)>();
                int count = Math.Max(2, rule.Count), window = Math.Max(count, rule.Window);
                foreach (var group in keys.Select((k, i) => (k, i)).Where(x => x.k != null).GroupBy(x => x.k))
                {
                    List<int> at = group.Select(x => x.i).ToList();
                    var flagged = new SortedSet<int>();
                    for (int a = 0; a + count - 1 < at.Count; a++)
                        if (at[a + count - 1] - at[a] < window)
                            for (int b = a; b < a + count; b++) flagged.Add(at[b]);
                    List<int> run = null;
                    int lastIndex = int.MinValue;
                    foreach (int s in flagged)
                    {
                        if (run == null || s - lastIndex >= window) { run = new List<int>(); result.Add((group.Key, run)); }
                        run.Add(s);
                        lastIndex = s;
                    }
                }
                return result;
            }

            /************ Repetition ************/

            private string Norm(Token t) =>
                _r.PronounSet.Contains(t.Lower) ? "\u0001p" : _r.ArticleSet.Contains(t.Lower) ? "\u0001d" : t.Stem;

            private bool Content(Token t) => !t.Glue && !_r.PronounSet.Contains(t.Lower) && !_r.ArticleSet.Contains(t.Lower);

            /// <summary>
            /// The same phrase more than once, allowing for different pronouns, articles and word
            /// forms ("Before he knew it" ~ "before she knew it"). Longest phrases first; a phrase
            /// needs a word that isn't a glue word, unless it opens its sentences. Returns the
            /// tokens covered, so the words in them aren't reported again as repeated words.
            /// </summary>
            private HashSet<int> RepeatedPhrases()
            {
                var covered = new HashSet<int>();
                StyleRules.RepetitionRules rule = _r.Repetition;
                int min = Math.Max(2, rule.PhraseMinWords), max = Math.Max(min, rule.PhraseMaxWords);
                string[] norms = _t.Select(Norm).ToArray();
                for (int n = max; n >= min; n--)
                {
                    var at = new Dictionary<string, List<int>>(StringComparer.Ordinal);
                    var order = new List<string>();
                    for (int i = 0; i + n <= _t.Count; i++)
                    {
                        Token first = _t[i];
                        if (Skip(first) || _t[i + n - 1].Sentence != first.Sentence) continue;
                        bool breaks = false, content = false;
                        for (int k = i; k < i + n; k++)
                        {
                            if (k > i && Break(k - 1, k)) { breaks = true; break; }
                            if (Content(_t[k])) content = true;
                        }
                        if (breaks) continue;
                        bool opening = n >= 4 && first.SentenceFirst;
                        if (!content && !opening) continue;
                        // A phrase ends on a word that means something ("at the end", not "at the end of the")
                        Token lastWord = _t[i + n - 1];
                        if (_r.ArticleSet.Contains(lastWord.Lower) || (lastWord.Glue && !opening)) continue;
                        string key = string.Join(" ", norms, i, n);
                        if (!at.TryGetValue(key, out var list)) { at[key] = list = new List<int>(); order.Add(key); }
                        list.Add(i);
                    }
                    foreach (string key in order)
                    {
                        List<int> starts = at[key];
                        if (starts.Count < 2) continue;
                        var kept = new List<int>();
                        foreach (int s in starts)
                        {
                            if (Enumerable.Range(s, n).Any(covered.Contains)) continue;
                            if (kept.Count > 0 && s < kept[kept.Count - 1] + n) continue; // overlaps the last
                            kept.Add(s);
                        }
                        if (kept.Count < 2) continue;
                        foreach (int s in kept) for (int k = s; k < s + n; k++) covered.Add(k);
                        var spans = kept.Select(s => (_t[s].Start, _t[s + n - 1].End - _t[s].Start)).ToList();
                        string text = Slice(spans[0].Item1, spans[0].Item1 + spans[0].Item2);
                        Add(StyleKind.RepeatedPhrase, spans, $"'{text}' (or something like it) appears {kept.Count} times. Is the repetition meant?", null, key);
                    }
                }
                return covered;
            }

            /// <summary>The same word, in any form, again within the rules' number of words (names and glue words aside).</summary>
            private void RepeatedWords(HashSet<int> covered)
            {
                StyleRules.RepetitionRules rule = _r.Repetition;
                var last = new Dictionary<string, int>(StringComparer.Ordinal);      // stem → its last token
                var open = new Dictionary<string, List<int>>(StringComparer.Ordinal); // stem → the tokens of its finding so far
                var findings = new List<List<int>>();
                for (int i = 0; i < _t.Count; i++)
                {
                    Token t = _t[i];
                    if (t.Glue || Skip(t) || t.Lower.Length < rule.MinimumWordLength || _r.RepetitionIgnoreSet.Contains(t.Lower)
                        || _r.PronounSet.Contains(t.Lower) || (t.Capital && !t.SentenceFirst) || covered.Contains(i))
                        continue;
                    if (last.TryGetValue(t.Stem, out int prev) && i - prev <= rule.CloseWords)
                    {
                        if (open.TryGetValue(t.Stem, out var run) && run[run.Count - 1] == prev) run.Add(i);
                        else { run = new List<int> { prev, i }; open[t.Stem] = run; findings.Add(run); }
                    }
                    last[t.Stem] = i;
                }
                foreach (List<int> run in findings)
                {
                    var spans = run.Select(k => (_t[k].Start, _t[k].Length)).ToList();
                    string words = string.Join(", ", run.Select(k => Slice(_t[k].Start, _t[k].End)).Distinct(StringComparer.OrdinalIgnoreCase));
                    Add(StyleKind.RepeatedWord, spans, $"'{words}': {run.Count} times within a few lines. A different word, or a pronoun, may read better.", null, _t[run[0]].Stem);
                }
            }
        }
    }
}
