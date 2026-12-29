using System.Text.RegularExpressions;

namespace Claudestrap.Utility
{
    public static class GameLink
    {
        public static long? PlaceId(string? text)
        {
            text = (text ?? "").Trim();
            if (long.TryParse(text, out long id))
                return id > 0 ? id : null;
            var m = Regex.Match(text, @"(?:games/|placeId=)(\d+)", RegexOptions.IgnoreCase);
            return m.Success && long.TryParse(m.Groups[1].Value, out id) && id > 0 ? id : null;
        }
    }
}
