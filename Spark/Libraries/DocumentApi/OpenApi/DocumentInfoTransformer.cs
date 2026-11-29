using Asp.Versioning.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.OpenApi
{
    internal sealed class DocumentInfoTransformer(
        IOptions<DocumentApiSetting> options,
        IApiVersionDescriptionProvider? versionDescriptionProvider = null) : IOpenApiDocumentTransformer
    {
        private readonly DocumentApiSetting _documentApiSetting = options.Value;

        public Task TransformAsync(
            OpenApiDocument document,
            OpenApiDocumentTransformerContext context,
            CancellationToken cancellationToken)
        {
            var description = versionDescriptionProvider?.ApiVersionDescriptions
                .FirstOrDefault(d => string.Equals(d.GroupName, context.DocumentName, StringComparison.OrdinalIgnoreCase));

            var versionLabel = description is not null
                ? description.ApiVersion.ToString()
                : context.DocumentName;

            var titleBase = string.IsNullOrWhiteSpace(_documentApiSetting.Title)
                ? "API"
                : _documentApiSetting.Title;

            var info = new OpenApiInfo
            {
                Title = $"{titleBase} v{versionLabel}",
                Version = versionLabel,
                Description = _documentApiSetting.Description
            };

            if (!string.IsNullOrWhiteSpace(_documentApiSetting.ContactName) ||
                !string.IsNullOrWhiteSpace(_documentApiSetting.ContactEmail))
            {
                info.Contact = new OpenApiContact
                {
                    Name = _documentApiSetting.ContactName,
                    Email = _documentApiSetting.ContactEmail,
                    Url = Uri.TryCreate(_documentApiSetting.ContactUrl, UriKind.Absolute, out var contactUri)
                        ? contactUri
                        : null
                };
            }

            if (!string.IsNullOrWhiteSpace(_documentApiSetting.LicenseName))
            {
                info.License = new OpenApiLicense
                {
                    Name = _documentApiSetting.LicenseName,
                    Url = Uri.TryCreate(_documentApiSetting.LicenseUrl, UriKind.Absolute, out var licenseUri)
                        ? licenseUri
                        : null
                };
            }

            document.Info = info;

            return Task.CompletedTask;
        }
    }
}
