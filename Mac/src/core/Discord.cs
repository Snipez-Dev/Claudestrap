using DiscordRPC;

namespace Claudestrap.Core;

public static class Discord
{
    private const string AppId = "1005469189907173486";
    private static DiscordRpcClient? _client;

    public static void Show(Visit v)
    {
        if (!App.Settings.Discord)
            return;

        try
        {
            if (_client is null)
            {
                _client = new DiscordRpcClient(AppId);
                _client.OnError += (_, e) => App.Logger.WriteLine("Discord", e.Message);
                _client.Initialize();
            }

            string name = v.Name.Length > 0 ? v.Name : "Roblox";
            var presence = new RichPresence
            {
                Details = Fit(name),
                State = App.Settings.DiscordCreator && v.Creator.Length > 0 ? Fit("by " + v.Creator) : v.Kind + " server",
                Timestamps = new Timestamps(v.Joined.ToUniversalTime()),
                Assets = new Assets { LargeImageKey = v.Icon.Length > 0 ? v.Icon : "roblox", LargeImageText = Fit(name) }
            };

            var buttons = new List<Button> { new() { Label = "See game page", Url = $"https://www.roblox.com/games/{v.PlaceId}" } };
            if (App.Settings.DiscordJoin && v.Kind == ServerKind.Public)
                buttons.Insert(0, new Button { Label = "Join server", Url = Launch.WebLink(v.PlaceId, v.JobId) });
            presence.Buttons = buttons.ToArray();
            _client.SetPresence(presence);
        }
        catch (Exception ex) { App.Logger.WriteException("Discord::Show", ex); }
    }

    private static string Fit(string text)
    {
        while (System.Text.Encoding.UTF8.GetByteCount(text) > 120)
            text = text[..^1];
        return text.Length < 2 ? text + "\u2800\u2800" : text;
    }

    public static void Clear() => _client?.ClearPresence();

    public static void Close()
    {
        _client?.Dispose();
        _client = null;
    }
}
