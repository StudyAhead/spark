namespace Spark.Libraries.MessageQueues.RabbitMQ.Options
{
    public class RabbitMqSetting
    {
        public string Host { get; set; } = "localhost";
        public ushort Port { get; set; } = 5672;
        public string Username { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string VirtualHost { get; set; } = string.Empty;
        public bool UseSsl { get; set; } = false;

        public string ConnectionString =>
            $"amqp{(UseSsl ? "s" : string.Empty)}://{Username}:{Password}@{Host}:{Port}/{VirtualHost}";
    }
}
