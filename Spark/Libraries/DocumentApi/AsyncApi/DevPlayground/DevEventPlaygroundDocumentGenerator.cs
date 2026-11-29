using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    internal sealed class DevEventPlaygroundDocumentGenerator(
        IEnumerable<IAsyncApiOperationProvider> operationProviders) : IDevEventPlaygroundDocumentGenerator
    {
        internal const string DocumentName = "_dev-events";
        internal const string DocumentRoute = "/openapi/_dev-events.json";
        internal const string EndpointBasePath = "/_dev/events";

        public JsonObject Generate(HttpContext httpContext)
        {
            var setting = httpContext.RequestServices
                .GetService<IOptions<DocumentApiSetting>>()?.Value ?? new DocumentApiSetting();

            var titleBase = string.IsNullOrWhiteSpace(setting.Title)
                ? "Service"
                : setting.Title;

            var playgroundTitle = string.IsNullOrWhiteSpace(setting.Scalar?.DevEventPlaygroundTitle)
                ? "Events Test"
                : setting.Scalar.DevEventPlaygroundTitle.Trim();

            var operations = operationProviders
                .SelectMany(p => p.GetOperations(httpContext.RequestServices))
                .Where(o => o.EnableTest)
                .OrderBy(o => o.ChannelAddress, StringComparer.OrdinalIgnoreCase)
                .ThenBy(o => o.OperationId, StringComparer.OrdinalIgnoreCase)
                .ToList();

            var serverUrl = $"{httpContext.Request.Scheme}://{httpContext.Request.Host.Value}{httpContext.Request.PathBase.Value}";

            var pathsNode = new JsonObject();
            var schemasNode = new JsonObject();
            var allTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var op in operations)
            {
                if (!schemasNode.ContainsKey(op.MessageName))
                {
                    schemasNode[op.MessageName] = AsyncApiSchemaFactory.CreateSchema(op.MessageType);
                }

                var tagsArray = new JsonArray();
                foreach (var tag in op.Tags)
                {
                    if (!string.IsNullOrWhiteSpace(tag))
                    {
                        allTags.Add(tag);
                        tagsArray.Add(tag);
                    }
                }

                var routePath = $"{EndpointBasePath}/{op.OperationId}";
                var descriptionLines = new List<string>
                {
                    $"[Development Only] Publishes `{op.MessageName}` via **{op.Protocol.ToUpperInvariant()}** to `{op.ChannelAddress}`."
                };

                if (!string.IsNullOrWhiteSpace(op.Summary))
                {
                    descriptionLines.Add(op.Summary);
                }

                if (!string.IsNullOrWhiteSpace(op.Description))
                {
                    descriptionLines.Add(op.Description);
                }

                pathsNode[routePath] = new JsonObject
                {
                    ["post"] = new JsonObject
                    {
                        ["operationId"] = $"publish_{op.OperationId}",
                        ["tags"] = tagsArray,
                        ["summary"] = op.Title,
                        ["description"] = string.Join("\n\n", descriptionLines),
                        ["requestBody"] = new JsonObject
                        {
                            ["required"] = true,
                            ["content"] = new JsonObject
                            {
                                ["application/json"] = new JsonObject
                                {
                                    ["schema"] = new JsonObject
                                    {
                                        ["$ref"] = $"#/components/schemas/{op.MessageName}"
                                    }
                                }
                            }
                        },
                        ["responses"] = new JsonObject
                        {
                            ["202"] = new JsonObject
                            {
                                ["description"] = "Event published to broker."
                            },
                            ["400"] = new JsonObject
                            {
                                ["description"] = "Invalid JSON payload for target event type."
                            },
                            ["503"] = new JsonObject
                            {
                                ["description"] = "Message broker publisher is unavailable."
                            }
                        }
                    }
                };
            }

            var document = new JsonObject
            {
                ["openapi"] = "3.1.0",
                ["info"] = new JsonObject
                {
                    ["title"] = $"{titleBase} — {playgroundTitle}",
                    ["version"] = "dev",
                    ["description"] =
                        "Development-only interactive bridge to publish test events directly into configured message brokers (RabbitMQ / Redis Pub-Sub). Automatically disabled outside Development."
                },
                ["servers"] = new JsonArray
                {
                    new JsonObject { ["url"] = serverUrl }
                },
                ["paths"] = pathsNode,
                ["components"] = new JsonObject
                {
                    ["schemas"] = schemasNode
                }
            };

            if (allTags.Count > 0)
            {
                var tagsNode = new JsonArray();
                foreach (var tagName in allTags.OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
                {
                    tagsNode.Add(new JsonObject { ["name"] = tagName });
                }

                document["tags"] = tagsNode;
            }

            return document;
        }
    }
}
