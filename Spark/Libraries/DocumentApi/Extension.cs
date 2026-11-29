using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Scalar.AspNetCore;
using Spark.Libraries.DocumentApi.AsyncApi;
using Spark.Libraries.DocumentApi.AsyncApi.DevPlayground;
using Spark.Libraries.DocumentApi.Scalar;

namespace Spark.Libraries.DocumentApi
{
    public static class ScalarConfig
    {
        public static void UseScalar(
            this WebApplication app,
            Action<ScalarOptions>? scalarOption = null,
            string endpointPrefix = "/scalar")
        {
            app.MapOpenApi().WithDocumentPerVersion();
            app.MapAsyncApi();
            app.MapDevEventPlayground();

            app.MapScalarApiReference(endpointPrefix, (options, httpContext) =>
            {
                var configurators = httpContext.RequestServices.GetServices<IScalarOptionsConfigurator>();
                foreach (var configurator in configurators)
                {
                    configurator.Configure(options, httpContext);
                }

                scalarOption?.Invoke(options);
            });
        }
    }
}
