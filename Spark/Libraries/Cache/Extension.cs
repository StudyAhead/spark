using Confluent.Kafka;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.Cache.Settings;
using StackExchange.Redis;
using System.Xml.Linq;

namespace Spark.Libraries.Cache
{
    public static class RedisConfig
    {
        public static void AddRedis(this WebApplicationBuilder builder)
        {
            var redisSettings = builder.Configuration.GetSection(nameof(RedisSetting)).Get<RedisSetting[]>();

            if(redisSettings is not null)
            {
                foreach (var redisSetting in redisSettings)
                {
                    builder.Services.AddKeyedSingleton<IDistributedCache>(redisSetting.ClientName, (sp, key) =>
                    {
                        var option = new ConfigurationOptions
                        {
                            ClientName = redisSetting.ClientName,
                            EndPoints = { { redisSetting.Host, redisSetting.Port } },
                            User = redisSetting.User,
                            Password = redisSetting.Password,
                            AbortOnConnectFail = false,
                            Ssl = redisSetting.UseSsl,
                            ConnectTimeout = redisSetting.ConnectTimeout,
                            IncludeDetailInExceptions = true
                        };
                        var cacheOption = new RedisCacheOptions()
                        {
                            ConfigurationOptions = option,
                            InstanceName = redisSetting.ClientName
                        };
                        return new RedisCache(cacheOption);
                    });
                }

                // Default cache
                var defaultInstance = redisSettings.FirstOrDefault();
                builder.Services.AddSingleton<IDistributedCache>(sp =>
                    sp.GetRequiredKeyedService<IDistributedCache>(defaultInstance));
            }
        }
    }
}
