using System.IO.Compression;

namespace Claudestrap.Core;

public static class Backup
{
    public static void Write(string file)
    {
        using var zip = ZipFile.Open(file, ZipArchiveMode.Create);
        using (var w = new StreamWriter(zip.CreateEntry("settings.json").Open()))
            w.Write(JsonSerializer.Serialize(App.Settings));
        foreach (string mod in Directory.EnumerateFiles(Paths.Mods, "*", SearchOption.AllDirectories).Where(f => !Path.GetFileName(f).StartsWith('.')))
            zip.CreateEntryFromFile(mod, "Mods/" + Path.GetRelativePath(Paths.Mods, mod).Replace('\\', '/'));
    }

    public static AppSettings Read(string file)
    {
        string tmp = Path.Combine(Paths.Base, "import-" + Guid.NewGuid().ToString("N")[..8]), mods = Path.Combine(tmp, "Mods");
        Directory.CreateDirectory(mods);
        try
        {
            AppSettings settings;
            using (var zip = ZipFile.OpenRead(file))
            {
                var entry = zip.GetEntry("settings.json") ?? throw new RobloxException("This is not a Claudestrap backup.");
                using (var s = entry.Open())
                    settings = JsonSerializer.Deserialize<AppSettings>(s) ?? throw new RobloxException("This is not a Claudestrap backup.");

                foreach (var e in zip.Entries.Where(e => e.FullName.StartsWith("Mods/") && e.Name.Length > 0))
                {
                    string target = Path.GetFullPath(Path.Combine(tmp, e.FullName));
                    if (!target.StartsWith(mods + Path.DirectorySeparatorChar))
                        throw new RobloxException("The backup contains invalid file names.");
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    e.ExtractToFile(target);
                }
            }

            string old = Path.Combine(tmp, "old");
            Directory.Move(Paths.Mods, old);
            try { Directory.Move(mods, Paths.Mods); }
            catch
            {
                Directory.Move(old, Paths.Mods);
                throw;
            }
            settings.AccountId = App.Settings.AccountId;
            return settings;
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException) { throw new RobloxException("This is not a Claudestrap backup."); }
        finally { Directory.Delete(tmp, true); }
    }
}
