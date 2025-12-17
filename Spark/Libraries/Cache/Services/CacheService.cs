using StackExchange.Redis;
using System.Text.Json;

namespace Spark.Libraries.Cache.Services
{
    public class CacheService : ICacheService
    {
        private readonly IDatabase _cache;
        private const int _defaultCacheTime = 60; // Default cache time in minutes

        private static readonly JsonSerializerOptions jsonOpt = new()
        {
            ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
            WriteIndented = false
        };

        public CacheService(IConnectionMultiplexer connectionMultiplexer)
        {
            _cache = connectionMultiplexer.GetDatabase();
        }

        public async Task<T> GetAsync<T>(string key)
        {
            var cacheValue = await _cache.StringGetAsync(key);

            // If cache has value, return cache data
            if (!cacheValue.IsNullOrEmpty)
            {
                return JsonSerializer.Deserialize<T>(cacheValue!)!;
            }

            return default!;
        }

        public async Task<T> GetAsync<T>(string type, string key)
        {
            var fullKey = $"{type}:{key}";

            var cacheValue = await _cache.StringGetAsync(fullKey);

            // If cache has value, return cache data
            if (!cacheValue.IsNullOrEmpty)
            {
                return JsonSerializer.Deserialize<T>(cacheValue!)!;
            }

            return default!;
        }

        public async Task RemoveAsync(string key)
        {
            await _cache.KeyDeleteAsync(key);
        }

        public async Task RemoveAsync(string type, string key)
        {
            var fullKey = $"{type}:{key}";

            await _cache.KeyDeleteAsync(fullKey);
        }

        public async Task SetAsync<T>(string type, string key, T value, int? timeCache)
        {
            var fullKey = $"{type}:{key}";
            var expireTime = timeCache ?? _defaultCacheTime;
            var json = JsonSerializer.Serialize(value, jsonOpt);

            await _cache.StringSetAsync(fullKey, json, TimeSpan.FromMinutes(expireTime));

        }

        public async Task SetAsync<T>(string key, T value, int? timeCache)
        {
            var expireTime = timeCache ?? _defaultCacheTime;
            var json = JsonSerializer.Serialize(value, jsonOpt);

            await _cache.StringSetAsync(key, json, TimeSpan.FromMinutes(expireTime));
        }

        public async Task RemoveTypeAsync(string type)
        {
            var keys = new List<RedisKey>();

            await foreach (var key in ScanKeysAsync($"{type}:*"))
            {
                keys.Add(key);
                if (keys.Count >= 100)
                {
                    await _cache.KeyDeleteAsync([.. keys]);
                    keys.Clear();
                }
            }

            if (keys.Count > 0)
                await _cache.KeyDeleteAsync([.. keys]);
        }

        private async IAsyncEnumerable<RedisKey> ScanKeysAsync(string pattern)
        {
            var endPoint = _cache.Multiplexer.GetEndPoints().FirstOrDefault();
            
            if(endPoint == null)
            {
                throw new NotImplementedException();
            }

            var server = _cache.Multiplexer.GetServer(endPoint);
            await foreach (var key in server.KeysAsync(pattern: pattern))
                yield return key;
        }
    }
}
