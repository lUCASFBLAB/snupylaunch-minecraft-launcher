using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace SnupyLaunch
{
    public class UpdateService
    {
        private readonly HttpClient _http = new();

        public static string DefaultFeedUrl => "update.json";

        public async Task<UpdateCheckResult> CheckForUpdatesAsync(string feedUrl, string currentVersion)
        {
            var json = await LoadFeedAsync(feedUrl);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new UpdateCheckResult
                {
                    HasUpdate = false,
                    Message = "Nenhum feed de atualização disponível.",
                };
            }

            UpdateFeed? feed;
            try
            {
                feed = JsonSerializer.Deserialize<UpdateFeed>(json);
            }
            catch
            {
                return new UpdateCheckResult
                {
                    HasUpdate = false,
                    Message = "Feed de atualização inválido.",
                };
            }

            if (feed == null || string.IsNullOrWhiteSpace(feed.Version))
            {
                return new UpdateCheckResult
                {
                    HasUpdate = false,
                    Message = "Feed de atualização não contém versão válida.",
                };
            }

            var current = ParseVersion(currentVersion);
            var latest = ParseVersion(feed.Version);

            if (latest == null || current == null)
            {
                return new UpdateCheckResult
                {
                    HasUpdate = false,
                    Message = "Falha ao comparar versões.",
                };
            }

            if (latest > current)
            {
                return new UpdateCheckResult
                {
                    HasUpdate = true,
                    LatestVersion = feed.Version,
                    DownloadUrl = feed.DownloadUrl,
                    Message = $"Atualização disponível: {feed.Version}. Clique em Install.",
                    Notes = feed.Notes,
                };
            }

            return new UpdateCheckResult
            {
                HasUpdate = false,
                Message = $"Você já está na versão mais recente ({currentVersion}).",
            };
        }

        private async Task<string?> LoadFeedAsync(string feedUrl)
        {
            if (Uri.TryCreate(feedUrl, UriKind.Absolute, out var uri) && (uri.Scheme == "http" || uri.Scheme == "https"))
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Get, uri);
                    request.Headers.UserAgent.ParseAdd("SnupyLaunch-Updater/1.0");
                    var response = await _http.SendAsync(request);
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsStringAsync();
                }
                catch
                {
                    return null;
                }
            }

            if (File.Exists(feedUrl))
            {
                return await File.ReadAllTextAsync(feedUrl);
            }

            return null;
        }

        private Version? ParseVersion(string version)
        {
            if (Version.TryParse(version, out var parsed))
                return parsed;

            if (version.Contains("-"))
            {
                var baseVersion = version.Split('-')[0];
                if (Version.TryParse(baseVersion, out var parsedBase))
                    return parsedBase;
            }

            return null;
        }
    }

    public class UpdateFeed
    {
        public string? Version { get; set; }
        public string? DownloadUrl { get; set; }
        public string? Notes { get; set; }
    }

    public class UpdateCheckResult
    {
        public bool HasUpdate { get; set; }
        public string? LatestVersion { get; set; }
        public string? DownloadUrl { get; set; }
        public string? Message { get; set; }
        public string? Notes { get; set; }
    }
}
