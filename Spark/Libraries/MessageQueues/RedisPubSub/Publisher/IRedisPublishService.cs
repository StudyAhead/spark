using Spark.Libraries.MessageQueues.RedisPubSub.Options;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Services
{
    public interface IRedisPublishService
    {
        /// <summary>
        /// Publish a message to the specified Redis channel using the configured resilience pipeline.
        /// </summary>
        Task<bool> PublishAsync<T>(string channel, string type, T payload, RedisPublishOptions? options = null);
    }
}
