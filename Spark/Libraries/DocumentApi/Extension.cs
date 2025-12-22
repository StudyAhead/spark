using Microsoft.AspNetCore.Builder;
using Microsoft.OpenApi.Models;
using Scalar.AspNetCore;
using Swashbuckle.AspNetCore.Swagger;

namespace Spark.Libraries.DocumentApi
{
    public static class ScalarConfig
    {
        public static void UseScalar(this WebApplication app, Action<ScalarOptions>? scalarOption = null, Action<SwaggerOptions>? swaggerOption = null)
        {
            app.UseSwagger(options =>
            {
                options.RouteTemplate = "/openapi/{documentName}.json";
                options.PreSerializeFilters.Add((swagger, httpReq) =>
                {
                    swagger.Servers.Add(new OpenApiServer { Url = $"{httpReq.Scheme}://{httpReq.Host.Value}" });
                });
                swaggerOption?.Invoke(options);
            });

            app.MapScalarApiReference(options =>
            {
                options.EndpointPathPrefix = "/scalar/{documentName}";
                scalarOption?.Invoke(options);
            });
        }
    }
}
