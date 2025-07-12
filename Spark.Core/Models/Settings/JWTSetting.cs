namespace Spark.Core.Models.Settings
{
    public class JwtSetting
    {
        public string SecurityKey { get; set; } = null!;
        public string Issuer { get; set; } = null!;
        public string Audience { get; set; } = null!;
        public int TokenExpiry { get; set; }
        public int? RefreshTokenExpiry { get; set; }

        public string GoogleTokenAudience { get; set; } = string.Empty;
    }


}
