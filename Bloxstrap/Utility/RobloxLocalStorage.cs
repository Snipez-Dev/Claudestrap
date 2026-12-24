using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Claudestrap.Utility
{
    internal static class RobloxLocalStorage
    {
        public static string? Get(string json, string key)
        {
            try { return JsonNode.Parse(json.TrimEnd('\0')) is JsonObject obj ? obj[key]?.ToString() : null; }
            catch (JsonException) { return null; }
        }

        public static string? Set(string json, string key, string value)
        {
            try
            {
                if (JsonNode.Parse(json.TrimEnd('\0')) is not JsonObject obj) return null;
                obj[key] = value;
                string updated = obj.ToJsonString(new JsonSerializerOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
                int padding = json.EndsWith('\0') ? Encoding.UTF8.GetByteCount(json) - Encoding.UTF8.GetByteCount(updated) : 0;
                return padding > 0 ? updated + new string('\0', padding) : updated;
            }
            catch (JsonException) { return null; }
        }
    }
}
