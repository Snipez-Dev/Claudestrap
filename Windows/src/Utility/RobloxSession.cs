namespace Claudestrap.Utility
{
    internal static class RobloxSession
    {
        public static bool Forget(string cookieFile, Action<string> log)
        {
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    if (!File.Exists(cookieFile)) return true;

                    File.SetAttributes(cookieFile, FileAttributes.Normal);
                    File.Delete(cookieFile);
                    log("Removed the previous Roblox session");
                    return true;
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    if (attempt == 5)
                    {
                        log($"Could not remove the previous Roblox session: {ex.Message}");
                        return false;
                    }
                    Thread.Sleep(200);
                }
            }
        }
    }
}
