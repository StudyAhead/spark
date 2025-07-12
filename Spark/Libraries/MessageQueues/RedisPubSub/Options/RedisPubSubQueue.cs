using Spark.Libraries.BackgroundServices.BackgroundTask;
using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Spark.Core.SeedWorks.Abstractions;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Options
{
    public class RedisPubSubQueue : BackgroundTaskQueue
    {
        private readonly ILogger<RedisPubSubQueue> _logger;

        public RedisPubSubQueue(ILogger<RedisPubSubQueue> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Method to queue a message for processing by a specific handler type.
        /// </summary>
        /// <param name="message"></param>
        /// <param name="handlerType"></param>
        /// <param name="serviceProvider"></param>
        /// <returns></returns>
        public Task QueueMessageProcessing(RedisMessage message, Type handlerType, IServiceProvider serviceProvider)
        {
            return QueueWorkItem(async (cancellationToken) =>
            {
                using var scope = serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetService(handlerType);

                if (handler == null)
                {
                    _logger.LogWarning("Handler {HandlerType} not found in DI container", handlerType.Name);
                    return;
                }

                // Xử lý dựa trên loại handler
                try
                {
                    if (handler is IRedisMessageHandler redisHandler)
                    {
                        await redisHandler.HandleMessageAsync(message, cancellationToken);
                    } else
                    {
                        // Kiểm tra nếu là ITypedMessageHandler<T>
                        var interfaces = handlerType.GetInterfaces()
                            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>));

                        foreach (var interfaceType in interfaces)
                        {
                            var payloadType = interfaceType.GetGenericArguments()[0];
                            var payload = message.GetPayloadAs(payloadType);

                            if (payload != null)
                            {
                                // Gọi dynamic HandleMessageAsync
                                var method = interfaceType.GetMethod("HandleMessageAsync");
                                await (Task)method!.Invoke(handler, new[] { payload, message.Type, cancellationToken })!;
                                break;
                            }
                        }
                    }
                } catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message with handler {HandlerType}", handlerType.Name);
                }
            });
        }
    }
}
