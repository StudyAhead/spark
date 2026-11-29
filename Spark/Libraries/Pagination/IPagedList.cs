namespace Spark.Libraries.Pagination
{
    /// <summary>
    /// Common interface for both offset-based and cursor-based pagination
    /// </summary>
    /// <typeparam name="T">The type of items in the paged result</typeparam>
    public interface IPagedList<out T> : IEnumerable<T> where T : class
    {
        /// <summary>
        /// The items in the current page
        /// </summary>
        IEnumerable<T> Items { get; }

        /// <summary>
        /// The number of items per page
        /// </summary>
        int PageSize { get; }

        /// <summary>
        /// Indicates whether there are more items available
        /// </summary>
        bool HasMore { get; }
    }
}
