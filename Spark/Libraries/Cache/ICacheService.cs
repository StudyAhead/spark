namespace Spark.Libraries.Cache
{
    public interface ICacheService
    {
        /// <summary>
        /// Get cache value by key
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="key"></param>
        /// <returns></returns>
        Task<T> GetAsync<T>(string key);

        /// <summary>
        /// Get cache value by key
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="type"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        Task<T> GetAsync<T>(string type, string key);


        /// <summary>
        /// Asynchronously retrieves a collection of items of type T corresponding to the specified keys.
        /// </summary>
        /// <typeparam name="T">The type of items to retrieve.</typeparam>
        /// <param name="keys">An array of keys identifying the items to retrieve. Each key must be non-null and non-empty.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains an enumerable collection of
        /// items of type T corresponding to the specified keys. If a key does not correspond to an item, the item may
        /// be omitted from the result.</returns>
        Task<IEnumerable<T>> GetAsync<T>(IEnumerable<string> keys);

        /// <summary>
        /// Set cache value by key
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="type"></param>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="timeCache"></param>
        /// <returns></returns>
        Task SetAsync<T>(string type, string key, T value, int? timeCache);

        /// <summary>
        /// Set cache value by key
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="key"></param>
        /// <param name="value"></param>
        /// <param name="timeCache"></param>
        /// <returns></returns>
        Task SetAsync<T>(string key, T value, int? timeCache);

        /// <summary>
        /// Asynchronously sets multiple key-value pairs in the cache, optionally specifying an expiration time for the
        /// cached items.
        /// </summary>
        /// <typeparam name="T">The type of the values to store in the cache.</typeparam>
        /// <param name="keyValuePairs">A dictionary containing the keys and values to be stored in the cache. Keys must be unique and not null.</param>
        /// <param name="type">An optional type or category for the cached items. If null, the items are stored without a specific type.</param>
        /// <param name="timeCache">The expiration time for the cached items, in seconds. If null, the items do not expire.</param>
        /// <returns>A task that represents the asynchronous set operation.</returns>
        Task SetAsync<T>(Dictionary<string, T> keyValuePairs, string? type, int? timeCache);

        /// <summary>
        /// Remove cache value by key
        /// </summary>
        /// <param name="key"></param>
        /// <returns></returns>
        Task RemoveAsync(string key);

        /// <summary>
        /// Remove cache value by key
        /// </summary>
        /// <param name="type"></param>
        /// <param name="key"></param>
        /// <returns></returns>
        Task RemoveAsync(string type, string key);

        /// <summary>
        /// Remove multiple cache keys at once (optimized batch operation)
        /// </summary>
        /// <param name="keys">Collection of keys to remove</param>
        /// <returns>Number of keys that were removed</returns>
        Task<long> RemoveAsync(IEnumerable<string> keys);

        /// <summary>
        /// Remove multiple cache keys with type prefix at once (optimized batch operation)
        /// </summary>
        /// <param name="type">Type prefix for the keys</param>
        /// <param name="keys">Collection of keys to remove (without type prefix)</param>
        /// <returns>Number of keys that were removed</returns>
        Task<long> RemoveAsync(string type, IEnumerable<string> keys);

        /// <summary>
        /// Remove cache keys matching a pattern (supports wildcards like user:* or *:active)
        /// </summary>
        /// <param name="pattern">Pattern to match keys (e.g., "user:*", "*:session", "temp:*:data")</param>
        /// <returns>Number of keys that were removed</returns>
        Task<long> RemoveByPatternAsync(string pattern);

        /// <summary>
        /// Remove cache value by type
        /// </summary>
        /// <param name="type"></param>
        /// <returns></returns>
        Task RemoveTypeAsync(string type);

        /// <summary>
        /// Determines the expiration time for cache based on the input value.
        /// </summary>
        /// <param name="timeCache">
        /// - null: use default cache time (60 minutes)
        /// - 0: cache indefinitely (no expiration)
        /// - > 0: use the specified time in minutes
        /// </param>
        /// <returns>TimeSpan for expiration, or null for indefinite cache</returns>
        public TimeSpan? GetExpireTime(int? timeCache);
    }
}
