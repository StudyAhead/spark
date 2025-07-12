namespace Spark.Core.Models.Settings
{
    public class MongoSetting
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Host { get; set; } = string.Empty;
        public string Port { get; set; } = string.Empty;
        public string DatabaseName { get; set; } = string.Empty;

        public string ConnectionString => $"mongodb://{Username}:{Password}@{Host}:{Port}/{DatabaseName}?authSource=admin&readPreference=primary&appname=MongoDB%20Compass&ssl=true";
    }
}
