using FluentValidation;
using Spark.Libraries.Mediatr.Behaviors;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using RookieShop.Persistence;
using System.Reflection;

namespace Spark.Libraries.Mediatr
{
    public static class MediatrConfig
    {
        public static void AddMediatr(this IServiceCollection services, Assembly assembly)
        {
            services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());

            services.AddMediatR(cfg =>
            {
                cfg.RegisterServicesFromAssembly(assembly);
                cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TxBehavior<,>), ServiceLifetime.Scoped);
                cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(CachingBehavior<,>), ServiceLifetime.Scoped);
                cfg.AddOpenBehavior(typeof(ValidationBehaviour<,>));
            });

        }
    }
}
