namespace Spark.Libraries.MessageQueues.RabbitMQ.Options
{
    public class RabbitMqSetting
    {
        public string Host { get; set; } = "localhost";
        public string Username { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public ushort Port { get; set; } = 5672;
    }
}
