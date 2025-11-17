using Spark.Libraries.Pagination.Implements;
using System.Linq.Expressions;

namespace Spark.Libraries.Repositories.Options
{
    public class Specification<T>
    {
        /// <summary>
        /// Condition to filter entities.
        /// </summary>
        public Expression<Func<T, bool>>? Criteria { get; set; }

        /// <summary>
        /// Navigation properties to include in the query.
        /// </summary>
        public List<Expression<Func<T, object>>> Includes { get; set; } = new();

        /// <summary>
        /// Sorting options for the query.
        /// </summary>
        public string? SortBy { get; set; }

        /// <summary>
        /// Specifies whether the sorting is ascending or descending.
        /// </summary>
        public bool IsAscending { get; set; } = true;

        #region Offset-based Pagination

        /// <summary>
        /// Current page number for pagination (offset-based).
        /// </summary>
        public int? Page { get; set; }

        /// <summary>
        /// Page size for pagination.
        /// </summary>
        public int? PageSize { get; set; }

        #endregion

        #region Cursor-based Pagination

        /// <summary>
        /// Pagination mode: Offset (default) or Cursor.
        /// </summary>
        public PaginationMode PaginationMode { get; set; } = PaginationMode.Offset;

        /// <summary>
        /// Cursor for cursor-based pagination (encoded).
        /// </summary>
        public string? Cursor { get; set; }

        /// <summary>
        /// Selector expression to use as cursor key (e.g., x => x.Id, x => x.CreatedAt, x => x.User.Id).
        /// Supports nested properties for cursor-based pagination.
        /// </summary>
        public Expression<Func<T, object>>? CursorKeySelector { get; set; }

        #endregion

        /// <summary>
        /// Gets or sets a value indicating whether the query should be executed without tracking changes to the
        /// entities.
        /// </summary>
        /// <remarks>When set to <see langword="true"/>, the entities returned by the query will not be
        /// tracked by the context,  meaning changes to those entities will not be persisted to the database. This is
        /// useful for read-only operations  or scenarios where tracking is unnecessary.</remarks>
        public bool AsNoTracking { get; set; } = false;

        /// <summary>
        /// Gets or sets a value indicating whether query filters should be ignored during query execution.
        /// </summary>
        /// <remarks>Query filters are typically used to restrict data returned by queries, such as
        /// applying global filters for multi-tenancy or soft deletes. Setting this property to <see langword="true"/>
        /// allows queries to bypass these filters, which can be useful for administrative operations or
        /// debugging.</remarks>
        public bool IgnoreQueryFilter { get; set; } = false;
    }

    /// <summary>
    /// Specification with projection support for selecting specific fields from entities.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <typeparam name="TResult">The result type after projection.</typeparam>
    public class Specification<T, TResult> : Specification<T>
    {
        /// <summary>
        /// Projection expression to select specific fields from the entity.
        /// </summary>
        /// <remarks>This allows you to map the entity to a DTO or select only the required fields,
        /// improving query performance by reducing data transfer.</remarks>
        public Expression<Func<T, TResult>>? Selector { get; set; }
    }
}
