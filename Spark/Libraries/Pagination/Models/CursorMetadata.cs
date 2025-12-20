using System.Text.Json;

namespace Spark.Libraries.Pagination.Models
{
    /// <summary>
    /// Metadata for cursor-based pagination
    /// </summary>
    public class CursorMetadata
    {
        /// <summary>
        /// The cursor pointing to the current position
        /// </summary>
        public string? Cursor { get; set; }

        /// <summary>
        /// The cursor for fetching the next page
        /// </summary>
        public string? NextCursor { get; set; }

        /// <summary>
        /// The cursor for fetching the previous page
        /// </summary>
        public string? PreviousCursor { get; set; }

        /// <summary>
        /// Indicates if there is a next page available
        /// </summary>
        public bool HasNextPage { get; set; }

        /// <summary>
        /// Indicates if there is a previous page available
        /// </summary>
        public bool HasPreviousPage { get; set; }

        /// <summary>
        /// Number of items per page
        /// </summary>
        public int PageSize { get; set; }

        /// <summary>
        /// Number of items in the current page
        /// </summary>
        public int Count { get; set; }

        public override string ToString()
        {
            return JsonSerializer.Serialize(this);
        }
    }
}
