namespace Claudestrap.Core;

public record Game(long UniverseId, long RootPlaceId, string Name, string Creator, string Icon);

public static class Api
{
    public static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    static Api() => Http.DefaultRequestHeaders.UserAgent.ParseAdd("Claudestrap/" + App.Version);

    private static async Task<JsonElement> Json(string url)
    {
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(url));
        return doc.RootElement.Clone();
    }

    public static async Task<Game?> Game(long universe)
    {
        var data = (await Json($"https://games.roblox.com/v1/games?universeIds={universe}")).GetProperty("data");
        if (data.GetArrayLength() == 0)
            return null;

        string icon = "";
        try
        {
            var thumbs = (await Json($"https://thumbnails.roblox.com/v1/games/icons?universeIds={universe}&returnPolicy=PlaceHolder&size=128x128&format=Png&isCircular=false")).GetProperty("data");
            if (thumbs.GetArrayLength() > 0)
                icon = thumbs[0].GetProperty("imageUrl").GetString() ?? "";
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException) { App.Logger.WriteLine("Api::Game", ex.Message); }

        var g = data[0];
        return new Game(universe, g.GetProperty("rootPlaceId").GetInt64(), g.GetProperty("name").GetString() ?? "", g.GetProperty("creator").GetProperty("name").GetString() ?? "", icon);
    }

    public static async Task<long?> Universe(long place)
    {
        var id = (await Json($"https://apis.roblox.com/universes/v1/places/{place}/universe")).GetProperty("universeId");
        return id.ValueKind == JsonValueKind.Number ? id.GetInt64() : null;
    }

    public static async Task<string?> Location(string ip)
    {
        try
        {
            var info = await Json($"https://ipinfo.io/{ip}/json");
            string Get(string n) => info.TryGetProperty(n, out var v) ? v.GetString() ?? "" : "";
            string city = Get("city"), region = Get("region"), country = Get("country");
            return string.Join(", ", new[] { city, region == city ? "" : region, country }.Where(s => s.Length > 0));
        }
        catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException or JsonException)
        {
            App.Logger.WriteLine("Api::Location", ex.Message);
            return null;
        }
    }
}
