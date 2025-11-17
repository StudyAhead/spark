using System.Text;

namespace Spark.Libraries.Pagination.Helpers
{
    /// <summary>
    /// Helper class for encoding and decoding cursors in cursor-based pagination
    /// </summary>
    public static class CursorHelper
    {
        /// <summary>
        /// Encodes a cursor value to a Base64 string
        /// </summary>
        /// <param name="value">The value to encode (e.g., ID, timestamp)</param>
        /// <returns>Base64 encoded cursor string</returns>
        public static string EncodeCursor(string value)
        {
            if (string.IsNullOrEmpty(value))
                return string.Empty;

            var bytes = Encoding.UTF8.GetBytes(value);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// Decodes a Base64 cursor string to its original value
        /// </summary>
        /// <param name="cursor">The Base64 encoded cursor</param>
        /// <returns>Decoded cursor value</returns>
        public static string DecodeCursor(string cursor)
        {
            if (string.IsNullOrEmpty(cursor))
                return string.Empty;

            try
            {
                var bytes = Convert.FromBase64String(cursor);
                return Encoding.UTF8.GetString(bytes);
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Creates a cursor from an ID
        /// </summary>
        /// <typeparam name="TKey">The type of the ID</typeparam>
        /// <param name="id">The ID value</param>
        /// <returns>Encoded cursor string</returns>
        public static string CreateCursorFromId<TKey>(TKey id)
        {
            return EncodeCursor(id?.ToString() ?? string.Empty);
        }

        /// <summary>
        /// Extracts an ID from a cursor
        /// </summary>
        /// <typeparam name="TKey">The type of the ID</typeparam>
        /// <param name="cursor">The cursor to decode</param>
        /// <returns>The extracted ID value</returns>
        public static TKey? ExtractIdFromCursor<TKey>(string cursor)
        {
            var decoded = DecodeCursor(cursor);
            if (string.IsNullOrEmpty(decoded))
                return default;

            try
            {
                return (TKey)Convert.ChangeType(decoded, typeof(TKey));
            }
            catch
            {
                return default;
            }
        }
    }
}
