using Microsoft.AspNetCore.Http;
using Spark.Core.Constants;
using Spark.Core.Models.Common;
using Spark.Libraries.Pagination.Implements;
using System.Text.Json;

namespace Spark.Libraries.Middlewares
{
    /// <summary>
    /// Middleware to automatically add pagination metadata to response header.
    /// Optimized version with early exits to minimize performance impact.
    /// Supports both direct PagedList and ApiResponse<PagedList<T>> patterns.
    /// </summary>
    public class PaginationMetadataMiddleware
    {
        private readonly RequestDelegate _next;

        public PaginationMetadataMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // ✅ Early exit: Skip if not likely to be paginated response
            if (!ShouldProcess(context))
            {
                await _next(context);
                return;
            }

            // Capture the original response body stream
            var originalBodyStream = context.Response.Body;

            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            try
            {
                // Call the next middleware in the pipeline
                await _next(context);

                // Only process successful JSON responses
                if (context.Response.StatusCode == StatusCodes.Status200OK &&
                    IsJsonResponse(context))
                {
                    // Read the response body
                    responseBody.Seek(0, SeekOrigin.Begin);
                    var responseText = await new StreamReader(responseBody).ReadToEndAsync();
                    responseBody.Seek(0, SeekOrigin.Begin);

                    // Try to extract and add pagination metadata
                    TryAddPaginationHeader(context, responseText);
                }

                // Copy the response body back to the original stream
                await responseBody.CopyToAsync(originalBodyStream);
            }
            finally
            {
                context.Response.Body = originalBodyStream;
            }
        }

        /// <summary>
        /// Determine if the request should be processed by this middleware.
        /// Early exit optimization to reduce overhead for non-paginated requests.
        /// </summary>
        private static bool ShouldProcess(HttpContext context)
        {
            // ✅ Only process API routes (customize this pattern as needed)
            if (!context.Request.Path.StartsWithSegments("/api"))
                return false;

            // ✅ Skip if explicitly disabled via header
            if (context.Request.Headers.ContainsKey(SystemConstant.SkipHeaderPagination))
                return false;

            return true;
        }

        /// <summary>
        /// Check if response is JSON content type
        /// </summary>
        private static bool IsJsonResponse(HttpContext context)
        {
            return context.Response.ContentType?.Contains("application/json", StringComparison.OrdinalIgnoreCase) ?? false;
        }

        private static void TryAddPaginationHeader(HttpContext context, string responseText)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseText);
                var root = doc.RootElement;

                // Try to extract metadata from response
                if (TryExtractMetadata(root, out var metadataJson))
                {
                    // Add serialized metadata to header using SystemConstant
                    context.Response.Headers.Append(SystemConstant.HeaderPagination, metadataJson);
                }
            }
            catch
            {
                // Ignore JSON parsing errors - not all responses are paginated JSON
            }
        }

        private static bool TryExtractMetadata(JsonElement root, out string metadataJson)
        {
            metadataJson = string.Empty;

            // Pattern 1: ApiResponse<PagedList<T>> - Extract from Data property
            // Response: { "status": 200, "message": "...", "data": { "items": [...], "metadata": {...} } }
            if (root.TryGetProperty(nameof(ApiResponse.Data), out var dataElement) && 
                dataElement.ValueKind == JsonValueKind.Object)
            {
                // Check if data is a PagedList (has metadata or cursorMetadata)
                if (dataElement.TryGetProperty(nameof(PagedList<object>.Metadata).ToLower(), out var metadata) || 
                    dataElement.TryGetProperty(nameof(PagedList<object>.OffsetMetadata).ToLower(), out metadata))
                {
                    metadataJson = metadata.GetRawText();
                    return true;
                }

                if (dataElement.TryGetProperty(nameof(PagedList<object>.CursorMetadata), out var cursorMetadata))
                {
                    metadataJson = cursorMetadata.GetRawText();
                    return true;
                }
            }

            // Pattern 2: Direct PagedList response (Ok(pagedList))
            // Response: { "items": [...], "metadata": {...} }
            if (root.TryGetProperty(nameof(PagedList<object>.Metadata).ToLower(), out var directMetadata) || 
                root.TryGetProperty(nameof(PagedList<object>.OffsetMetadata).ToLower(), out directMetadata))
            {
                metadataJson = directMetadata.GetRawText();
                return true;
            }

            if (root.TryGetProperty(nameof(PagedList<object>.CursorMetadata), out var directCursorMetadata))
            {
                metadataJson = directCursorMetadata.GetRawText();
                return true;
            }

            // Pattern 3: Custom wrapper with metadata at root level
            // Response: { "success": true, "data": [...], "metadata": {...} }
            if (root.TryGetProperty(nameof(PagedList<object>.Metadata).ToLower(), out var rootMetadata))
            {
                metadataJson = rootMetadata.GetRawText();
                return true;
            }

            return false;
        }
    }
}
