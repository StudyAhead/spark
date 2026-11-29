using MongoDB.Bson;
using MongoDB.Driver;
using Spark.Libraries.Pagination.Implements;
using Spark.Libraries.Pagination.Helpers;
using System.Linq.Expressions;
using System.Reflection;

namespace Spark.Libraries.Mongo.Extensions
{
    public static class PipelineExtension
    {
        public static IAggregateFluent<T> Where<T>(
            this IAggregateFluent<T> pipeline,
            Expression<Func<T, bool>> predicate)
        {
            var filterDoc = predicate.ToBsonDocument();
            return pipeline.AppendStage<T>(new BsonDocument("$match", filterDoc));
        }

        public static IAggregateFluent<T> Sort<T>(
            this IAggregateFluent<T> pipeline,
            string fieldName,
            bool ascending = true)
        {
            var direction = ascending ? 1 : -1;
            var sortDoc = new BsonDocument(fieldName, direction);
            return pipeline.AppendStage<T>(new BsonDocument("$sort", sortDoc));
        }

        /// <summary>
        /// Sort by cursor using expression selector
        /// </summary>
        public static IAggregateFluent<T> Sort<T>(
            this IAggregateFluent<T> pipeline,
            Expression<Func<T, object>> keySelector,
            bool ascending)
        {
            var fieldName = GetFieldName(keySelector);
            return pipeline.Sort(fieldName, ascending);
        }

        #region Offset-based Pagination

        public static IAggregateFluent<T> Paginate<T>(
            this IAggregateFluent<T> pipeline,
            int page,
            int pageSize)
        {
            if (page < 1 || pageSize < 1)
                return pipeline;

            var skip = (page - 1) * pageSize;

            pipeline = pipeline.AppendStage<T>(new BsonDocument("$skip", skip));
            pipeline = pipeline.AppendStage<T>(new BsonDocument("$limit", pageSize));

            return pipeline;
        }

        public static async Task<PagedList<T>> ToPagedListAsync<T>(
            this IAggregateFluent<T> pipeline,
            int page,
            int pageSize)
            where T : class
        {
            var items = await pipeline.Paginate(page, pageSize).ToListAsync();

            return new PagedList<T>(items, items?.Count ?? 0, page, pageSize);
        }

        #endregion

        #region Cursor-based Pagination

        /// <summary>
        /// Apply cursor-based pagination using expression selector
        /// </summary>
        public static IAggregateFluent<T> Paginate<T>(
            this IAggregateFluent<T> pipeline,
            Expression<Func<T, object>> keySelector,
            string? cursor,
            int pageSize,
            bool ascending = true)
        {
            if (pageSize < 1)
                throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

            // Apply cursor filter if provided
            if (!string.IsNullOrEmpty(cursor))
            {
                pipeline = pipeline.Where(keySelector, cursor, ascending);
            }

            // Apply sorting
            pipeline = pipeline.Sort(keySelector, ascending);

            // Take pageSize + 1 to check for next page
            return pipeline.AppendStage<T>(new BsonDocument("$limit", pageSize + 1));
        }

        /// <summary>
        /// Apply cursor-based pagination using field name
        /// </summary>
        public static IAggregateFluent<T> Paginate<T>(
            this IAggregateFluent<T> pipeline,
            string cursorFieldName,
            string? cursor,
            int pageSize,
            bool ascending = true)
        {
            if (pageSize < 1)
                throw new ArgumentException("Page size must be greater than 0", nameof(pageSize));

            // Apply cursor filter if provided
            if (!string.IsNullOrEmpty(cursor))
            {
                pipeline = pipeline.Where(cursorFieldName, cursor, ascending);
            }

            // Apply sorting
            pipeline = pipeline.Sort(cursorFieldName, ascending);

            // Take pageSize + 1 to check for next page
            return pipeline.AppendStage<T>(new BsonDocument("$limit", pageSize + 1));
        }

        /// <summary>
        /// Apply cursor filter using expression selector
        /// </summary>
        public static IAggregateFluent<T> Where<T>(
            this IAggregateFluent<T> pipeline,
            Expression<Func<T, object>> keySelector,
            string cursor,
            bool ascending)
        {
            var cursorValueStr = CursorHelper.DecodeCursor(cursor);
            if (string.IsNullOrEmpty(cursorValueStr))
                return pipeline;

            // Extract field name from expression
            var fieldName = GetFieldName(keySelector);
            
            return pipeline.Where(fieldName, cursor, ascending);
        }

        /// <summary>
        /// Apply cursor filter using field name
        /// </summary>
        public static IAggregateFluent<T> Where<T>(
            this IAggregateFluent<T> pipeline,
            string fieldName,
            string cursor,
            bool ascending)
        {
            var cursorValueStr = CursorHelper.DecodeCursor(cursor);
            if (string.IsNullOrEmpty(cursorValueStr))
                return pipeline;

            // Create MongoDB filter
            var comparison = ascending ? "$gt" : "$lt";
            var filterDoc = new BsonDocument(fieldName, new BsonDocument(comparison, cursorValueStr));
            
            return pipeline.AppendStage<T>(new BsonDocument("$match", filterDoc));
        }

        /// <summary>
        /// Extract field name from expression (supports nested properties)
        /// </summary>
        public static string GetFieldName<T>(Expression<Func<T, object>> expression)
        {
            var body = expression.Body;

            // Unwrap Convert expression if present
            if (body is UnaryExpression unary && unary.NodeType == ExpressionType.Convert)
            {
                body = unary.Operand;
            }

            // Handle member access (e.g., x => x.Id or x => x.User.Id)
            if (body is MemberExpression member)
            {
                var names = new List<string>();
                var currentMember = member;

                while (currentMember != null)
                {
                    names.Insert(0, currentMember.Member.Name);

                    if (currentMember.Expression is MemberExpression parentMember)
                    {
                        currentMember = parentMember;
                    }
                    else
                    {
                        break;
                    }
                }

                return string.Join(".", names);
            }

            throw new ArgumentException($"Expression '{expression}' is not a valid member access expression");
        }

        #endregion

        #region Lookup/Include

        public static IAggregateFluent<T> Include<T>(
            this IAggregateFluent<T> pipeline,
            params Expression<Func<T, object>>[] includes)
            where T : class
        {
            foreach (var include in includes)
            {
                // extract property info
                var member = include.Body switch
                {
                    MemberExpression m => m,
                    UnaryExpression
                    {
                        Operand: MemberExpression um
                    } => um,
                    _ => null
                };

                if (member == null) continue;
                var prop = (System.Reflection.PropertyInfo)member.Member;
                var attr = prop.GetCustomAttribute<ReferenceAttribute>();
                if (attr == null) continue;

                // $lookup
                pipeline = pipeline.AppendStage<T>(new BsonDocument("$lookup", new BsonDocument
                {
                    { "from", attr.CollectionName },
                    { "localField", attr.LocalField },
                    { "foreignField", attr.ForeignField },
                    { "as", prop.Name }
                }));

                // $unwind
                pipeline = pipeline.AppendStage<T>(new BsonDocument("$unwind", new BsonDocument
                {
                    { "path", "$" + prop.Name },
                    { "preserveNullAndEmptyArrays", true }
                }));
            }
            return pipeline;
        }
    
        public static IAggregateFluent<T> Project<T>(
            this IAggregateFluent<T> pipeline,
            Expression<Func<T, object>> projection)
        {
            var projectionDoc = projection.ToBsonDocument();
            return pipeline.AppendStage<T>(new BsonDocument("$project", projectionDoc));
        }

        #endregion
    }
}
