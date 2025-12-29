using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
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
            var configuration = builder.Configuration;
            var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
            if (allowedOrigins == null || allowedOrigins.Length == 0)
            {
                allowedOrigins = ConstantExtension.GetUrls(typeof(HostConstant.LocalHost));
                if (builder.Environment.IsProduction())
                {
                    allowedOrigins = ConstantExtension.GetUrls(typeof(HostConstant.Production));
                }
            }

            builder.Services.AddCors(options =>
            {
                options.AddPolicy(SystemConstant.CorsPolicyName, policy =>
                    policy.WithOrigins(allowedOrigins)
                          .AllowAnyHeader()
                          .AllowAnyMethod()
                );
            });
        }
    }
}
