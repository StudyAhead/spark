using Spark.Libraries.Pagination.Models;
using Spark.Libraries.Pagination.Converters;
using System.Collections;
using System.Text.Json.Serialization;

namespace Spark.Libraries.Pagination.Implements
{
    /// <summary>
    /// Unified pagination list supporting both offset-based and cursor-based pagination
    /// </summary>
    /// <typeparam name="T">The type of items in the paged result</typeparam>
    [JsonConverter(typeof(PagedListJsonConverterFactory))]
    public partial class PagedList<T> : IPagedList<T> where T : class
    {
        public IEnumerable<T> Items { get; init; }
        
        // Offset-based properties
        public int TotalItems { get; init; }
        public int TotalPages { get; init; }
        public int CurrentPage { get; init; }
        public int EachPage { get; init; }

        // Cursor-based properties
        public string? Cursor { get; init; }
        public string? NextCursor { get; init; }
        public string? PreviousCursor { get; init; }
        public bool HasNextPage { get; init; }
        public bool HasPreviousPage { get; init; }

        // Pagination mode
        public PaginationMode Mode { get; init; }

        // Interface implementations
        public int PageSize => EachPage > 0 ? EachPage : Items?.Count() ?? 0;
        public bool HasMore => Mode == PaginationMode.Offset 
            ? CurrentPage < TotalPages 
            : HasNextPage;

        public object Metadata => Mode == PaginationMode.Offset 
            ? OffsetMetadata 
            : CursorMetadata;

        // Metadata for offset-based
        public OffsetMetadata OffsetMetadata => new OffsetMetadata
        {
            TotalCount = TotalItems,
            TotalPages = TotalPages,
            CurrentPage = CurrentPage,
            PageSize = EachPage
        };

        // Metadata for cursor-based
        public CursorMetadata CursorMetadata => new CursorMetadata
        {
            Cursor = Cursor,
            NextCursor = NextCursor,
            PreviousCursor = PreviousCursor,
            HasNextPage = HasNextPage,
            HasPreviousPage = HasPreviousPage,
            PageSize = PageSize,
            Count = Items?.Count() ?? 0
        };

        public IEnumerator<T> GetEnumerator()
        {
            return Items.GetEnumerator();
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }

    /// <summary>
    /// Specifies the pagination mode
    /// </summary>
    public enum PaginationMode
    {
        /// <summary>
        /// Offset-based pagination (default) - uses page numbers
        /// </summary>
        Offset = 0,

        /// <summary>
        /// Cursor-based pagination - uses cursors for better performance
        /// </summary>
        Cursor = 1
    }
}
