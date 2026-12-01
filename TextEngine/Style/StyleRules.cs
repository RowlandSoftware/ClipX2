using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ClipX2.TextEngine.Style
{
    /// <summary>
    /// One language's word lists and limits for Style Advice (<see cref="StyleChecker"/>), read
    /// from a JSON file (Dictionaries\en.style.json for English). The checks are the same in every
    /// language; what counts as a glue word, an adverb or a passive comes from the file, so
    /// another language needs only a file of its own. Lists are matched in lower case.
    /// </summary>
    public sealed class StyleRules
    {
        public string Language { get; set; } = "";
        public int MinimumWords { get; set; } = 300;
        public int MinimumSentences { get; set; } = 15;
        public TargetRules Targets { get; set; } = new TargetRules();
        public StickyRules Sticky { get; set; } = new StickyRules();
        public List<string> GlueWords { get; set; } = new List<string>();
        public List<string> Pronouns { get; set; } = new List<string>();
        public List<string> Articles { get; set; } = new List<string>();
        public AdverbRules Adverbs { get; set; } = new AdverbRules();
        public PassiveRules Passive { get; set; } = new PassiveRules();
        public List<string> VagueWords { get; set; } = new List<string>();
        /// <summary>Vague words for which other words from the thesaurus are offered (nice, good, stuff).</summary>
        public List<string> VagueWithSynonyms { get; set; } = new List<string>();
        public List<string> Intensifiers { get; set; } = new List<string>();
        public Dictionary<string, string> IntensifierReplacements { get; set; } = new Dictionary<string, string>();
        public List<string> TellingWords { get; set; } = new List<string>();
        public Dictionary<string, string> WordyPhrases { get; set; } = new Dictionary<string, string>();
        public HiddenVerbRules HiddenVerbs { get; set; } = new HiddenVerbRules();
        public List<string> SpeechVerbs { get; set; } = new List<string>();
        public List<string> SaidAlternatives { get; set; } = new List<string>();
        public List<string> RepetitionIgnore { get; set; } = new List<string>();
        public RepetitionRules Repetition { get; set; } = new RepetitionRules();
        public SentenceStartRules SentenceStarts { get; set; } = new SentenceStartRules();
        public StemmingRules Stemming { get; set; } = new StemmingRules();

        public sealed class TargetRules
        {
            public double GlueMaxPercent { get; set; } = 40;
            /// <summary>Sticky sentences, of all sentences.</summary>
            public double StickyMaxPercent { get; set; } = 20;
            public double PronounMinPercent { get; set; } = 4;
            public double PronounMaxPercent { get; set; } = 15;
            public double InitialPronounMaxPercent { get; set; } = 30;
            public double AdverbMaxPercent { get; set; } = 3;
            public double PassiveMaxPercent { get; set; } = 10;
        }

        public sealed class StickyRules
        {
            public int MinimumWords { get; set; } = 10;
            public double StickyPercent { get; set; } = 45;
            public double VeryStickyPercent { get; set; } = 60;
        }

        public sealed class AdverbRules
        {
            public string Suffix { get; set; } = "";
            public int MinimumLength { get; set; } = 5;
            public List<string> NotAdverbs { get; set; } = new List<string>();
            /// <summary>
            /// Other forms that show a word with the suffix isn't an adverb, when the spelling
            /// dictionary knows them: "y>ying" (sully: sullying, a verb), "y>ies" (belly: bellies,
            /// a noun), "y>ier" (lovely: lovelier, an adjective). Before the "&gt;", what to take
            /// off the end; after it, what to put on.
            /// </summary>
            public List<string> NotIfForms { get; set; } = new List<string>();
            public List<string> FlatAdverbs { get; set; } = new List<string>();
            public List<string> LinkingVerbs { get; set; } = new List<string>();
            public List<string> Determiners { get; set; } = new List<string>();
            public List<string> Modifiers { get; set; } = new List<string>();
            public List<string> Followers { get; set; } = new List<string>();
            /// <summary>A flat adverb and the next word that make a preposition ("close to"): not an adverb.</summary>
            public List<string> Prepositions { get; set; } = new List<string>();
        }

        public sealed class PassiveRules
        {
            public List<string> BeForms { get; set; } = new List<string>();
            public List<string> Between { get; set; } = new List<string>();
            public List<string> ParticipleEndings { get; set; } = new List<string>();
            public List<string> IrregularParticiples { get; set; } = new List<string>();
            public List<string> NotParticiples { get; set; } = new List<string>();
        }

        public sealed class HiddenVerbRules
        {
            public List<string> WeakVerbs { get; set; } = new List<string>();
            public Dictionary<string, string> Nouns { get; set; } = new Dictionary<string, string>();
        }

        public sealed class RepetitionRules
        {
            public int CloseWords { get; set; } = 40;
            public int MinimumWordLength { get; set; } = 4;
            public int PhraseMinWords { get; set; } = 3;
            public int PhraseMaxWords { get; set; } = 6;
        }

        public sealed class RunRule
        {
            public int Count { get; set; } = 3;
            public int Window { get; set; } = 4;
        }

        public sealed class SentenceStartRules
        {
            public RunRule SameWord { get; set; } = new RunRule { Count = 3, Window = 4 };
            public RunRule IngWord { get; set; } = new RunRule { Count = 2, Window = 3 };
            public RunRule Pronoun { get; set; } = new RunRule { Count = 4, Window = 5 };
            public string IngEnding { get; set; } = "";
            public List<string> NotIngWords { get; set; } = new List<string>();
        }

        public sealed class StemmingRules
        {
            public int MinimumStem { get; set; } = 3;
            public List<List<string>> Endings { get; set; } = new List<List<string>>();
            public List<string> KeepEndings { get; set; } = new List<string>();
            public bool DropFinalE { get; set; }
            public bool Undouble { get; set; }
        }

        /************ Loading ************/

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        /// <summary>Reads rules from JSON text.</summary>
        public static StyleRules Parse(string json)
        {
            StyleRules rules = JsonSerializer.Deserialize<StyleRules>(json, JsonOptions) ?? new StyleRules();
            rules.Prepare();
            return rules;
        }

        /// <summary>Reads rules from a file.</summary>
        public static StyleRules Load(string path) => Parse(File.ReadAllText(path));

        /// <summary>The file name for a dictionary or language: en_GB → en_GB.style.json.</summary>
        public static string FileName(string language) => language + ".style.json";

        /// <summary>
        /// The rules file for a dictionary (en_GB), looked for in each folder in turn: the
        /// dictionary's own (en_GB.style.json), then its language's (en.style.json). Null if none.
        /// </summary>
        public static string Find(string dictionary, IEnumerable<string> folders)
        {
            if (string.IsNullOrEmpty(dictionary)) return null;
            string code = TextStatistics.LanguageCode(dictionary);
            var names = new List<string> { FileName(dictionary) };
            if (!string.Equals(code, dictionary, StringComparison.OrdinalIgnoreCase)) names.Add(FileName(code));
            foreach (string name in names)
                foreach (string folder in folders)
                {
                    string path = Path.Combine(folder, name);
                    if (File.Exists(path)) return path;
                }
            return null;
        }

        /************ Prepared lookups ************/

        internal HashSet<string> Glue, PronounSet, ArticleSet, NotAdverbSet, FlatAdverbSet, LinkingSet, DeterminerSet,
            ModifierSet, FollowerSet, PrepositionSet, BeSet, BetweenSet, IrregularSet, NotParticipleSet, WeakVerbSet, SpeechSet, AlternativeSet,
            RepetitionIgnoreSet, NotIngSet;

        /// <summary>Phrases by their first word (lists of words, longest first): vague words, intensifiers, telling words, wordy phrases.</summary>
        internal Dictionary<string, List<string[]>> VagueIndex, IntensifierIndex, TellingIndex, WordyIndex;

        internal Dictionary<string, string> NounVerbs, VeryReplacements, WordyReplacements;

        private static HashSet<string> Set(IEnumerable<string> words) =>
            new HashSet<string>((words ?? Enumerable.Empty<string>()).Select(w => w.ToLowerInvariant()), StringComparer.Ordinal);

        private static Dictionary<string, List<string[]>> Index(IEnumerable<string> phrases)
        {
            var index = new Dictionary<string, List<string[]>>(StringComparer.Ordinal);
            foreach (string p in phrases ?? Enumerable.Empty<string>())
            {
                string[] words = p.ToLowerInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                if (words.Length == 0) continue;
                if (!index.TryGetValue(words[0], out var list)) index[words[0]] = list = new List<string[]>();
                list.Add(words);
            }
            foreach (var list in index.Values) list.Sort((a, b) => b.Length.CompareTo(a.Length));
            return index;
        }

        private static Dictionary<string, string> Lower(Dictionary<string, string> d) =>
            (d ?? new Dictionary<string, string>()).GroupBy(kv => kv.Key.ToLowerInvariant())
                .ToDictionary(g => g.Key, g => g.First().Value ?? "", StringComparer.Ordinal);

        internal void Prepare()
        {
            Glue = Set(GlueWords);
            PronounSet = Set(Pronouns);
            ArticleSet = Set(Articles);
            NotAdverbSet = Set(Adverbs?.NotAdverbs);
            FlatAdverbSet = Set(Adverbs?.FlatAdverbs);
            LinkingSet = Set(Adverbs?.LinkingVerbs);
            DeterminerSet = Set(Adverbs?.Determiners);
            ModifierSet = Set(Adverbs?.Modifiers);
            FollowerSet = Set(Adverbs?.Followers);
            PrepositionSet = Set(Adverbs?.Prepositions);
            BeSet = Set(Passive?.BeForms);
            BetweenSet = Set(Passive?.Between);
            IrregularSet = Set(Passive?.IrregularParticiples);
            NotParticipleSet = Set(Passive?.NotParticiples);
            WeakVerbSet = Set(HiddenVerbs?.WeakVerbs);
            SpeechSet = Set(SpeechVerbs);
            AlternativeSet = Set(SaidAlternatives);
            RepetitionIgnoreSet = Set(RepetitionIgnore);
            NotIngSet = Set(SentenceStarts?.NotIngWords);
            VagueIndex = Index(VagueWords);
            IntensifierIndex = Index(Intensifiers);
            TellingIndex = Index(TellingWords);
            WordyIndex = Index(WordyPhrases?.Keys);
            NounVerbs = Lower(HiddenVerbs?.Nouns);
            VeryReplacements = Lower(IntensifierReplacements);
            WordyReplacements = Lower(WordyPhrases);
            Adverbs ??= new AdverbRules();
            Passive ??= new PassiveRules();
            Targets ??= new TargetRules();
            Sticky ??= new StickyRules();
            Repetition ??= new RepetitionRules();
            SentenceStarts ??= new SentenceStartRules();
            Stemming ??= new StemmingRules();
        }

        /// <summary>
        /// A word reduced to a common form for comparing ("walked", "walking", "walks" → "walk"),
        /// by the file's endings: rough, but the same for every form of a regular word.
        /// </summary>
        internal string Stem(string lower)
        {
            string w = lower;
            int min = Math.Max(1, Stemming.MinimumStem);
            foreach (List<string> pair in Stemming.Endings)
            {
                if (pair == null || pair.Count == 0) continue;
                string ending = pair[0], replacement = pair.Count > 1 ? pair[1] : "";
                if (!w.EndsWith(ending, StringComparison.Ordinal) || w.Length - ending.Length < min) continue;
                if (Stemming.KeepEndings.Any(k => w.EndsWith(k, StringComparison.Ordinal) && k.Length >= ending.Length)) continue;
                w = w.Substring(0, w.Length - ending.Length) + replacement;
                break;
            }
            if (Stemming.DropFinalE && w.Length > min && w[w.Length - 1] == 'e') w = w.Substring(0, w.Length - 1);
            if (Stemming.Undouble && w.Length > min && w[w.Length - 1] == w[w.Length - 2] && "aeiou".IndexOf(w[w.Length - 1]) < 0)
                w = w.Substring(0, w.Length - 1);
            return w;
        }
    }
}
