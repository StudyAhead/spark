namespace Spark.Core.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true, Inherited = true)]
    public class RedisMessageHandlerAttribute : Attribute
    {
        public string Channel { get; }
        public string MessageType { get; }
        public string? Pipeline { get; set; }

        public RedisMessageHandlerAttribute(string channel, string messageType = "*", string? pipeline = null)
        {
            Channel = channel;
            MessageType = messageType;
            Pipeline = pipeline;
        }
    }
}
