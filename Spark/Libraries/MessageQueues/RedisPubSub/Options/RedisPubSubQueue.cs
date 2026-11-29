using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Polly;
using Spark.Core.Extensions;
using Spark.Core.SeedWorks.Abstractions;
using Spark.Libraries.BackgroundServices.BackgroundTask;
using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;
using Spark.Libraries.RetryStragety.Services;
using Spark.Libraries.RetryStragety.Settings;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Options
{
    public class RedisPubSubQueue : BackgroundTaskQueue
    {
        private readonly ILogger<RedisPubSubQueue> _logger;
        private readonly IResiliencePipelineFactory _pipelineFactory;

        public RedisPubSubQueue(ILogger<RedisPubSubQueue> logger, IResiliencePipelineFactory pipelineFactory)
        {
            _logger = logger;
            _pipelineFactory = pipelineFactory;
        }

        /// <summary>
        /// Enqueue a message to be processed by a specific handler type.
        /// Processing is wrapped by a resilience pipeline (e.g., retry/timeout/CB).
        /// </summary>
        public Task QueueMessageProcessing(RedisMessage message, Type handlerType, IServiceProvider serviceProvider
            , string? pipelineName = null, CancellationToken ct = default)
        {
            return QueueWorkItem(async (cancellationToken) =>
            {
                using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, ct);
                var token = linkedCts.Token;

                using var scope = serviceProvider.CreateScope();
                var handler = scope.ServiceProvider.GetService(handlerType);

                if (handler == null)
                {
                    _logger.LogWarning("Handler {HandlerType} not found in DI container", handlerType.Name);
                    return;
                }

                // Subscriber-side resilience: configure a pipeline dedicated for handlers
                var pipe = _pipelineFactory.GetOrCreatePipeline<bool>(
                    name: pipelineName ?? ResilienceDefaults.PresetTypeDefault.Default.GetDescription(),
                    resultFailurePredicate: b => !b,
                    customShouldHandleBuilder: cfg => new PredicateBuilder<bool>()
                        .Handle<Exception>() // retry on any exception from handler
                        .HandleResult(b => !b) // false means handler reported failure
                );

                try
                {
                    var success = await pipe.ExecuteAsync(async pollyToken =>
                    {
                        using var innerLinked = CancellationTokenSource.CreateLinkedTokenSource(token, pollyToken);

                        // Strategy: if handler throws => failure; if completes => success
                        if (handler is IRedisMessageHandler redisHandler)
                        {
                            await redisHandler.HandleMessageAsync(message, innerLinked.Token).ConfigureAwait(false);
                            return true;
                        } else
                        {
                            // ITypedMessageHandler<T> support
                            var interfaces = handlerType.GetInterfaces()
                                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>))
                                .ToArray();

                            if (interfaces.Length == 0)
                                throw new InvalidOperationException($"Handler {handlerType.Name} does not implement a supported handler interface.");

                            foreach (var interfaceType in interfaces)
                            {
                                var payloadType = interfaceType.GetGenericArguments()[0];
                                var payload = message.GetPayloadAs(payloadType);
                                if (payload != null)
                                {
                                    var method = interfaceType.GetMethod("HandleMessageAsync");
                                    var task = (Task?)method!.Invoke(handler, new object?[] { payload!, message.Type, innerLinked.Token });
                                    if (task is null) throw new InvalidOperationException($"Handler {handlerType.Name} returned null task.");
                                    await task.ConfigureAwait(false);
                                    return true; // success
                                }
                            }

                            // no matching ITypedMessageHandler<T> for this payload
                            _logger.LogWarning("No matching ITypedMessageHandler<T> for message type {Type} on handler {Handler}", message.Type, handlerType.Name);
                            return false; // trigger retry per policy
                        }
                    }, token).ConfigureAwait(false);

                    if (!success)
                    {
                        _logger.LogWarning("Handler {Handler} reported failure for message type {Type}", handlerType.Name, message.Type);
                    }
                } catch (OperationCanceledException)
                {
                    // shutting down or request cancelled
                    _logger.LogInformation("Message processing cancelled for handler {HandlerType}", handlerType.Name);
                } catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing message with handler {HandlerType}", handlerType.Name);
                }
            });
        }
    }
}
