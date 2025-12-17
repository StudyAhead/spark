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

            if(redisSettings is not null)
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

                    // Register IConnectionMultiplexer (Singleton - Use generally connection)
                    builder.Services.AddKeyedSingleton<IConnectionMultiplexer>(
                        redisSetting.ClientName,
                        (sp, key) => ConnectionMultiplexer.Connect(option)
                    );

                    // Register ICacheService (Scoped - inject by request)
                    builder.Services.AddKeyedScoped<ICacheService>(
                    redisSetting.ClientName,
                    (sp, key) => new CacheService(
                        sp.GetRequiredKeyedService<IConnectionMultiplexer>(key)));
                }

                // Default cache
                var defaultInstance = redisSettings.FirstOrDefault();
                builder.Services.AddScoped<ICacheService>(sp =>
                    sp.GetRequiredKeyedService<ICacheService>(defaultInstance));
            }
        }
    }
}
