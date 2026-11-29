using Spark.Core.Extensions;
using static Spark.Libraries.RetryStragety.Settings.ResilienceDefaults;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Options
{
    public class RedisPublishOptions
    {
        public string PipelineName { get; set; } = PresetTypeDefault.PubSubReliable.GetDescription();
        public CancellationToken CancellationToken { get; set; } = default;
    }
}
