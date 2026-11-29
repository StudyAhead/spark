using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.Scalar
{
    internal sealed class ScalarThemeConfigurator : IScalarOptionsConfigurator
    {
        private const string TranslucentShellCss = """
            html body.dark-mode .references-shell,
            html body.light-mode .references-shell,
            .references-shell {
                --refs-shell-backdrop: var(--scalar-background-1) !important;
                --refs-shell-gutter: 0px !important;
                --refs-shell-toolbar-height: 44px !important;
                padding: 0 !important;
                background: var(--scalar-background-1) !important;
            }
            .references-shell-toolbar {
                background: color-mix(in srgb, var(--scalar-background-1) 76%, transparent) !important;
                backdrop-filter: blur(12px);
                -webkit-backdrop-filter: blur(12px);
                border-bottom: 1px solid var(--scalar-border-color);
                padding-inline: 16px;
            }
            .references-shell-frame {
                border: none !important;
                border-radius: 0 !important;
                box-shadow: none !important;
            }
            """;

        private const string DraculaPaletteCss = """
            .dark-mode,
            body.dark-mode {
                --scalar-background-1: #282a36;
                --scalar-background-2: #21222c;
                --scalar-background-3: #343746;
                --scalar-background-accent: #bd93f926;
                --scalar-color-1: #f8f8f2;
                --scalar-color-2: #cfcfe2;
                --scalar-color-3: #6272a4;
                --scalar-color-accent: #bd93f9;
                --scalar-border-color: #44475a;
                --scalar-color-green: #50fa7b;
                --scalar-color-blue: #8be9fd;
                --scalar-color-orange: #ffb86c;
                --scalar-color-red: #ff5555;
                --scalar-color-purple: #bd93f9;
                --scalar-color-yellow: #f1fa8c;
                --scalar-button-1: #bd93f9;
                --scalar-button-1-hover: #caa6fa;
                --scalar-button-1-color: #1e1f29;
                --scalar-sidebar-background-1: #21222c;
                --scalar-sidebar-color-1: #f8f8f2;
                --scalar-sidebar-color-2: #b8bedd;
                --scalar-sidebar-color-active: #ff79c6;
                --scalar-sidebar-border-color: #44475a;
                --scalar-sidebar-item-hover-background: #343746;
                --scalar-sidebar-item-active-background: #44475a80;
                --scalar-sidebar-search-background: #282a36;
                --scalar-sidebar-search-border-color: #44475a;
                --scalar-sidebar-search-color: #f8f8f2;
                --scalar-scrollbar-color: #6272a466;
                --scalar-scrollbar-color-active: #bd93f9aa;
            }
            .light-mode,
            body.light-mode {
                --scalar-background-1: #ffffff;
                --scalar-background-2: #f5f4fa;
                --scalar-background-3: #ebe8f5;
                --scalar-background-accent: #7c3aed1a;
                --scalar-color-1: #282a36;
                --scalar-color-2: #4c5270;
                --scalar-color-3: #6272a4;
                --scalar-color-accent: #7c3aed;
                --scalar-border-color: #dcd9eb;
                --scalar-button-1: #7c3aed;
                --scalar-button-1-hover: #6d28d9;
                --scalar-button-1-color: #ffffff;
                --scalar-sidebar-background-1: #f5f4fa;
                --scalar-sidebar-color-1: #282a36;
                --scalar-sidebar-color-2: #4c5270;
                --scalar-sidebar-color-active: #d63384;
                --scalar-sidebar-border-color: #dcd9eb;
                --scalar-sidebar-item-hover-background: #ebe8f5;
                --scalar-sidebar-item-active-background: #7c3aed1a;
            }
            """;

        public void Configure(ScalarOptions options, HttpContext httpContext)
        {
            var ui = httpContext.RequestServices
                .GetService<IOptions<DocumentApiSetting>>()?.Value?.Scalar
                ?? new ScalarUiSetting();

            options.DarkMode = ui.DarkMode;
            options.PersistentAuthentication = ui.PersistentAuthentication;

            if (ui.HideAskAi)
            {
                options.Agent = new ScalarAgentOptions { Disabled = true };
            }

            if (string.IsNullOrWhiteSpace(ui.Theme) ||
                string.Equals(ui.Theme, "Dracula", StringComparison.OrdinalIgnoreCase))
            {
                ScalarCssBuilder.AppendCustomCss(options, DraculaPaletteCss);
            }
            else if (Enum.TryParse<ScalarTheme>(ui.Theme, ignoreCase: true, out var builtInTheme))
            {
                options.Theme = builtInTheme;
            }

            ScalarCssBuilder.AppendCustomCss(options, TranslucentShellCss);

            if (!string.IsNullOrWhiteSpace(ui.CustomCss))
            {
                ScalarCssBuilder.AppendCustomCss(options, ui.CustomCss);
            }
        }
    }
}
