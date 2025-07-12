using Spark.Libraries.MessageQueues.RedisPubSub.Settings;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Subscriber
{
    public interface IRedisMessageHandler
    {
        Task HandleMessageAsync(RedisMessage message, CancellationToken cancellationToken);
    }
}
