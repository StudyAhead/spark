using Spark.Libraries.Repositories.Options;
using Spark.Core.Models.Common;
using Spark.Core.SeedWorks.Abstractions;
using System.Linq.Expressions;

namespace Spark.Libraries.Repositories
{
    public interface IRepository<T, TKey> where T : class, IEntity<TKey>
    {
        /// <summary>
        /// Get an entity by its ID asynchronously.
        /// </summary>
        Task<T?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default);


        Task<T?> GetByAsync(Expression<Func<T, bool>> predicate,
            params Expression<Func<T, object>>[]? includes);

        /// <summary>
        /// Get entities based on the provided specification.
        /// </summary>
        /// <param name="spec"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<PagedList<T>> GetListAsync(Specification<T>? spec, CancellationToken cancellationToken = default);

        /// <summary>
        /// Add a new entity asynchronously.
        /// </summary>
        Task AddAsync(T entity);

        /// <summary>
        /// Update an existing entity.
        /// </summary>
        /// <param name="entity"></param>
        void Update(T entity);

        /// <summary>
        /// Delete an entity.
        /// </summary>
        void Delete(T entity);
    }
}
