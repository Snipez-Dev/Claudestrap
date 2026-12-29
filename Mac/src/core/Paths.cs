namespace Claudestrap.Core;

public static class Paths
{
    public static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    public static readonly string Base = Path.Combine(Home, "Library", "Application Support", "Claudestrap");
    public static readonly string Versions = Path.Combine(Base, "Versions");
    public static readonly string Studio = Path.Combine(Base, "Studio");
    public static readonly string Mods = Path.Combine(Base, "Mods");
    public static readonly string Settings = Path.Combine(Base, "settings.json");
    public static readonly string Accounts = Path.Combine(Base, "accounts.json");
    public static readonly string History = Path.Combine(Base, "history.json");
    public static readonly string Playtime = Path.Combine(Base, "playtime.json");
    public static readonly string News = Path.Combine(Base, "news.json");
    public static readonly string RobloxLogs = Path.Combine(Home, "Library", "Logs", "Roblox");
    public static readonly string RobloxSettings = Path.Combine(Home, "Library", "Roblox", "GlobalBasicSettings_13.xml");
    public static readonly string Log = Path.Combine(Base, "claudestrap.log");

    public static void Create()
    {
        foreach (string dir in new[] { Base, Versions, Mods })
            Directory.CreateDirectory(dir);

        if (File.Exists(Log) && new FileInfo(Log).Length > 2_000_000)
            File.Delete(Log);
    }
}
