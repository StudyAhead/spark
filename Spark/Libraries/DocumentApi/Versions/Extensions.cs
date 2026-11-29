using Asp.Versioning;
using Microsoft.Extensions.DependencyInjection;
using Spark.Core.Constants;

namespace Spark.Libraries.DocumentApi.Versions
{
    public static class ApiVersionConfig
    {
        public static IApiVersioningBuilder AddAPIVersioning(this IServiceCollection services)
        {
            return services.AddApiVersioning(opt =>
            {
                opt.AssumeDefaultVersionWhenUnspecified = true;
                opt.DefaultApiVersion = new ApiVersion(1);
                opt.ReportApiVersions = true;
                opt.ApiVersionReader = ApiVersionReader.Combine(
                        new HeaderApiVersionReader(SystemConstant.HeaderApiVersion),
                        new QueryStringApiVersionReader(SystemConstant.HeaderApiVersion),
                        new UrlSegmentApiVersionReader()
                );
            }).AddMvc()
            .AddApiExplorer(opt =>
            {
                opt.GroupNameFormat = "'v'V";
                opt.SubstituteApiVersionInUrl = true;
            });
        }
    }
}
