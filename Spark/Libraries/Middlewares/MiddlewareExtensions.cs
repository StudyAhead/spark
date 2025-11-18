using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;

namespace Spark.Libraries.Middlewares
{
    /// <summary>
    /// Extension methods for registering middlewares
    /// </summary>
    public static class MiddlewareExtensions
    {
        /// <summary>
        /// Add pagination metadata middleware to automatically serialize pagination metadata to response header
        /// </summary>
        public static IApplicationBuilder UsePaginationMetadata(this IApplicationBuilder app)
        {
            return app.UseMiddleware<PaginationMetadataMiddleware>();
        }

        /// <summary>
        /// Add global exception handler middleware for consistent error handling
        /// </summary>
        /// <remarks>
        /// This middleware should be added early in the pipeline to catch all unhandled exceptions.
        /// It provides:
        /// - Structured error responses
        /// - Environment-aware error details (dev vs production)
        /// - Proper HTTP status codes
        /// - Comprehensive logging
        /// </remarks>
        public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
        {
            return app.UseMiddleware<GlobalException>();
        }

        /// <summary>
        /// Configures a global exception handler middleware (legacy method name - use UseGlobalExceptionHandler instead)
        /// </summary>
        [Obsolete("Use UseGlobalExceptionHandler instead", false)]
        public static void ConfigureExceptionHandler(this IApplicationBuilder app)
        {
            app.UseMiddleware<GlobalException>();
        }

        /// <summary>
        /// Register middleware services to dependency injection container
        /// </summary>
        public static IServiceCollection AddMiddlewares(this IServiceCollection services)
        {
            services.AddTransient<GlobalException>();
            services.AddTransient<PaginationMetadataMiddleware>();
            
            return services;
        }
    }
}
