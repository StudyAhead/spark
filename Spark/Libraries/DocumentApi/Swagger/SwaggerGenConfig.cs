using Asp.Versioning.ApiExplorer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi.Models;
using Spark.Libraries.DocumentApi.Settings;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Spark.Libraries.DocumentApi.Swagger
{
    public class SwaggerGenConfig : IConfigureNamedOptions<SwaggerGenOptions>
    {
        private readonly IApiVersionDescriptionProvider _provider;
        private readonly DocumentApiSetting _documentApiSetting;

        public SwaggerGenConfig(IApiVersionDescriptionProvider provider,
            IOptions<DocumentApiSetting> options)
        {
            _provider = provider;
            _documentApiSetting = options.Value;
        }

        public void Configure(string? name, SwaggerGenOptions options)
        {
            Configure(options);
        }

        public void Configure(SwaggerGenOptions options)
        {
            foreach (var description in _provider.ApiVersionDescriptions)
            {
                options.SwaggerDoc(description.GroupName, new OpenApiInfo
                {
                    Title = $"{_documentApiSetting.Title} v{description.ApiVersion}",
                    Version = description.ApiVersion.ToString(),
                    Description = _documentApiSetting.Description,
                    Contact = new OpenApiContact
                    {
                        Name = "Admin",
                        Email = "support.study@gmail.com",
                        Url = new("https://max-h.vercel.app")
                    },
                    License = new() { Name = "MIT", Url = new("https://opensource.org/licenses/MIT") },
                });
            }
        }
    }
}
