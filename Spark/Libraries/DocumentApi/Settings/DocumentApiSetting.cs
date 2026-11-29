namespace Spark.Libraries.DocumentApi.Settings
{
    public class DocumentApiSetting
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string? LogoUrl { get; set; }

        public string ContactName { get; set; } = "Admin";
        public string ContactEmail { get; set; } = "support.study@gmail.com";
        public string ContactUrl { get; set; } = "https://max-h.vercel.app";

        public string LicenseName { get; set; } = "MIT";
        public string LicenseUrl { get; set; } = "https://opensource.org/licenses/MIT";

        public ScalarUiSetting Scalar { get; set; } = new();

        public bool EnableAsyncApi { get; set; } = true;
        public bool EnableDevEventPlayground { get; set; } = true;

        public List<ExternalDocumentSetting> Documents { get; set; } = [];
    }

    public class ScalarUiSetting
    {
        public string Theme { get; set; } = "Dracula";
        public bool DarkMode { get; set; } = true;
        public bool ShowHeader { get; set; } = true;
        public bool ShowHeaderInProduction { get; set; } = true;
        public bool PersistentAuthentication { get; set; } = true;
        public bool HideAskAi { get; set; } = false;
        public string? CustomCss { get; set; }

        /// <summary>
        /// Format for auto-discovered OpenAPI version documents in the dropdown (default: "API {0}", e.g. "API V1").
        /// </summary>
        public string OpenApiTitleFormat { get; set; } = "API {0}";

        /// <summary>
        /// Display title of the auto-generated AsyncAPI document in the dropdown (default: "Async Events").
        /// </summary>
        public string AsyncApiTitle { get; set; } = "Async Events";

        /// <summary>
        /// Display title of the Development-only Dev Events Playground document in the dropdown (default: "Events Test").
        /// </summary>
        public string DevEventPlaygroundTitle { get; set; } = "Events Test";

        /// <summary>
        /// Optional prefixes stripped from channel addresses when generating short AsyncAPI sidebar titles
        /// (e.g. ["asb.event."]). The full broker address is always preserved in channel.address.
        /// </summary>
        public List<string> ChannelTitleTrimPrefixes { get; set; } = [];

        /// <summary>
        /// When true (default), events without an explicit [AsyncApiEvent(Tag = "...")] are automatically
        /// grouped by the first word of their display title (e.g. "Document Created" -> "Document")
        /// instead of falling back to the transport protocol name.
        /// </summary>
        public bool AutoGroupEventsByFirstWord { get; set; } = true;
    }

    public class ExternalDocumentSetting
    {
        public string Name { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string Url { get; set; } = string.Empty;
        public bool IsDefault { get; set; }
        public bool IsAsyncApi { get; set; }
    }
}
