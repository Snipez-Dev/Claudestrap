using System.Net.Http;
using System.Text.Json;

namespace Claudestrap.Utility
{
    public record ServerDetails(string Region, DateTime? FirstSeen)
    {
        private const int PerRequest = 25;

        public string Age(DateTime nowUtc)
        {
            if (FirstSeen is not { } seen || seen > nowUtc)
                return "";
            var t = nowUtc - seen;
            return t.TotalDays >= 1 ? $"{(int)t.TotalDays} d {t.Hours} h" : t.TotalHours >= 1 ? $"{t.Hours} h {t.Minutes} min" : $"{t.Minutes} min";
        }

        public static Dictionary<string, ServerDetails> Parse(string json)
        {
            var found = new Dictionary<string, ServerDetails>();
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("servers", out var servers) || servers.ValueKind != JsonValueKind.Array)
                return found;

            foreach (var s in servers.EnumerateArray())
            {
                string Get(string name) => s.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString()! : "";
                if (Get("server_id") is not { Length: > 0 } id)
                    continue;

                string region = string.Join(", ", new[] { Get("city"), Get("country") }.Where(x => x.Length > 0));
                DateTime? seen = DateTimeOffset.TryParse(Get("first_seen"), System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal, out var t) ? t.UtcDateTime : null;
                found[id] = new ServerDetails(region, seen);
            }
            return found;
        }

        public static async Task<Dictionary<string, ServerDetails>> Load(HttpClient http, long place, IEnumerable<string> ids, CancellationToken token = default)
        {
            var all = new Dictionary<string, ServerDetails>();
            foreach (var part in ids.Chunk(PerRequest))
            {
                using var res = await http.GetAsync($"https://apis.rovalra.com/v1/servers/details?place_id={place}&server_ids={string.Join(',', part)}", token);
                if (!res.IsSuccessStatusCode)
                    break;
                foreach (var (id, info) in Parse(await res.Content.ReadAsStringAsync(token)))
                    all[id] = info;
            }
            return all;
        }
    }
}
