using System.Text.Json;
using System.Text.Json.Serialization;
using Spark.Libraries.Pagination.Implements;

namespace Spark.Libraries.Pagination.Converters
{
    public class PagedListJsonConverterFactory : JsonConverterFactory
    {
        public override bool CanConvert(Type typeToConvert)
        {
            if (!typeToConvert.IsGenericType)
            {
                return false;
            }

            var typeDef = typeToConvert.GetGenericTypeDefinition();
            return typeDef == typeof(PagedList<>);
        }

        public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
        {
            var itemType = typeToConvert.GetGenericArguments()[0];
            var converterType = typeof(PagedListConverter<>).MakeGenericType(itemType);
            return (JsonConverter)Activator.CreateInstance(converterType)!;
        }

        private class PagedListConverter<T> : JsonConverter<PagedList<T>> where T : class
        {
            public override PagedList<T>? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
            {
                if (reader.TokenType != JsonTokenType.StartObject)
                {
                    throw new JsonException();
                }

                // Since PagedList has init properties, we can deserialize it using a surrogate DTO
                var surrogate = JsonSerializer.Deserialize<PagedListSurrogate>(ref reader, options);
                if (surrogate == null)
                {
                    return null;
                }

                return new PagedList<T>
                {
                    Items = surrogate.Items ?? Enumerable.Empty<T>(),
                    TotalItems = surrogate.TotalItems,
                    TotalPages = surrogate.TotalPages,
                    CurrentPage = surrogate.CurrentPage,
                    EachPage = surrogate.EachPage,
                    Cursor = surrogate.Cursor,
                    NextCursor = surrogate.NextCursor,
                    PreviousCursor = surrogate.PreviousCursor,
                    HasNextPage = surrogate.HasNextPage,
                    HasPreviousPage = surrogate.HasPreviousPage,
                    Mode = surrogate.Mode
                };
            }

            public override void Write(Utf8JsonWriter writer, PagedList<T> value, JsonSerializerOptions options)
            {
                var surrogate = new PagedListSurrogate
                {
                    Items = value.Items,
                    TotalItems = value.TotalItems,
                    TotalPages = value.TotalPages,
                    CurrentPage = value.CurrentPage,
                    EachPage = value.EachPage,
                    Cursor = value.Cursor,
                    NextCursor = value.NextCursor,
                    PreviousCursor = value.PreviousCursor,
                    HasNextPage = value.HasNextPage,
                    HasPreviousPage = value.HasPreviousPage,
                    Mode = value.Mode
                };

                JsonSerializer.Serialize(writer, surrogate, options);
            }

            private class PagedListSurrogate
            {
                public IEnumerable<T>? Items { get; set; }
                public int TotalItems { get; set; }
                public int TotalPages { get; set; }
                public int CurrentPage { get; set; }
                public int EachPage { get; set; }
                public string? Cursor { get; set; }
                public string? NextCursor { get; set; }
                public string? PreviousCursor { get; set; }
                public bool HasNextPage { get; set; }
                public bool HasPreviousPage { get; set; }
                public PaginationMode Mode { get; set; }
            }
        }
    }
}
