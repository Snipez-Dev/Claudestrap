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
