namespace Claudestrap.Utility
{
    public static class ServerHistoryFile
    {
        private const string LOG_IDENT = "ServerHistoryFile";
        private static readonly object Sync = new();
        private static string FilePath => Path.Combine(Paths.Base, "ServerHistory.json");

        public static void Add(ActivityData entry)
        {
            if (entry.PlaceId == 0) return;

            lock (Sync)
            {
                try
                {
                    var list = File.Exists(FilePath)
                        ? JsonSerializer.Deserialize<List<ActivityData>>(File.ReadAllText(FilePath)) ?? new() : new();

                    list.RemoveAll(x => x.PlaceId == entry.PlaceId && x.JobId == entry.JobId);
                    list.Insert(0, entry);

                    File.WriteAllText(FilePath, JsonSerializer.Serialize(list.Take(30), new JsonSerializerOptions { WriteIndented = true }));
                }
                catch (Exception ex) { App.Logger.WriteException(LOG_IDENT, ex); }
            }
        }
    }
}
