namespace Claudestrap.Core;

public record Target(long PlaceId, string? JobId = null, string? AccessCode = null);

public static class Launch
{
    public static string WebLink(long place, string job) => $"https://www.roblox.com/games/start?placeId={place}&gameInstanceId={job}";

    public static string DeepLink(Target t) => $"roblox://experiences/start?placeId={t.PlaceId}"
        + (t.AccessCode is { Length: > 0 } code ? "&accessCode=" + code : t.JobId is { Length: > 0 } job ? "&gameInstanceId=" + job : "");

    public static string WithTarget(string uri, Target t)
    {
        string request = t.AccessCode is { Length: > 0 } code ? $"RequestPrivateGame&placeId={t.PlaceId}&accessCode={code}"
            : t.JobId is { Length: > 0 } job ? $"RequestGameJob&placeId={t.PlaceId}&gameId={job}&isPlayTogetherGame=false"
            : $"RequestGame&placeId={t.PlaceId}&isPlayTogetherGame=false";
        string launcher = Uri.EscapeDataString("https://www.roblox.com/Game/PlaceLauncher.ashx?request=" + request);
        return uri.Replace("+launchmode:app+", "+launchmode:play+") + "+placelauncherurl:" + launcher;
    }

    public static Target? TargetFrom(string link)
    {
        if (PlaceFrom(link) is not { } place)
            return null;
        string? Get(string name) => System.Text.RegularExpressions.Regex.Match(link, name + @"=([0-9a-fA-F\-]{36})") is { Success: true } m ? m.Groups[1].Value : null;
        return new Target(place, Get("gameInstanceId"), Get("accessCode"));
    }

    public static long? PlaceFrom(string text)
    {
        text = text.Trim();
        if (long.TryParse(text, out long id))
            return id > 0 ? id : null;
        var m = System.Text.RegularExpressions.Regex.Match(text, @"(?:games/|placeId=|//play/)(\d+)");
        return m.Success && long.TryParse(m.Groups[1].Value, out id) ? id : null;
    }
}
