using Polly;
using Spark.Libraries.RetryStragety.Options;

namespace Spark.Libraries.RetryStragety.Services
{
    public interface IResiliencePipelineFactory
    {
        /// <summary>
        /// /// Get or create a ResiliencePipeline<T> for the named config.
        /// resultFailurePredicate: optional predicate that returns true when a result should be treated as failure (so retry/cb will trigger).
        /// customShouldHandleBuilder: optional builder to produce a PredicateBuilder<T> (for custom exception/result handling).
        /// </summary>
        ResiliencePipeline<T> GetOrCreatePipeline<T>(
            string name,
            Func<T, bool>? resultFailurePredicate = null,
            Func<ResiliencePipelineOptions, PredicateBuilder<T>>? customShouldHandleBuilder = null);

        /// <summary>
        /// Invalidate a cached pipeline for the given name and result type.
        /// </summary>
        bool Invalidate(string name, Type resultType);

        /// <summary>
        /// Invalidate all cached pipelines for the given name (all result types).
        /// </summary>
        void InvalidateAllForName(string name);

        /// <summary>
        /// Replace internal configs (used when reloading config at runtime)
        /// </summary>
        void UpdateConfigs(IEnumerable<ResiliencePipelineOptions> configs);
    }
}
