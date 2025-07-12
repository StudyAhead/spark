using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using StackExchange.Redis;
using System.Text.Json;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Services
{
    public class RedisPublishService : IRedisPublishService
    {
        private readonly IConnectionMultiplexer _connectionMultiplexer;

        public RedisPublishService(IConnectionMultiplexer connectionMultiplexer)
        {
            _connectionMultiplexer = connectionMultiplexer;
        }

        public async Task PublishAsync<T>(string channel, string type, T payload)
        {
            var message = RedisMessage.Create(channel, type, payload);
            await PublishAsync(channel, message);
        }

        public async Task PublishAsync(string channel, RedisMessage message)
        {
            var subscriber = _connectionMultiplexer.GetSubscriber();
            await subscriber.PublishAsync(channel, JsonSerializer.Serialize(message));
        }
    }
}
