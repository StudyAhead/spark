using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.RetryStragety.Options;
using Spark.Libraries.RetryStragety.Services;
using Spark.Libraries.RetryStragety.Settings;

namespace Spark.Libraries.RetryStragety
{
    /// <summary>
    /// Extension methods for registering resilience pipelines in ASP.NET Core dependency injection.
    /// </summary>
    public static class ResilienceExtensions
    {
        /// <summary>
        /// Read "ResiliencePipelines" section (array) from configuration and register factory singleton.
        /// Also wires up ChangeToken to update factory configs at runtime if configuration reloads.
        /// </summary>
        public static IServiceCollection AddResiliencePipelines(this IServiceCollection services, IConfiguration configuration)
        {
            ResilienceDefaults.MergeFromConfiguration(configuration);

            services.AddSingleton<IResiliencePipelineFactory, ResiliencePipelineFactory>();

            return services;
        }
    }
}
