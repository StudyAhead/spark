using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal static class AsyncApiEndpoints
    {
        internal const string DefaultDocumentName = "events";
        internal const string RouteTemplate = "/asyncapi/{documentName}.json";

        internal static string BuildDocumentRoute(string documentName = DefaultDocumentName) =>
            $"/asyncapi/{documentName}.json";

        internal static bool IsEnabled(IServiceProvider serviceProvider)
        {
            var setting = serviceProvider.GetService<IOptions<DocumentApiSetting>>()?.Value;
            if (setting is { EnableAsyncApi: false })
            {
                return false;
            }

            var generator = serviceProvider.GetService<IAsyncApiDocumentGenerator>();
            return generator is not null && generator.HasOperations(serviceProvider);
        }

        public static void MapAsyncApi(this WebApplication app)
        {
            app.MapGet(RouteTemplate, (string documentName, HttpContext httpContext) =>
            {
                if (!string.Equals(documentName, DefaultDocumentName, StringComparison.OrdinalIgnoreCase))
                {
                    return Results.NotFound();
                }

                if (!IsEnabled(httpContext.RequestServices))
                {
                    return Results.NotFound();
                }

                var generator = httpContext.RequestServices.GetRequiredService<IAsyncApiDocumentGenerator>();
                return Results.Json(generator.Generate(httpContext.RequestServices));
            }).ExcludeFromDescription();
        }
    }
}
