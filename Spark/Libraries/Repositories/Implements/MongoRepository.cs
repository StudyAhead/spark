using Spark.Libraries.Mongo.Extensions;
using Spark.Libraries.Repositories.Abstractions;
using Spark.Libraries.Repositories.Options;
using MongoDB.Driver;
using Spark.Libraries.Pagination.Implements;
using Spark.Libraries.Pagination.Helpers;
using Spark.Core.SeedWorks.Abstractions;
using System.Linq.Expressions;

namespace Spark.Libraries.Repositories.Implements
{
    public class MongoRepository<T, TKey> : IMongoRepository<T, TKey> where T : class, IEntity<TKey>
    {
        protected readonly IMongoCollection<T> _collection;

        public MongoRepository(IMongoDatabase database, string? collectionName = null)
        {
            _collection = database.GetCollection<T>(collectionName ?? typeof(T).Name);
        }

        public async Task<T?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
        {
            // Construct and execute aggregation
            var aggregate = _collection.Aggregate(new AggregateOptions());

            return await aggregate.FirstOrDefaultAsync(cancellationToken);
        }

        public async Task<T?> GetByAsync(Expression<Func<T, bool>> predicate, 
            params Expression<Func<T, object>>[]? includes)
        {
            // Construct and execute aggregation
            var aggregate = _collection.Aggregate(new AggregateOptions());
            aggregate = aggregate.Where(predicate);

            if (includes != null && includes.Any())
            {
                foreach (var include in includes)
                {
                    aggregate = aggregate.Include(include);
                }
            }

            return await aggregate.FirstOrDefaultAsync();
        }

        public async Task<TResult?> GetByAsync<TResult>(
            Expression<Func<T, bool>> predicate,
            Expression<Func<T, TResult>> selector,
            params Expression<Func<T, object>>[]? includes) where TResult : class
        {
            // Construct and execute aggregation
            var aggregate = _collection.Aggregate(new AggregateOptions());
            aggregate = aggregate.Where(predicate);

            if (includes != null && includes.Any())
            {
                foreach (var include in includes)
                {
                    aggregate = aggregate.Include(include);
                }
            }

            // Project using selector
            var projectedAggregate = aggregate.Project(selector);

            return await projectedAggregate.FirstOrDefaultAsync();
        }

        public async Task<PagedList<T>> GetListAsync(Specification<T>? spec, CancellationToken cancellationToken = default)
        {
            // Build base pipeline without pagination
            var basePipeline = BuildPipeline(_collection.Aggregate(new AggregateOptions()), spec, includePagination: false);

            // Execute based on pagination mode
            if (spec?.PaginationMode == PaginationMode.Cursor)
            {
                // Cursor: Apply pagination and fetch
                var paginatedPipeline = ApplyCursorPagination(basePipeline, spec);
                return await ExecuteCursorPaginationAsync(paginatedPipeline, spec, cancellationToken);
            }
            else
            {
                // Offset: Get count first (MongoDB doesn't have efficient COUNT in aggregation)
                // For offset, we fetch all and count in-memory (MongoDB limitation)
                var paginatedPipeline = ApplyOffsetPagination(basePipeline, spec);
                var items = await paginatedPipeline.ToListAsync(cancellationToken);
                
                // For MongoDB, we need to count before pagination for accuracy
                var countPipeline = BuildPipeline(_collection.Aggregate(new AggregateOptions()), spec, includePagination: false);
                var allItems = await countPipeline.ToListAsync(cancellationToken);
                var count = allItems.Count;

                return new PagedList<T>(
                    items, 
                    count, 
                    spec?.Page ?? 1, 
                    spec?.PageSize ?? count);
            }
        }

        public IAggregateFluent<T> Filter(Specification<T> spec)
        {
            // Construct and return aggregation
            var aggregate = _collection.Aggregate(new AggregateOptions());
            aggregate = BuildPipeline(aggregate, spec, includePagination: false);

            return aggregate;
        }

        public async Task AddAsync(T entity)
        {
            await _collection.InsertOneAsync(entity);
        }

        public void Update(T entity)
        {
            var filter = Builders<T>.Filter.Eq(e => e.Id, entity.Id);
            _collection.ReplaceOne(filter, entity);
        }

        public void Delete(T entity)
        {
            var filter = Builders<T>.Filter.Eq(e => e.Id, entity.Id);
            _collection.DeleteOne(filter);
        }

        #region Private Helper Methods

        /// <summary>
        /// Apply cursor pagination to pipeline (without executing)
        /// </summary>
        private static IAggregateFluent<T> ApplyCursorPagination(IAggregateFluent<T> pipeline, Specification<T>? spec)
        {
            if (spec == null) return pipeline;

            var cursorKeySelector = GetCursorKeySelector(spec);
            return pipeline.Paginate(cursorKeySelector, spec.Cursor, spec.PageSize ?? 10, spec.IsAscending);
        }

        /// <summary>
        /// Apply offset pagination to pipeline (without executing)
        /// </summary>
        private static IAggregateFluent<T> ApplyOffsetPagination(IAggregateFluent<T> pipeline, Specification<T>? spec)
        {
            if (spec?.Page.HasValue == true && spec.PageSize.HasValue)
            {
                return pipeline.Paginate(spec.Page.Value, spec.PageSize.Value);
            }
            return pipeline;
        }

        /// <summary>
        /// Execute cursor-based pagination
        /// </summary>
        private static async Task<PagedList<T>> ExecuteCursorPaginationAsync(
            IAggregateFluent<T> pipeline,
            Specification<T>? spec,
            CancellationToken cancellationToken)
        {
            var pageSize = spec?.PageSize ?? 10;
            var items = await pipeline.ToListAsync(cancellationToken);

            // Check if there's a next page
            var hasNextPage = items.Count > pageSize;
            if (hasNextPage)
            {
                items = items.Take(pageSize).ToList();
            }

            // Generate next cursor
            string? nextCursor = null;
            if (hasNextPage && items.Count > 0)
            {
                var cursorKeySelector = GetCursorKeySelector(spec);
                var compiledSelector = cursorKeySelector.Compile();
                var lastKey = compiledSelector(items[^1]);
                nextCursor = CursorHelper.CreateCursorFromId(lastKey);
            }

            return PagedList<T>.CreateCursorBased(
                items: items,
                pageSize: pageSize,
                cursor: spec?.Cursor,
                nextCursor: nextCursor,
                hasNextPage: hasNextPage
            );
        }

        /// <summary>
        /// Build aggregation pipeline with filters, lookups, and sorting
        /// </summary>
        private static IAggregateFluent<T> BuildPipeline(
            IAggregateFluent<T> aggregate, 
            Specification<T>? spec,
            bool includePagination = false)
        {
            // If no specification, return empty pipeline
            if (spec == null)
                return aggregate;

            // match
            if (spec.Criteria != null)
            {
                aggregate = aggregate.Where(spec.Criteria);
            }

            // lookups
            if (spec.Includes != null && spec.Includes.Count > 0)
            {
                foreach (var include in spec.Includes)
                {
                    aggregate = aggregate.Include(include);
                }
            }

            // sort
            if (!string.IsNullOrWhiteSpace(spec.SortBy))
            {
                aggregate = aggregate.Sort(spec.SortBy, spec.IsAscending);
            }
            else if (spec.PaginationMode == PaginationMode.Cursor)
            {
                // For cursor pagination without explicit SortBy, use cursor key for sorting
                var cursorKeySelector = GetCursorKeySelector(spec);
                aggregate = aggregate.Sort(cursorKeySelector, spec.IsAscending);
            }

            // Legacy: Apply pagination if explicitly requested (backward compatibility)
            if (includePagination)
            {
                if (spec.PaginationMode == PaginationMode.Cursor)
                {
                    aggregate = ApplyCursorPagination(aggregate, spec);
                }
                else if (spec.Page.HasValue && spec.PageSize.HasValue)
                {
                    aggregate = ApplyOffsetPagination(aggregate, spec);
                }
            }

            return aggregate;
        }

        /// <summary>
        /// Get cursor key selector from specification
        /// </summary>
        private static Expression<Func<T, object>> GetCursorKeySelector(Specification<T>? spec)
        {
            if (spec == null)
                throw new InvalidOperationException("Specification cannot be null when using cursor pagination");

            if (spec.CursorKeySelector != null)
                return spec.CursorKeySelector;

            throw new InvalidOperationException("CursorKeySelector must be specified when using cursor-based pagination");
        }

        #endregion
    }
}
