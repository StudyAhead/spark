using Microsoft.EntityFrameworkCore;
using Spark.Libraries.Pagination.Implements;
using Spark.Libraries.Pagination.Helpers;
using System.Linq.Expressions;

namespace Spark.Libraries.EntityFramework.Extensions
{
    public static class QueryableExtensions
    {
        /// <summary>
        /// Paginate and sort the queryable
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <param name="query">The queryable to apply pagination and sorting to</param>
        /// <param name="propertyName">The name of the property to sort by</param>
        /// <param name="isAscending">Flag to specify ascending or descending sorting order</param>
        /// <returns>The queryable with pagination and sorting applied</returns>
        /// <exception cref="ArgumentException">Thrown when the property name is null or empty</exception>
        public static IQueryable<T> Sort<T>(this IQueryable<T> query, string propertyName, bool isAscending = false)
        {
            if (string.IsNullOrWhiteSpace(propertyName))
            {
                throw new ArgumentException("Property name cannot be null or empty.", nameof(propertyName));
            }

            // Create parameter expression for the entity type
            ParameterExpression parameter = Expression.Parameter(typeof(T), string.Empty);

            // Create member expression for accessing the property or field by its name
            MemberExpression property = Expression.PropertyOrField(parameter, propertyName);

            // Create lambda expression to represent the sorting logic
            LambdaExpression lambda = Expression.Lambda(property, parameter);

            // Determine the sorting method based on isAscending flag
            string methodName = isAscending ? "OrderBy" : "OrderByDescending";

            // Create method call expression for the sorting operation
            MethodCallExpression orderByCall = Expression.Call(
                typeof(Queryable),
                methodName,
                new Type[2] { typeof(T), property.Type },
                query.Expression,
                Expression.Quote(lambda)
            );

            // Cast the result to IOrderedQueryable<T> to maintain the sorting order
            return (IOrderedQueryable<T>)query.Provider.CreateQuery<T>(orderByCall);
        }

        #region Offset-based Pagination

        /// <summary>
        /// Convert to paged list
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <param name="query">The queryable to apply pagination to</param>
        /// <param name="page">The page number</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>The queryable with pagination applied</returns>
        public static async Task<PagedList<T>> ToPagedListAsync<T>(
            this IQueryable<T> query,
            int page,
            int pageSize,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var count = await query.CountAsync(cancellationToken);
            var items = await query.Paginate(page, pageSize).ToListAsync(cancellationToken);

            return new PagedList<T>(items, count, page, pageSize);
        }

        /// <summary>
        /// Paginate the queryable
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="query"></param>
        /// <param name="page"></param>
        /// <param name="pageSize"></param>
        /// <returns></returns>
        public static IQueryable<T> Paginate<T>(this IQueryable<T> query, int page, int pageSize)
        {
            if (page < 1 || pageSize < 1)
                return query;

            return query.Skip((page - 1) * pageSize).Take(pageSize);
        }

        #endregion

        #region Cursor-based Pagination

        /// <summary>
        /// Paginate the queryable using cursor-based pagination with expression selector
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <param name="query">The queryable to paginate</param>
        /// <param name="keySelector">Expression to select the cursor key (supports nested properties)</param>
        /// <param name="cursor">The cursor value from the previous page (null for first page)</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="ascending">Whether to sort in ascending order</param>
        /// <returns>Paginated and sorted queryable</returns>
        public static IQueryable<T> PaginateCursor<T>(
            this IQueryable<T> query,
            Expression<Func<T, object>> keySelector,
            string? cursor,
            int pageSize,
            bool ascending = true)
        {
            if (pageSize < 1)
                throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

            // Extract the actual type from the selector (handle boxing for value types)
            var actualKeyType = GetActualKeyType(keySelector);

            // Apply cursor filter if provided
            if (!string.IsNullOrEmpty(cursor))
            {
                query = query.WhereCursorDynamic(keySelector, cursor, ascending, actualKeyType);
            }

            // Apply sorting and take items (pageSize + 1 to check for next page)
            return query
                .OrderByCursorDynamic(keySelector, ascending)
                .Take(pageSize + 1);
        }

        /// <summary>
        /// Paginate the queryable using cursor-based pagination
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <param name="query">The queryable to paginate</param>
        /// <param name="cursorPropertyName">The name of the property to use as cursor</param>
        /// <param name="cursor">The cursor value from the previous page (null for first page)</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="ascending">Whether to sort in ascending order</param>
        /// <returns>Paginated and sorted queryable</returns>
        public static IQueryable<T> PaginateCursor<T>(
            this IQueryable<T> query,
            string cursorPropertyName,
            string? cursor,
            int pageSize,
            bool ascending = true)
        {
            if (pageSize < 1)
                throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

            // Apply cursor filter if provided
            if (!string.IsNullOrEmpty(cursor))
            {
                query = query.WhereCursor(cursorPropertyName, cursor, ascending);
            }

            // Apply sorting and take items (pageSize + 1 to check for next page)
            return query
                .OrderByCursor(cursorPropertyName, ascending)
                .Take(pageSize + 1);
        }

        /// <summary>
        /// Paginate the queryable using cursor-based pagination with property selector
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <typeparam name="TKey">The type of the cursor key property</typeparam>
        /// <param name="query">The queryable to paginate</param>
        /// <param name="keySelector">Expression to select the property used for cursor</param>
        /// <param name="cursor">The cursor value from the previous page (null for first page)</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="ascending">Whether to sort in ascending order</param>
        /// <returns>Paginated and sorted queryable</returns>
        public static IQueryable<T> PaginateCursor<T, TKey>(
            this IQueryable<T> query,
            Expression<Func<T, TKey>> keySelector,
            string? cursor,
            int pageSize,
            bool ascending = true)
            where TKey : IComparable<TKey>
        {
            if (pageSize < 1)
                throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

            // Apply cursor filter if provided
            if (!string.IsNullOrEmpty(cursor))
            {
                var cursorValue = CursorHelper.ExtractIdFromCursor<TKey>(cursor);
                if (!EqualityComparer<TKey>.Default.Equals(cursorValue, default!))
                {
                    query = query.WhereCursor(keySelector, cursorValue!, ascending);
                }
            }

            // Apply sorting and take items (pageSize + 1 to check for next page)
            return query
                .OrderByCursor(keySelector, ascending)
                .Take(pageSize + 1);
        }

        /// <summary>
        /// Convert to cursor-based paged list using expression selector
        /// </summary>
        public static async Task<PagedList<T>> ToCursorPagedListAsync<T>(
            this IQueryable<T> query,
            Expression<Func<T, object>> keySelector,
            string? cursor,
            int pageSize,
            bool ascending = true,
            CancellationToken cancellationToken = default)
            where T : class
        {
            // Use PaginateCursor to get paginated query
            var items = await query
                .PaginateCursor(keySelector, cursor, pageSize, ascending)
                .ToListAsync(cancellationToken);

            // Check if there's a next page
            var hasNextPage = items.Count > pageSize;
            if (hasNextPage)
            {
                items = items.Take(pageSize).ToList();
            }

            // Generate next cursor from the last item
            string? nextCursor = null;
            if (hasNextPage && items.Count != 0)
            {
                var compiledSelector = keySelector.Compile();
                var lastKey = compiledSelector(items[^1]);
                nextCursor = CursorHelper.CreateCursorFromId(lastKey);
            }

            return PagedList<T>.CreateCursorBased(
                items: items,
                pageSize: pageSize,
                cursor: cursor,
                nextCursor: nextCursor,
                hasNextPage: hasNextPage
            );
        }

        /// <summary>
        /// Convert to cursor-based paged list using a property selector
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <typeparam name="TKey">The type of the cursor key property</typeparam>
        /// <param name="query">The queryable to apply pagination to</param>
        /// <param name="keySelector">Expression to select the property used for cursor (e.g., x => x.Id)</param>
        /// <param name="cursor">The cursor value from the previous page (null for first page)</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="ascending">Whether to sort in ascending order</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Cursor-based paged list</returns>
        public static async Task<PagedList<T>> ToCursorPagedListAsync<T, TKey>(
            this IQueryable<T> query,
            Expression<Func<T, TKey>> keySelector,
            string? cursor,
            int pageSize,
            bool ascending = true,
            CancellationToken cancellationToken = default)
            where T : class
            where TKey : IComparable<TKey>
        {
            // Use PaginateCursor to get paginated query
            var items = await query
                .PaginateCursor(keySelector, cursor, pageSize, ascending)
                .ToListAsync(cancellationToken);

            // Check if there's a next page
            var hasNextPage = items.Count > pageSize;
            if (hasNextPage)
            {
                items = items.Take(pageSize).ToList();
            }

            // Generate next cursor from the last item
            string? nextCursor = null;
            if (hasNextPage && items.Count != 0)
            {
                var compiledSelector = keySelector.Compile();
                var lastKey = compiledSelector(items[^1]);
                nextCursor = CursorHelper.CreateCursorFromId(lastKey);
            }

            return PagedList<T>.CreateCursorBased(
                items: items,
                pageSize: pageSize,
                cursor: cursor,
                nextCursor: nextCursor,
                hasNextPage: hasNextPage
            );
        }

        /// <summary>
        /// Convert to cursor-based paged list using a property name
        /// </summary>
        /// <typeparam name="T">The type of the elements in the queryable</typeparam>
        /// <param name="query">The queryable to apply pagination to</param>
        /// <param name="cursorPropertyName">The name of the property to use as cursor (e.g., "Id")</param>
        /// <param name="cursor">The cursor value from the previous page (null for first page)</param>
        /// <param name="pageSize">The number of items per page</param>
        /// <param name="ascending">Whether to sort in ascending order (default: true)</param>
        /// <param name="cancellationToken">Cancellation token</param>
        /// <returns>Cursor-based paged list</returns>
        public static async Task<PagedList<T>> ToCursorPagedListAsync<T>(
            this IQueryable<T> query,
            string cursorPropertyName,
            string? cursor,
            int pageSize,
            bool ascending = true,
            CancellationToken cancellationToken = default)
            where T : class
        {
            if (string.IsNullOrWhiteSpace(cursorPropertyName))
                throw new ArgumentException("Cursor property name cannot be null or empty", nameof(cursorPropertyName));

            // Use PaginateCursor to get paginated query
            var items = await query
                .PaginateCursor(cursorPropertyName, cursor, pageSize, ascending)
                .ToListAsync(cancellationToken);

            // Check if there's a next page
            var hasNextPage = items.Count > pageSize;
            if (hasNextPage)
            {
                items = items.Take(pageSize).ToList();
            }

            // Generate next cursor from the last item
            string? nextCursor = null;
            if (hasNextPage && items.Count != 0)
            {
                var lastItem = items.LastOrDefault();
                var propertyValue = typeof(T).GetProperty(cursorPropertyName)?.GetValue(lastItem);
                if (propertyValue != null)
                {
                    nextCursor = CursorHelper.CreateCursorFromId(propertyValue);
                }
            }

            return PagedList<T>.CreateCursorBased(
                items: items,
                pageSize: pageSize,
                cursor: cursor,
                nextCursor: nextCursor,
                hasNextPage: hasNextPage
            );
        }

        #region Helper Methods

        /// <summary>
        /// Get the actual type of the key from the expression (handles boxing of value types)
        /// </summary>
        private static Type GetActualKeyType<T>(Expression<Func<T, object>> keySelector)
        {
            var body = keySelector.Body;
            
            // If it's a Convert expression (boxing), get the operand type
            if (body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            {
                return unary.Operand.Type;
            }
            
            return body.Type;
        }

        /// <summary>
        /// Apply cursor-based filtering with dynamic expression
        /// </summary>
        private static IQueryable<T> WhereCursorDynamic<T>(
            this IQueryable<T> query,
            Expression<Func<T, object>> keySelector,
            string cursor,
            bool ascending,
            Type actualKeyType)
        {
            var cursorValueStr = CursorHelper.DecodeCursor(cursor);
            if (string.IsNullOrEmpty(cursorValueStr))
                return query;

            // Convert cursor value to actual type
            var cursorValue = Convert.ChangeType(cursorValueStr, actualKeyType);
            var constant = Expression.Constant(cursorValue, actualKeyType);

            // Get the property expression (unwrap Convert if needed)
            var propertyExpression = keySelector.Body;
            if (propertyExpression is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            {
                propertyExpression = unary.Operand;
            }

            // Create comparison expression
            var comparison = ascending
                ? Expression.GreaterThan(propertyExpression, constant)
                : Expression.LessThan(propertyExpression, constant);

            var lambda = Expression.Lambda<Func<T, bool>>(comparison, keySelector.Parameters[0]);
            return query.Where(lambda);
        }

        /// <summary>
        /// Apply cursor-based ordering with dynamic expression (supports nested properties)
        /// </summary>
        public static IQueryable<T> OrderByCursorDynamic<T>(
            this IQueryable<T> query,
            Expression<Func<T, object>> keySelector,
            bool ascending)
        {
            // Get the property expression (unwrap Convert if needed)
            var propertyExpression = keySelector.Body;
            Type keyType;
            
            if (propertyExpression is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            {
                propertyExpression = unary.Operand;
                keyType = propertyExpression.Type;
            }
            else
            {
                keyType = propertyExpression.Type;
            }

            var parameter = keySelector.Parameters[0];
            var lambda = Expression.Lambda(propertyExpression, parameter);

            // Create OrderBy/OrderByDescending method call
            var methodName = ascending ? "OrderBy" : "OrderByDescending";
            var method = typeof(Queryable).GetMethods()
                .First(m => m.Name == methodName && m.GetParameters().Length == 2)
                .MakeGenericMethod(typeof(T), keyType);

            return (IQueryable<T>)method.Invoke(null, new object[] { query, lambda })!;
        }

        /// <summary>
        /// Apply cursor-based filtering to the query
        /// </summary>
        private static IQueryable<T> WhereCursor<T, TKey>(
            this IQueryable<T> query,
            Expression<Func<T, TKey>> keySelector,
            TKey cursorValue,
            bool ascending)
            where TKey : IComparable<TKey>
        {
            var parameter = keySelector.Parameters[0];
            var property = keySelector.Body;

            // Create comparison expression: property > cursorValue (ascending) or property < cursorValue (descending)
            var constant = Expression.Constant(cursorValue, typeof(TKey));
            var comparison = ascending
                ? Expression.GreaterThan(property, constant)
                : Expression.LessThan(property, constant);

            var lambda = Expression.Lambda<Func<T, bool>>(comparison, parameter);
            return query.Where(lambda);
        }

        /// <summary>
        /// Apply cursor-based filtering to the query using property name
        /// </summary>
        private static IQueryable<T> WhereCursor<T>(
            this IQueryable<T> query,
            string propertyName,
            string cursor,
            bool ascending)
        {
            var cursorValueStr = CursorHelper.DecodeCursor(cursor);
            if (string.IsNullOrEmpty(cursorValueStr))
                return query;

            var parameter = Expression.Parameter(typeof(T), "x");
            var property = Expression.Property(parameter, propertyName);
            var propertyType = property.Type;

            // Convert cursor value to property type
            var cursorValue = Convert.ChangeType(cursorValueStr, propertyType);
            var constant = Expression.Constant(cursorValue, propertyType);

            // Create comparison expression
            var comparison = ascending
                ? Expression.GreaterThan(property, constant)
                : Expression.LessThan(property, constant);

            var lambda = Expression.Lambda<Func<T, bool>>(comparison, parameter);
            return query.Where(lambda);
        }

        /// <summary>
        /// Apply cursor-based ordering to the query
        /// </summary>
        private static IQueryable<T> OrderByCursor<T, TKey>(
            this IQueryable<T> query,
            Expression<Func<T, TKey>> keySelector,
            bool ascending)
        {
            return ascending
                ? query.OrderBy(keySelector)
                : query.OrderByDescending(keySelector);
        }

        /// <summary>
        /// Apply cursor-based ordering to the query using property name
        /// </summary>
        private static IQueryable<T> OrderByCursor<T>(
            this IQueryable<T> query,
            string propertyName,
            bool ascending)
        {
            return query.Sort(propertyName, ascending);
        }

        #endregion

        #endregion
    }
}
