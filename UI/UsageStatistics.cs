using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace ClipX2.UI
{
    /// <summary>
    /// How often each tool is used (ClipX 1's ClipX-Stats), in a file of its own,
    /// %AppData%\ClipX2\usage.json, not in settings.json. Only tool tags, counts and dates:
    /// never any text. Counted by the tool handler (<c>Form1.RunTool</c>) for every tool however
    /// started; PowerButton runs are counted separately as well, as ClipX 1 did.
    ///
    /// "Usage" is since <see cref="Since"/> (the last upload); "Total" is since <see cref="FirstUse"/>.
    /// <see cref="Days"/> holds the same uses by calendar day, for sharing (<see cref="UsageUploader"/>,
    /// only if the user agreed): a batch being sent waits in <see cref="Pending"/> until the server
    /// confirms it, so a retry sends exactly the same and nothing is counted twice or lost.
    /// </summary>
    internal sealed class UsageStatistics
    {
        public DateTime FirstUse { get; set; } = DateTime.Now;
        public DateTime Since { get; set; } = DateTime.Now;
        public Dictionary<string, int> Usage { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> Total { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> PowerButtonUsage { get; set; } = new Dictionary<string, int>();
        public Dictionary<string, int> PowerButtonTotal { get; set; } = new Dictionary<string, int>();

        /// <summary>This copy of ClipX's random identity for shared usage (not linked to the person); also in the registry.</summary>
        public Guid InstallId { get; set; }
        /// <summary>Uses by local calendar day ("2026-12-03") and tool: [all uses, of which in PowerButtons]. Kept for <see cref="KeepDays"/> days.</summary>
        public SortedDictionary<string, Dictionary<string, int[]>> Days { get; set; } = new SortedDictionary<string, Dictionary<string, int[]>>(StringComparer.Ordinal);
        /// <summary>The batch being sent, until the server confirms it; null if none.</summary>
        public PendingUpload Pending { get; set; }
        /// <summary>When a batch was last confirmed by the server.</summary>
        public DateTime? LastUpload { get; set; }
        /// <summary>Why the last attempt failed (for checking by hand), or null.</summary>
        public string LastUploadError { get; set; }

        /// <summary>How long daily counts are kept if they can't be sent (sharing off, no connection).</summary>
        public const int KeepDays = 730;

        public static string FilePath { get; } = Path.Combine(AppSettings.Folder, "usage.json");

        private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions { WriteIndented = true };

        private static UsageStatistics _current;

        /// <summary>The statistics, loaded on first use.</summary>
        public static UsageStatistics Current => _current ??= Load();

        /// <summary>Counts one use of a tool, and saves.</summary>
        public static void Record(string tag, bool fromPowerButton = false)
        {
            if (string.IsNullOrEmpty(tag)) return;
            UsageStatistics s = Current;
            Add(s.Usage, tag);
            Add(s.Total, tag);
            if (fromPowerButton)
            {
                Add(s.PowerButtonUsage, tag);
                Add(s.PowerButtonTotal, tag);
            }
            string today = DateTime.Now.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (!s.Days.TryGetValue(today, out Dictionary<string, int[]> day))
            {
                s.Days[today] = day = new Dictionary<string, int[]>(StringComparer.Ordinal);
                s.DropOldDays();
            }
            if (!day.TryGetValue(tag, out int[] n) || n == null || n.Length < 2) day[tag] = n = new int[2];
            n[0]++;
            if (fromPowerButton) n[1]++;
            s.Save();
        }

        private static void Add(Dictionary<string, int> counts, string tag) =>
            counts[tag] = counts.TryGetValue(tag, out int n) ? n + 1 : 1;

        /// <summary>After an upload: the "since" counts start again (the totals carry on).</summary>
        public void StartNewPeriod()
        {
            Usage.Clear();
            PowerButtonUsage.Clear();
            Since = DateTime.Now;
            Save();
        }

        private void DropOldDays()
        {
            string oldest = DateTime.Now.AddDays(-KeepDays).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            foreach (string d in Days.Keys.Where(d => string.CompareOrdinal(d, oldest) < 0).ToList()) Days.Remove(d);
        }

        /// <summary>
        /// The daily counts so far become the batch to send (a new upload ID; from the start of the
        /// period to now); counting goes on afresh. Nothing is frozen if a batch is already waiting.
        /// </summary>
        public PendingUpload Freeze()
        {
            if (Pending != null) return Pending;
            if (Days.Count == 0) return null;
            DateTime from = Since;
            if (DateTime.TryParseExact(Days.Keys.First(), "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out DateTime first) && first < from)
                from = first; // counts from before the period began (sharing switched on late)
            Pending = new PendingUpload { Upload = Guid.NewGuid(), From = from.ToUniversalTime(), To = DateTime.UtcNow, Days = Days };
            Days = new SortedDictionary<string, Dictionary<string, int[]>>(StringComparer.Ordinal);
            StartNewPeriod(); // saves
            return Pending;
        }

        /// <summary>The server has the batch: it goes.</summary>
        public void Confirmed()
        {
            Pending = null;
            LastUpload = DateTime.Now;
            LastUploadError = null;
            Save();
        }

        /// <summary>The server refused the batch as faulty: it goes (resending it would be refused for ever); the reason is kept.</summary>
        public void Refused(string reason)
        {
            Pending = null;
            LastUploadError = reason;
            Save();
        }

        /************ The install ID ************/

        private const string RegistryKey = @"Software\RowlandSoftware\ClipX2", RegistryValue = "InstallId";

        /// <summary>
        /// The install ID: in this file and in the registry, each restoring the other if lost (a
        /// deleted settings folder, a registry cleaner); made once, the first time either is missing.
        /// </summary>
        private void EnsureInstallId()
        {
            Guid inRegistry = Guid.Empty;
            try
            {
                using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RegistryKey);
                if (key?.GetValue(RegistryValue) is string text) Guid.TryParse(text, out inRegistry);
            }
            catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { }

            bool changed = false;
            if (InstallId == Guid.Empty) { InstallId = inRegistry != Guid.Empty ? inRegistry : Guid.NewGuid(); changed = true; }
            if (inRegistry != InstallId)
            {
                try
                {
                    using var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RegistryKey);
                    key?.SetValue(RegistryValue, InstallId.ToString());
                }
                catch (Exception ex) when (ex is System.Security.SecurityException || ex is UnauthorizedAccessException || ex is IOException) { }
            }
            if (changed) Save();
        }

        private static UsageStatistics Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    UsageStatistics s = JsonSerializer.Deserialize<UsageStatistics>(File.ReadAllText(FilePath), JsonOptions);
                    if (s != null)
                    {
                        s.Usage ??= new Dictionary<string, int>();
                        s.Total ??= new Dictionary<string, int>();
                        s.PowerButtonUsage ??= new Dictionary<string, int>();
                        s.PowerButtonTotal ??= new Dictionary<string, int>();
                        s.Days = new SortedDictionary<string, Dictionary<string, int[]>>(s.Days ?? new SortedDictionary<string, Dictionary<string, int[]>>(), StringComparer.Ordinal);
                        if (s.Pending != null && (s.Pending.Days == null || s.Pending.Days.Count == 0)) s.Pending = null;
                        s.EnsureInstallId();
                        return s;
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is JsonException || ex is UnauthorizedAccessException)
            {
                // Unreadable: start again (keeping the bad file aside)
                try { File.Copy(FilePath, FilePath + ".bad", overwrite: true); } catch (Exception) { }
            }
            var fresh = new UsageStatistics();
            fresh.EnsureInstallId();
            return fresh;
        }

        /// <summary>Saves; a failure to save loses only these counts, so it is ignored.</summary>
        public void Save()
        {
            try
            {
                Directory.CreateDirectory(AppSettings.Folder);
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(this, JsonOptions));
                File.Move(temp, FilePath, overwrite: true);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException) { }
        }
    }

    /// <summary>A batch of daily counts on its way to the server (<see cref="UsageStatistics.Pending"/>).</summary>
    internal sealed class PendingUpload
    {
        public Guid Upload { get; set; }
        /// <summary>UTC: the start of the period it covers.</summary>
        public DateTime From { get; set; }
        /// <summary>UTC: when it was frozen.</summary>
        public DateTime To { get; set; }
        public SortedDictionary<string, Dictionary<string, int[]>> Days { get; set; }
    }
}
