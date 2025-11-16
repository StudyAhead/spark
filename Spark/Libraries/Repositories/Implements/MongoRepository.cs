using Spark.Libraries.Mongo.Extensions;
using Spark.Libraries.Repositories.Abstractions;
using Spark.Libraries.Repositories.Options;
using MongoDB.Driver;
using Spark.Core.Models.Common;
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
            var agg = _collection.Aggregate(new AggregateOptions());
            agg = BuildPipeline(agg, spec);
            var items = await agg.ToListAsync(cancellationToken);
            var count = items.Count;

            return new PagedList<T>(items, count, spec?.Page ?? 1, spec?.PageSize ?? count);
        }

        public IAggregateFluent<T> Filter(Specification<T> spec)
        {
            // Construct and return aggregation
            var aggregate = _collection.Aggregate(new AggregateOptions());
            aggregate = BuildPipeline(aggregate, spec);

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

        private static IAggregateFluent<T> BuildPipeline(IAggregateFluent<T> aggregate, Specification<T>? spec)
        {
            // If no specification, return empty pipeline
            if (spec == null)
                return aggregate;

            // match
            if (spec?.Criteria != null)
            {
                aggregate.Where(spec.Criteria);
            }

            // lookups
            if (spec?.Includes != null && spec.Includes.Any())
            {
                spec.Includes.ForEach(include =>
                {
                    aggregate.Include(include);
                });
            }

            // sort
            if (!string.IsNullOrWhiteSpace(spec?.SortBy))
            {
                aggregate.Sort(spec.SortBy, spec.IsAscending);
            }

            // skip / limit
            if (spec?.Page.HasValue == true && spec.PageSize.HasValue)
            {
                aggregate.Paginate(spec.Page.Value, spec.PageSize.Value);
            }

            return aggregate;
        }

    }

}
