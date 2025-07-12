namespace Spark.Core.Attributes
{
    [AttributeUsage(AttributeTargets.Class, AllowMultiple = true)]
    public class RedisMessageHandlerAttribute : Attribute
    {
        public string Channel { get; }
        public string MessageType { get; }

        public RedisMessageHandlerAttribute(string channel, string messageType = "*")
        {
            Channel = channel;
            MessageType = messageType;
        }
    }
}
