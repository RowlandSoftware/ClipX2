using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ClipX2.TextEngine.Synonyms
{
    /// <summary>How a term in a meaning is related to the word looked up.</summary>
    public enum TermRelation
    {
        /// <summary>A synonym: the same meaning.</summary>
        Synonym,
        /// <summary>Close in meaning (WordNet's "similar term").</summary>
        Similar,
        /// <summary>Related (WordNet's "related term").</summary>
        Related,
        /// <summary>A broader word for it (WordNet's "generic term": fasten for tie).</summary>
        Broader,
        /// <summary>The opposite.</summary>
        Opposite,
        /// <summary>A narrower, more exact word: a kind of it (grin, beam, smirk for smile).</summary>
        Narrower,
    }

    /// <summary>A word or phrase in a meaning.</summary>
    public sealed class ThesaurusTerm
    {
        public ThesaurusTerm(string text, TermRelation relation) { Text = text; Relation = relation; }
        public string Text { get; }
        public TermRelation Relation { get; }
        public override string ToString() => Relation == TermRelation.Synonym ? Text : $"{Text} ({Relation})";
    }

    /// <summary>One meaning of a word: its part of speech (noun, verb, adj, adv) and the terms for it.</summary>
    public sealed class ThesaurusMeaning
    {
        public ThesaurusMeaning(string headword, string partOfSpeech, IReadOnlyList<ThesaurusTerm> terms)
        {
            Headword = headword; PartOfSpeech = partOfSpeech; Terms = terms;
        }
        /// <summary>The word whose meaning this is (tie, for tied as a verb).</summary>
        public string Headword { get; }
        /// <summary>"noun", "verb", "adj", "adv", or "" if not given.</summary>
        public string PartOfSpeech { get; }
        public IReadOnlyList<ThesaurusTerm> Terms { get; }
    }

    /// <summary>
    /// A thesaurus in MyThes format, as LibreOffice's (th_en_US_v2.dat with its .idx; made from
    /// Princeton WordNet). The .dat starts with its encoding, then for each word a line
    /// "word|meanings" and that many lines "(pos)|term|term (generic term)|…". The .idx gives each
    /// word's byte offset in the .dat; it is read into memory, and entries are read from the .dat
    /// when looked up. If there is no .idx, the .dat is read through once to make one.
    /// </summary>
    public sealed class Thesaurus
    {
        private readonly string _datPath;
        private readonly Encoding _encoding;
        private readonly Dictionary<string, long> _offsets;
        private readonly object _lock = new object();
        private readonly Dictionary<string, IReadOnlyList<ThesaurusMeaning>> _cache = new Dictionary<string, IReadOnlyList<ThesaurusMeaning>>(StringComparer.Ordinal);

        private Thesaurus(string datPath, Encoding encoding, Dictionary<string, long> offsets)
        {
            _datPath = datPath; _encoding = encoding; _offsets = offsets;
        }

        /// <summary>How many words it has.</summary>
        public int Count => _offsets.Count;

        /// <summary>The file it reads from.</summary>
        public string Path => _datPath;

        /// <summary>Reads the index (name.idx beside name.dat), or makes one from the .dat.</summary>
        public static Thesaurus Load(string datPath)
        {
            Encoding encoding = ReadEncoding(datPath);
            string idxPath = System.IO.Path.ChangeExtension(datPath, ".idx");
            var offsets = File.Exists(idxPath) ? ReadIndex(idxPath, encoding) : MakeIndex(datPath, encoding);
            return new Thesaurus(datPath, encoding, offsets);
        }

        /// <summary>
        /// The thesaurus for a language (en_GB): th_en_GB_v2.dat or th_en_GB.dat in the first folder
        /// that has one, else one for the same language (th_en_US_v2.dat serves en_GB); null if none.
        /// </summary>
        public static string Find(string locale, IEnumerable<string> folders)
        {
            if (string.IsNullOrEmpty(locale)) return null;
            string name = locale.Replace('-', '_');
            string language = name.Split('_')[0];
            var existing = folders.Where(f => !string.IsNullOrEmpty(f) && Directory.Exists(f)).ToList();
            foreach (string folder in existing)
                foreach (string file in new[] { $"th_{name}_v2.dat", $"th_{name}.dat" })
                {
                    string path = System.IO.Path.Combine(folder, file);
                    if (File.Exists(path)) return path;
                }
            foreach (string folder in existing)
            {
                string any = Directory.EnumerateFiles(folder, $"th_{language}*.dat")
                    .OrderBy(p => p, StringComparer.OrdinalIgnoreCase)
                    .FirstOrDefault();
                if (any != null) return any;
            }
            return null;
        }

        private static Encoding ReadEncoding(string datPath)
        {
            using (var reader = new StreamReader(datPath, Encoding.ASCII))
                return EncodingFor(reader.ReadLine());
        }

        private static Encoding EncodingFor(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Equals("UTF-8", StringComparison.OrdinalIgnoreCase) || name.Equals("UTF8", StringComparison.OrdinalIgnoreCase))
                return new UTF8Encoding(false);
            try { return Encoding.GetEncoding(name); }
            catch (ArgumentException) { return Encoding.GetEncoding("ISO-8859-1"); }
        }

        private static Dictionary<string, long> ReadIndex(string idxPath, Encoding encoding)
        {
            var offsets = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            using (var reader = new StreamReader(idxPath, encoding))
            {
                reader.ReadLine(); // the encoding
                reader.ReadLine(); // the count
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    int bar = line.LastIndexOf('|');
                    if (bar <= 0) continue;
                    if (long.TryParse(line.Substring(bar + 1), out long offset))
                    {
                        string word = line.Substring(0, bar);
                        if (!offsets.ContainsKey(word)) offsets[word] = offset;
                    }
                }
            }
            return offsets;
        }

        private static Dictionary<string, long> MakeIndex(string datPath, Encoding encoding)
        {
            var offsets = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
            using (var stream = new FileStream(datPath, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16))
            {
                ReadLineAt(stream, encoding); // the encoding
                while (stream.Position < stream.Length)
                {
                    long at = stream.Position;
                    string head = ReadLineAt(stream, encoding);
                    if (head == null) break;
                    int bar = head.LastIndexOf('|');
                    if (bar <= 0 || !int.TryParse(head.Substring(bar + 1), out int count)) continue;
                    string word = head.Substring(0, bar);
                    if (!offsets.ContainsKey(word)) offsets[word] = at;
                    for (int i = 0; i < count; i++) ReadLineAt(stream, encoding);
                }
            }
            return offsets;
        }

        /// <summary>Reads one line from the stream's position (bytes up to \n), leaving it after the line.</summary>
        private static string ReadLineAt(Stream stream, Encoding encoding)
        {
            var bytes = new List<byte>(128);
            int b;
            while ((b = stream.ReadByte()) >= 0 && b != '\n') bytes.Add((byte)b);
            if (b < 0 && bytes.Count == 0) return null;
            if (bytes.Count > 0 && bytes[bytes.Count - 1] == '\r') bytes.RemoveAt(bytes.Count - 1);
            return encoding.GetString(bytes.ToArray());
        }

        /// <summary>Whether the thesaurus has the word (as it is: tied, not tie).</summary>
        public bool Contains(string word) => !string.IsNullOrEmpty(word) && _offsets.ContainsKey(word);

        private Dictionary<string, List<string>> _narrower; // "verb|smile" → grin, beam, smirk…

        /// <summary>
        /// Builds the index of narrower words: MyThes files give each word its broader words
        /// ("grin: smile (generic term)") but not the other way round, so the whole .dat is read
        /// once, and each meaning's words are filed under each of its broader words. Takes a
        /// fraction of a second; call it in the background. <see cref="Narrower"/> is empty until then.
        /// </summary>
        public void IndexNarrower()
        {
            var sets = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
            using (var reader = new StreamReader(_datPath, _encoding, false, 1 << 16))
            {
                reader.ReadLine(); // the encoding
                string head;
                while ((head = reader.ReadLine()) != null)
                {
                    int bar = head.LastIndexOf('|');
                    if (bar <= 0 || !int.TryParse(head.Substring(bar + 1), out int count)) continue;
                    string headword = head.Substring(0, bar);
                    for (int i = 0; i < count; i++)
                    {
                        string line = reader.ReadLine();
                        if (line == null) break;
                        if (line.IndexOf("(generic term)", StringComparison.Ordinal) < 0) continue;
                        string[] parts = line.Split('|');
                        string pos = parts[0].Trim().Trim('(', ')').Trim();
                        var members = new List<string> { headword };
                        var broader = new List<string>();
                        for (int k = 1; k < parts.Length; k++)
                        {
                            string t = parts[k].Trim();
                            if (t.EndsWith(" (generic term)", StringComparison.Ordinal)) broader.Add(t.Substring(0, t.Length - 15).Trim().ToLowerInvariant());
                            else if (t.IndexOf(" (", StringComparison.Ordinal) < 0 && t.Length > 0) members.Add(t);
                        }
                        foreach (string b in broader)
                        {
                            string key = pos + "|" + b;
                            if (!sets.TryGetValue(key, out var set)) sets[key] = set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                            foreach (string m in members)
                                if (!string.Equals(m, b, StringComparison.OrdinalIgnoreCase)) set.Add(m);
                        }
                    }
                }
            }
            var index = new Dictionary<string, List<string>>(sets.Count, StringComparer.Ordinal);
            foreach (var pair in sets)
                index[pair.Key] = pair.Value.OrderBy(w => w.IndexOf(' ') >= 0).ThenBy(w => w, StringComparer.OrdinalIgnoreCase).ToList();
            lock (_lock) _narrower = index;
        }

        /// <summary>How many meanings the word has (0 if it isn't in the thesaurus): read from its heading line only.</summary>
        public int MeaningCount(string word)
        {
            if (string.IsNullOrEmpty(word) || !_offsets.TryGetValue(word, out long offset)) return 0;
            string key = word.ToLowerInvariant();
            lock (_lock)
            {
                if (_cache.TryGetValue(key, out var known)) return known.Count;
                if (_counts.TryGetValue(key, out int n)) return n;
                using (var stream = new FileStream(_datPath, FileMode.Open, FileAccess.Read, FileShare.Read, 512))
                {
                    stream.Position = offset;
                    string head = ReadLineAt(stream, _encoding);
                    int bar = head?.LastIndexOf('|') ?? -1;
                    n = bar > 0 && int.TryParse(head.Substring(bar + 1), out int c) ? c : 0;
                }
                _counts[key] = n;
                return n;
            }
        }

        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

        /// <summary>Whether the narrower words have been indexed.</summary>
        public bool HasNarrower { get { lock (_lock) return _narrower != null; } }

        /// <summary>
        /// Narrower, more exact words for a word as a part of speech (smile, verb: beam, grin,
        /// simper, smirk), single words first; empty if none, or not indexed yet.
        /// </summary>
        public IReadOnlyList<string> Narrower(string word, string partOfSpeech)
        {
            if (string.IsNullOrEmpty(word)) return Array.Empty<string>();
            lock (_lock)
                return _narrower != null && _narrower.TryGetValue((partOfSpeech ?? "") + "|" + word.ToLowerInvariant(), out var list)
                    ? list : (IReadOnlyList<string>)Array.Empty<string>();
        }

        /// <summary>The meanings of the word as it is (no other forms tried); empty if it isn't in the thesaurus.</summary>
        public IReadOnlyList<ThesaurusMeaning> Lookup(string word)
        {
            if (string.IsNullOrEmpty(word) || !_offsets.TryGetValue(word, out long offset)) return Array.Empty<ThesaurusMeaning>();
            string key = word.ToLowerInvariant();
            lock (_lock)
            {
                if (_cache.TryGetValue(key, out var known)) return known;
                var meanings = new List<ThesaurusMeaning>();
                using (var stream = new FileStream(_datPath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096))
                {
                    stream.Position = offset;
                    string head = ReadLineAt(stream, _encoding);
                    int bar = head?.LastIndexOf('|') ?? -1;
                    if (bar > 0 && int.TryParse(head.Substring(bar + 1), out int count))
                    {
                        string headword = head.Substring(0, bar);
                        for (int i = 0; i < count; i++)
                        {
                            string line = ReadLineAt(stream, _encoding);
                            if (line == null) break;
                            meanings.Add(ParseMeaning(headword, line));
                        }
                    }
                }
                _cache[key] = meanings;
                return meanings;
            }
        }

        private static ThesaurusMeaning ParseMeaning(string headword, string line)
        {
            string[] parts = line.Split('|');
            string pos = parts[0].Trim().Trim('(', ')').Trim();
            var terms = new List<ThesaurusTerm>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < parts.Length; i++)
            {
                string text = parts[i].Trim();
                TermRelation relation = TermRelation.Synonym;
                int open = text.LastIndexOf(" (", StringComparison.Ordinal);
                if (open > 0 && text.EndsWith(")", StringComparison.Ordinal))
                {
                    string note = text.Substring(open + 2, text.Length - open - 3);
                    text = text.Substring(0, open).Trim();
                    relation = note.StartsWith("generic", StringComparison.OrdinalIgnoreCase) ? TermRelation.Broader
                        : note.StartsWith("similar", StringComparison.OrdinalIgnoreCase) ? TermRelation.Similar
                        : note.StartsWith("related", StringComparison.OrdinalIgnoreCase) ? TermRelation.Related
                        : note.StartsWith("antonym", StringComparison.OrdinalIgnoreCase) ? TermRelation.Opposite
                        : TermRelation.Related;
                }
                if (text.Length == 0 || string.Equals(text, headword, StringComparison.OrdinalIgnoreCase)) continue;
                if (seen.Add(text + "|" + relation)) terms.Add(new ThesaurusTerm(text, relation));
            }
            return new ThesaurusMeaning(headword, pos, terms);
        }
    }
}
