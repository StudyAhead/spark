using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Scalar.AspNetCore;
using Spark.Libraries.DocumentApi.AsyncApi;
using Spark.Libraries.DocumentApi.AsyncApi.DevPlayground;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.Scalar
{
    internal sealed class ScalarDocumentConfigurator : IScalarOptionsConfigurator
    {
        public void Configure(ScalarOptions options, HttpContext httpContext)
        {
            var registeredNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var hasDefault = false;

            var setting = httpContext.RequestServices
                .GetService<IOptions<DocumentApiSetting>>()?.Value
                ?? new DocumentApiSetting();

            if (setting.Documents is { Count: > 0 })
            {
                foreach (var document in setting.Documents)
                {
                    if (string.IsNullOrWhiteSpace(document.Name) || string.IsNullOrWhiteSpace(document.Url))
                    {
                        continue;
                    }

                    if (!registeredNames.Add(document.Name))
                    {
                        continue;
                    }

                    var title = string.IsNullOrWhiteSpace(document.Title)
                        ? document.Name
                        : document.Title;

                    var isDefault = document.IsDefault && !hasDefault;
                    if (isDefault)
                    {
                        hasDefault = true;
                    }

                    if (document.IsAsyncApi)
                    {
                        options.AddAsyncApiDocument(document.Name, title, document.Url, isDefault: isDefault);
                    }
                    else
                    {
                        options.AddDocument(document.Name, title, document.Url, isDefault: isDefault);
                    }
                }
            }

            var scalarSetting = setting.Scalar ?? new ScalarUiSetting();

            var provider = httpContext.RequestServices.GetService<IApiVersionDescriptionProvider>();
            if (provider is { ApiVersionDescriptions.Count: > 0 })
            {
                foreach (var description in provider.ApiVersionDescriptions)
                {
                    if (!registeredNames.Add(description.GroupName))
                    {
                        continue;
                    }

                    var isDefault = !hasDefault;
                    hasDefault = true;

                    var versionLabel = description.GroupName.ToUpperInvariant();
                    var openApiTitle = FormatOpenApiTitle(scalarSetting.OpenApiTitleFormat, versionLabel);

                    options.AddDocument(
                        description.GroupName,
                        openApiTitle,
                        $"/openapi/{description.GroupName}.json",
                        isDefault: isDefault);
                }
            }

            if (AsyncApiEndpoints.IsEnabled(httpContext.RequestServices) &&
                registeredNames.Add(AsyncApiEndpoints.DefaultDocumentName))
            {
                var isDefault = !hasDefault;
                hasDefault = true;

                var asyncApiTitle = string.IsNullOrWhiteSpace(scalarSetting.AsyncApiTitle)
                    ? "Async Events"
                    : scalarSetting.AsyncApiTitle.Trim();

                options.AddAsyncApiDocument(
                    AsyncApiEndpoints.DefaultDocumentName,
                    asyncApiTitle,
                    AsyncApiEndpoints.BuildDocumentRoute(),
                    isDefault: isDefault);
            }

            if (DevEventPlaygroundEndpoints.IsPlaygroundEnabled(httpContext.RequestServices) &&
                registeredNames.Add(DevEventPlaygroundDocumentGenerator.DocumentName))
            {
                var isDefault = !hasDefault;
                var playgroundTitle = string.IsNullOrWhiteSpace(scalarSetting.DevEventPlaygroundTitle)
                    ? "Events Test"
                    : scalarSetting.DevEventPlaygroundTitle.Trim();

                options.AddDocument(
                    DevEventPlaygroundDocumentGenerator.DocumentName,
                    playgroundTitle,
                    DevEventPlaygroundDocumentGenerator.DocumentRoute,
                    isDefault: isDefault);
            }
        }

        private static string FormatOpenApiTitle(string? format, string versionLabel)
        {
            if (string.IsNullOrWhiteSpace(format))
            {
                return $"API {versionLabel}";
            }

            return format.Contains("{0}", StringComparison.Ordinal)
                ? format.Replace("{0}", versionLabel, StringComparison.Ordinal)
                : $"{format.Trim()} {versionLabel}";
        }
    }
}
