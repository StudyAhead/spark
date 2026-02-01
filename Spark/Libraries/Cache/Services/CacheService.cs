using StackExchange.Redis;
using System.Text.Json;

namespace Spark.Libraries.Cache.Services
{
    public class CacheService : ICacheService
    {
        private readonly IDatabase _cache;
        public static int DefaultCacheTime { get; set; } = 60; // Default cache time in minutes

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
                return JsonSerializer.Deserialize<T>(cacheValue.ToString()!, jsonOpt)!;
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
                return JsonSerializer.Deserialize<T>(cacheValue.ToString(), jsonOpt)!;
            }

            return default!;
        }

        public async Task<IEnumerable<T>> GetAsync<T>(IEnumerable<string> keys)
        {
            var redisKeys = keys.Select(k => (RedisKey)k).ToArray();

            if (redisKeys.Length == 0)
            {
                return Enumerable.Empty<T>();
            }

            var cacheValues = await _cache.StringGetAsync(redisKeys);

            var results = new List<T>(cacheValues.Length);

            foreach(var cacheValue in cacheValues)
            {
                if(!cacheValue.IsNullOrEmpty)
                {
                    var item = JsonSerializer.Deserialize<T>(cacheValue.ToString()!, jsonOpt);
                    if(item is not null)
                    {
                        results.Add(item);
                    }
                }
            }

            return results;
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

        public async Task<long> RemoveAsync(IEnumerable<string> keys)
        {
            if (keys == null || !keys.Any())
            {
                return 0;
            }

            var redisKeys = keys.Select(k => (RedisKey)k).ToArray();

            if (redisKeys.Length == 0)
            {
                return 0;
            }

            // Redis KeyDeleteAsync supports array of keys - very efficient
            // Returns the number of keys that were removed
            return await _cache.KeyDeleteAsync(redisKeys);
        }

        public async Task<long> RemoveAsync(string type, IEnumerable<string> keys)
        {
            if (keys == null || !keys.Any())
            {
                return 0;
            }

            var redisKeys = keys.Select(k => (RedisKey)$"{type}:{k}").ToArray();

            if (redisKeys.Length == 0)
            {
                return 0;
            }

            return await _cache.KeyDeleteAsync(redisKeys);
        }

        public async Task<long> RemoveByPatternAsync(string pattern)
        {
            var keys = new List<RedisKey>();
            long totalDeleted = 0;

            await foreach (var key in ScanKeysAsync(pattern))
            {
                keys.Add(key);
                
                // Delete in batches of 1000 keys for optimal performance
                if (keys.Count >= 1000)
                {
                    totalDeleted += await _cache.KeyDeleteAsync([.. keys]);
                    keys.Clear();
                }
            }

            if (keys.Count > 0)
            {
                totalDeleted += await _cache.KeyDeleteAsync([.. keys]);
            }

            return totalDeleted;
        }

        public async Task SetAsync<T>(string type, string key, T value, int? timeCache)
        {
            var fullKey = $"{type}:{key}";
            var expireTime = GetExpireTime(timeCache);
            var json = JsonSerializer.Serialize(value, jsonOpt);

            await _cache.StringSetAsync(fullKey, json, expireTime);

        }

        public async Task SetAsync<T>(string key, T value, int? timeCache)
        {
            var expireTime = GetExpireTime(timeCache);
            var json = JsonSerializer.Serialize(value, jsonOpt);

            await _cache.StringSetAsync(key, json, expireTime);
        }

        public async Task SetAsync<T>(Dictionary<string, T> keyValuePairs, string? type, int? timeCache)
        {
            if (keyValuePairs == null || keyValuePairs.Count == 0)
            {
                return;
            }

            var expireTime = GetExpireTime(timeCache);

            // Với số lượng nhỏ (< 10), dùng batch đơn giản
            if (keyValuePairs.Count < 10)
            {
                await SetBatchAsync(keyValuePairs, type, expireTime);
            }
            else
            {
                await SetChunkingAsync(keyValuePairs, type, expireTime);
            }
        }

        private async Task SetBatchAsync<T>(Dictionary<string, T> keyValuePairs, string? type, TimeSpan? expireTime)
        {
            var batch = _cache.CreateBatch();
            var tasks = new List<Task>(keyValuePairs.Count);

            foreach (var kvp in keyValuePairs)
            {
                var json = JsonSerializer.Serialize(kvp.Value, jsonOpt);
                var fullKey = type != null ? $"{type}:{kvp.Key}" : kvp.Key;
                tasks.Add(batch.StringSetAsync(fullKey, json, expireTime));
            }

            batch.Execute();
            await Task.WhenAll(tasks);
        }

        private async Task SetChunkingAsync<T>(Dictionary<string, T> keyValuePairs, string? type, TimeSpan? expireTime)
        {
            const int batchSize = 100;
            var chunks = keyValuePairs.Chunk(batchSize);

            foreach (var chunk in chunks)
            {
                var batch = _cache.CreateBatch();
                var tasks = new List<Task>(chunk.Length);

                foreach (var kvp in chunk)
                {
                    var json = JsonSerializer.Serialize(kvp.Value, jsonOpt);
                    var fullKey = type != null ? $"{type}:{kvp.Key}" : kvp.Key;
                    tasks.Add(batch.StringSetAsync(fullKey, json, expireTime));
                }

                batch.Execute();
                await Task.WhenAll(tasks);
            }
        }

        public TimeSpan? GetExpireTime(int? timeCache)
        {
            // If timeCache is 0, cache indefinitely (no expiration)
            if (timeCache == 0)
            {
                return null;
            }

            // If timeCache is null, use default cache time, otherwise use the specified time
            return TimeSpan.FromMinutes(timeCache ?? DefaultCacheTime);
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
