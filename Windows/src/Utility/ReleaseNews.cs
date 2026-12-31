using System.Text.Json;
using System.Text.RegularExpressions;

namespace Claudestrap.Utility
{
    internal static class ReleaseNews
    {
        internal sealed record Entry(string Title, DateTime Date, string Content, string Url);

        public static List<Entry> Parse(string json)
        {
            using var doc = JsonDocument.Parse(json);
            var list = new List<Entry>();

            foreach (var release in doc.RootElement.EnumerateArray())
            {
                if (release.GetProperty("draft").GetBoolean()) continue;

                string tag = release.GetProperty("tag_name").GetString() ?? "";
                string? name = release.GetProperty("name").GetString();
                string body = release.GetProperty("body").GetString() ?? "";

                list.Add(new Entry(
                    string.IsNullOrWhiteSpace(name) ? tag : name,
                    release.GetProperty("published_at").GetDateTime().ToLocalTime(),
                    Clean(body, tag),
                    release.GetProperty("html_url").GetString() ?? ""));
            }

            return list.OrderByDescending(x => x.Date).ToList();
        }

        public static List<Entry> ParseChangelog(string changelog, string releasesJson, string url)
        {
            using var doc = JsonDocument.Parse(releasesJson);
            Version latest = new(0, 0);
            foreach (var release in doc.RootElement.EnumerateArray())
                if (!release.GetProperty("draft").GetBoolean()
                    && Version.TryParse(release.GetProperty("tag_name").GetString()?.TrimStart('v'), out var v) && v > latest)
                    latest = v;

            // parts: text before the first version, then pairs of version and notes
            string[] parts = Regex.Split(changelog.Replace("\r\n", "\n"), @"(?m)^(\d+\.\d+\.\d+)[ \t]*$");
            var list = new List<Entry>();
            for (int i = 1; i + 1 < parts.Length; i += 2)
                if (Version.TryParse(parts[i], out var version) && version > latest)
                    list.Add(new Entry(parts[i], default, Clean(parts[i + 1], parts[i]), url));
            return list;
        }

        private static string Clean(string body, string tag)
        {
            string text = body.Replace("\r\n", "\n").Trim();
            string version = tag.TrimStart('v');
            if (text.StartsWith(version + "\n", StringComparison.Ordinal))
                text = text[version.Length..].TrimStart();

            text = Regex.Replace(text, @"(?m)^#{1,6}\s*", "");
            text = Regex.Replace(text, @"(?m)^[*-] ", "• ");
            text = Regex.Replace(text, @"\[([^\]]+)\]\((https?://[^)]+)\)", "$1");
            return text.Replace("**", "").Replace("`", "");
        }
    }
}
