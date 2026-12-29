using System.Text;

namespace Claudestrap.Core;

public static class Watcher
{
    private static readonly List<Helper> Started = new();
    private static Activity _activity = new();
    private static string? _file;
    private static long _pos;
    private static string _rest = "";
    private static bool _wasOpen;

    public static Visit? Current => _activity.Current;
    public static bool RobloxOpen { get; private set; }
    public static event Action? Changed;

    public static async Task Run()
    {
        while (true)
        {
            try { await Step(); }
            catch (Exception ex) { App.Logger.WriteException("Watcher", ex); }
            await Task.Delay(RobloxOpen ? 1500 : 3000);
        }
    }

    private static async Task Step()
    {
        var (since, window) = await Players();
        RobloxOpen = window;

        if (_wasOpen != RobloxOpen)
        {
            _wasOpen = RobloxOpen;
            if (!RobloxOpen)
                await ClosePrograms();
            Changed?.Invoke();
        }

        if (since is null || !App.Settings.Tracking)
        {
            _activity.End();
            _file = null;
            return;
        }

        string? newest = Directory.Exists(Paths.RobloxLogs)
            ? Directory.GetFiles(Paths.RobloxLogs, "*_Player_*_last.log").Where(f => !f.Contains("CrashHandler") && File.GetLastWriteTimeUtc(f) >= since.Value.AddSeconds(-5)).MaxBy(File.GetCreationTimeUtc)
            : null;
        if (newest is null)
            return;

        if (newest != _file)
        {
            _activity.End();
            _activity = new Activity();
            _activity.Joined += OnJoined;
            _activity.Left += OnLeft;
            _file = newest;
            _pos = 0;
            _rest = "";
        }
        ReadNew();
    }

    public static async Task<bool> HasWindow() => (await Players()).Window;

    private static async Task<(DateTime? Since, bool Window)> Players()
    {
        var res = await Shell.Run("/usr/bin/pgrep", "-x", "RobloxPlayer");
        string pids = string.Join(',', res.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries));
        if (res.Code != 0 || pids.Length == 0)
            return (null, false);

        res = await Shell.Run("/bin/ps", "-o", "etime=,args=", "-p", pids);
        var lines = res.Out.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.Trim().Split(' ', 2)).Where(l => l.Length == 2).ToList();
        if (lines.Count == 0)
            return (null, false);
        return (DateTime.UtcNow - lines.Max(l => Elapsed(l[0])), lines.Any(l => !l[1].Contains("-launchToTray")));
    }

    public static TimeSpan Elapsed(string text)
    {
        var parts = text.Split('-', ':').Select(int.Parse).Reverse().ToArray();
        return new TimeSpan(parts.ElementAtOrDefault(3), parts.ElementAtOrDefault(2), parts.ElementAtOrDefault(1), parts[0]);
    }

    private static void ReadNew()
    {
        using var fs = new FileStream(_file!, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        fs.Position = _pos;
        using var reader = new StreamReader(fs, Encoding.UTF8);
        string text = _rest + reader.ReadToEnd();
        _pos = fs.Length;
        int end = text.LastIndexOf('\n');
        _rest = text[(end + 1)..];
        if (end < 0)
            return;
        foreach (string line in text[..end].Split('\n'))
            _activity.Read(line);
    }

    private static async void OnJoined(Visit v)
    {
        App.Logger.WriteLine("Watcher", $"Joined place {v.PlaceId}");
        try
        {
            if (v.UniverseId == 0)
                v.UniverseId = await Api.Universe(v.PlaceId) ?? 0;
            if (v.UniverseId != 0 && await Api.Game(v.UniverseId) is { } game)
                (v.Name, v.Creator, v.Icon) = (game.Name, game.Creator, game.Icon);
        }
        catch (Exception ex) { App.Logger.WriteException("Watcher::OnJoined", ex); }

        History.Add(v);
        if (v.Left is null)
        {
            Discord.Show(v);
            if (App.Settings.JoinNotice)
                await Notify(v);
        }
        Changed?.Invoke();
    }

    private static async Task Notify(Visit v)
    {
        string where = await Api.Location(v.Address) ?? "Unknown location";
        await Shell.Run("/usr/bin/osascript", "-e", "on run a", "-e", "display notification (item 2 of a) with title (item 1 of a)", "-e", "end run",
            v.Name.Length > 0 ? v.Name : "Joined a game", $"{v.Kind} server in {where}");
    }

    private static void OnLeft(Visit v)
    {
        App.Logger.WriteLine("Watcher", $"Left place {v.PlaceId}");
        History.AddTime(v);
        History.Save();
        Discord.Clear();
        Changed?.Invoke();
    }

    public static async Task StartPrograms()
    {
        foreach (var h in App.Settings.Programs)
        {
            if (!(File.Exists(h.Path) || Directory.Exists(h.Path)) || await Running(h))
                continue;
            var args = new List<string> { "-g", "-a", h.Path };
            if (h.Args.Trim().Length > 0)
                args.AddRange(h.Args.Split(' ', StringSplitOptions.RemoveEmptyEntries).Prepend("--args"));
            var res = await Shell.Run("/usr/bin/open", args.ToArray());
            App.Logger.WriteLine("Watcher::StartPrograms", res.Code == 0 ? $"Started {h.Name}" : $"{h.Name}: {res.Out}");
            if (res.Code == 0 && h.AutoClose)
                Started.Add(h);
        }
    }

    private static async Task<bool> Running(Helper h) => (await Pids(h)).Count > 0;

    private static async Task<List<string>> Pids(Helper h)
    {
        string prefix = h.Path.TrimEnd('/') + "/";
        var res = await Shell.Run("/bin/ps", "-axo", "pid=,comm=");
        return res.Out.Split('\n').Select(l => l.Trim()).Where(l => l.Contains(' ')).Select(l => l.Split(' ', 2)).Where(p => p[1].Trim().StartsWith(prefix)).Select(p => p[0]).ToList();
    }

    private static async Task ClosePrograms()
    {
        foreach (var h in Started)
        {
            var pids = await Pids(h);
            if (pids.Count > 0)
                await Shell.Run("/bin/kill", pids.ToArray());
            App.Logger.WriteLine("Watcher::ClosePrograms", $"Closed {h.Name}");
        }
        Started.Clear();
    }
}
