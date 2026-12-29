using System.Text.Json.Serialization;

namespace Claudestrap.Core;

public class Executor
{
    [JsonPropertyName("title")] public string Title { get; set; } = "";
    [JsonPropertyName("rbxversion")] public string RobloxVersion { get; set; } = "";
    [JsonPropertyName("updateStatus")] public bool Updated { get; set; }
    [JsonPropertyName("platform")] public string Platform { get; set; } = "";
    [JsonPropertyName("hidden")] public bool? Hidden { get; set; }

    public string Label => Updated ? "Updated" : "Downgrade";
}

public static class Executors
{
    private static readonly HttpClient Http = Net.Client(TimeSpan.FromSeconds(10));
    private static List<Executor> _list = new();
    private static DateTime _loaded;

    static Executors() => Http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "WEAO-3PService");

    public static async Task<IReadOnlyList<Executor>> Get(bool fresh = false)
    {
        if (!fresh && _list.Count > 0 && DateTime.UtcNow - _loaded < TimeSpan.FromMinutes(5))
            return _list;

        try
        {
            var all = JsonSerializer.Deserialize<List<Executor>>(await Fetch()) ?? new();
            _list = all.Where(e => e.Platform == "Mac" && e.Hidden != true && e.Title.Length > 0 && Roblox.IsVersion(e.RobloxVersion)).OrderBy(e => e.Title).ToList();
            _loaded = DateTime.UtcNow;
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException) { App.Logger.WriteException("Executors", ex); }
        return _list;
    }

    private static async Task<string> Fetch()
    {
        try { return await Http.GetStringAsync("https://weao.xyz/api/status/exploits"); }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) { return await Http.GetStringAsync("https://weao.gg/api/status/exploits"); }
    }

    public static async Task<IReadOnlyList<Executor>> Load()
    {
        for (int wait = 3; ; wait = Math.Min(wait * 2, 60))
        {
            var list = await Get();
            if (list.Count > 0)
                return list;
            await Task.Delay(TimeSpan.FromSeconds(wait));
        }
    }

    public static async Task<string?> VersionFor(string title) => (await Get(true)).FirstOrDefault(e => e.Title == title)?.RobloxVersion;
}
