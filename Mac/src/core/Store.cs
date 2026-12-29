namespace Claudestrap.Core;

public class AppSettings
{
    public bool SyncEnabled { get; set; }
    public string Executor { get; set; } = "";
    public string? AccountId { get; set; }
    public string Theme { get; set; } = "System";
    public bool Reinstall { get; set; }
    public bool CheckUpdates { get; set; } = true;
    public int Radius { get; set; } = 5;
    public bool Tracking { get; set; } = true;
    public bool JoinNotice { get; set; }
    public bool Discord { get; set; }
    public bool DiscordJoin { get; set; }
    public bool DiscordCreator { get; set; } = true;
    public string BrowserPlace { get; set; } = "";
    public List<SavedGame> Games { get; set; } = new();
    public List<Helper> Programs { get; set; } = new();
    public Dictionary<string, JsonElement> Flags { get; set; } = new();
}

public class Helper
{
    public string Name { get; set; } = "";
    public string Path { get; set; } = "";
    public string Args { get; set; } = "";
    public bool AutoClose { get; set; } = true;
}

public static class Store
{
    private static readonly JsonSerializerOptions Opts = new() { WriteIndented = true };

    public static T Load<T>(string path) where T : new()
    {
        if (!File.Exists(path))
            return new T();

        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path)) ?? new T(); }
        catch (JsonException ex)
        {
            App.Logger.WriteException("Store::Load", ex);
            File.Copy(path, path + ".broken", true);
            return new T();
        }
    }

    public static void Save<T>(string path, T value)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, Opts));
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(tmp, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.Move(tmp, path, true);
    }
}
