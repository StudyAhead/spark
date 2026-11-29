namespace Spark.Libraries.Pagination.Implements
{
    /// <summary>
    /// Partial class containing cursor-based pagination constructors and factory methods
    /// </summary>
    public partial class PagedList<T> where T : class
    {
        #region Constructors for Cursor-based Pagination

        /// <summary>
        /// Creates a cursor-based paginated list using constructor
        /// </summary>
        /// <param name="items">The items in the current page</param>
        /// <param name="pageSize">Number of items per page</param>
        /// <param name="cursor">The current cursor</param>
        /// <param name="nextCursor">The cursor for the next page</param>
        /// <param name="previousCursor">The cursor for the previous page</param>
        /// <param name="hasNextPage">Whether there is a next page</param>
        /// <param name="hasPreviousPage">Whether there is a previous page</param>
        public PagedList(
            IEnumerable<T> items,
            int pageSize,
            string? cursor,
            string? nextCursor,
            string? previousCursor,
            bool hasNextPage,
            bool hasPreviousPage)
        {
            Mode = PaginationMode.Cursor;
            Items = items;
            EachPage = pageSize;
            Cursor = cursor;
            NextCursor = nextCursor;
            PreviousCursor = previousCursor;
            HasNextPage = hasNextPage;
            HasPreviousPage = hasPreviousPage;
            // Set offset properties to default
            TotalItems = 0;
            TotalPages = 0;
            CurrentPage = 0;
        }

        #endregion

        #region Factory Methods for Cursor-based Pagination

        /// <summary>
        /// Creates a cursor-based paginated list
        /// </summary>
        /// <param name="items">The items in the current page</param>
        /// <param name="pageSize">Number of items per page</param>
        /// <param name="cursor">The current cursor</param>
        /// <param name="nextCursor">The cursor for the next page</param>
        /// <param name="previousCursor">The cursor for the previous page</param>
        /// <param name="hasNextPage">Whether there is a next page</param>
        /// <param name="hasPreviousPage">Whether there is a previous page</param>
        /// <returns>A cursor-based paginated list</returns>
        public static PagedList<T> CreateCursorBased(
            IEnumerable<T> items,
            int pageSize,
            string? cursor = null,
            string? nextCursor = null,
            string? previousCursor = null,
            bool hasNextPage = false,
            bool hasPreviousPage = false)
        {
            return new PagedList<T>
            {
                Mode = PaginationMode.Cursor,
                Items = items,
                EachPage = pageSize,
                Cursor = cursor,
                NextCursor = nextCursor,
                PreviousCursor = previousCursor,
                HasNextPage = hasNextPage,
                HasPreviousPage = hasPreviousPage,
                // Set offset properties to default
                TotalItems = 0,
                TotalPages = 0,
                CurrentPage = 0
            };
        }

        /// <summary>
        /// Creates an empty cursor-based paginated list
        /// </summary>
        /// <param name="pageSize">Number of items per page</param>
        /// <returns>An empty cursor-based paginated list</returns>
        public static PagedList<T> CreateEmptyCursorBased(int pageSize = 0)
        {
            return new PagedList<T>
            {
                Mode = PaginationMode.Cursor,
                Items = [],
                EachPage = pageSize,
                HasNextPage = false,
                HasPreviousPage = false,
                TotalItems = 0,
                TotalPages = 0,
                CurrentPage = 0
            };
        }

        #endregion
    }
}
