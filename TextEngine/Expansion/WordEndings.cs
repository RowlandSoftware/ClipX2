using System;
using System.Collections.Generic;
using System.Linq;

namespace ClipX2.TextEngine.Expansion
{
    /// <summary>
    /// Endings for Auto-Expand's forms: families of endings (plural, -ed, -ing…), each with its
    /// spelling rules, and the words they make. A rule is written as what comes off the end, then
    /// what goes on: "+s", "-y+ies" (synergy → synergies), "*+ed" (the last letter doubled: plan →
    /// planned), "-e+ing" (make → making). The spelling dictionary, if given, tells which of a
    /// family's words are real, so the likely one comes first.
    /// </summary>
    public static class WordEndings
    {
        /// <summary>A family of endings: its default suffix (what is typed after the abbreviation), name and rules.</summary>
        public sealed class Family
        {
            internal Family(string id, string name, params string[] rules) { Id = id; Name = name; Rules = rules; }
            /// <summary>The suffix it starts with, and its identity: "s" (so /syn + s = /syns).</summary>
            public string Id { get; }
            public string Name { get; }
            public IReadOnlyList<string> Rules { get; }
        }

        public static IReadOnlyList<Family> Families { get; } = new[]
        {
            new Family("s", "Plural, -s", "+s", "+es", "-y+ies"),
            new Family("d", "Past, -ed", "+ed", "+d", "*+ed", "-y+ied"),
            new Family("g", "-ing", "+ing", "-e+ing", "*+ing", "-ie+ying"),
            new Family("r", "-er, -or", "+er", "+r", "*+er", "-y+ier", "+or", "-e+or"),
            new Family("l", "-ly", "+ly", "-y+ily", "-le+ly", "-e+ly", "+ally"),
            new Family("b", "-able, -ible", "+able", "-e+able", "-y+iable", "+ible", "-e+ible"),
            new Family("c", "-ance, -ence, -cy", "+ance", "+ence", "-e+ance", "-e+ence", "-t+ce", "-t+cy", "-y+iance"),
            new Family("f", "-ful", "+ful", "-y+iful"),
            new Family("i", "-ion, -ation", "+ion", "-e+ion", "+ation", "-e+ation"),
            new Family("m", "-ment", "+ment", "-e+ment"),
            new Family("n", "-ness", "+ness", "-y+iness"),
            new Family("v", "-ive", "+ive", "-e+ive", "+ative", "-e+ative"),
            new Family("y", "-y", "+y", "-e+y", "*+y"),
        };

        public static Family Find(string id) => Families.FirstOrDefault(f => f.Id == id);

        /// <summary>
        /// The word with a rule applied ("synergy", "-y+ies" → "synergies"), or null if the rule
        /// doesn't fit it (the word doesn't end in what comes off; a doubling that the word's end
        /// doesn't allow). Only the last word of a phrase changes, as it's at the end.
        /// </summary>
        public static string Apply(string word, string rule)
        {
            if (string.IsNullOrEmpty(word) || string.IsNullOrEmpty(rule)) return null;
            int plus = rule.IndexOf('+');
            if (plus < 0) return null;
            string head = rule.Substring(0, plus), add = rule.Substring(plus + 1);
            bool doubled = head == "*";
            string strip = head.StartsWith("-", StringComparison.Ordinal) ? head.Substring(1) : "";
            if (!char.IsLetter(word[word.Length - 1])) return null;

            if (strip.Length > 0)
            {
                if (!word.EndsWith(strip, StringComparison.OrdinalIgnoreCase) || word.Length <= strip.Length) return null;
                word = word.Substring(0, word.Length - strip.Length);
            }
            if (doubled)
            {
                if (!CanDouble(word)) return null;
                word += word[word.Length - 1];
            }
            return word + add; // UKs, not UKS: change it by hand if capitals are wanted
        }

        /// <summary>
        /// The words a family's rules make from a word, without repeats: real ones (as
        /// <paramref name="isWord"/> says, of the last word) first, each in the rules' order.
        /// </summary>
        public static List<(string Rule, string Result, bool IsWord)> Candidates(string word, Family family, Func<string, bool> isWord = null)
        {
            var all = new List<(string Rule, string Result, bool IsWord)>();
            if (family == null || string.IsNullOrWhiteSpace(word)) return all;
            word = word.Trim();
            foreach (string rule in family.Rules)
            {
                string result = Apply(word, rule);
                if (result == null || all.Any(c => c.Result == result)) continue;
                bool real = false;
                if (isWord != null)
                {
                    string last = LastWord(result);
                    try { real = last.Length > 0 && isWord(last); } catch (Exception) { /* no dictionary: none known */ }
                }
                all.Add((rule, result, real));
            }
            return all.Where(c => c.IsWord).Concat(all.Where(c => !c.IsWord)).ToList();
        }

        /// <summary>The last word of a phrase (letters, digits, apostrophes and hyphens).</summary>
        private static string LastWord(string s)
        {
            int end = s.Length, start = end;
            while (start > 0 && (char.IsLetterOrDigit(s[start - 1]) || s[start - 1] == '\'' || s[start - 1] == '’' || s[start - 1] == '-')) start--;
            return s.Substring(start, end - start);
        }

        /// <summary>A short word ending consonant, vowel, consonant (plan, stop; not w, x or y): its last letter doubles.</summary>
        private static bool CanDouble(string word)
        {
            if (word.Length < 3) return false;
            char a = char.ToLowerInvariant(word[word.Length - 3]), b = char.ToLowerInvariant(word[word.Length - 2]), c = char.ToLowerInvariant(word[word.Length - 1]);
            const string vowels = "aeiou";
            return char.IsLetter(a) && char.IsLetter(c) && vowels.IndexOf(a) < 0 && vowels.IndexOf(b) >= 0 && vowels.IndexOf(c) < 0 && "wxy".IndexOf(c) < 0;
        }

        /// <summary>A rule as the user sees it: "+s", "y → ies", "double + ed".</summary>
        public static string Describe(string rule)
        {
            if (string.IsNullOrEmpty(rule)) return "typed";
            int plus = rule.IndexOf('+');
            if (plus < 0) return rule;
            string head = rule.Substring(0, plus), add = rule.Substring(plus + 1);
            if (head == "*") return "double + " + add;
            if (head.StartsWith("-", StringComparison.Ordinal)) return head.Substring(1) + " → " + add;
            return "+ " + add;
        }
    }
}
