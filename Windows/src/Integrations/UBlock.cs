using System.IO.Compression;
using System.Security.Cryptography;

namespace Claudestrap.Integrations
{
    public static class UBlock
    {
        private const string Feed = "https://api.github.com/repos/gorhill/uBlock/releases/latest";
        private static string Folder => Path.Combine(Paths.Base, "uBlock");

        private static string? Installed() => !Directory.Exists(Folder) ? null
            : Directory.GetDirectories(Folder).Where(d => File.Exists(Path.Combine(d, "manifest.json"))).OrderByDescending(Directory.GetCreationTimeUtc).FirstOrDefault();

        public static async Task<string?> GetAsync()
        {
            string? current = Installed();
            if (current is not null && DateTime.UtcNow - Directory.GetLastWriteTimeUtc(current) < TimeSpan.FromDays(3))
                return current;

            try
            {
                var release = await Http.GetJson<GithubRelease>(Feed);
                if (!Version.TryParse(release.TagName, out var version))
                    throw new InvalidDataException("Unexpected uBlock version.");

                string target = Path.Combine(Folder, version.ToString());
                if (!File.Exists(Path.Combine(target, "manifest.json")))
                    await DownloadAsync(release, target);

                Directory.SetLastWriteTimeUtc(target, DateTime.UtcNow);
                return target;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or UnauthorizedAccessException or JsonException)
            {
                App.Logger.WriteException("UBlock", ex);
                return current;
            }
        }

        public static void RemoveOthers(string used)
        {
            foreach (string dir in Directory.GetDirectories(Folder).Where(d => d != used))
                Directory.Delete(dir, true);
        }

        private static async Task DownloadAsync(GithubRelease release, string target)
        {
            var asset = release.Assets?.FirstOrDefault(a => a.Name.EndsWith(".chromium.zip")) ?? throw new InvalidDataException("uBlock has no download for Chromium.");
            byte[] zip = await App.HttpClient.GetByteArrayAsync(asset.BrowserDownloadUrl);
            if (!string.Equals(asset.Digest, "sha256:" + Convert.ToHexString(SHA256.HashData(zip)), StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("The uBlock download is damaged.");

            string tmp = Path.Combine(Folder, "tmp-" + Guid.NewGuid().ToString("N")[..8]);
            try
            {
                using (var archive = new ZipArchive(new MemoryStream(zip)))
                    archive.ExtractToDirectory(tmp);
                string root = Path.GetDirectoryName(Directory.GetFiles(tmp, "manifest.json", SearchOption.AllDirectories).OrderBy(f => f.Length).First())!;
                Directory.Move(root, target);
            }
            finally
            {
                if (Directory.Exists(tmp))
                    Directory.Delete(tmp, true);
            }
            App.Logger.WriteLine("UBlock", $"Installed uBlock Origin {release.TagName}");
        }
    }
}
