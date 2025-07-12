using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Spark.Core.Constants;
using Spark.Libraries.BackgroundServices.Settings;
using Spark.Libraries.Cache;
using Spark.Libraries.Configurations;
using Spark.Libraries.DocumentApi;
using Spark.Libraries.DocumentApi.Settings;
using Spark.Libraries.DocumentApi.Swagger;
using Spark.Libraries.Middlewares;

namespace Spark.Libraries
{
    public static class DependencyInjection
    {
        public static void AddLibrary(this WebApplicationBuilder builder)
        {
            // Add global exception middleware
            builder.Services.AddScoped<GlobalException>();
            builder.Services.AddControllers();

            // Set up AutoMapper
            builder.Services.AddAutoMapper(AppDomain.CurrentDomain.GetAssemblies());

            // Set up configuration
            builder.Services.Configure<DocumentApiSetting>(builder.Configuration.GetSection(nameof(DocumentApiSetting)));
            builder.Services.Configure<WorkerSetting>(builder.Configuration.GetSection(nameof(WorkerSetting)));

            // Set up swagger
            builder.Services.AddSwagger(builder.Configuration);

            // Set up caching Redis
            builder.AddRedis();

            // Set up cors
            builder.AddCors();

            // Anothers
            builder.Services.AddAuthorization();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen();
        }

        public static async Task UseLibrary(this WebApplication app)
        {
            // Use custom middleware for error handling
            app.UseMiddleware<GlobalException>();

            // Anothers
            app.UseCors(SystemConstant.CorsPolicyName);

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment() || app.Environment.IsProduction())
            {
                app.UseScalar();
            }

            app.UseHttpsRedirection();

            app.UseAuthentication();

            app.UseAuthorization();

            app.MapControllers();

            await app.RunAsync();
        }

    }
}
