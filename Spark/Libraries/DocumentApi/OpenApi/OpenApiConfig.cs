using Asp.Versioning;
using Asp.Versioning.OpenApi.Transformers;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Spark.Libraries.DocumentApi.AsyncApi;
using Spark.Libraries.DocumentApi.AsyncApi.DevPlayground;
using Spark.Libraries.DocumentApi.Scalar;
using Spark.Libraries.DocumentApi.Versions;

namespace Spark.Libraries.DocumentApi.OpenApi
{
    public static class OpenApiConfig
    {
        public static void AddOpenApiDocument(
            this IServiceCollection services,
            IConfiguration config,
            Action<OpenApiOptions>? configureOptions = null)
        {
            services.AddAPIVersioning()
                .AddOpenApi(options =>
                {
                    options.Document.AddDocumentTransformer<DocumentInfoTransformer>();
                    options.Document.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
                    configureOptions?.Invoke(options.Document);
                });

            services.Replace(ServiceDescriptor.Singleton<XmlCommentsTransformer>(
                _ => SafeXmlCommentsTransformer.CreateForEntryAssembly()));

            services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IAsyncApiOperationProvider, AttributeAsyncApiOperationProvider>());
            services.TryAddEnumerable(
                ServiceDescriptor.Singleton<IAsyncApiServerProvider, ConfigurationAsyncApiServerProvider>());
            services.TryAddSingleton<IAsyncApiDocumentGenerator, AsyncApiDocumentGenerator>();

            services.TryAddEnumerable(new[]
            {
                ServiceDescriptor.Singleton<IDevEventPublisher, MassTransitDevEventPublisher>(),
                ServiceDescriptor.Singleton<IDevEventPublisher, RedisDevEventPublisher>()
            });
            services.TryAddSingleton<IDevEventPlaygroundDocumentGenerator, DevEventPlaygroundDocumentGenerator>();

            services.TryAddEnumerable(new[]
            {
                ServiceDescriptor.Singleton<IScalarOptionsConfigurator, ScalarDocumentConfigurator>(),
                ServiceDescriptor.Singleton<IScalarOptionsConfigurator, ScalarThemeConfigurator>(),
                ServiceDescriptor.Singleton<IScalarOptionsConfigurator, ScalarBrandingConfigurator>()
            });
        }

        public static IServiceCollection ConfigureAsyncApiDiscovery(
            this IServiceCollection services,
            Action<AsyncApiDiscoveryOptions> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);
            services.Configure(configure);
            return services;
        }
    }
}
