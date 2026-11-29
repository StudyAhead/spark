using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.BackgroundServices.Workers;
using Spark.Libraries.MessageQueues.RedisPubSub.Options;
using Spark.Libraries.MessageQueues.RedisPubSub.Services;
using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;
using Spark.Libraries.RetryStragety;
using System.Reflection;

namespace Spark.Libraries.MessageQueues.RedisPubSub
{
    public static class RedisPubSubExtensions
    {
        /// <summary>
        /// Register both publisher and subscriber Redis
        /// </summary>
        ///
        public static IServiceCollection AddRedisPubSub(this IServiceCollection services, IConfiguration configuration)
        {
            // Register Redis Pub/Sub services
            services.AddSingleton<IRedisPublishService, RedisPublishService>();
            services.AddSingleton<RedisPubSubQueue>();
            services.AddSingleton<RedisSubscriberBackgroundService>();

            // Register background services
            services.AddHostedService(provider => provider.GetRequiredService<RedisSubscriberBackgroundService>());
            services.AddHostedService<WorkerService<RedisPubSubQueue>>();

            // Register resilience pipelines for Redis Pub/Sub
            services.AddResiliencePipelines(configuration);

            return services;
        }

        /// <summary>
        /// Register only Redis Publisher
        /// </summary>
        public static IServiceCollection AddRedisPublisher(this IServiceCollection services, IConfiguration configuration)
        {
            // Register resilience pipelines for Redis Pub/Sub
            services.AddResiliencePipelines(configuration);

            services.AddSingleton<IRedisPublishService, RedisPublishService>();
            return services;
        }

        /// <summary>
        /// Register only Redis Subscriber
        /// </summary>
        public static IServiceCollection AddRedisSubscriber(this IServiceCollection services, IConfiguration configuration)
        {
            services.AddSingleton<RedisPubSubQueue>();
            services.AddSingleton<RedisSubscriberBackgroundService>();

            services.AddHostedService(provider => provider.GetRequiredService<RedisSubscriberBackgroundService>());
            services.AddHostedService<WorkerService<RedisPubSubQueue>>();

            // Register resilience pipelines for Redis Pub/Sub
            services.AddResiliencePipelines(configuration);

            return services;
        }

        /// <summary>
        /// Scan and register all Redis message handlers from assemblies specification
        /// </summary>
        public static IServiceCollection AddRedisMessageHandlers(this IServiceCollection services, params Assembly[] assemblies)
        {
            // If no assemblies specified, use the calling assembly
            if (assemblies == null || assemblies.Length == 0)
            {
                assemblies = new[] { Assembly.GetCallingAssembly() };
            }

            // Find and register all Redis message handlers
            HandlerDiscovery.DiscoverAndRegisterHandlers(services, assemblies);

            return services;
        }

        /// <summary>
        /// Register a Redis message handler specification
        /// </summary>
        public static IServiceCollection AddRedisMessageHandler<THandler>(this IServiceCollection services, string channel)
            where THandler : class, IRedisMessageHandler
        {
            services.AddScoped<THandler>();
            services.AddScoped<IRedisMessageHandler, THandler>();

            return services;
        }
    }
}
