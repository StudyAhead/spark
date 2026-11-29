using System.Text;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal static class AsyncApiNamingHelper
    {
        public static string SanitizeKey(string raw)
        {
            var sb = new StringBuilder(raw.Length);
            foreach (var ch in raw)
            {
                sb.Append(char.IsLetterOrDigit(ch) ? ch : '_');
            }

            return sb.ToString().Trim('_');
        }

        public static string ToKebabCase(string value)
        {
            var sb = new StringBuilder(value.Length + 8);
            for (var i = 0; i < value.Length; i++)
            {
                var ch = value[i];
                if (char.IsUpper(ch) && i > 0)
                {
                    sb.Append('-');
                }

                sb.Append(char.ToLowerInvariant(ch));
            }

            return sb.ToString();
        }

        public static string FormatEventTitle(string messageName)
        {
            if (string.IsNullOrWhiteSpace(messageName))
            {
                return messageName;
            }

            var trimmed = messageName.Length > 5 && messageName.EndsWith("Event", StringComparison.Ordinal)
                ? messageName[..^5]
                : messageName;

            var sb = new StringBuilder(trimmed.Length + 8);
            for (var i = 0; i < trimmed.Length; i++)
            {
                var ch = trimmed[i];
                if (i > 0 && char.IsUpper(ch))
                {
                    var prevIsLower = char.IsLower(trimmed[i - 1]);
                    var nextIsLower = i + 1 < trimmed.Length && char.IsLower(trimmed[i + 1]);
                    if (prevIsLower || nextIsLower)
                    {
                        sb.Append(' ');
                    }
                }

                sb.Append(ch);
            }

            return sb.ToString();
        }

        public static string? ExtractFirstWord(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var token = value
                .Split([' ', '.', '_', '-', '/', ':'], StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault();

            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            return token.Length == 1
                ? token.ToUpperInvariant()
                : char.ToUpperInvariant(token[0]) + token[1..];
        }
    }
}
