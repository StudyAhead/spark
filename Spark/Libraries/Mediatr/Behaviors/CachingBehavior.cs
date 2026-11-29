using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Spark.Core.Attributes;
using Spark.Core.Models.Common;
using Spark.Libraries.Cache;
using Spark.Libraries.Cache.Helpers;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;

namespace Spark.Libraries.Mediatr.Behaviors
{
    public class CachingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
    {
        private readonly IServiceProvider _serviceProvider;
        private static readonly ConcurrentDictionary<Type, CacheAttribute?> _attributeCache = new();

        public CachingBehavior(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            // Check if the request has CacheAttribute
            var cacheAttribute = _attributeCache.GetOrAdd(
                typeof(TRequest),
                static type => type.GetCustomAttribute<CacheAttribute>());
            if (cacheAttribute == null)
            {
                return await next();
            }

            // Get default cache service if not provided
            var cache = string.IsNullOrEmpty(cacheAttribute.ServiceKey)
                ? _serviceProvider.GetRequiredService<ICacheService>()
                : _serviceProvider.GetRequiredKeyedService<ICacheService>(cacheAttribute.ServiceKey);

            // Generate cache key
            var key = ProdCacheKey.Compute(request, prefix: cacheAttribute.Key, scope: typeof(TRequest).Name);

            // Check if the cache has the response
            var cached = await cache.GetAsync<TResponse>(key);
            if (cached is not null)
            {
                return cached;
            }

            // Call the next handler in the pipeline
            var response = await next();

            // Check if error occurred or response.Data is empty
            if (ShouldCache(response))
            {
                await cache.SetAsync(key, response, cacheAttribute.ExpirationTime);
            }

            return response;
        }

        private static bool ShouldCache(TResponse response)
        {
            return response switch
            {
                null => false,
                ApiResponse { IsSuccess: true, Data: not null } => true,
                ICollection { Count: > 0 } => true,
                IEnumerable enumerable => HasItems(enumerable),
                _ => true
            };
        }

        private static bool HasItems(IEnumerable enumerable)
        {
            var enumerator = enumerable.GetEnumerator();
            try
            {
                return enumerator.MoveNext();
            }
            finally
            {
                (enumerator as IDisposable)?.Dispose();
            }
        }
    }
}
