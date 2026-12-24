using System;
using System.IO;

namespace Claudestrap.Utility;

public static class RobloxFileNames
{
    public static bool IsLogFor(string path, bool studio)
    {
        string name = Path.GetFileName(path);
        return !name.Contains("CrashHandler", StringComparison.OrdinalIgnoreCase)
            && !name.Contains(studio ? "_Player_" : "_Studio_", StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsRobloxProcess(string processName, string? exePath)
    {
        if (!processName.Equals("eurotrucks2", StringComparison.OrdinalIgnoreCase))
            return true;

        var parts = exePath?.Split('\\', '/');
        return parts?.Length > 1 && parts[^2].StartsWith("version-", StringComparison.OrdinalIgnoreCase);
    }
}
