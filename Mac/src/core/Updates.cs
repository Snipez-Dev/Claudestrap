namespace Claudestrap.Core;

public static class Updates
{
    private const string Repo = "Snipez-Dev/Claudestrap";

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
}
