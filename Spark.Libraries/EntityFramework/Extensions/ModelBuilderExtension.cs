using Microsoft.EntityFrameworkCore;
using Spark.Core.SeedWorks.Abstractions;
using System.Linq.Expressions;
using System.Reflection;

namespace Spark.Libraries.EntityFramework.Extensions
{
    public static class ModelBuilderExtensions
    {
        public static void ApplySoftDeleteQueryFilter(this ModelBuilder modelBuilder)
        {
            // Get all entity types in the model
            var entityTypes = modelBuilder.Model.GetEntityTypes();

            // Filter the entity types to those that implement ISoftDelete
            entityTypes.Select(entityTypes => entityTypes.ClrType)
                .Where(clrType => typeof(ISoftDelete).IsAssignableFrom(clrType))
                .ToList()
                .ForEach(clrType =>
                {
                    // Get the IsDeleted property
                    var isDeletedProperty = clrType.GetProperty("IsDeleted", BindingFlags.Public | BindingFlags.Instance);

                    if (isDeletedProperty != null && isDeletedProperty.PropertyType == typeof(bool))
                    {
                        var parameter = Expression.Parameter(clrType, "e");
                        var filter = Expression.Lambda(
                            Expression.Equal(
                                Expression.Property(parameter, isDeletedProperty),
                                Expression.Constant(false)
                            ),
                            parameter
                        );

                        // Apply the query filter
                        modelBuilder.Entity(clrType).HasQueryFilter(filter);
                    }
                });

        }
    }
}
