using System.Text.Json;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Settings
{
    public class RedisMessage
    {
        public string MessageId { get; init; } = Guid.NewGuid().ToString("N");
        public string Channel { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string Payload { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;

        public T? GetPayload<T>()
        {
            if (string.IsNullOrEmpty(Payload))
                return default;

            return JsonSerializer.Deserialize<T>(Payload);
        }

        public object? GetPayloadAs(Type type)
        {
            if (string.IsNullOrEmpty(Payload))
                return null;

            return JsonSerializer.Deserialize(Payload, type);
        }

        public static RedisMessage Create<T>(string channel, string type, T payload)
        {
            return new RedisMessage
            {
                Channel = channel,
                Type = type,
                Payload = JsonSerializer.Serialize(payload),
                Timestamp = DateTime.UtcNow
            };
        }
    }
}
