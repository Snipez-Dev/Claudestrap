using DiscordRPC;
using DiscordRPC.Message;
using Claudestrap;
using System.Linq;
using Claudestrap.Utility;

public static class DiscordManager
{
    private static DiscordRpcClient _client;

    public static void Initialize(string clientId)
    {
        if (_client != null) return; // already initialized
        _client = new DiscordRpcClient(clientId);
        _client.Initialize();
    }

    public static void UpdatePresence(string title, string stateUrl, (string label, string link)[] buttons, string largeImageKey = null)
    {
        if (_client == null) return;

        var rpcButtons = buttons?.Select(b => new DiscordRPC.Button { Label = DiscordText.Fit(b.label, 32), Url = b.link }).ToArray();

        var assets = new Assets();

        if (!string.IsNullOrWhiteSpace(largeImageKey))
        {
            assets.LargeImageKey = DiscordText.Image(largeImageKey);
            assets.LargeImageText = DiscordText.Fit(title);
        }

        _client.SetPresence(new DiscordRPC.RichPresence
        {
            Details = DiscordText.Fit(title),
            State = DiscordText.Fit(stateUrl),
            Assets = assets,
            Buttons = rpcButtons
        });
    }

    public static void Shutdown()
    {
        _client?.Dispose();
        _client = null;
    }
}