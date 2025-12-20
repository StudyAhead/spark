using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.Cache.Services;
using Spark.Libraries.Cache.Settings;
using StackExchange.Redis;

namespace Spark.Libraries.Cache
{
    public static class RedisConfig
    {
        public static void AddRedis(this WebApplicationBuilder builder)
        {
            var redisSettings = builder.Configuration.GetSection(nameof(RedisSetting)).Get<RedisSetting[]>();

            if(redisSettings is not null && redisSettings.Length > 0)
            {
                foreach (var redisSetting in redisSettings)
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

                    // Register IConnectionMultiplexer (Singleton)
                    builder.Services.AddKeyedSingleton<IConnectionMultiplexer>(
                        redisSetting.ClientName,
                        (sp, key) => ConnectionMultiplexer.Connect(option)
                    );

                    // Register ICacheService (Singleton - thread-safe for Redis)
                    builder.Services.AddKeyedSingleton<ICacheService>(
                    redisSetting.ClientName,
                    (sp, key) => new CacheService(
                        sp.GetRequiredKeyedService<IConnectionMultiplexer>(key)));
                }

                // Default cache
                var defaultClientName = redisSettings[0].ClientName;
                
                builder.Services.AddSingleton<IConnectionMultiplexer>(sp =>
                    sp.GetRequiredKeyedService<IConnectionMultiplexer>(defaultClientName));

                builder.Services.AddSingleton<ICacheService>(sp =>
                    sp.GetRequiredKeyedService<ICacheService>(defaultClientName));
            }
        }
    }
}
