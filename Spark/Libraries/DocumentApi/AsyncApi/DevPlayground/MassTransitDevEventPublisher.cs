using MassTransit;
using Microsoft.Extensions.DependencyInjection;

namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    internal sealed class MassTransitDevEventPublisher : IDevEventPublisher
    {
        public bool CanHandle(string protocol) =>
            string.Equals(protocol, "amqp", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(protocol, "amqps", StringComparison.OrdinalIgnoreCase);

        public async Task PublishAsync(
            AsyncApiOperationDescriptor operation,
            object message,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken)
        {
            var publishEndpoint = serviceProvider.GetService<IPublishEndpoint>()
                ?? throw new InvalidOperationException(
                    "MassTransit IPublishEndpoint is not registered in DI. Configure RabbitMQ/MassTransit before publishing test events.");

            await publishEndpoint.Publish(message, operation.MessageType, cancellationToken);
        }
    }
}
