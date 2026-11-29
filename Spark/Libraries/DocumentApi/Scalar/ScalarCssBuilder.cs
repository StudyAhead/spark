using Scalar.AspNetCore;

namespace Spark.Libraries.DocumentApi.Scalar
{
    internal static class ScalarCssBuilder
    {
        public static void AppendCustomCss(ScalarOptions options, string css)
        {
            if (string.IsNullOrWhiteSpace(css))
            {
                return;
            }

            options.CustomCss = string.IsNullOrWhiteSpace(options.CustomCss)
                ? css
                : $"{options.CustomCss}\n{css}";
        }

        public static string EscapeCssString(string value) =>
            value
                .Replace("\\", "\\\\")
                .Replace("\"", "\\\"")
                .Replace("\r", string.Empty)
                .Replace("\n", string.Empty);
    }
}
