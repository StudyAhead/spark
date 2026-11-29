using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.Scalar
{
    internal sealed class ScalarBrandingConfigurator : IScalarOptionsConfigurator
    {
        public void Configure(ScalarOptions options, HttpContext httpContext)
        {
            var setting = httpContext.RequestServices
                .GetService<IOptions<DocumentApiSetting>>()?.Value
                ?? new DocumentApiSetting();

            if (!string.IsNullOrWhiteSpace(setting.Title))
            {
                options.Title = setting.Title;
            }

            if (!string.IsNullOrWhiteSpace(setting.LogoUrl))
            {
                options.Favicon = setting.LogoUrl;
            }

            var ui = setting.Scalar ?? new ScalarUiSetting();
            if (!ui.ShowHeader)
            {
                options.ShowDeveloperTools = DeveloperToolsVisibility.Never;
                return;
            }

            options.ShowDeveloperTools = ui.ShowHeaderInProduction
                ? DeveloperToolsVisibility.Always
                : DeveloperToolsVisibility.Localhost;

            ScalarCssBuilder.AppendCustomCss(options, BuildBrandedHeaderCss(setting.Title, setting.LogoUrl));
        }

        private static string BuildBrandedHeaderCss(string? title, string? logoUrl)
        {
            var hasTitle = !string.IsNullOrWhiteSpace(title);
            var hasLogo = !string.IsNullOrWhiteSpace(logoUrl);

            if (!hasTitle && !hasLogo)
            {
                return """
                    header.api-reference-toolbar > div {
                        justify-content: flex-end;
                    }
                    header.api-reference-toolbar > div > :not(:nth-child(2)) {
                        display: none !important;
                    }
                    """;
            }

            var css = new StringBuilder();
            css.AppendLine("""
                header.api-reference-toolbar > div > :nth-child(n+3) {
                    display: none !important;
                }
                header.api-reference-toolbar > div > :first-child {
                    display: flex !important;
                    align-items: center;
                    gap: 8px;
                    margin-inline-end: auto;
                }
                header.api-reference-toolbar > div > :first-child > * {
                    display: none !important;
                }
                """);

            if (hasLogo)
            {
                css.AppendLine($$"""
                    header.api-reference-toolbar > div > :first-child::before {
                        content: "";
                        display: inline-block;
                        width: 22px;
                        height: 22px;
                        flex-shrink: 0;
                        background: url("{{ScalarCssBuilder.EscapeCssString(logoUrl!)}}") no-repeat center / contain;
                    }
                    """);
            }

            if (hasTitle)
            {
                css.AppendLine($$"""
                    header.api-reference-toolbar > div > :first-child::after {
                        content: "{{ScalarCssBuilder.EscapeCssString(title!)}}";
                        font-size: 13px;
                        font-weight: 600;
                        color: var(--scalar-color-1);
                        letter-spacing: -0.01em;
                        white-space: nowrap;
                    }
                    """);
            }

            return css.ToString();
        }
    }
}
