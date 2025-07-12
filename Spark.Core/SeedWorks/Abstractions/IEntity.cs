namespace Spark.Core.SeedWorks.Abstractions
{
    public interface IEntity<T>
    {
        T Id { get; set; }
    }
}
