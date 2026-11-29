namespace Spark.Libraries.Pagination.Implements
{
    /// <summary>
    /// Partial class containing offset-based pagination constructors
    /// </summary>
    public partial class PagedList<T> where T : class
    {
        #region Constructors for Offset-based Pagination (Default)

        /// <summary>
        /// Creates an offset-based paginated list from a collection
        /// </summary>
        /// <param name="items">The items to paginate</param>
        public PagedList(IEnumerable<T>? items)
        {
            Mode = PaginationMode.Offset;
            Items = items ?? [];
            TotalItems = items?.Count() ?? 0;
            TotalPages = 1;
            CurrentPage = 1;
            EachPage = items?.Count() ?? 0;
        }

        /// <summary>
        /// Creates an empty offset-based paginated list
        /// </summary>
        public PagedList()
        {
            Mode = PaginationMode.Offset;
            Items = new List<T>();
            TotalItems = 0;
            TotalPages = 1;
            CurrentPage = 1;
            EachPage = 0;
        }

        /// <summary>
        /// Creates an offset-based paginated list with full pagination information
        /// </summary>
        /// <param name="items">The items in the current page</param>
        /// <param name="totalItems">Total number of items across all pages</param>
        /// <param name="currentPage">The current page number (1-based)</param>
        /// <param name="eachPage">Number of items per page</param>
        public PagedList(IEnumerable<T> items, int totalItems, int currentPage, int eachPage)
        {
            Mode = PaginationMode.Offset;
            Items = items;
            TotalItems = totalItems;
            CurrentPage = currentPage;
            EachPage = eachPage;
            TotalPages = (int)Math.Ceiling(totalItems / (double)eachPage);
        }

        #endregion
    }
}
