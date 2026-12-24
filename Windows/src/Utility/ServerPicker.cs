using Claudestrap.Models.APIs.Roblox;

namespace Claudestrap.Utility
{
    internal static class ServerPicker
    {
        public static Server? Closest(IEnumerable<Server>? servers, string? currentJobId = null) =>
            servers?.Where(s => s.Playing < s.MaxPlayers && s.Id != currentJobId)
                .OrderBy(s => s.Ping <= 0)
                .ThenBy(s => s.Ping)
                .FirstOrDefault();
    }
}
