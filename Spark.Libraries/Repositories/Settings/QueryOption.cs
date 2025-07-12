using System.Linq.Expressions;

namespace Spark.Libraries.Repositories.Settings
{
    public class QueryOption<T>
    {
        public Expression<Func<T, bool>>? Predicate { get; set; }
        public IList<Expression<Func<T, object>>>? IncludeProperties { get; set; }
        public string? SortBy { get; set; }
        public bool IsAscending { get; set; } = true;
        public int? Page { get; set; }
        public int? PageSize { get; set; }
        public bool AsNoTracking { get; set; } = false;
    }
}
