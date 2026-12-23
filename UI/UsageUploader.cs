using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace ClipX2.UI
{
    /// <summary>
    /// Shares the usage counts with RowlandSoftware, only if the user agreed
    /// (<see cref="AppSettings.ShareUsage"/>): about once a month, the daily counts so far
    /// (tool tags and numbers, never any text) with the install ID, ClipX's and Windows' versions
    /// and the interface language. The batch is frozen first (<see cref="UsageStatistics.Freeze"/>),
    /// so a retry at the next start sends exactly the same; it goes only when the server confirms
    /// it. Redirects (rowlandsoftware.com's 301) are followed here, sending the data again, as an
    /// automatic redirect would turn the POST into a GET and drop it. See the web site's
    /// usage.php and privacy page for the other side.
    /// </summary>
    internal static class UsageUploader
    {
        public const string Endpoint = "https://rowlandsoftware.com/ClipX2/usage.php";
        public const string PrivacyPage = "https://rowlandsoftware.com/ClipX2/privacy.php";

        /// <summary>Where batches go: <see cref="Endpoint"/> (a test points it at a server on this computer).</summary>
        internal static string Address = Endpoint;

        /// <summary>How long between batches.</summary>
        public static readonly TimeSpan Interval = TimeSpan.FromDays(30);

        private const int MaxRedirects = 5;

        private static readonly HttpClient Http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromSeconds(30),
        };

        private static bool _busy;

        /// <summary>A batch is waiting, or a month has passed since the last one (or the first use) and there is something to send.</summary>
        public static bool IsDue(UsageStatistics u, DateTime now) =>
            u.Pending != null || (u.Days.Count > 0 && now - (u.LastUpload ?? u.FirstUse) >= Interval);

        /// <summary>
        /// Sends the counts if sharing is on and they're due (or <paramref name="force"/>). Never
        /// throws: a failure leaves the batch to be sent next time. Call on the UI thread (the
        /// counts are changed there); only the sending itself runs in the background.
        /// </summary>
        /// <param name="sending">Called just before anything is sent (to say so in the status bar).</param>
        /// <returns>What happened, for the record (null if nothing was sent).</returns>
        public static async Task<string> UploadIfDueAsync(bool force = false, Action sending = null)
        {
            if (_busy || AppSettings.Current.ShareUsage != true) return null;
            UsageStatistics u = UsageStatistics.Current;
            if (!force && !IsDue(u, DateTime.Now)) return null;
            PendingUpload batch = u.Freeze();
            if (batch == null) return null;

            _busy = true;
            try
            {
                string body = Body(u.InstallId, batch);
                sending?.Invoke();
                // All of it on another thread: finding a proxy, the name lookup and a firewall's or
                // virus checker's first look at the connection can take seconds
                string address = Address;
                var (status, reply) = await Task.Run(() => PostAsync(address, body)).ConfigureAwait(true);
                if (status == 200 && IsOk(reply))
                {
                    u.Confirmed();
                    return "sent";
                }
                if (status == 400 || status == 413)
                {
                    u.Refused($"{status}: {Shorten(reply)}"); // faulty: resending would be refused for ever
                    return "refused";
                }
                u.LastUploadError = $"{status}: {Shorten(reply)}"; // 429, 5xx…: kept for next time
                u.Save();
                return "failed";
            }
            catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is InvalidOperationException || ex is UriFormatException)
            {
                u.LastUploadError = ex.GetType().Name + ": " + ex.Message; // offline, timed out…: next time
                u.Save();
                return "failed";
            }
            finally { _busy = false; }
        }

        /// <summary>The JSON sent: the web site's contract, schema 2.</summary>
        internal static string Body(Guid install, PendingUpload batch)
        {
            var o = new Dictionary<string, object>
            {
                ["schema"] = 2,
                ["install"] = install.ToString(),
                ["upload"] = batch.Upload.ToString(),
                ["version"] = ClipXVersion(),
                ["os"] = "Windows",
                ["windows"] = Environment.OSVersion.Version.ToString(3),
            };
            string language = CultureInfo.CurrentUICulture.Name;
            if (!string.IsNullOrEmpty(language)) o["language"] = language;
            o["from"] = batch.From.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            o["to"] = batch.To.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);
            o["days"] = batch.Days;
            return JsonSerializer.Serialize(o);
        }

        private static string ClipXVersion()
        {
            Version v = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(2, 0, 0);
            return v.ToString(3);
        }

        /// <summary>
        /// POSTs the JSON, following redirects by sending it again to the new address (https only,
        /// at most <see cref="MaxRedirects"/>). The final status and reply.
        /// </summary>
        private static async Task<(int Status, string Reply)> PostAsync(string address, string json)
        {
            var url = new Uri(address);
            for (int hop = 0; hop <= MaxRedirects; hop++)
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json"),
                };
                request.Headers.UserAgent.ParseAdd("ClipX/" + ClipXVersion());
                using HttpResponseMessage response = await Http.SendAsync(request).ConfigureAwait(false);
                int status = (int)response.StatusCode;
                if (status is 301 or 302 or 303 or 307 or 308 && response.Headers.Location != null)
                {
                    url = response.Headers.Location.IsAbsoluteUri ? response.Headers.Location : new Uri(url, response.Headers.Location);
                    if (url.Scheme != Uri.UriSchemeHttps && !url.IsLoopback) throw new InvalidOperationException("Redirected away from https: " + url);
                    continue;
                }
                string reply = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                return (status, reply);
            }
            throw new InvalidOperationException("Too many redirects");
        }

        private static bool IsOk(string reply)
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(reply);
                return doc.RootElement.ValueKind == JsonValueKind.Object
                    && doc.RootElement.TryGetProperty("ok", out JsonElement ok) && ok.ValueKind == JsonValueKind.True;
            }
            catch (JsonException) { return false; }
        }

        private static string Shorten(string s) => s == null ? "" : s.Length <= 200 ? s : s.Substring(0, 200) + "…";
    }
}
