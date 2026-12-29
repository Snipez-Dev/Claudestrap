using System.Security.Cryptography;

namespace Claudestrap.Core;

public static class Updates
{
    private const string Repo = "Snipez-Dev/Claudestrap", Id = "io.github.snipez-dev.claudestrap";

    public static string Page(string version) => $"https://github.com/{Repo}/releases/tag/mac-v{version}";

    public static bool IsNewer(string remote, string local) => Version.TryParse(remote.Trim(), out var r) && Version.TryParse(local, out var l) && r > l;

    public static async Task<string?> Newer()
    {
        try
        {
            string remote = (await Api.Http.GetStringAsync($"https://raw.githubusercontent.com/{Repo}/main/Mac/version.txt")).Trim();
            return IsNewer(remote, App.Version) ? remote : null;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
        {
            App.Logger.WriteLine("Updates", ex.Message);
            return null;
        }
    }

    public static string? Bundle(string dir)
    {
        const string end = ".app/Contents/MacOS";
        dir = dir.TrimEnd('/');
        return dir.EndsWith(end) && !dir.Contains("/AppTranslocation/") && !dir.StartsWith("/Volumes/") ? dir[..^(end.Length - 4)] : null;
    }

    public static async Task Install(string version, Action<double, string> progress, CancellationToken ct)
    {
        string app = Bundle(AppContext.BaseDirectory) ?? throw new RobloxException("Drag Claudestrap into Applications first, then it can update itself.");
        string tmp = Path.Combine(Paths.Base, "update-" + Guid.NewGuid().ToString("N")[..8]), dmg = Path.Combine(tmp, "Claudestrap.dmg"), mount = Path.Combine(tmp, "mount");
        string fresh = app + ".new", old = app + ".old";
        Directory.CreateDirectory(mount);
        bool mounted = false;
        try
        {
            using var doc = JsonDocument.Parse(await Api.Http.GetStringAsync($"https://api.github.com/repos/{Repo}/releases/tags/mac-v{version}", ct));
            var asset = doc.RootElement.GetProperty("assets").EnumerateArray().First(a => a.GetProperty("name").GetString() == "Claudestrap-Mac.dmg");
            await Roblox.Download(asset.GetProperty("browser_download_url").GetString()!, dmg, "Claudestrap " + version, progress, ct);

            progress(1, "Installing the update...");
            string hash;
            using (var fs = File.OpenRead(dmg))
                hash = "sha256:" + Convert.ToHexString(await SHA256.HashDataAsync(fs, ct));
            if (!string.Equals(hash, asset.GetProperty("digest").GetString(), StringComparison.OrdinalIgnoreCase))
                throw new RobloxException("The update is damaged. Try again.");

            await Do("/usr/bin/hdiutil", "attach", "-quiet", "-nobrowse", "-noautoopen", "-readonly", "-mountpoint", mount, dmg);
            mounted = true;
            string source = Path.Combine(mount, "Claudestrap.app"), info = Path.Combine(source, "Contents", "Info");
            await Do("/usr/bin/codesign", "--verify", "--deep", "--strict", source);
            if ((await Do("/usr/bin/defaults", "read", info, "CFBundleIdentifier")).Trim() != Id || (await Do("/usr/bin/defaults", "read", info, "CFBundleShortVersionString")).Trim() != version)
                throw new RobloxException("The update does not contain the expected version.");

            Remove(fresh);
            Remove(old);
            await Do("/usr/bin/ditto", source, fresh);
            ct.ThrowIfCancellationRequested();
            Directory.Move(app, old);
            try { Directory.Move(fresh, app); }
            catch
            {
                Directory.Move(old, app);
                throw;
            }
        }
        finally
        {
            if (mounted)
                await Shell.Run("/usr/bin/hdiutil", "detach", "-quiet", "-force", mount);
            Remove(fresh);
            Remove(tmp);
        }
        App.Logger.WriteLine("Updates", $"Updated {App.Version} to {version}");
    }

    public static async Task Restart()
    {
        await Shell.Run("/usr/bin/open", "-n", Bundle(AppContext.BaseDirectory)!);
        Environment.Exit(0);
    }

    public static void Cleanup()
    {
        try
        {
            if (Bundle(AppContext.BaseDirectory) is { } app)
                Remove(app + ".old");
            foreach (string dir in Directory.GetDirectories(Paths.Base, "update-*").Concat(Directory.GetDirectories(Paths.Base, "download-*")))
                Remove(dir);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { App.Logger.WriteLine("Updates::Cleanup", ex.Message); }
    }

    private static void Remove(string dir)
    {
        if (Directory.Exists(dir))
            Directory.Delete(dir, true);
    }

    private static async Task<string> Do(string file, params string[] args)
    {
        var res = await Shell.Run(file, args);
        return res.Code == 0 ? res.Out : throw new RobloxException($"The update could not be installed: {Path.GetFileName(file)} {res.Out.Trim()}");
    }
}
