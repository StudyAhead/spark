using Spark.Libraries.Repositories.Options;
using MongoDB.Driver;
using Spark.Core.SeedWorks.Abstractions;

namespace Spark.Libraries.Repositories.Abstractions
{
    public interface IMongoRepository<T, TKey> : IRepository<T, TKey> where T : class, IEntity<TKey>
    {
        IAggregateFluent<T> Filter(Specification<T> spec);
    }
}
