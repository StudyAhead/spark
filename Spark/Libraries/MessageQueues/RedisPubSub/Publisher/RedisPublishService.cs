using Spark.Core.Extensions;
using Spark.Libraries.MessageQueues.RedisPubSub.Options;
using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using Spark.Libraries.RetryStragety.Services;
using StackExchange.Redis;
using System.Text.Json;
using static Spark.Libraries.RetryStragety.Settings.ResilienceDefaults;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Services
{

    public class RedisPublishService : IRedisPublishService
    {
        private readonly IConnectionMultiplexer _conn;
        private readonly IResiliencePipelineFactory _pipelineFactory;

        public RedisPublishService(IConnectionMultiplexer conn, IResiliencePipelineFactory pf)
        {
            _conn = conn;
            _pipelineFactory = pf;
        }

        public async Task<bool> PublishAsync<T>(string channel, string type, T payload, RedisPublishOptions? options = null)
        {
            var message = RedisMessage.Create(channel, type, payload);

            options ??= new RedisPublishOptions
            {
                PipelineName = PresetTypeDefault.PubSubReliable.GetDescription(),
                CancellationToken = default
            };

            return await PublishAsync(channel, message, options);
        }

        private async Task<bool> PublishAsync(string channel, RedisMessage message, RedisPublishOptions options)
        {
            // default bool pipeline treats false as failure
            var pipeline = _pipelineFactory.GetOrCreatePipeline<bool>(options.PipelineName);
            var json = JsonSerializer.Serialize(message);
            return await pipeline.ExecuteAsync(async pollyToken =>
            {
                using var linked = CancellationTokenSource.CreateLinkedTokenSource(pollyToken, options.CancellationToken);
                var redisChannel = new RedisChannel(channel, RedisChannel.PatternMode.Literal);
                long receivers = await _conn.GetSubscriber()
                    .PublishAsync(redisChannel, json)
                    .WaitAsync(linked.Token);

                return receivers > 0;
            }, options.CancellationToken);
        }
    }
}
