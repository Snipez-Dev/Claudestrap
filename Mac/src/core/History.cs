namespace Claudestrap.Core;

public static class History
{
    private const int Max = 50;
    private static List<Visit>? _all;

    public static List<Visit> All => _all ??= Store.Load<List<Visit>>(Paths.History);

    public static void Add(Visit v)
    {
        All.RemoveAll(x => x.JobId == v.JobId);
        All.Insert(0, v);
        if (All.Count > Max)
            All.RemoveRange(Max, All.Count - Max);
        Save();
    }

    private static Dictionary<long, double>? _time;

    public static Dictionary<long, double> Time
    {
        get
        {
            if (_time is not null)
                return _time;
            if (File.Exists(Paths.Playtime))
                return _time = Store.Load<Dictionary<long, double>>(Paths.Playtime);
            return _time = All.Where(v => v.Left is not null).GroupBy(Key).ToDictionary(g => g.Key, g => g.Sum(v => (v.Left!.Value - v.Joined).TotalMinutes));
        }
    }

    public static long Key(Visit v) => v.UniverseId != 0 ? v.UniverseId : -v.PlaceId;

    public static void AddTime(Visit v)
    {
        if (v.Left is not { } left || left <= v.Joined)
            return;
        Time[Key(v)] = Time.GetValueOrDefault(Key(v)) + (left - v.Joined).TotalMinutes;
        Store.Save(Paths.Playtime, Time);
    }

    public static void Save() => Store.Save(Paths.History, All);

    public static void Clear()
    {
        All.Clear();
        Time.Clear();
        Save();
        Store.Save(Paths.Playtime, Time);
    }
}
