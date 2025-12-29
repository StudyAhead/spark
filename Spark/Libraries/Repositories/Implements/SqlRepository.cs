using Spark.Libraries.EntityFramework.Extensions;
using Spark.Libraries.Repositories.Abstractions;
using Spark.Libraries.Repositories.Options;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Spark.Libraries.Pagination.Implements;
using Spark.Libraries.Pagination.Helpers;
using Spark.Core.SeedWorks.Abstractions;
using System.Linq.Expressions;

namespace Spark.Libraries.Repositories.Implements
{
    public class SqlRepository<T, TKey> : ISqlRepository<T, TKey> where T : class, IEntity<TKey>
    {
        private readonly DbContext _ctx;
        protected readonly DbSet<T> _db;

        public SqlRepository(DbContext context)
        {
            _ctx = context;
            _db = context.Set<T>();
        }

        public async Task<T?> GetByIdAsync(TKey id, CancellationToken cancellationToken = default)
        {
            IQueryable<T> q = _db;

            return await q.FirstOrDefaultAsync(e => e.Id!.Equals(id)!, cancellationToken);
        }

        public async Task<T?> GetByAsync(Expression<Func<T, bool>> predicate, 
            params Expression<Func<T, object>>[]? includes)
        {
            IQueryable<T> q = _db
                .Where(predicate)
                .AsSplitQuery();

            if (includes != null)
            {
                foreach (var inc in includes)
                    q = q.Include(inc);
            }

            return await q.FirstOrDefaultAsync();
        }

        public async Task<TResult?> GetByAsync<TResult>(
            Expression<Func<T, bool>> predicate,
            Expression<Func<T, TResult>> selector,
            params Expression<Func<T, object>>[]? includes) where TResult : class
        {
            IQueryable<T> q = _db
                .Where(predicate)
                .AsSplitQuery();

            if (includes != null)
            {
                foreach (var inc in includes)
                    q = q.Include(inc);
            }

            return await q.Select(selector).FirstOrDefaultAsync();
        }

        public IQueryable<T> Filter(Specification<T> spec)
        {
            IQueryable<T> q = _db;

            q = BuildQuery(q, spec, includePagination: false);

            return q;
        }

        public async Task<PagedList<T>> GetListAsync(Specification<T>? spec, CancellationToken cancellationToken = default)
        {
            // Build base query without pagination for counting
            var baseQuery = BuildQuery(_db.AsQueryable(), spec, includePagination: false);

            // Execute based on pagination mode
            if (spec?.PaginationMode == PaginationMode.Cursor)
            {
                // Cursor: Apply pagination and fetch
                var paginatedQuery = ApplyCursorPagination(baseQuery, spec);
                return await ExecuteCursorPaginationAsync(paginatedQuery, spec, cancellationToken);
            }
            else
            {
                // Offset: Get count first, then apply pagination
                var count = await baseQuery.CountAsync(cancellationToken);
                var paginatedQuery = ApplyOffsetPagination(baseQuery, spec);
                var items = await paginatedQuery.ToListAsync(cancellationToken);
                
                return new PagedList<T>(
                    items, 
                    count, 
                    spec?.Page ?? 1, 
                    spec?.PageSize ?? count);
            }
        }

        public async Task<PagedList<TResult>> GetListAsync<TResult>(
            Specification<T, TResult> spec, 
            CancellationToken cancellationToken = default) where TResult : class
        {
            if (spec.Selector == null)
            {
                throw new InvalidOperationException("Selector must be provided in Specification<T, TResult>");
            }

            // Build base query without pagination
            var baseQuery = BuildQuery(_db.AsQueryable(), spec as Specification<T>, includePagination: false);

            // Execute based on pagination mode
            if (spec?.PaginationMode == PaginationMode.Cursor)
            {
                // Cursor with projection: Fetch original entities with cursor, then project
                var paginatedQuery = ApplyCursorPagination(baseQuery, spec as Specification<T>);
                return await ExecuteCursorPaginationWithProjectionAsync(
                    paginatedQuery,
                    spec,
                    cancellationToken);
            }
            else
            {
                // Offset with projection: Count original, paginate, then project
                var count = await baseQuery.CountAsync(cancellationToken);
                var paginatedQuery = ApplyOffsetPagination(baseQuery, spec as Specification<T>);
                var items = await paginatedQuery
                    .Select(spec!.Selector)
                    .ToListAsync(cancellationToken);
                
                return new PagedList<TResult>(
                    items, 
                    count, 
                    spec?.Page ?? 1, 
                    spec?.PageSize ?? count);
            }
        }

        public async Task AddAsync(T entity)
        {
            await _db.AddAsync(entity);
        }

        public void Update(T entity)
        {
            if (_ctx.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }

            _ctx.Entry(entity).State = EntityState.Modified;
        }

        public void Delete(T entity)
        {
            if (_ctx.Entry(entity).State == EntityState.Detached)
            {
                _db.Attach(entity);
            }

            _db.Remove(entity);
        }

        #region Private Helper Methods

        /// <summary>
        /// Apply cursor pagination to query (without executing)
        /// </summary>
        private static IQueryable<T> ApplyCursorPagination(IQueryable<T> query, Specification<T>? spec)
        {
            if (spec == null) return query;

            var cursorKeySelector = GetCursorKeySelector(spec);
            
            // Apply sorting if not already sorted
            query = query.OrderByCursorDynamic(cursorKeySelector, spec.IsAscending);
            
            // Apply cursor pagination
            return query.PaginateCursor(cursorKeySelector, spec.Cursor, spec.PageSize ?? 10, spec.IsAscending);
        }

        /// <summary>
        /// Apply offset pagination to query (without executing)
        /// </summary>
        private static IQueryable<T> ApplyOffsetPagination(IQueryable<T> query, Specification<T>? spec)
        {
            if (spec?.Page.HasValue is true && spec.PageSize.HasValue)
            {
                return query.Paginate(spec.Page.Value, spec.PageSize.Value);
            }
            return query;
        }

        /// <summary>
        /// Execute cursor-based pagination for non-projected queries
        /// </summary>
        private static async Task<PagedList<T>> ExecuteCursorPaginationAsync(
            IQueryable<T> query,
            Specification<T>? spec,
            CancellationToken cancellationToken)
        {
            var pageSize = spec?.PageSize ?? 10;
            var items = await query.ToListAsync(cancellationToken);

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
        /// Execute cursor-based pagination for projected queries
        /// Key optimization: Fetch original entities ONCE, then project in-memory
        /// </summary>
        private static async Task<PagedList<TResult>> ExecuteCursorPaginationWithProjectionAsync<TResult>(
            IQueryable<T> paginatedQuery,
            Specification<T, TResult> spec,
            CancellationToken cancellationToken) where TResult : class
        {
            var pageSize = spec?.PageSize ?? 10;

            // Fetch original entities with pagination already applied
            var originalItems = await paginatedQuery.ToListAsync(cancellationToken);

            // Check if we have next page
            var hasNextPage = originalItems.Count > pageSize;
            
            // Generate next cursor before projection
            string? nextCursor = null;
            if (hasNextPage && originalItems.Count > 0)
            {
                var cursorKeySelector = GetCursorKeySelector(spec as Specification<T>);
                var compiledSelector = cursorKeySelector.Compile();
                var lastKey = compiledSelector(originalItems[pageSize - 1]);
                nextCursor = CursorHelper.CreateCursorFromId(lastKey);
            }

            // Take only required items before projection
            if (hasNextPage)
            {
                originalItems = originalItems.Take(pageSize).ToList();
            }

            // Project in-memory (already fetched)
            var compiledProjection = spec!.Selector!.Compile();
            var projectedItems = originalItems.Select(compiledProjection).ToList();

            return PagedList<TResult>.CreateCursorBased(
                items: projectedItems,
                pageSize: pageSize,
                cursor: spec.Cursor,
                nextCursor: nextCursor,
                hasNextPage: hasNextPage
            );
        }

        /// <summary>
        /// Build query with filters, includes, and sorting (NO pagination)
        /// </summary>
        /// <param name="query">Base queryable</param>
        /// <param name="spec">Specification with query options</param>
        /// <param name="includePagination">Whether to include pagination (deprecated, kept for backward compat)</param>
        private static IQueryable<T> BuildQuery(
            IQueryable<T> query, 
            Specification<T>? spec, 
            bool includePagination = false)
        {
            if (spec == null) return query;

            // Apply tracking options
            if (spec.AsNoTracking)
            {
                query = query
                    .AsSplitQuery()
                    .AsNoTracking();
            }

            if (spec.IgnoreQueryFilter)
            {
                query = query.IgnoreQueryFilters();
            }

            // Apply filters
            if (spec.Criteria != null)
                query = query.Where(spec.Criteria);

            // Apply includes
            if (spec.Includes != null && spec.Includes.Count > 0)
            {
                foreach (var inc in spec.Includes)
                    query = query.Include(inc);
            }

            // Apply sorting (required for cursor, optional for offset)
            if (!string.IsNullOrWhiteSpace(spec.SortBy))
            {
                query = query.Sort(spec.SortBy, spec.IsAscending);
            }
            else if (spec.PaginationMode == PaginationMode.Cursor)
            {
                // For cursor pagination without explicit SortBy, use cursor key for sorting
                var cursorKeySelector = GetCursorKeySelector(spec);
                query = query.OrderByCursorDynamic(cursorKeySelector, spec.IsAscending);
            }

            // Legacy: Apply pagination if explicitly requested (backward compatibility)
            // In new optimized flow, pagination is applied separately
            if (includePagination)
            {
                if (spec.PaginationMode == PaginationMode.Cursor)
                {
                    query = ApplyCursorPagination(query, spec);
                }
                else if (spec.Page.HasValue && spec.PageSize.HasValue)
                {
                    query = ApplyOffsetPagination(query, spec);
                }
            }

            return query;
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
