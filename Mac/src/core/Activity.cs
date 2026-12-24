using System.Text.RegularExpressions;

namespace Claudestrap.Core;

public enum ServerKind { Public, Private, Reserved }

public class Visit
{
    public long PlaceId { get; set; }
    public long UniverseId { get; set; }
    public string JobId { get; set; } = "";
    public string AccessCode { get; set; } = "";
    public string Address { get; set; } = "";
    public ServerKind Kind { get; set; }
    public DateTime Joined { get; set; }
    public DateTime? Left { get; set; }
    public string Name { get; set; } = "";
    public string Creator { get; set; } = "";
    public string Icon { get; set; } = "";
}

public partial class Activity
{
    [GeneratedRegex(@"! Joining game '([0-9a-f\-]{36})' place ([0-9]+) at ([0-9\.]+)")]
    private static partial Regex Joining();
    [GeneratedRegex(@"""accessCode"":""([0-9a-f\-]{36})""")]
    private static partial Regex Access();
    [GeneratedRegex(@"universeid:([0-9]+)")]
    private static partial Regex Universe();
    [GeneratedRegex(@"UDMUX Address = ([0-9\.]+)")]
    private static partial Regex Udmux();
    [GeneratedRegex(@"^(\d{4}-\d\d-\d\dT[\d:.]+Z)")]
    private static partial Regex Stamp();

    private Visit _next = new();
    private bool _reserved;

    public Visit? Current { get; private set; }
    public event Action<Visit>? Joined;
    public event Action<Visit>? Left;

    private static DateTime Time(string line) =>
        Stamp().Match(line) is { Success: true } m && DateTime.TryParse(m.Groups[1].Value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t) ? t : DateTime.UtcNow;

    public void Read(string line)
    {
        if (line.Contains("[FLog::GameJoinUtil] GameJoinUtil::joinGamePostPrivateServer"))
        {
            _next.Kind = ServerKind.Private;
            _next.AccessCode = Access().Match(line).Groups[1].Value;
        }
        else if (line.Contains("[FLog::GameJoinUtil] GameJoinUtil::initiateTeleportToReservedServer"))
            _reserved = true;
        else if (line.Contains("[FLog::Output] ! Joining game") && Joining().Match(line) is { Success: true } join)
        {
            if (Current is not null)
                End(Time(line));
            _next.JobId = join.Groups[1].Value;
            _next.PlaceId = long.Parse(join.Groups[2].Value);
            _next.Address = join.Groups[3].Value;
            if (_reserved)
                _next.Kind = ServerKind.Reserved;
            _reserved = false;
        }
        else if (line.Contains("[FLog::GameJoinLoadTime] Report game_join_loadtime:") && Universe().Match(line) is { Success: true } uni)
            _next.UniverseId = long.Parse(uni.Groups[1].Value);
        else if (line.Contains("[FLog::Network] UDMUX Address = ") && Udmux().Match(line) is { Success: true } udmux)
            _next.Address = udmux.Groups[1].Value;
        else if (line.Contains("[FLog::Network] serverId:") && _next.PlaceId != 0 && Current is null)
        {
            Current = _next;
            Current.Joined = Time(line);
            _next = new();
            Joined?.Invoke(Current);
        }
        else if (line.Contains("[FLog::Network] Time to disconnect replication data:") && Current is not null)
            End(Time(line));
        else if (line.Contains("[FLog::SingleSurfaceApp] leaveUGCGameInternal") && Current is null)
            _next = new();
    }

    public void End(DateTime? time = null)
    {
        if (Current is not { } visit)
            return;
        visit.Left = time ?? DateTime.UtcNow;
        Current = null;
        Left?.Invoke(visit);
    }
}
