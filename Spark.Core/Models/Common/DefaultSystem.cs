using Spark.Core.Enums;

namespace Spark.Core.Models.Common
{
    public class DefaultSystem
    {
        /// <summary>
        /// Size File is 1GB
        /// </summary>
        public int LimitSizeFile { get; set; } = 1073741824;

        /// <summary>
        /// Time to cache is 60 minutes
        /// </summary>
        public int CacheTime { get; set; } = 60;

        /// <summary>
        /// Default system name
        /// </summary>
        public string Region { get; set; } = string.Empty;

        /// <summary>
        /// Naming convention for the system
        /// </summary>
        public string NamingConvention { get; set; } = SystemEnums.NamingConvention.Default.ToString();
    }
}
