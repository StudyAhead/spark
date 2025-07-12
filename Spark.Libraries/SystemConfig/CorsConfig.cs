using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Spark.Core.Constants;
using Spark.Core.Extensions;

namespace Spark.Libraries.Configurations
{
    public static class CorsConfig
    {
        public static void AddCors(this WebApplicationBuilder builder)
        {
            var origins = ConstantExtension.GetUrls(typeof(HostConstant.LocalHost));

            if (builder.Environment.IsProduction())
            {
                origins = ConstantExtension.GetUrls(typeof(HostConstant.Production));
            }

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(SystemConstant.CorsPolicyName, policy =>
                  policy.WithOrigins(origins)
                        .AllowAnyHeader()
                        .AllowAnyMethod()
                );
            });
        }
    }
}
