using Microsoft.Extensions.DependencyInjection;
using Spark.Libraries.MessageQueues.RedisPubSub.Services;

namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    internal sealed class RedisDevEventPublisher : IDevEventPublisher
    {
        public bool CanHandle(string protocol) =>
            string.Equals(protocol, "redis", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(protocol, "rediss", StringComparison.OrdinalIgnoreCase);

        public async Task PublishAsync(
            AsyncApiOperationDescriptor operation,
            object message,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var redisPublisher = serviceProvider.GetService<IRedisPublishService>()
                ?? throw new InvalidOperationException(
                    "IRedisPublishService is not registered in DI. Configure Redis Pub/Sub before publishing test events.");

            await redisPublisher.PublishAsync(operation.ChannelAddress, operation.MessageName, message);
        }
    }
}
