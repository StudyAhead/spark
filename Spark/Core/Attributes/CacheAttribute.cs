namespace Spark.Core.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class CacheAttribute : Attribute
    {
        /// <summary>
        /// Gets the unique identifier associated with this instance.
        /// </summary>
        public string Key { get; }

        /// <summary>
        /// Gets the expiration time, in seconds, for the associated item.
        /// </summary>
        public int ExpirationTime { get; }

        /// <summary>
        /// Gets the unique key that identifies the service instance.
        /// </summary>
        public string? ServiceKey { get; }

        public CacheAttribute(string key, int expirationTime = 60)
        {
            Key = key;
            ExpirationTime = expirationTime;
        }
    }
}
