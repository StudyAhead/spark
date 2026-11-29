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

            // Discover handlers from assemblies (no service resolution to avoid scope leaks)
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
                _logger.LogInformation("[Subscriber] Found {HandlerCount} handlers for channel {Channel}",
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

            // Freeze handler map to avoid race while subscribing
            var snapshot = _handlers.ToArray();
            var tasks = new List<Task>(snapshot.Length);

            foreach (var (channelName, handlersForChannel) in snapshot)
            {
                var channel = new RedisChannel(channelName, RedisChannel.PatternMode.Literal);

                // Use ChannelMessageQueue to avoid async-void callback
                var queue = await subscriber.SubscribeAsync(channel).ConfigureAwait(false);

                _logger.LogInformation("Subscribed to Redis channel: {Channel} with {HandlerCount} handlers",
                    channelName, handlersForChannel.Count);

                tasks.Add(ProcessChannelAsync(queue, channelName, handlersForChannel, stoppingToken));
            }

            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(false);
            } catch (OperationCanceledException)
            {
                // normal shutdown
            } finally
            {
                // Cleanly unsubscribe on stop
                foreach (var (channelName, _) in snapshot)
                {
                    try
                    {
                        await subscriber.UnsubscribeAsync(new RedisChannel(channelName, RedisChannel.PatternMode.Literal))
                            .ConfigureAwait(false);
                    } catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Unsubscribe failed for {Channel}", channelName);
                    }
                }
            }
        }

        private async Task ProcessChannelAsync(
            ChannelMessageQueue queue,
            string channelName,
            List<HandlerInfo> handlersForChannel,
            CancellationToken ct)
        {
            var db = _connectionMultiplexer.GetDatabase();

            while (!ct.IsCancellationRequested)
            {
                ChannelMessage msg;
                try
                {
                    msg = await queue.ReadAsync(ct).ConfigureAwait(false);
                } catch (OperationCanceledException)
                {
                    break; // app stopping
                } catch (ObjectDisposedException)
                {
                    break; // unsubscribed/disposing
                }

                if (!msg.Message.HasValue)
                {
                    _logger.LogWarning("Received null or empty message from channel {Channel}", channelName);
                    continue;
                }

                RedisMessage? envelope;
                try
                {
                    // Ensure msg.Message is not null before deserialization
                    envelope = JsonSerializer.Deserialize<RedisMessage>(msg.Message.ToString());
                    if (envelope is null)
                    {
                        _logger.LogWarning("Failed to deserialize message from channel {Channel}", channelName);
                        continue;
                    }
                } catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Deserialize error on channel {Channel}", channelName);
                    continue;
                }

                // (tùy chọn) dedup theo Id
                if (!string.IsNullOrEmpty(envelope.MessageId))
                {
                    try
                    {
                        var first = await db.StringSetAsync($"dedup:{envelope.MessageId}", "1", TimeSpan.FromHours(1), When.NotExists)
                                            .ConfigureAwait(false);
                        if (!first)
                        {
                            _logger.LogDebug("Skip duplicate message {Id} on {Channel}", envelope.MessageId, channelName);
                            continue;
                        }
                    } catch (Exception ex)
                    {
                        _logger.LogDebug(ex, "Dedup check failed for message {Id}", envelope.MessageId);
                    }
                }

                var eligible = handlersForChannel
                    .Where(h => h.MessageType == "*" || string.Equals(h.MessageType, envelope.Type, StringComparison.Ordinal))
                    .ToList();

                foreach (var h in eligible)
                {
                    try
                    {
                        await _taskQueue.QueueMessageProcessing(envelope, h.Type, _serviceProvider, h.PipelineName, ct)
                                        .ConfigureAwait(false);
                        _logger.LogDebug("Queued message of type {MessageType} for handler {Handler}", envelope.Type, h.Type.Name);
                    } catch (OperationCanceledException) { return; } catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error queueing message for handler {Handler} on channel {Channel}", h.Type.Name, channelName);
                    }
                }
            }
        }
    }
}
