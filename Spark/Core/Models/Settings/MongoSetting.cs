namespace Spark.Core.Models.Settings
{
    public class MongoSetting
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Host { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;
        public bool IsRetryWrites { get; set; } = true;

        public string ConnectionString => $"mongodb+srv://{Username}:{Password}@{Host}/?retryWrites={IsRetryWrites}&w=majority&appName={DatabaseName}";
    }
}
