using Spark.Core.SeedWorks.Abstractions;

namespace Spark.Core.SeedWorks.Implements
{
    public abstract class BaseEntity<T> : IEntity<T>
    {
        public T Id { get; set; } = default!;
    }
}
