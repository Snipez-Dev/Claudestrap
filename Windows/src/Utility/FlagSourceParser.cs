using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace Claudestrap.Utility;

public static class FlagSourceParser
{
    public static Dictionary<string, object> Parse(string text)
    {
        var flags = new Dictionary<string, object>();

        if (text.TrimStart().StartsWith('{'))
        {
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;
            if (root.TryGetProperty("applicationSettings", out var inner)) root = inner;

            foreach (var p in root.EnumerateObject())
                flags[p.Name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() ?? "" : p.Value.GetRawText();

            return flags;
        }

        foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            int eq = line.IndexOf('=');
            string name = (eq > 0 ? line[..eq] : line).Trim();
            name = name.Split(' ').Last();

            if (name.Length > 0 && char.IsLetter(name[0]))
                flags[name] = eq > 0 ? line[(eq + 1)..].Trim() : "";
        }

        return flags;
    }

    public static string ToJson(IEnumerable<KeyValuePair<string, string>> flags)
    {
        var lines = flags
            .GroupBy(f => new string(f.Key.TakeWhile(char.IsUpper).ToArray()) + new string(f.Key.SkipWhile(char.IsUpper).TakeWhile(char.IsLower).ToArray()))
            .OrderBy(g => g.Key)
            .Select(g => string.Join(",\n", g.OrderByDescending(f => f.Key.Length + f.Value.Length)
                .Select(f => $"    {Quote(f.Key)}: {Quote(f.Value)}")));

        return "{\n" + string.Join(",\n\n", lines) + "\n}\n";
    }

    private static readonly JsonSerializerOptions Plain = new() { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static string Quote(string s) => JsonSerializer.Serialize(s, Plain);
}
