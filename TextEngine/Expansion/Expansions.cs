using System;
using System.Collections.Generic;
using System.Linq;

namespace ClipX2.TextEngine.Expansion
{
    /// <summary>
    /// One abbreviation and what it expands to (Auto-Expand). The abbreviation is letters and
    /// digits, optionally after one introducing character (<see cref="Expander.Introducers"/>):
    /// "ab", "AB", "/syn", "/dat". The replacement may run over several lines and hold date and
    /// time placeholders ({d MMM yyyy}); see <see cref="Expander.ResolvePlaceholders"/>.
    /// </summary>
    public sealed class ExpansionEntry
    {
        public bool Enabled { get; set; } = true;
        public string Abbreviation { get; set; } = "";
        public string Replacement { get; set; } = "";
        /// <summary>
        /// Smart replace for this entry (its forms too); null: as its set's
        /// <see cref="ExpansionSet.SmartReplace"/> (entries saved before there was a choice each).
        /// </summary>
        public bool? SmartReplace { get; set; }
        /// <summary>Other forms: the abbreviation with a suffix ("/syn" + "s") for another word ("synergies").</summary>
        public List<ExpansionForm> Forms { get; set; } = new List<ExpansionForm>();

        public ExpansionEntry Clone()
        {
            var c = (ExpansionEntry)MemberwiseClone();
            c.Forms = (Forms ?? new List<ExpansionForm>()).Select(f => f.Clone()).ToList();
            return c;
        }
    }

    /// <summary>
    /// A form of an entry: its abbreviation with <see cref="Suffix"/> added expands to
    /// <see cref="Replacement"/>. Made by an ending rule (<see cref="Rule"/>, so it follows the
    /// entry's word when that changes), or typed (Rule null: kept as it is).
    /// </summary>
    public sealed class ExpansionForm
    {
        public bool Enabled { get; set; } = true;
        /// <summary>The ending's family (<see cref="WordEndings.Families"/>' Id: "s", "d", "g"…), or "" for a custom form.</summary>
        public string Family { get; set; } = "";
        /// <summary>What is typed after the abbreviation: "s" (so /syns).</summary>
        public string Suffix { get; set; } = "";
        /// <summary>The ending rule it was made by ("-y+ies"), or null if typed.</summary>
        public string Rule { get; set; }
        public string Replacement { get; set; } = "";

        public ExpansionForm Clone() => (ExpansionForm)MemberwiseClone();
    }

    /// <summary>A named list of abbreviations, with or without Smart replace.</summary>
    public sealed class ExpansionSet
    {
        /// <summary>Permanent identity: a PowerButton names its set by it, so renaming doesn't break it.</summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        public string Name { get; set; } = "";
        /// <summary>
        /// Follow the case typed (/Syn → Synergy, /SYN → SYNERGY) and capitalise at the start of a
        /// sentence. Off: an abbreviation matches only as entered and expands exactly as entered.
        /// Each entry may say otherwise (<see cref="ExpansionEntry.SmartReplace"/>); this is for the
        /// ones that don't, and new ones.
        /// </summary>
        public bool SmartReplace { get; set; } = true;

        /// <summary>Whether an entry of this set is smart replaced: its own choice, or the set's.</summary>
        public bool IsSmart(ExpansionEntry e) => e?.SmartReplace ?? SmartReplace;
        public List<ExpansionEntry> Entries { get; set; } = new List<ExpansionEntry>();

        public ExpansionSet Clone()
        {
            var c = (ExpansionSet)MemberwiseClone();
            c.Entries = (Entries ?? new List<ExpansionEntry>()).Select(e => e.Clone()).ToList();
            return c;
        }

        /// <summary>
        /// Every abbreviation this set expands (entries and their forms that are ticked), with its
        /// replacement; later ones of the same abbreviation are left out.
        /// </summary>
        public IEnumerable<(string Abbreviation, string Replacement, bool Smart)> Pairs()
        {
            foreach (ExpansionEntry e in Entries ?? Enumerable.Empty<ExpansionEntry>())
            {
                if (e == null || !e.Enabled || !Expander.IsValidAbbreviation(e.Abbreviation)) continue;
                bool smart = IsSmart(e);
                yield return (e.Abbreviation, e.Replacement ?? "", smart);
                foreach (ExpansionForm f in e.Forms ?? Enumerable.Empty<ExpansionForm>())
                    if (f != null && f.Enabled && !string.IsNullOrEmpty(f.Suffix) && Expander.IsValidAbbreviation(e.Abbreviation + f.Suffix)
                        && !string.IsNullOrEmpty(f.Replacement))
                        yield return (e.Abbreviation + f.Suffix, f.Replacement, smart);
            }
        }
    }
}
