using System.Runtime.InteropServices;

namespace Claudestrap.Core;

public class RobloxException(string message) : Exception(message);

public class Client(string name, string folder, string type, string zip)
{
    public static readonly Client Player = new("RobloxPlayer", Paths.Versions, "MacPlayer", "RobloxPlayer");
    public static readonly Client Studio = new("RobloxStudio", Paths.Studio, "MacStudio", "RobloxStudioApp");

    public string Name { get; } = name;
    public string Folder { get; } = folder;
    public string Type { get; } = type;
    public string Zip { get; } = zip;
    public string Label => Name == "RobloxStudio" ? "Roblox Studio" : "Roblox";

    public string Dir(string version) => Path.Combine(Folder, version);
    public string App(string version) => Path.Combine(Dir(version), Name + ".app");
    public List<Process> Running() => Process.GetProcessesByName(Name).ToList();

    public string? Installed() => Directory.Exists(Folder)
        ? Directory.GetDirectories(Folder, "version-*").Select(Path.GetFileName).Where(v => Directory.Exists(App(v!))).OrderByDescending(v => Directory.GetCreationTimeUtc(Dir(v!))).FirstOrDefault()
        : null;
}

public static class Roblox
{
    private const string TeamId = "2CFABCH843";
    private static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };

    public static async Task<string> LiveVersion(Client client)
    {
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var doc = JsonDocument.Parse(await Http.GetStringAsync("https://clientsettingscdn.roblox.com/v2/client-version/" + client.Type, cts.Token));
        string version = doc.RootElement.GetProperty("clientVersionUpload").GetString() ?? "";
        return IsVersion(version) ? version : throw new RobloxException("Roblox returned no valid version.");
    }

    public static bool IsVersion(string v) => v.StartsWith("version-") && v.Length == 24 && v[8..].All(char.IsAsciiHexDigit);

    public static async Task Install(Client client, string version, Action<double, string> progress, CancellationToken ct)
    {
        if (!IsVersion(version))
            throw new RobloxException($"'{version}' is not a Roblox version.");
        if (Directory.Exists(client.App(version)))
            return;

        string tmp = Path.Combine(Paths.Base, "download-" + Guid.NewGuid().ToString("N")[..8]);
        Directory.CreateDirectory(tmp);
        try
        {
            string arch = RuntimeInformation.OSArchitecture == Architecture.Arm64 ? "mac/arm64" : "mac", zip = Path.Combine(tmp, "roblox.zip");
            await Download($"https://setup.rbxcdn.com/{arch}/{version}-{client.Zip}.zip", zip, client.Label, progress, ct);

            progress(1, $"Installing {client.Label}...");
            var res = await Shell.Run("/usr/bin/ditto", "-x", "-k", zip, tmp);
            string app = Path.Combine(tmp, client.Name + ".app");
            if (res.Code != 0 || !Directory.Exists(app))
                throw new RobloxException("Roblox could not be unpacked: " + res.Out);

            res = await Shell.Run("/usr/bin/codesign", "--verify", "--deep", "--strict", $"-R=anchor apple generic and certificate leaf[subject.OU] = \"{TeamId}\"", app);
            if (res.Code != 0)
                throw new RobloxException("The download is damaged or not from Roblox.");

            ct.ThrowIfCancellationRequested();
            Directory.CreateDirectory(client.Dir(version));
            Directory.Move(app, client.App(version));
            App.Logger.WriteLine("Roblox::Install", $"Installed {version}");
        }
        finally { Directory.Delete(tmp, true); }

        foreach (string old in Directory.GetDirectories(client.Folder, "version-*").Where(d => Path.GetFileName(d) != version))
            Directory.Delete(old, true);
    }

    private static async Task Download(string url, string path, string label, Action<double, string> progress, CancellationToken ct)
    {
        using var res = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        if (res.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            throw new RobloxException("Roblox no longer offers this version for download.");
        res.EnsureSuccessStatusCode();

        long total = res.Content.Headers.ContentLength ?? 0, done = 0;
        using var src = await res.Content.ReadAsStreamAsync(ct);
        using var dst = File.Create(path);
        var buf = new byte[1 << 17];
        while (true)
        {
            using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
            stall.CancelAfter(TimeSpan.FromSeconds(30));
            int n;
            try { n = await src.ReadAsync(buf, stall.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested) { throw new RobloxException("The download stopped. Check your connection."); }
            if (n == 0)
                break;
            await dst.WriteAsync(buf.AsMemory(0, n), ct);
            done += n;
            if (total > 0)
                progress((double)done / total, $"Downloading {label}... {done >> 20} of {total >> 20} MB");
        }
        if (total > 0 && done != total)
            throw new RobloxException("The download is incomplete. Try again.");
    }

    public static void AllowSelfUpdate(Client client, string version, bool allow)
    {
        string used = Path.Combine(client.App(version), "Contents", "MacOS", "RobloxPlayerInstaller.app"), parked = Path.Combine(client.Dir(version), "RobloxPlayerInstaller.app");
        if (allow && Directory.Exists(parked) && !Directory.Exists(used))
            Directory.Move(parked, used);
        else if (!allow && Directory.Exists(used))
        {
            if (Directory.Exists(parked))
                Directory.Delete(parked, true);
            Directory.Move(used, parked);
        }
    }

    public static void Delete(Client client, string version)
    {
        if (IsVersion(version) && Directory.Exists(client.Dir(version)))
            Directory.Delete(client.Dir(version), true);
    }

    public static List<Process> Players() => Client.Player.Running();

    public static async Task Close()
    {
        for (int i = 0; i < 20; i++)
        {
            var open = Process.GetProcessesByName("RobloxMenuBar").Concat(Players()).ToList();
            if (open.Count == 0)
                return;
            foreach (var p in open)
                using (p)
                    p.Kill();
            await Task.Delay(500);
        }
        throw new RobloxException("Roblox could not be closed. Quit it yourself and try again.");
    }

    public static async Task Start(Client client, string version, string? uri)
    {
        string app = client.App(version);
        var args = uri is null ? new[] { "-n", app } : new[] { "-n", "-a", app, uri };
        var res = await Shell.Run("/usr/bin/open", args);
        if (res.Code != 0)
            throw new RobloxException("Roblox could not be started: " + (uri is null ? res.Out : res.Out.Replace(uri, "...")));
    }
}
