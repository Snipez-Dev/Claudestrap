using System;
using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Claudestrap.RobloxInterfaces
{
    public static class KrypticAPI
    {
        public const string ExecutorTitle = "Kryptic";
        private const string VersionsUrl = "http://45.13.227.233:6382/api/Kryptic/versions";
        private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(20) };
        private static readonly SemaphoreSlim CacheLock = new(1, 1);
        private static readonly Regex VersionPattern = new(@"^version-[0-9a-fA-F]{16}$", RegexOptions.Compiled);

        private static SupportedVersion? _cachedVersion;
        private static DateTime _fetchedAt;

        public sealed record SupportedVersion(string VersionGuid, string Release);

        public static SupportedVersion? SelectSupportedVersion(string json)
        {
            try
            {
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.ValueKind != JsonValueKind.Object ||
                    !document.RootElement.TryGetProperty("versions", out var versions) || versions.ValueKind != JsonValueKind.Array)
                    return null;

                SupportedVersion? selected = null;
                foreach (var entry in versions.EnumerateArray())
                {
                    if (entry.ValueKind != JsonValueKind.Object ||
                        !entry.TryGetProperty("supported", out var supported) || supported.ValueKind != JsonValueKind.True)
                        continue;

                    string? guid = entry.TryGetProperty("version", out var version) && version.ValueKind == JsonValueKind.String
                        ? version.GetString() : null;
                    string release = entry.TryGetProperty("release", out var releaseValue) && releaseValue.ValueKind == JsonValueKind.String
                        ? releaseValue.GetString() ?? string.Empty
                        : string.Empty;
                    selected = new SupportedVersion(guid ?? string.Empty, release);
                }

                return selected is not null && VersionPattern.IsMatch(selected.VersionGuid) ? selected : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        public static async Task<SupportedVersion?> GetSupportedVersionAsync(bool forceRefresh = false)
        {
            if (!forceRefresh && _cachedVersion is not null && DateTime.UtcNow - _fetchedAt < CacheTtl)
                return _cachedVersion;

            await CacheLock.WaitAsync().ConfigureAwait(false);
            try
            {
                if (!forceRefresh && _cachedVersion is not null && DateTime.UtcNow - _fetchedAt < CacheTtl)
                    return _cachedVersion;

                using var response = await Http.GetAsync(VersionsUrl).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                    return _cachedVersion;

                var selected = SelectSupportedVersion(await response.Content.ReadAsStringAsync().ConfigureAwait(false));
                if (selected is null)
                    return null;

                _cachedVersion = selected;
                _fetchedAt = DateTime.UtcNow;
                return selected;
            }
            catch (HttpRequestException)
            {
                return _cachedVersion;
            }
            catch (TaskCanceledException)
            {
                return _cachedVersion;
            }
            finally
            {
                CacheLock.Release();
            }
        }

        public static async Task<string?> GetSupportedVersionGuidAsync(bool forceRefresh = false)
        {
            return (await GetSupportedVersionAsync(forceRefresh).ConfigureAwait(false))?.VersionGuid;
        }
    }
}
