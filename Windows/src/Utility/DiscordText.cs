using System.Globalization;
using System.Text;

namespace Claudestrap.Utility
{
    public static class DiscordText
    {
        public static string Fit(string? text, int maxBytes = 128)
        {
            text ??= "";
            if (Encoding.UTF8.GetByteCount(text) <= maxBytes)
                return text;

            var sb = new StringBuilder();
            int used = 3;
            var parts = StringInfo.GetTextElementEnumerator(text);
            while (parts.MoveNext())
            {
                string part = parts.GetTextElement();
                used += Encoding.UTF8.GetByteCount(part);
                if (used > maxBytes)
                    break;
                sb.Append(part);
            }
            return sb.ToString().TrimEnd() + "…";
        }

        public static string Image(string? key) => key is not null && Encoding.UTF8.GetByteCount(key) <= 256 ? key : "";
    }
}
