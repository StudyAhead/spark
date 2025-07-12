using Spark.Libraries.EntityFramework.Extensions;
using Spark.Libraries.Repositories.Abstractions;
using Spark.Libraries.Repositories.Options;
using Microsoft.EntityFrameworkCore;
using MongoDB.Driver;
using Spark.Core.Models.Common;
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

        public IQueryable<T> Filter(Specification<T> spec)
        {
            IQueryable<T> q = _db;

            q = BuildQuery(q, spec);

            return q;
        }

        public async Task<PagedList<T>> GetListAsync(Specification<T>? spec, CancellationToken cancellationToken = default)
        {
            IQueryable<T> q = _db;

            q = BuildQuery(q, spec);
            var count = await q.CountAsync();

            return new PagedList<T>(q, count, spec?.Page ?? 1, spec?.PageSize ?? count);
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

        private static IQueryable<T> BuildQuery(IQueryable<T> query, Specification<T>? spec)
        {
            if(spec == null) return query;

            if(spec.AsNoTracking)
            {
                query = query
                    .AsSplitQuery()
                    .AsNoTracking();
            }

            if(spec.IgnoreQueryFilter)
            {
                query = query.IgnoreQueryFilters();
            }

            if (spec.Criteria != null)
                query = query.Where(spec.Criteria);

            if (spec.Includes != null)
            {
                foreach (var inc in spec.Includes)
                    query = query.Include(inc);
            }

            if(!string.IsNullOrWhiteSpace(spec.SortBy))
                query.Sort(spec.SortBy, spec.IsAscending);

            if (spec.Page.HasValue && spec.PageSize.HasValue)
            {
                query.Paginate(spec.Page.Value, spec.PageSize.Value);
            }

            return query;
        }
    }

}
