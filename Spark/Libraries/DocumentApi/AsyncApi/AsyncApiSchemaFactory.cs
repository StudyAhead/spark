using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Schema;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal static class AsyncApiSchemaFactory
    {
        internal static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
        {
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            Converters = { new JsonStringEnumConverter() }
        };

        private static readonly JsonSchemaExporterOptions ExporterOptions = new()
        {
            TreatNullObliviousAsNonNullable = true,
            TransformSchemaNode = (_, schema) =>
            {
                if (schema is JsonObject obj)
                {
                    obj.Remove("$schema");
                    if (obj["type"] is JsonArray typeArr &&
                        typeArr.Count == 2 &&
                        typeArr.Any(t => t?.GetValue<string>() == "object") &&
                        typeArr.Any(t => t?.GetValue<string>() == "null"))
                    {
                        obj["type"] = "object";
                    }
                }

                return schema;
            }
        };

        public static JsonNode CreateSchema(Type messageType)
        {
            try
            {
                return JsonSchemaExporter.GetJsonSchemaAsNode(
                    SerializerOptions,
                    messageType,
                    ExporterOptions);
            }
            catch
            {
                return new JsonObject
                {
                    ["type"] = "object",
                    ["title"] = messageType.Name
                };
            }
        }
    }
}
