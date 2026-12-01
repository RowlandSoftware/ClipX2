using System;
using System.Collections.Generic;
using System.Linq;

namespace ClipX2.TextEngine.Synonyms
{
    /// <summary>A word or phrase offered for the word looked up, in the same form where it could be made.</summary>
    public sealed class Synonym
    {
        public Synonym(string text, string baseText, TermRelation relation, bool inForm)
        {
            Text = text; BaseText = baseText; Relation = relation; InForm = inForm;
        }
        /// <summary>As it would go into the text (knotted for tied); the base form if that couldn't be made.</summary>
        public string Text { get; }
        /// <summary>As the thesaurus has it (knot).</summary>
        public string BaseText { get; }
        public TermRelation Relation { get; }
        /// <summary>Whether <see cref="Text"/> is in the word's form (false: only the base form could be given).</summary>
        public bool InForm { get; }
        public override string ToString() => Text;
    }

    /// <summary>One meaning of the word, with what it offers.</summary>
    public sealed class SynonymGroup
    {
        public SynonymGroup(ThesaurusMeaning meaning, WordFormKind form, IReadOnlyList<Synonym> synonyms, bool narrower = false)
        {
            Meaning = meaning; Form = form; Synonyms = synonyms; IsNarrower = narrower;
        }

        /// <summary>Not a meaning but the narrower, more exact words for the word as this part of speech (smile: grin, beam).</summary>
        public bool IsNarrower { get; }
        public ThesaurusMeaning Meaning { get; }
        /// <summary>The form of the word looked up, compared with <see cref="ThesaurusMeaning.Headword"/>.</summary>
        public WordFormKind Form { get; }
        public IReadOnlyList<Synonym> Synonyms { get; }

        /// <summary>"verb: tie (past)", for a heading.</summary>
        public string Describe()
        {
            string pos = Meaning.PartOfSpeech switch
            {
                "adj" => "adjective",
                "adv" => "adverb",
                "" => "",
                string p => p,
            };
            string form = Form switch
            {
                WordFormKind.Plural => Meaning.PartOfSpeech == "noun" ? " (plural)" : " (-s form)",
                WordFormKind.Past => " (past)",
                WordFormKind.Participle => " (past participle)",
                WordFormKind.PastOrParticiple => " (past)",
                WordFormKind.Ing => " (-ing form)",
                WordFormKind.Comparative => " (comparative)",
                WordFormKind.Superlative => " (superlative)",
                _ => "",
            };
            return (pos.Length > 0 ? pos + ": " : "") + Meaning.Headword + form + (IsNarrower ? ", more exact" : "");
        }
    }

    /// <summary>
    /// Looks a word up in the thesaurus in whatever form it is in (tied: tied itself, and tie as a
    /// verb) and gives the terms in the same form (knotted, bound, fastened), using
    /// <see cref="Inflections"/>. For the Thesaurus tool and Style Advice's repeated words.
    /// </summary>
    public sealed class SynonymFinder
    {
        private readonly Thesaurus _thesaurus;
        private readonly Inflections _forms;

        /// <summary>Words after which an -ed form is a past participle (has tied, was tied), not a past tense.</summary>
        private static readonly HashSet<string> ParticipleAfter = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "have", "has", "had", "having", "be", "is", "am", "are", "was", "were", "been", "being", "get", "got", "gets", "getting",
            "'ve", "’ve", "not", "never", "just", "already", "often",
        };

        public SynonymFinder(Thesaurus thesaurus, Inflections forms)
        {
            _thesaurus = thesaurus ?? throw new ArgumentNullException(nameof(thesaurus));
            _forms = forms ?? Inflections.Empty();
        }

        public Thesaurus Thesaurus => _thesaurus;

        /// <summary>The most narrower words listed for a word (move has hundreds): the commonest, if <see cref="Commonness"/> is set.</summary>
        public const int MaxNarrower = 60;

        /// <summary>A word with this many meanings or fewer counts as specific (stroll); more, many-sided (make: 49).</summary>
        private const int SpecificMeanings = 5;

        /// <summary>
        /// How common a word is (higher: commoner; 0 if not known), for putting the commonest
        /// narrower words first (walk: march, stroll before ambulate); null: alphabetical.
        /// </summary>
        public Func<string, double> Commonness { get; set; }
        public Inflections Forms => _forms;

        /// <summary>Whether the thesaurus has the word or phrase in any form (looked up: look up; slave's: slave).</summary>
        public bool Knows(string word)
        {
            if (string.IsNullOrWhiteSpace(word)) return false;
            string w = word.Trim();
            if (_forms.SplitPossessive(w, out string stem, out _)) w = stem;
            return _forms.BaseForms(w.ToLowerInvariant()).Any(f => _thesaurus.Contains(f.Base));
        }

        /// <summary>
        /// The meanings of the word, each with its terms in the word's form. <paramref name="previousWord"/>
        /// (the word before it in the text, if known) tells a past participle from a past tense.
        /// </summary>
        public IReadOnlyList<SynonymGroup> Look(string word, string previousWord = null)
        {
            // A possessive (slave's): the word looked up as a noun, and 's put back on each term
            if (word != null && _forms.SplitPossessive(word.Trim(), out string stem, out string ending))
                return LookPlain(stem, previousWord)
                    .Where(g => g.Meaning.PartOfSpeech == "noun" || g.Meaning.PartOfSpeech == "")
                    .Select(g => new SynonymGroup(g.Meaning, g.Form, g.Synonyms
                        .Select(s => new Synonym(Inflections.AddPossessive(s.Text, ending), s.BaseText, s.Relation, s.InForm)).ToList()))
                    .ToList();
            return LookPlain(word, previousWord);
        }

        private List<SynonymGroup> LookPlain(string word, string previousWord)
        {
            var groups = new List<SynonymGroup>();
            if (string.IsNullOrWhiteSpace(word)) return groups;
            string lower = word.Trim().ToLowerInvariant();
            bool participle = previousWord != null && ParticipleAfter.Contains(previousWord.Trim());
            var done = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (lemma, kind) in _forms.BaseForms(lower))
            {
                if (!_thesaurus.Contains(lemma) || !done.Add(lemma + "|" + kind)) continue;
                WordFormKind form = kind == WordFormKind.PastOrParticiple && participle ? WordFormKind.Participle : kind;
                foreach (ThesaurusMeaning meaning in _thesaurus.Lookup(lemma))
                {
                    if (!Fits(meaning.PartOfSpeech, form)) continue;
                    var synonyms = new List<Synonym>();
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { lower, lemma };
                    foreach (ThesaurusTerm term in meaning.Terms)
                    {
                        string text = form == WordFormKind.Base ? term.Text : _forms.Inflect(term.Text, form, meaning.PartOfSpeech);
                        bool inForm = text != null;
                        text = Inflections.MatchCase(word.Trim(), text ?? term.Text);
                        if (seen.Add(text)) synonyms.Add(new Synonym(text, term.Text, term.Relation, inForm));
                    }
                    if (synonyms.Count > 0) groups.Add(new SynonymGroup(meaning, form, synonyms));
                }
                // Narrower, more exact words (smile: grin, beam, smirk), for each part of speech it has here
                foreach (string pos in _thesaurus.Lookup(lemma).Select(m => m.PartOfSpeech).Where(p => Fits(p, form)).Distinct())
                {
                    var narrower = new List<Synonym>();
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { lower, lemma };
                    IEnumerable<string> terms = _thesaurus.Narrower(lemma, pos);
                    Func<string, double> commonness = Commonness;
                    // Specific words first (stroll, stride: few meanings), not the many-sided ones WordNet
                    // also files here in some odd sense (make, come); the commoner first among them
                    terms = terms.OrderBy(t => _thesaurus.MeaningCount(t) <= SpecificMeanings ? 0 : 1)
                        .ThenByDescending(t => commonness != null && t.IndexOf(' ') < 0 ? commonness(t) : 0); // stable: alphabetical among equals
                    foreach (string term in terms.Take(MaxNarrower))
                    {
                        string text = form == WordFormKind.Base ? term : _forms.Inflect(term, form, pos);
                        bool inForm = text != null;
                        text = Inflections.MatchCase(word.Trim(), text ?? term);
                        if (inForm && seen.Add(text)) narrower.Add(new Synonym(text, term, TermRelation.Narrower, true)); // obscure ones that can't be put in the form: left out
                    }
                    if (narrower.Count > 0)
                        groups.Add(new SynonymGroup(new ThesaurusMeaning(lemma, pos, narrower.Select(n => new ThesaurusTerm(n.BaseText, TermRelation.Narrower)).ToList()), form, narrower, narrower: true));
                }
            }
            return groups;
        }

        /// <summary>Whether a meaning with this part of speech can have the word in this form (tied as a verb, not a noun).</summary>
        private static bool Fits(string pos, WordFormKind form)
        {
            switch (form)
            {
                case WordFormKind.Base: return true;
                case WordFormKind.Plural: return pos == "noun" || pos == "verb" || pos == "";
                case WordFormKind.Comparative:
                case WordFormKind.Superlative: return pos == "adj" || pos == "adv" || pos == "";
                default: return pos == "verb" || pos == "";
            }
        }

        /// <summary>
        /// Words to put in place of the word, for a quick choice (Style Advice): in the word's form;
        /// synonyms and similar words, none broader or opposite, nor phrases with the word itself
        /// (tied up for tied). Taken a meaning at a time, the first of each meaning, then the second
        /// and so on, so the commonest meanings all have a say. <paramref name="maxMeanings"/> takes
        /// only the commonest meanings (they come first); <paramref name="keep"/>, if given, says
        /// which words are wanted (common ones, say).
        /// </summary>
        public IReadOnlyList<string> Suggest(string word, string previousWord = null, int max = 12, bool broaderIfFew = true, int maxMeanings = int.MaxValue, Func<string, bool> keep = null)
        {
            var groups = Look(word, previousWord).Take(maxMeanings).ToList(); // the commonest meanings come first
            var own = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { word.Trim() };
            foreach (var g in groups) own.Add(g.Meaning.Headword);
            bool Wanted(Synonym s) =>
                s.InForm && (keep == null || keep(s.Text)) && (s.Relation == TermRelation.Synonym || s.Relation == TermRelation.Similar)
                && !s.Text.Split(' ', '-').Any(own.Contains) && !s.BaseText.Split(' ', '-').Any(own.Contains);
            var lists = groups
                .Select(g => g.Synonyms.Where(s => Wanted(s) && s.Relation == TermRelation.Synonym)
                    .Concat(g.Synonyms.Where(s => Wanted(s) && s.Relation == TermRelation.Similar)).ToList())
                .Where(l => l.Count > 0).ToList();
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Take(List<List<Synonym>> from, int upTo)
            {
                for (int round = 0; result.Count < upTo && from.Any(l => round < l.Count); round++)
                    foreach (var list in from)
                        if (round < list.Count && result.Count < upTo && seen.Add(list[round].Text)) result.Add(list[round].Text);
            }
            Take(lists, max);
            // Then more exact words (smiled: grinned, beamed), from the narrower groups
            if (result.Count < max)
                Take(groups.Where(g => g.IsNarrower)
                    .Select(g => g.Synonyms.Where(s => s.InForm && (keep == null || keep(s.Text)) && !s.BaseText.Split(' ', '-').Any(own.Contains)).ToList())
                    .Where(l => l.Count > 0).ToList(), max);
            // Few true synonyms (walked): broader words too, a few
            if (broaderIfFew && result.Count < 4)
                Take(groups.Select(g => g.Synonyms.Where(s => s.InForm && s.Relation == TermRelation.Broader
                    && !s.BaseText.Split(' ', '-').Any(own.Contains)).ToList()).Where(l => l.Count > 0).ToList(), Math.Min(max, 6));
            return result;
        }
    }
}
