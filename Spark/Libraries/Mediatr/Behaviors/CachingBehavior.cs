using Spark.Libraries.Cache;
using MediatR;
using Spark.Core.Attributes;
using Spark.Core.Models.Common;
using System.Collections;
using System.Reflection;
using Spark.Libraries.Cache.Helpers;

namespace Spark.Libraries.Mediatr.Behaviors
{
    public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
    {
        private readonly ICacheService _cache;

        public CachingBehavior(ICacheService cache)
        {
            _cache = cache;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            // Check if the request has a CacheAttribute
            var cacheAttribute = typeof(TRequest).GetCustomAttribute<CacheAttribute>();
            if (cacheAttribute == null)
            {
                return await next();
            }

            // Generate cache key
            var key = ProdCacheKey.Compute(request, prefix: cacheAttribute.Key, scope: typeof(TRequest).Name);

            // Check if the cache has the response
            var cached = await _cache.GetAsync<TResponse>(key);
            if (cached is not null)
            {
                return cached;
            }

            // Call the next handler in the pipeline
            var response = await next();

            // Check if error occurred or response.Data is empty
            var shouldCache = (response is ApiResponse apiResponse && apiResponse.IsSuccess && apiResponse.Data != null) ||
                            (response is IEnumerable enumerables && enumerables.Cast<dynamic>().Any());
            if (shouldCache)
            {
                // Set the cache with the response
                await _cache.SetAsync(key, response, cacheAttribute.ExpirationTime);
            }

            return response;
        }
    }
}
