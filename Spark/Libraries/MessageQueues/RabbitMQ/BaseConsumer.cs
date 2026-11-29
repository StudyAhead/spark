using MassTransit;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace Spark.Libraries.MessageQueues.RabbitMQ
{
    public abstract class BaseConsumer<T> : IConsumer<T> where T : class
    {
        protected readonly ILogger<BaseConsumer<T>> _logger;

        protected BaseConsumer(ILogger<BaseConsumer<T>> logger) => _logger = logger;

        public async Task Consume(ConsumeContext<T> context)
        {
            var eventName = typeof(T).Name;
            var corr = context.CorrelationId ?? context.ConversationId ?? context.MessageId ?? NewId.NextGuid();

            using var scope = _logger.BeginScope(new Dictionary<string, object?>
            {
                ["CorrelationId"] = corr,
                ["MessageType"] = eventName
            });

            var sw = Stopwatch.StartNew();
            using var activity = new Activity($"consume {eventName}")
                .AddTag("messaging.system", "rabbitmq")
                .AddTag("messaging.destination", context.DestinationAddress?.ToString() ?? "unknown")
                .AddTag("messaging.message_id", context.MessageId?.ToString() ?? "")
                .AddTag("messaging.correlation_id", corr.ToString());
            activity.Start();

            _logger.LogInformation("Consuming {Event} (CorrelationId={CorrelationId})", eventName, corr);

            try
            {
                await HandleAsync(context);
                sw.Stop();
                activity?.SetTag("processing.ms", sw.ElapsedMilliseconds);
                _logger.LogInformation("Done {Event} in {Elapsed} ms (CorrelationId={CorrelationId})",
                    eventName, sw.ElapsedMilliseconds, corr);
            } catch (OperationCanceledException ex)
            {
                _logger.LogWarning(ex, "Canceled {Event} (CorrelationId={CorrelationId})", eventName, corr);
                activity?.SetStatus(ActivityStatusCode.Error, "canceled");
            } catch (Exception ex)
            {
                sw.Stop();
                activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
                _logger.LogError(ex, "Failed {Event} after {Elapsed} ms (CorrelationId={CorrelationId})",
                    eventName, sw.ElapsedMilliseconds, corr);
            } finally { 
                activity?.Stop(); 
            }
        }

        protected abstract Task HandleAsync(ConsumeContext<T> context);
    }
}
