namespace Claudestrap.Core;

public static class Cleaner
{
    private static readonly string[] Targets =
    {
        "Library/Roblox/LocalStorage",
        "Library/Roblox/InExperience_cache",
        "Library/Roblox/InExperience_cache_checksum",
        "Library/Roblox/UniversalApp_cache",
        "Library/Roblox/AnalyticsSettings.xml",
        "Library/Logs/Roblox",
        "Library/Caches/com.roblox.RobloxPlayer",
        "Library/HTTPStorages/com.roblox.RobloxPlayer",
        "Library/HTTPStorages/com.roblox.RobloxPlayer.binarycookies",
        "Library/WebKit/com.roblox.RobloxPlayer"
    };

    public static int Run(string home, IProgress<double> progress)
    {
        var files = new List<string>();
        foreach (string path in Targets.Select(t => Path.Combine(home, t)))
        {
            if (File.Exists(path))
                files.Add(path);
            else if (Directory.Exists(path))
                files.AddRange(Directory.EnumerateFiles(path, "*", new EnumerationOptions
                {
                    RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint
                }).Where(f => !Path.GetFileName(f).Contains("_Studio_")));
        }

        int done = 0;
        for (int i = 0; i < files.Count; i++)
        {
            try
            {
                File.Delete(files[i]);
                done++;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { App.Logger.WriteException("Cleaner", ex); }
            progress.Report((i + 1.0) / files.Count);
        }
        App.Logger.WriteLine("Cleaner", $"Deleted {done} of {files.Count} files");
        return done;
    }
}
