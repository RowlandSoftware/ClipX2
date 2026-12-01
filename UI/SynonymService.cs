using System;
using System.IO;
using System.Threading.Tasks;
using ClipX2.TextEngine.Spelling;
using ClipX2.TextEngine.Synonyms;

namespace ClipX2.UI
{
    /// <summary>
    /// The thesaurus for the spelling language (th_en_US_v2.dat in Dictionaries, LibreOffice's,
    /// from WordNet), with its word forms (en.forms.json): read in the background the first time
    /// it is wanted, and kept while ClipX is open. Used by the Thesaurus tool (chTHE) and by
    /// Style Advice for repeated words. The spelling dictionary, once loaded, checks the forms
    /// made (knot: knotted, not knoted).
    /// </summary>
    internal static class SynonymService
    {
        private static readonly object Lock = new object();
        private static string _locale;
        private static Task<SynonymFinder> _loading;

        /// <summary>The finder for the locale (en_GB); its result is null if there is no thesaurus for the language.</summary>
        public static Task<SynonymFinder> Get(string locale, Func<Task<SpellChecker>> speller = null)
        {
            locale ??= "en_GB";
            Task<SynonymFinder> loading;
            lock (Lock)
            {
                if (_loading == null || !string.Equals(_locale, locale, StringComparison.OrdinalIgnoreCase))
                {
                    _locale = locale;
                    _loading = Task.Run(() => Load(locale));
                }
                loading = _loading;
            }
            Task<SpellChecker> spelling = speller?.Invoke();
            if (spelling != null)
                return loading.ContinueWith(t =>
                {
                    SynonymFinder finder = t.Status == TaskStatus.RanToCompletion ? t.Result : null;
                    if (finder != null && finder.Forms.IsWord == null)
                    {
                        try
                        {
                            if (spelling.Wait(5000) && spelling.Status == TaskStatus.RanToCompletion && spelling.Result != null)
                            {
                                SpellingDictionary dictionary = spelling.Result.Dictionary;
                                finder.Forms.IsWord = dictionary.IsCorrect; // thread-safe
                                TextEngine.Spelling.WordFrequencies frequencies = spelling.Result.Frequencies;
                                if (frequencies != null && frequencies.Count > 0) finder.Commonness = frequencies.Bonus;
                            }
                        }
                        catch (AggregateException) { } // no dictionary: the forms are made by rule alone
                    }
                    return finder;
                }, TaskScheduler.Default);
            return loading;
        }

        /// <summary>Whether there is a thesaurus file for the locale's language.</summary>
        public static bool Available(string locale) => Thesaurus.Find(locale ?? "en_GB", DictionaryCatalogue.Folders) != null;

        private static SynonymFinder Load(string locale)
        {
            string path = Thesaurus.Find(locale, DictionaryCatalogue.Folders);
            if (path == null) return null;
            Thesaurus thesaurus;
            try { thesaurus = Thesaurus.Load(path); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            Inflections forms = null;
            string formsPath = Inflections.Find(locale, DictionaryCatalogue.Folders);
            if (formsPath != null)
            {
                try { forms = Inflections.Load(formsPath); }
                catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is System.Text.Json.JsonException) { }
            }
            try { thesaurus.IndexNarrower(); } // smile: grin, beam, smirk (a fraction of a second)
            catch (IOException) { }
            return new SynonymFinder(thesaurus, forms);
        }
    }
}
