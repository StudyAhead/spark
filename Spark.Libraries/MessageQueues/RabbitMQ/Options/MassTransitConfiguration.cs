using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using System.Reflection;

namespace Spark.Libraries.MessageQueues.RabbitMQ.Options
{
    public static class MassTransitConfiguration
    {
        public static void AddMassTransitWithRabbitMq(
            this IServiceCollection services,
            IConfiguration configuration,
            params Assembly[] consumerAssemblies)
        {
            // Bind RabbitMQ options from configuration
            services.Configure<RabbitMqSetting>(configuration.GetSection(nameof(RabbitMqSetting)));
            services.AddSingleton(resolver =>
                resolver.GetRequiredService<IOptions<RabbitMqSetting>>().Value);

            services.AddMassTransit(x =>
            {
                // Register all consumers from provided assemblies
                foreach (var assembly in consumerAssemblies)
                {
                    x.AddConsumers(assembly);
                }

                x.UsingRabbitMq((context, cfg) =>
                {
                    var options = context.GetRequiredService<RabbitMqSetting>();

                    cfg.Host(options.Host, h =>
                    {
                        h.Username(options.Username);
                        h.Password(options.Password);
                    });
                });
            });

            services.AddMassTransitHostedService();
        }
    }
}
