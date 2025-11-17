using Spark.Libraries.Repositories.Options;
using Spark.Core.SeedWorks.Abstractions;
using Spark.Libraries.Pagination.Implements;

namespace Spark.Libraries.Repositories.Abstractions
{
    public interface ISqlRepository<T, TKey> : IRepository<T, TKey> where T : class, IEntity<TKey>
    {
        IQueryable<T> Filter(Specification<T> spec);

        /// <summary>
        /// Get a projected list of entities based on the provided specification with selector.
        /// </summary>
        /// <typeparam name="TResult">The result type after projection.</typeparam>
        /// <param name="spec">Specification with selector for projection.</param>
        /// <param name="cancellationToken">Cancellation token.</param>
        /// <returns>Paged list of projected results.</returns>
        Task<PagedList<TResult>> GetListAsync<TResult>(Specification<T, TResult> spec, CancellationToken cancellationToken = default) where TResult : class;
    }
}
