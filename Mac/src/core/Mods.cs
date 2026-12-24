using System.Text.Json.Nodes;

namespace Claudestrap.Core;

public static class Mods
{
    private class Applied
    {
        public List<string> Replaced { get; set; } = new();
        public List<string> Added { get; set; } = new();
    }

    public static int Apply(string? modsDir, string versionDir, string app)
    {
        string resources = Path.Combine(app, "Contents", "Resources"), originals = Path.Combine(versionDir, "originals"), list = Path.Combine(versionDir, "mods.json");
        var old = Store.Load<Applied>(list);

        foreach (string f in old.Replaced)
        {
            string saved = Path.Combine(originals, f);
            if (File.Exists(saved))
                File.Copy(saved, Path.Combine(resources, f), true);
        }
        foreach (string f in old.Added)
            File.Delete(Path.Combine(resources, f));

        var now = new Applied();
        void Backup(string rel)
        {
            string saved = Path.Combine(originals, rel);
            if (!File.Exists(saved))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(saved)!);
                File.Copy(Path.Combine(resources, rel), saved);
            }
            if (!now.Replaced.Contains(rel))
                now.Replaced.Add(rel);
        }

        foreach (string src in modsDir is null ? [] : Directory.EnumerateFiles(modsDir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(modsDir!, src);
            if (Path.GetFileName(rel).StartsWith('.') || !rel.Contains('/'))
                continue;

            string dst = Path.Combine(resources, rel);
            if (File.Exists(dst))
                Backup(rel);
            else
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                now.Added.Add(rel);
            }
            Store.Save(list, now);
            File.Copy(src, dst, true);
        }

        int count = now.Replaced.Count + now.Added.Count;
        if (modsDir is not null && File.Exists(Path.Combine(modsDir, Presets.Font)))
        {
            string families = Path.Combine("content", "fonts", "families");
            foreach (string file in Directory.GetFiles(Path.Combine(resources, families), "*.json"))
            {
                string rel = Path.Combine(families, Path.GetFileName(file));
                if (JsonNode.Parse(File.ReadAllText(file)) is not { } family || family["faces"] is not JsonArray faces)
                    continue;
                foreach (var face in faces)
                    face!["assetId"] = "rbxasset://fonts/CustomFont.ttf";
                Backup(rel);
                Store.Save(list, now);
                File.WriteAllText(file, family.ToJsonString());
            }
        }

        Store.Save(list, now);
        return count;
    }

    public static void WriteFlags(string app, Dictionary<string, JsonElement> flags)
    {
        string dir = Path.Combine(app, "Contents", "MacOS", "ClientSettings"), file = Path.Combine(dir, "ClientAppSettings.json");
        if (flags.Count == 0)
        {
            if (File.Exists(file)) File.Delete(file);
            return;
        }
        Directory.CreateDirectory(dir);
        File.WriteAllText(file, JsonSerializer.Serialize(flags));
    }
}
