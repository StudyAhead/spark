using MassTransit;

namespace Spark.Libraries.MessageQueues.RabbitMQ
{
    public static class RabbitMqExtensions
    {
        public const string QuorumQueueType = "quorum";
        public const string XQueueType = "x-queue-type";

        public static void UseQuorumQueue(this IReceiveEndpointConfigurator endpoint)
        {
            if (endpoint is IRabbitMqReceiveEndpointConfigurator rmq)
                rmq.SetQueueArgument(XQueueType, QuorumQueueType);
        }
    }
}
