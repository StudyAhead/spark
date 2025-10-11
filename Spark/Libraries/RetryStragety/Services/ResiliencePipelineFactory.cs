using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using Polly.Retry;
using Polly.Timeout;
using Spark.Libraries.RetryStragety.Options;
using Spark.Libraries.RetryStragety.Settings;
using StackExchange.Redis;
using System.Collections.Concurrent;

namespace Spark.Libraries.RetryStragety.Services
{
    /// <summary>
    /// Factory for creating and managing resilience pipelines using Polly strategies.
    /// </summary>
    public class ResiliencePipelineFactory : IResiliencePipelineFactory
    {
        private readonly object _configsLock = new();
        private readonly ILogger<ResiliencePipelineFactory>? _logger;

        // cache: key = "{name}:{typeof(T).FullName}" -> Lazy<object> (stores ResiliencePipeline<T>)
        private readonly ConcurrentDictionary<string, Lazy<object>> _cache = new(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Creates a new instance of ResiliencePipelineFactory with the provided configurations.
        /// </summary>
        public ResiliencePipelineFactory(ILogger<ResiliencePipelineFactory> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// Get or create a ResiliencePipeline<T> for the named config.
        /// </summary>
        public ResiliencePipeline<T> GetOrCreatePipeline<T>(
            string name,
            Func<T, bool>? resultFailurePredicate = null,
            Func<ResiliencePipelineOptions, PredicateBuilder<T>>? customShouldHandleBuilder = null)
        {
            if (string.IsNullOrEmpty(name)) throw new ArgumentNullException(nameof(name));

            if (!ResilienceDefaults.TryGet(name, out var cfg) || cfg == null)
                throw new ArgumentException($"Pipeline config named '{name}' not found.");

            var key = $"{name}:{typeof(T).FullName}";

            // Lazy construction to ensure only one builder runs even under race.
            var lazy = _cache.GetOrAdd(key, k => new Lazy<object>(() =>
            {
                _logger?.LogInformation("Building resilience pipeline for key {Key}", k);
                var pipeline = BuildPipeline<T>(cfg, resultFailurePredicate, customShouldHandleBuilder);
                return pipeline!;
            }, LazyThreadSafetyMode.ExecutionAndPublication));

            return (ResiliencePipeline<T>)lazy.Value!;
        }

        /// <summary>
        /// Invalidate a cached pipeline for the given name and result type.
        /// </summary>
        public bool Invalidate(string name, Type resultType)
        {
            var key = $"{name}:{resultType.FullName}";
            return _cache.TryRemove(key, out _);
        }

        /// <summary>
        /// Invalidate all cached pipelines for the given name (all result types).
        /// </summary>
        public void InvalidateAllForName(string name)
        {
            var prefix = name + ":";
            var keys = _cache.Keys.Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)).ToArray();
            foreach (var k in keys)
                _cache.TryRemove(k, out _);
        }

        /// <summary>
        /// Replace internal configs (used when reloading config at runtime).
        /// </summary>
        public void UpdateConfigs(IEnumerable<ResiliencePipelineOptions> configs)
        {
            if (configs == null) throw new ArgumentNullException(nameof(configs));
            lock (_configsLock)
            {
                var newDict = configs.ToDictionary(c => c.Name, StringComparer.OrdinalIgnoreCase);

                // find names removed or changed
                var removedOrChanged = ResilienceDefaults.Presets.Keys
                    .Where(oldName =>
                    {
                        if (!newDict.TryGetValue(oldName, out var newCfg)) return true; // removed
                        var oldCfg = ResilienceDefaults.Presets[oldName];
                        // shallow compare some relevant properties - if any change, mark changed
                        return oldCfg.RetryCount != newCfg.RetryCount
                            || oldCfg.BaseDelayMilliseconds != newCfg.BaseDelayMilliseconds
                            || oldCfg.JitterMilliseconds != newCfg.JitterMilliseconds
                            || oldCfg.TimeoutPerAttemptSeconds != newCfg.TimeoutPerAttemptSeconds
                            || oldCfg.MinimumThroughput != newCfg.MinimumThroughput
                            || Math.Abs(oldCfg.FailureRatio - newCfg.FailureRatio) > 0.0001
                            || oldCfg.BreakDurationSeconds != newCfg.BreakDurationSeconds;
                    }).ToArray();

                // update backing configs
                ResilienceDefaults.UpdatePresets(newDict);

                // invalidate pipelines for removed/changed names
                foreach (var name in removedOrChanged)
                {
                    _logger?.LogInformation("Config for pipeline '{Name}' changed/removed - invalidating cache entries", name);
                    InvalidateAllForName(name);
                }
            }
        }

        // Build pipeline for T
        private ResiliencePipeline<T> BuildPipeline<T>(ResiliencePipelineOptions cfg, Func<T, bool>? resultFailurePredicate, Func<ResiliencePipelineOptions, PredicateBuilder<T>>? customShouldHandleBuilder)
        {
            PredicateBuilder<T> shouldHandle;
            if (customShouldHandleBuilder != null)
            {
                shouldHandle = customShouldHandleBuilder(cfg);
            } else
            {
                var pb = new PredicateBuilder<T>();
                // default transient exceptions - adapt if your library should include more kinds
                pb = pb.Handle<StackExchange.Redis.RedisConnectionException>().Handle<StackExchange.Redis.RedisTimeoutException>();
                if (resultFailurePredicate != null)
                    pb = pb.HandleResult(resultFailurePredicate);
                else if (typeof(T) == typeof(bool))
                    pb = pb.HandleResult(obj => !(obj is true)); // for bool treat false as failure
                shouldHandle = pb;
            }

            var builder = new ResiliencePipelineBuilder<T>();

            // Circuit breaker outer
            builder = builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions<T>
            {
                FailureRatio = Math.Max(0.0, cfg.FailureRatio),
                MinimumThroughput = Math.Max(1, cfg.MinimumThroughput),
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = cfg.BreakDuration,
                ShouldHandle = shouldHandle,
                OnOpened = args =>
                {
                    if (args.Outcome.Exception is Exception ex)
                        _logger?.LogWarning("Circuit [{Name}] opened for {Break}. Exception: {Ex}", cfg.Name, args.BreakDuration, ex.GetType().Name);
                    else
                        _logger?.LogWarning("Circuit [{Name}] opened for {Break}. Result: {Result}", cfg.Name, args.BreakDuration, args.Outcome.Result);
                    return ValueTask.CompletedTask;
                },
                OnClosed = args =>
                {
                    _logger?.LogInformation("Circuit [{Name}] closed.", cfg.Name);
                    return ValueTask.CompletedTask;
                },
                OnHalfOpened = args =>
                {
                    _logger?.LogInformation("Circuit [{Name}] half-open (probing).", cfg.Name);
                    return ValueTask.CompletedTask;
                }
            });

            // Retry middle
            if(cfg.RetryCount > 0)
            {
                builder = builder.AddRetry(new RetryStrategyOptions<T>
                {
                    MaxRetryAttempts = cfg.RetryCount,
                    ShouldHandle = shouldHandle,
                    DelayGenerator = args =>
                    {
                        var attempt = args.AttemptNumber; // 0-based
                        var multiplier = Math.Pow(2, attempt);
                        var baseMs = cfg.BaseDelay.TotalMilliseconds * multiplier;
                        var jitter = Random.Shared.NextDouble() * cfg.JitterMilliseconds;
                        var delay = TimeSpan.FromMilliseconds(baseMs + jitter);
                        return new ValueTask<TimeSpan?>(delay);
                    },
                    OnRetry = args =>
                    {
                        _logger?.LogWarning("Retry [{Name}] attempt {Attempt}/{Max}.", cfg.Name, args.AttemptNumber + 1, cfg.RetryCount);
                        return ValueTask.CompletedTask;
                    }
                });
            } else
            {
                _logger?.LogInformation("Retry disabled for pipeline '{Name}' (RetryCount=0).", cfg.Name);
            }

            // Timeout inner
            builder = builder.AddTimeout(new TimeoutStrategyOptions
            {
                Timeout = cfg.TimeoutPerAttempt,
                OnTimeout = args =>
                {
                    _logger?.LogWarning("Timeout [{Name}] after {Timeout}.", cfg.Name, args.Timeout);
                    return ValueTask.CompletedTask;
                }
            });

            var pipeline = builder.Build();

            return pipeline!;
        }
    }
}
