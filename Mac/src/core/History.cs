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

    public static void Save() => Store.Save(Paths.History, All);

    public static void Clear()
    {
        All.Clear();
        Save();
    }
}
