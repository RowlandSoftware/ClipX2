using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ClipX2.TextEngine.Synonyms
{
    /// <summary>The form a word is in, compared with its base form (tie: tied is past).</summary>
    public enum WordFormKind
    {
        Base,
        /// <summary>-s: a plural noun, or the he/she/it form of a verb (ties).</summary>
        Plural,
        Past,
        Participle,
        /// <summary>-ed, which may be either (tied): which one is decided from the word before.</summary>
        PastOrParticiple,
        Ing,
        Comparative,
        Superlative,
    }

    /// <summary>
    /// Word forms for a language (English so far): a word's possible base forms (tied: tie;
    /// bound: bind; knotted: knot), and a word put into a form (knot, past: knotted). Regular
    /// forms follow English spelling rules, each guess checked against the spelling dictionary
    /// (<see cref="IsWord"/>) when there is one; the irregular forms are listed in
    /// Dictionaries\en.forms.json.
    /// </summary>
    public sealed class Inflections
    {
        public List<List<string>> IrregularVerbs { get; set; } = new List<List<string>>();
        public List<List<string>> IrregularPlurals { get; set; } = new List<List<string>>();
        public List<List<string>> IrregularComparisons { get; set; } = new List<List<string>>();
        public List<string> NotForms { get; set; } = new List<string>();
        /// <summary>Words before 's that make a contraction, not a possessive (it's, he's, let's).</summary>
        public List<string> NotPossessive { get; set; } = new List<string>();

        /// <summary>Whether a word (lower case) is in the spelling dictionary; null if there is none.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public Func<string, bool> IsWord { get; set; }

        private Dictionary<string, string[]> _verbByBase, _plural, _comparison;      // base → forms
        private Dictionary<string, List<(string Base, WordFormKind Form)>> _irregularOf; // form → bases
        private HashSet<string> _notForms, _notPossessive;

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        };

        public static Inflections Parse(string json)
        {
            Inflections forms = JsonSerializer.Deserialize<Inflections>(json, JsonOptions) ?? new Inflections();
            forms.Prepare();
            return forms;
        }

        public static Inflections Load(string path) => Parse(File.ReadAllText(path));

        /// <summary>English rules with no irregular forms (when there is no file).</summary>
        public static Inflections Empty() { var f = new Inflections(); f.Prepare(); return f; }

        /// <summary>The file for a language: en_GB.forms.json, else en.forms.json, in the first folder that has one; null if none.</summary>
        public static string Find(string locale, IEnumerable<string> folders)
        {
            if (string.IsNullOrEmpty(locale)) return null;
            string name = locale.Replace('-', '_');
            string language = name.Split('_')[0];
            var list = folders.Where(f => !string.IsNullOrEmpty(f)).ToList();
            foreach (string file in new[] { name + ".forms.json", language + ".forms.json" })
                foreach (string folder in list)
                {
                    string path = Path.Combine(folder, file);
                    if (File.Exists(path)) return path;
                }
            return null;
        }

        private void Prepare()
        {
            _verbByBase = new Dictionary<string, string[]>(StringComparer.Ordinal);
            _plural = new Dictionary<string, string[]>(StringComparer.Ordinal);
            _comparison = new Dictionary<string, string[]>(StringComparer.Ordinal);
            _irregularOf = new Dictionary<string, List<(string, WordFormKind)>>(StringComparer.Ordinal);
            _notForms = new HashSet<string>(NotForms.Select(w => w.ToLowerInvariant()), StringComparer.Ordinal);
            _notPossessive = new HashSet<string>(NotPossessive.Select(w => w.ToLowerInvariant()), StringComparer.Ordinal);

            void Of(string form, string b, WordFormKind kind)
            {
                foreach (string spelling in form.Split('/'))
                {
                    string s = spelling.Trim().ToLowerInvariant();
                    if (s.Length == 0 || s == b) continue;
                    if (!_irregularOf.TryGetValue(s, out var list)) _irregularOf[s] = list = new List<(string, WordFormKind)>();
                    if (!list.Contains((b, kind))) list.Add((b, kind));
                }
            }
            foreach (var v in IrregularVerbs.Where(v => v.Count >= 3))
            {
                string b = v[0].ToLowerInvariant();
                _verbByBase[b] = new[] { First(v[1]), First(v[2]) };
                bool same = First(v[1]) == First(v[2]);
                Of(v[1], b, same ? WordFormKind.PastOrParticiple : WordFormKind.Past);
                if (!same) Of(v[2], b, WordFormKind.Participle);
            }
            foreach (var p in IrregularPlurals.Where(p => p.Count >= 2))
            {
                string b = p[0].ToLowerInvariant();
                _plural[b] = new[] { First(p[1]) };
                Of(p[1], b, WordFormKind.Plural);
            }
            foreach (var c in IrregularComparisons.Where(c => c.Count >= 3))
            {
                string b = c[0].ToLowerInvariant();
                _comparison[b] = new[] { First(c[1]), First(c[2]) };
                Of(c[1], b, WordFormKind.Comparative);
                Of(c[2], b, WordFormKind.Superlative);
            }
        }

        private static string First(string spellings) => spellings.Split('/')[0].Trim().ToLowerInvariant();

        private static bool IsVowel(char c) => "aeiou".IndexOf(c) >= 0;

        /// <summary>Ends consonant–vowel–consonant (knot, big, refer): the last letter may be doubled before -ed, -ing, -er.</summary>
        private static bool MayDouble(string w) =>
            w.Length >= 3 && !IsVowel(w[w.Length - 1]) && "wxy".IndexOf(w[w.Length - 1]) < 0
            && IsVowel(w[w.Length - 2]) && !IsVowel(w[w.Length - 3]);

        /// <summary>
        /// What the word (lower case) may be a form of: itself first, then each possible base form
        /// and the form it would be in (tied: tied as it is; tie, past or participle). The guesses
        /// aren't checked: keep those the thesaurus (or the dictionary) knows.
        /// </summary>
        public IReadOnlyList<(string Base, WordFormKind Form)> BaseForms(string word)
        {
            var result = new List<(string, WordFormKind)> { (word, WordFormKind.Base) };
            if (string.IsNullOrEmpty(word)) return result;
            if (word.IndexOf(' ') >= 0)
            {
                // A phrase: a verb changes its first word (looked up: look up), a noun its last
                // (nautical miles) or the one before "of" (signs of the zodiac)
                string[] parts = word.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                int of = Array.FindIndex(parts, x => x == "of" || x == "in" || x == "for" || x == "on");
                var places = new List<int> { 0, parts.Length - 1 };
                if (of > 0) places.Add(of - 1);
                foreach (int i in places.Distinct())
                    foreach (var (b, kind) in BaseForms(parts[i]))
                    {
                        if (kind == WordFormKind.Base || kind == WordFormKind.Comparative || kind == WordFormKind.Superlative) continue;
                        if (kind != WordFormKind.Plural && i != 0) continue; // verb forms: the first word only
                        string[] copy = (string[])parts.Clone();
                        copy[i] = b;
                        string phrase = string.Join(" ", copy);
                        if (!result.Contains((phrase, kind))) result.Add((phrase, kind));
                    }
                return result;
            }
            void Add(string b, WordFormKind kind)
            {
                if (b.Length >= 2 && b != word && !result.Contains((b, kind))) result.Add((b, kind));
            }
            if (_irregularOf.TryGetValue(word, out var irregular))
                foreach (var (b, kind) in irregular) Add(b, kind);
            else
                for (int cut = 2; cut <= word.Length - 2; cut++) // underwent: undergo; foreseen: foresee
                    if (_irregularOf.TryGetValue(word.Substring(cut), out var tail))
                    {
                        foreach (var (b, kind) in tail) Add(word.Substring(0, cut) + b, kind);
                        break;
                    }
            if (_notForms.Contains(word)) return result;
            int n = word.Length;
            string Cut(int k) => word.Substring(0, n - k);
            bool Doubled(int k) => n - k >= 3 && word[n - k - 1] == word[n - k - 2] && !IsVowel(word[n - k - 1]);

            if (n > 4 && word.EndsWith("ies")) Add(Cut(3) + "y", WordFormKind.Plural);
            if (n > 3 && word.EndsWith("es"))
            {
                string stem = Cut(2); // boxes, churches, potatoes: not ties (tie + s)
                if (stem.EndsWith("s") || stem.EndsWith("x") || stem.EndsWith("z") || stem.EndsWith("ch") || stem.EndsWith("sh") || stem.EndsWith("o")) Add(stem, WordFormKind.Plural);
            }
            if (n > 3 && word.EndsWith("s") && !word.EndsWith("ss") && !word.EndsWith("us") && !word.EndsWith("is")) Add(Cut(1), WordFormKind.Plural);

            if (n > 4 && word.EndsWith("ied")) Add(Cut(3) + "y", WordFormKind.PastOrParticiple);
            if (n > 3 && word.EndsWith("ed"))
            {
                Add(Cut(1), WordFormKind.PastOrParticiple);           // tied: tie, laced: lace
                Add(Cut(2), WordFormKind.PastOrParticiple);           // fastened: fasten
                if (Doubled(2)) Add(Cut(3), WordFormKind.PastOrParticiple); // knotted: knot
            }
            if (n >= 5 && word.EndsWith("ying")) Add(Cut(4) + "ie", WordFormKind.Ing); // tying: tie
            if (n > 4 && word.EndsWith("ing"))
            {
                Add(Cut(3), WordFormKind.Ing);
                Add(Cut(3) + "e", WordFormKind.Ing);
                if (Doubled(3)) Add(Cut(4), WordFormKind.Ing);
            }
            if (n > 4 && word.EndsWith("ier")) Add(Cut(3) + "y", WordFormKind.Comparative);
            if (n > 5 && word.EndsWith("iest")) Add(Cut(4) + "y", WordFormKind.Superlative);
            if (n > 3 && word.EndsWith("er"))
            {
                Add(Cut(2), WordFormKind.Comparative);
                Add(Cut(1), WordFormKind.Comparative);
                if (Doubled(2)) Add(Cut(3), WordFormKind.Comparative);
            }
            if (n > 4 && word.EndsWith("est"))
            {
                Add(Cut(3), WordFormKind.Superlative);
                Add(Cut(2), WordFormKind.Superlative);
                if (Doubled(3)) Add(Cut(4), WordFormKind.Superlative);
            }
            return result;
        }

        /// <summary>
        /// The term (a word or phrase from the thesaurus) in the form given; null if it can't be
        /// made (no guess the dictionary knows). <paramref name="partOfSpeech"/> (noun, verb, adj,
        /// adv) decides which word of a phrase changes: the last of a noun (nautical miles), else
        /// the first (tied up); an adjective phrase is compared with more and most.
        /// </summary>
        public string Inflect(string term, WordFormKind form, string partOfSpeech = null)
        {
            if (form == WordFormKind.Base || string.IsNullOrEmpty(term)) return term;
            if (form == WordFormKind.PastOrParticiple) form = WordFormKind.Past;
            string[] words = term.Split(' ');
            if (words.Length > 1)
            {
                if (form == WordFormKind.Comparative) return "more " + term;
                if (form == WordFormKind.Superlative) return "most " + term;
                bool noun = string.Equals(partOfSpeech, "noun", StringComparison.OrdinalIgnoreCase);
                int of = Array.FindIndex(words, x => x == "of" || x == "in" || x == "for" || x == "on");
                int which = !noun ? 0 : of > 0 ? of - 1 : words.Length - 1; // signs of the zodiac
                string changed = InflectWord(words[which].ToLowerInvariant(), form, noun);
                if (changed == null) return null;
                words[which] = MatchCase(words[which], changed);
                return string.Join(" ", words);
            }
            string one = InflectWord(term.ToLowerInvariant(), form, string.Equals(partOfSpeech, "noun", StringComparison.OrdinalIgnoreCase));
            return one == null ? null : MatchCase(term, one);
        }

        private string InflectWord(string w, WordFormKind form, bool noun)
        {
            if (w.Length == 0) return null;
            switch (form)
            {
                case WordFormKind.Past when _verbByBase.TryGetValue(w, out var v): return v[0];
                case WordFormKind.Participle when _verbByBase.TryGetValue(w, out var v): return v[1];
                case WordFormKind.Plural when _plural.TryGetValue(w, out var p): return p[0];
                case WordFormKind.Plural when !noun && w == "be": return "is";
                case WordFormKind.Plural when !noun && w == "have": return "has";
                case WordFormKind.Comparative when _comparison.TryGetValue(w, out var c): return c[0];
                case WordFormKind.Superlative when _comparison.TryGetValue(w, out var c): return c[1];
            }
            if ((form == WordFormKind.Past || form == WordFormKind.Participle) && PrefixedIrregular(w) is string[] forms)
                return form == WordFormKind.Past ? forms[0] : forms[1];
            return Regular(w, form);
        }

        /// <summary>
        /// An irregular verb with a prefix (undergo, forgo, foresee, withhold): the past and
        /// participle of the verb it ends with, prefixed (underwent, undergone), if the dictionary
        /// knows them; null if not one, or with no dictionary to check.
        /// </summary>
        private string[] PrefixedIrregular(string w)
        {
            if (IsWord == null) return null;
            for (int cut = 2; cut <= w.Length - 2; cut++)
            {
                string prefix = w.Substring(0, cut), rest = w.Substring(cut);
                if (_verbByBase.TryGetValue(rest, out var v) && IsWord(prefix + v[0]) && IsWord(prefix + v[1]))
                    return new[] { prefix + v[0], prefix + v[1] };
            }
            return null;
        }

        /// <summary>The regular form: the guesses in order, the first the dictionary knows (or the first, with no dictionary).</summary>
        private string Regular(string w, WordFormKind form)
        {
            var guesses = new List<string>();
            int n = w.Length;
            char last = w[n - 1];
            bool consonantY = last == 'y' && n >= 2 && !IsVowel(w[n - 2]);
            string doubled = MayDouble(w) ? w + last : null;
            switch (form)
            {
                case WordFormKind.Plural:
                    if (consonantY) guesses.Add(w.Substring(0, n - 1) + "ies");
                    if (w.EndsWith("s") || w.EndsWith("x") || w.EndsWith("z") || w.EndsWith("ch") || w.EndsWith("sh") || w.EndsWith("o")) guesses.Add(w + "es");
                    guesses.Add(w + "s");
                    break;
                case WordFormKind.Past:
                case WordFormKind.Participle:
                    if (last == 'e') guesses.Add(w + "d");
                    else if (consonantY) guesses.Add(w.Substring(0, n - 1) + "ied");
                    else
                    {
                        if (doubled != null) guesses.Add(doubled + "ed");
                        guesses.Add(w + "ed");
                    }
                    break;
                case WordFormKind.Ing:
                    if (w.EndsWith("ie")) guesses.Add(w.Substring(0, n - 2) + "ying");
                    else if (w.EndsWith("ee") || w.EndsWith("ye") || w.EndsWith("oe") || w == "be") guesses.Add(w + "ing");
                    else if (last == 'e' && n > 2) guesses.Add(w.Substring(0, n - 1) + "ing");
                    else
                    {
                        if (doubled != null) guesses.Add(doubled + "ing");
                        guesses.Add(w + "ing");
                    }
                    break;
                case WordFormKind.Comparative:
                case WordFormKind.Superlative:
                    string end = form == WordFormKind.Comparative ? "er" : "est";
                    if (consonantY) guesses.Add(w.Substring(0, n - 1) + "i" + end);
                    else if (last == 'e') guesses.Add(w + end.Substring(1));
                    else
                    {
                        if (doubled != null) guesses.Add(doubled + end);
                        guesses.Add(w + end);
                    }
                    if (w.EndsWith("er") || w.EndsWith("est")) return null; // compared already (bigger)
                    string longer = (form == WordFormKind.Comparative ? "more " : "most ") + w;
                    if (IsWord == null) return n > 6 ? longer : guesses[0];
                    return guesses.FirstOrDefault(IsWord) ?? longer;
            }
            if (guesses.Count == 0) return null;
            if (IsWord == null) return guesses.Count > 1 && doubled != null && guesses[0].StartsWith(doubled) ? guesses[1] : guesses[0];
            return guesses.FirstOrDefault(IsWord);
        }

        /// <summary>
        /// A possessive split into the word and its ending: slave's (slave, 's), slaves' (slaves, '),
        /// with a straight or curly apostrophe. False for a word without one, or a contraction
        /// (it's, he's: <see cref="NotPossessive"/>).
        /// </summary>
        public bool SplitPossessive(string word, out string stem, out string ending)
        {
            stem = word; ending = "";
            if (string.IsNullOrEmpty(word) || word.Length < 3) return false;
            int n = word.Length;
            char last = word[n - 1], before = word[n - 2];
            bool Apostrophe(char c) => c == '\'' || c == '’';
            if ((last == 's' || last == 'S') && Apostrophe(before) && n >= 4)
            {
                stem = word.Substring(0, n - 2); ending = word.Substring(n - 2);
            }
            else if (Apostrophe(last) && (before == 's' || before == 'S'))
            {
                stem = word.Substring(0, n - 1); ending = word.Substring(n - 1);
            }
            else return false;
            if (_notPossessive != null && _notPossessive.Contains(stem.ToLowerInvariant())) { stem = word; ending = ""; return false; }
            return true;
        }

        /// <summary>The possessive ending put back: drudge + 's; drudges + '; men + ' gives men's.</summary>
        public static string AddPossessive(string word, string ending)
        {
            if (string.IsNullOrEmpty(ending)) return word;
            if (ending.Length == 1 && !word.EndsWith("s", StringComparison.OrdinalIgnoreCase)) return word + ending + "s";
            return word + ending;
        }

        /// <summary>The replacement with the capitals of the original: KNOT for TIE, Knot for Tie.</summary>
        public static string MatchCase(string original, string replacement)
        {
            if (string.IsNullOrEmpty(original) || string.IsNullOrEmpty(replacement)) return replacement;
            bool allUpper = original.Length > 1 && original.Any(char.IsLetter) && original.Where(char.IsLetter).All(char.IsUpper);
            if (allUpper) return replacement.ToUpperInvariant();
            if (char.IsUpper(original[0]) && char.IsLower(replacement[0])) return char.ToUpperInvariant(replacement[0]) + replacement.Substring(1);
            return replacement;
        }
    }
}
