using Spark.Libraries.Repositories.Options;
using Spark.Core.SeedWorks.Abstractions;

namespace Spark.Libraries.Repositories.Abstractions
{
    public interface ISqlRepository<T, TKey> : IRepository<T, TKey> where T : class, IEntity<TKey>
    {
        IQueryable<T> Filter(Specification<T> spec);
    }
}
