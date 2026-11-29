using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.Cache.Settings;
using Spark.Libraries.MessageQueues.RabbitMQ.Options;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal sealed class ConfigurationAsyncApiServerProvider : IAsyncApiServerProvider
    {
        public IEnumerable<AsyncApiServerDescriptor> GetServers(IServiceProvider serviceProvider)
        {
            var configuration = serviceProvider.GetService<IConfiguration>();
            if (configuration is null)
            {
                yield break;
            }

            var rabbitSection = configuration.GetSection(nameof(RabbitMqSetting));
            if (rabbitSection.Exists())
            {
                var rabbit = rabbitSection.Get<RabbitMqSetting>();
                if (rabbit is not null && !string.IsNullOrWhiteSpace(rabbit.Host))
                {
                    var pathname = string.IsNullOrWhiteSpace(rabbit.VirtualHost)
                        ? null
                        : $"/{rabbit.VirtualHost.TrimStart('/')}";

                    yield return new AsyncApiServerDescriptor(
                        Name: "rabbitmq",
                        Host: $"{rabbit.Host}:{rabbit.Port}",
                        Protocol: rabbit.UseSsl ? "amqps" : "amqp",
                        Pathname: pathname,
                        Description: "RabbitMQ Message Broker");
                }
            }

            var redisSection = configuration.GetSection(nameof(RedisSetting));
            if (redisSection.Exists())
            {
                var redisList = redisSection.Get<List<RedisSetting>>();
                if (redisList is not { Count: > 0 })
                {
                    var singleRedis = redisSection.Get<RedisSetting>();
                    if (singleRedis is not null && !string.IsNullOrWhiteSpace(singleRedis.Host))
                    {
                        redisList = [singleRedis];
                    }
                }

                if (redisList is not null)
                {
                    foreach (var redis in redisList.Where(r => !string.IsNullOrWhiteSpace(r.Host)))
                    {
                        var serverKey = string.IsNullOrWhiteSpace(redis.ClientName)
                            ? "redis"
                            : $"redis_{AsyncApiNamingHelper.SanitizeKey(redis.ClientName)}";

                        yield return new AsyncApiServerDescriptor(
                            Name: serverKey,
                            Host: $"{redis.Host}:{redis.Port}",
                            Protocol: redis.UseSsl ? "rediss" : "redis",
                            Description: string.IsNullOrWhiteSpace(redis.ClientName)
                                ? "Redis Pub/Sub Broker"
                                : $"Redis Pub/Sub Broker ({redis.ClientName})");
                    }
                }
            }
        }
    }
}
