using MongoDB.Bson;
using MongoDB.Driver;
using Spark.Core.Models.Common;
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

        public static async Task<PagedList<T>> ToPagedListAsync<T>(
            this IAggregateFluent<T> pipeline,
            int page,
            int pageSize)
            where T : class
        {
            var items = await pipeline.Paginate(page, pageSize).ToListAsync();

            return new PagedList<T>(items, items?.Count ?? 0, page, pageSize);
        }
    }
}
