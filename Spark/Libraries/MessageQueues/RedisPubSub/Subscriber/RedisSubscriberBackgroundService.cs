using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Spark.Libraries.MessageQueues.RedisPubSub.Options;
using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using StackExchange.Redis;
using System.Text.Json;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Subscriber
{
    public class RedisSubscriberBackgroundService : BackgroundService
    {
        private readonly IConnectionMultiplexer _connectionMultiplexer;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<RedisSubscriberBackgroundService> _logger;
        private readonly RedisPubSubQueue _taskQueue;
        private readonly Dictionary<string, List<HandlerInfo>> _handlers;

        public RedisSubscriberBackgroundService(
            IConnectionMultiplexer connectionMultiplexer,
            IServiceProvider serviceProvider,
            RedisPubSubQueue taskQueue,
            ILogger<RedisSubscriberBackgroundService> logger)
        {
            _connectionMultiplexer = connectionMultiplexer;
            _serviceProvider = serviceProvider;
            _taskQueue = taskQueue;
            _logger = logger;

            // Discovery hadndlers from DI Container
            _handlers = HandlerDiscovery.GetChannelHandlers(serviceProvider);
            Logs();
        }

        public int SubscribedChannelCount => _handlers.Count;

        private void Logs()
        {
            if (_handlers.Count == 0)
            {
                _logger.LogWarning("No Redis message handlers found. Ensure handlers are registered correctly.");
            } else
            {
                _logger.LogInformation("Found {HandlerCount} Redis message handlers", _handlers.Count);
            }

            foreach (var handler in _handlers)
            {
                _logger.LogInformation("[Subcsriber] Found {HandlerCount} handlers for channel {Channel}",
                    handler.Value.Count, handler.Key);
            }
        }

        public void RegisterHandler<THandler>(string channel) where THandler : IRedisMessageHandler
        {
            if (!_handlers.ContainsKey(channel))
            {
                _handlers[channel] = new List<HandlerInfo>();
            }

            _handlers[channel].Add(new HandlerInfo { Type = typeof(THandler), MessageType = "*" });
            _logger.LogInformation("Registered handler {Handler} for channel {Channel}", typeof(THandler).Name, channel);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var subscriber = _connectionMultiplexer.GetSubscriber();

            foreach (var channelEntry in _handlers)
            {
                var channel = channelEntry.Key;
                await subscriber.SubscribeAsync(channel, async (redisChannel, value) =>
                {
                    try
                    {
                        if (!value.HasValue)
                        {
                            _logger.LogWarning("Received null or empty message from channel {Channel}", channel);
                            return;
                        }

                        var message = JsonSerializer.Deserialize<RedisMessage>(value);
                        if (message == null)
                        {
                            _logger.LogWarning("Failed to deserialize message from channel {Channel}", channel);
                            return;
                        }

                        // Select handler suitable for message type
                        var eligibleHandlers = channelEntry.Value
                            .Where(h => h.MessageType == "*" || h.MessageType == message.Type)
                            .ToList();

                        foreach (var handlerInfo in eligibleHandlers)
                        {
                            await _taskQueue.QueueMessageProcessing(message, handlerInfo.Type, _serviceProvider);
                            _logger.LogDebug("Queued message of type {MessageType} for handler {Handler}",
                                message.Type, handlerInfo.Type.Name);
                        }
                    } catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing Redis message from channel {Channel}", channel);
                    }
                });

                _logger.LogInformation("Subscribed to Redis channel: {Channel} with {HandlerCount} handlers",
                    channel, channelEntry.Value.Count);
            }

            await Task.Delay(Timeout.Infinite, stoppingToken);
        }
    }
}
