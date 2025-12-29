namespace Spark.Libraries.Cache.Settings
{
    public class RedisSetting
    {
        public string ClientName { get; set; } = null!;
        public string Host { get; set; } = null!;
        public int Port { get; set; }
        public string User { get; set; } = null!;
        public string Password { get; set; } = null!;
        public bool UseSsl { get; set; }
        public int ConnectTimeout { get; set; }

        public string ConnectionString => $"{Host}:{Port},password={Password},ssl={UseSsl},abortConnect=false";
    }
}
