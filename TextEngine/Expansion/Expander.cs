using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ClipX2.TextEngine.Expansion
{
    /// <summary>
    /// Auto-Expand: abbreviations in a text replaced by what they stand for, in one go ("AB" →
    /// "Alice Brown", "/dat" → today's date). An abbreviation is found only as a whole word: it
    /// starts a word (after a space, a line break, an opening bracket or quote) and anything but
    /// a letter or digit ends it, so "AB's" gives "Alice Brown's" and "ab." "Alice Brown.". Words
    /// in web and e-mail addresses are left alone, and the text the replacements bring in isn't
    /// looked at again.
    /// </summary>
    public sealed class Expander
    {
        /// <summary>The characters that may start an abbreviation (/syn), so it never clashes with a word.</summary>
        public const string Introducers = "/\\;#=~";

        private sealed class Entry
        {
            public string Abbreviation, Replacement;
            public bool Smart;
            public int Rank;
        }

        private readonly Dictionary<string, List<Entry>> _entries = new Dictionary<string, List<Entry>>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// An expander for these sets, the later ones winning where they share an abbreviation
        /// (the always-on set first, then the one chosen).
        /// </summary>
        public Expander(IEnumerable<ExpansionSet> sets)
        {
            int rank = 0;
            foreach (ExpansionSet set in sets ?? Enumerable.Empty<ExpansionSet>())
            {
                if (set == null) continue;
                rank++;
                foreach (var (abbreviation, replacement, smart) in set.Pairs())
                {
                    if (!_entries.TryGetValue(abbreviation, out List<Entry> list)) _entries[abbreviation] = list = new List<Entry>();
                    if (list.Any(e => e.Rank == rank && e.Abbreviation == abbreviation)) continue; // the first in a set stays
                    list.Add(new Entry { Abbreviation = abbreviation, Replacement = replacement, Smart = smart, Rank = rank });
                }
            }
        }

        /// <summary>How many abbreviations the sets hold.</summary>
        public int Count => _entries.Values.Sum(l => l.Count);

        /// <summary>
        /// The edits that expand every abbreviation in [<paramref name="from"/>, <paramref name="to"/>)
        /// (characters just outside are read for context), in text order.
        /// </summary>
        /// <param name="text">The whole text.</param>
        /// <param name="from">Where the range starts.</param>
        /// <param name="to">Where it ends (exclusive).</param>
        /// <param name="now">The date and time for placeholders ({d MMM yyyy}).</param>
        public List<TextEdit> Expand(string text, int from, int to, DateTime now)
        {
            var edits = new List<TextEdit>();
            if (string.IsNullOrEmpty(text) || _entries.Count == 0) return edits;
            from = Math.Max(0, from);
            to = Math.Min(text.Length, to);

            int i = from;
            while (i < to)
            {
                char c = text[i];
                bool lead = Introducers.IndexOf(c) >= 0 && i + 1 < text.Length && char.IsLetterOrDigit(text[i + 1]);
                if (!(lead || char.IsLetterOrDigit(c)) || !StartsWord(text, i, lead)) { i++; continue; }

                int end = lead ? i + 1 : i;
                while (end < text.Length && char.IsLetterOrDigit(text[end])) end++;
                if (end > to) break; // runs on past the range: not a whole word in it

                if (InAddress(text, i))
                {
                    while (i < text.Length && !char.IsWhiteSpace(text[i])) i++;
                    continue;
                }

                string typed = text.Substring(i, end - i);
                Entry entry = Find(typed);
                if (entry == null && lead) { i++; continue; } // "/ab" not known: perhaps "ab" is
                if (entry != null)
                {
                    string replacement = ResolvePlaceholders(entry.Replacement, now).Replace("\r\n", "\n").Replace('\r', '\n');
                    if (entry.Smart) replacement = FollowCase(typed, entry.Abbreviation, replacement, IsSentenceStart(text, i));
                    edits.Add(new TextEdit(i, end - i, replacement));
                }
                i = end;
            }
            return edits;
        }

        /// <summary>
        /// Whether an abbreviation is found whatever its case in the text: with Smart replace, or
        /// starting with / etc. (/manu, /MANU: Manchester United, as entered). One without either
        /// (IT, AB) is found only as entered, so it never catches an ordinary word (it).
        /// </summary>
        public static bool FoundInAnyCase(string abbreviation, bool smart) =>
            smart || (!string.IsNullOrEmpty(abbreviation) && Introducers.IndexOf(abbreviation[0]) >= 0);

        /// <summary>The entry for what was typed: the latest set's; in a set, an exact match first.</summary>
        private Entry Find(string typed)
        {
            if (!_entries.TryGetValue(typed, out List<Entry> list)) return null;
            return list.Where(e => e.Abbreviation == typed || FoundInAnyCase(e.Abbreviation, e.Smart))
                       .OrderByDescending(e => e.Rank)
                       .ThenByDescending(e => e.Abbreviation == typed)
                       .FirstOrDefault();
        }

        /************ Where a word starts ************/

        private const string Opening = "([{<\"'“‘«‹„‚";
        private const string Closing = ")]}>\"'”’»›";

        /// <summary>
        /// Whether a word starts at <paramref name="i"/>: not after a letter or digit, nor after an
        /// apostrophe inside a word (don't); an abbreviation with an introducer only after a space,
        /// a line break or an opening bracket or quote, so "and/or" never holds "/or".
        /// </summary>
        private static bool StartsWord(string text, int i, bool lead)
        {
            if (i == 0) return true;
            char p = text[i - 1];
            if (char.IsLetterOrDigit(p)) return false;
            if ((p == '\'' || p == '’') && i >= 2 && char.IsLetterOrDigit(text[i - 2])) return false;
            if (!lead) return true; // AB/CD: both
            return char.IsWhiteSpace(p) || Opening.IndexOf(p) >= 0 || p == '\u2029';
        }

        /// <summary>A web or e-mail address or a file name around <paramref name="i"/>: ://, www., @ or \ inside, or a dot between letters.</summary>
        private static bool InAddress(string text, int i)
        {
            int start = i, end = i;
            while (start > 0 && !char.IsWhiteSpace(text[start - 1])) start--;
            while (end < text.Length && !char.IsWhiteSpace(text[end])) end++;
            while (start < end && Opening.IndexOf(text[start]) >= 0) start++;
            while (end > start && (Closing.IndexOf(text[end - 1]) >= 0 || ".,;:!?".IndexOf(text[end - 1]) >= 0)) end--;
            if (end - start < 4) return false;
            string chunk = text.Substring(start, end - start);
            if (chunk.IndexOf("://", StringComparison.Ordinal) >= 0 || chunk.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) return true;
            for (int k = 1; k < chunk.Length - 1; k++)
            {
                char c = chunk[k];
                if (c == '@' && char.IsLetterOrDigit(chunk[k - 1])) return true;
                if (c == '\\' && char.IsLetterOrDigit(chunk[k - 1])) return true;
                if (c == '.' && char.IsLetter(chunk[k - 1]) && char.IsLetter(chunk[k + 1])) return true;
            }
            return false;
        }

        /// <summary>
        /// Whether position <paramref name="i"/> starts a sentence: the start of the text or of a
        /// line, or after . ? or ! and a space, unless that ends an abbreviation (e.g.), as
        /// Sentence case judges it. Opening quotes and brackets before it don't count.
        /// </summary>
        public static bool IsSentenceStart(string text, int i)
        {
            int j = i - 1;
            while (j >= 0 && Opening.IndexOf(text[j]) >= 0) j--;
            if (j < 0) return true;
            if (IsLineBreak(text[j])) return true;
            if (!char.IsWhiteSpace(text[j])) return false;
            while (j >= 0 && char.IsWhiteSpace(text[j]))
            {
                if (IsLineBreak(text[j])) return true;
                j--;
            }
            if (j < 0) return true;
            int mark = j;
            while (mark >= 0 && Closing.IndexOf(text[mark]) >= 0) mark--;
            if (mark < 0 || ClipXConstants.SentenceTerminators.IndexOf(text[mark]) < 0) return false;
            string word = Utils.GetContext(text, mark, out _);
            return !Utils.IsAbbrev(word);
        }

        private static bool IsLineBreak(char c) => c == '\n' || c == '\r' || c == '\v' || c == '\f' || c == '\u2028' || c == '\u2029';

        /************ Smart replace ************/

        /// <summary>
        /// The replacement in the case typed: as entered if typed as entered or in small letters;
        /// all capitals (two letters or more) in capitals; a capital first letter, or the start of
        /// a sentence, its first letter capitalised (/Ty → Thank you: for a name always in
        /// capitals, untick Smart and enter it so).
        /// </summary>
        public static string FollowCase(string typed, string abbreviation, string replacement, bool sentenceStart)
        {
            if (string.IsNullOrEmpty(replacement)) return replacement;
            if (typed != abbreviation)
            {
                int letters = 0, upper = 0;
                char first = '\0';
                foreach (char ch in typed)
                {
                    if (!char.IsLetter(ch)) continue;
                    if (letters == 0) first = ch;
                    letters++;
                    if (char.IsUpper(ch)) upper++;
                }
                if (letters >= 2 && upper == letters) return replacement.ToUpper(CultureInfo.CurrentCulture);
                if (letters > 0 && char.IsUpper(first)) return CapitaliseFirst(replacement);
            }
            return sentenceStart ? CapitaliseFirst(replacement) : replacement;
        }

        private static string CapitaliseFirst(string s)
        {
            for (int k = 0; k < s.Length; k++)
                if (char.IsLetter(s[k]))
                    return char.IsUpper(s[k]) ? s : s.Substring(0, k) + char.ToUpper(s[k], CultureInfo.CurrentCulture) + s.Substring(k + 1);
            return s;
        }

        /************ Abbreviations ************/

        /// <summary>Letters and digits, after at most one of <see cref="Introducers"/>.</summary>
        public static bool IsValidAbbreviation(string abbreviation)
        {
            if (string.IsNullOrEmpty(abbreviation)) return false;
            int start = Introducers.IndexOf(abbreviation[0]) >= 0 ? 1 : 0;
            if (abbreviation.Length == start) return false;
            for (int k = start; k < abbreviation.Length; k++)
                if (!char.IsLetterOrDigit(abbreviation[k])) return false;
            return true;
        }

        /// <summary>Whether a character may be typed at <paramref name="index"/> of an abbreviation.</summary>
        public static bool IsAllowed(char c, int index) => char.IsLetterOrDigit(c) || (index == 0 && Introducers.IndexOf(c) >= 0);

        /************ Placeholders ************/

        /// <summary>The standard one-letter date and time formats ({d} = the short date).</summary>
        private const string StandardFormats = "dDfFgGMmOoRrstTuUYy";
        /// <summary>The letters of custom date and time formats (d MMM yyyy, HH:mm).</summary>
        private const string FormatLetters = "dMyHhmstfFzKg";

        /// <summary>
        /// Date and time placeholders replaced: {d MMM yyyy} → 2 Dec 2026 (.NET's date and time
        /// formats, in the user's language); {{ and }} for braces themselves. Anything else in
        /// braces that isn't a date format ({note}) is left as it is.
        /// </summary>
        public static string ResolvePlaceholders(string replacement, DateTime now)
        {
            if (string.IsNullOrEmpty(replacement) || (replacement.IndexOf('{') < 0 && replacement.IndexOf('}') < 0)) return replacement ?? "";
            var sb = new StringBuilder(replacement.Length + 16);
            for (int k = 0; k < replacement.Length; k++)
            {
                char c = replacement[k];
                if ((c == '{' || c == '}') && k + 1 < replacement.Length && replacement[k + 1] == c) { sb.Append(c); k++; continue; }
                if (c == '{')
                {
                    int close = replacement.IndexOf('}', k + 1);
                    if (close > k + 1)
                    {
                        string format = replacement.Substring(k + 1, close - k - 1);
                        if (IsDateFormat(format))
                        {
                            try
                            {
                                sb.Append(now.ToString(format, CultureInfo.CurrentCulture));
                                k = close;
                                continue;
                            }
                            catch (FormatException) { /* left as typed */ }
                        }
                    }
                }
                sb.Append(c);
            }
            return sb.ToString();
        }

        /// <summary>Whether text in braces is a date and time format: a standard letter, or format letters, separators and 'quoted' text.</summary>
        public static bool IsDateFormat(string format)
        {
            if (string.IsNullOrEmpty(format) || format.Length > 64 || format.IndexOf('\n') >= 0 || format.IndexOf('{') >= 0) return false;
            if (format.Length == 1) return StandardFormats.IndexOf(format[0]) >= 0;
            bool anyLetter = false;
            for (int k = 0; k < format.Length; k++)
            {
                char c = format[k];
                if (c == '\'' || c == '"')
                {
                    int close = format.IndexOf(c, k + 1);
                    if (close < 0) return false;
                    k = close;
                    continue;
                }
                if (c == '\\') { k++; continue; }
                if (char.IsLetter(c))
                {
                    if (FormatLetters.IndexOf(c) < 0) return false;
                    anyLetter = true;
                }
            }
            return anyLetter;
        }
    }
}
