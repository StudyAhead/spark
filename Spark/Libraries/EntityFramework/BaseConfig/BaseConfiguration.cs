using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Spark.Core.SeedWorks.Implements;

namespace Spark.Libraries.EntityFramework.BaseConfig
{
    public abstract class BaseConfiguration<T, TKey> : IEntityTypeConfiguration<T>
    where T : BaseAuditableEntity<TKey>
    {
        public virtual void Configure(EntityTypeBuilder<T> builder)
        {
            builder.Property(e => e.CreatedAt)
                    .HasColumnType("timestamp with time zone")
                    .HasDefaultValueSql("CURRENT_TIMESTAMP")
                    .HasColumnName("CreatedAt");

            builder.Property(e => e.UpdatedAt)
                .HasColumnType("timestamp with time zone")
                .HasColumnName("UpdatedAt");

            builder.Property(e => e.Version)
                .HasDefaultValueSql("gen_random_uuid()")
                .HasColumnName("Version")
                .IsConcurrencyToken();

            builder.Property(e => e.Version)
                .HasColumnName("xmin")
                .IsRowVersion()
                .IsConcurrencyToken();

        }
    }
}
