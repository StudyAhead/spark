using Spark.Libraries.MessageQueues.RedisPubSub.Settings;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Services
{
    public interface IRedisPublishService
    {
        Task PublishAsync<T>(string channel, string type, T payload);
        Task PublishAsync(string channel, RedisMessage message);
    }
}
