using System.Net;
using System.Text.Json;

namespace Claudestrap.Utility
{
    public enum AccountState { Unknown, Active, LoggedOut, Warned, Banned }

    public sealed record AccountStatus(AccountState State, DateTime? Until = null)
    {
        public string Label => State switch
        {
            AccountState.LoggedOut => "Logged out",
            AccountState.Warned => "Warning",
            AccountState.Banned when Until is { } end => $"Banned until {end.ToLocalTime():d}",
            AccountState.Banned => "Banned",
            _ => ""
        };

        public static AccountStatus FromSession(HttpStatusCode code, string body)
        {
            if (body.Contains("moderated", StringComparison.OrdinalIgnoreCase))
                return new(AccountState.Banned);
            if (code == HttpStatusCode.Unauthorized)
                return new(AccountState.LoggedOut);

            return new(code == HttpStatusCode.OK && Read(body) is { } user && user.TryGetProperty("id", out _)
                ? AccountState.Active : AccountState.Unknown);
        }

        public static bool IsBannedProfile(string body) =>
            Read(body) is { } user && user.TryGetProperty("isBanned", out var banned) && banned.ValueKind == JsonValueKind.True;

        public static AccountStatus? FromModeration(string body)
        {
            if (Read(body) is not { } root || !root.TryGetProperty("punishmentTypeDescription", out var type)
                || type.ValueKind != JsonValueKind.String || type.GetString() is not { Length: > 0 } text || text == "None")
                return null;

            if (text.Contains("warn", StringComparison.OrdinalIgnoreCase))
                return new(AccountState.Warned);

            DateTime? end = root.TryGetProperty("endDate", out var date) && date.ValueKind == JsonValueKind.String
                && date.TryGetDateTime(out var value) ? value : null;
            return new(AccountState.Banned, end);
        }

        private static JsonElement? Read(string body)
        {
            try
            {
                using var doc = JsonDocument.Parse(body);
                return doc.RootElement.ValueKind == JsonValueKind.Object ? doc.RootElement.Clone() : null;
            }
            catch (JsonException) { return null; }
        }
    }
}
