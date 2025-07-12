namespace Spark.Core.SeedWorks.Implements
{
    public class BaseAuditableEntity<T> : BaseEntity<T>
    {
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public uint Version { get; set; }
    }
}
