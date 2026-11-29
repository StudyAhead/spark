using System.Text.Json.Nodes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Spark.Libraries.DocumentApi.Settings;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal sealed class AsyncApiDocumentGenerator(
        IEnumerable<IAsyncApiOperationProvider> operationProviders,
        IEnumerable<IAsyncApiServerProvider> serverProviders) : IAsyncApiDocumentGenerator
    {
        public bool HasOperations(IServiceProvider serviceProvider) =>
            CollectOperations(serviceProvider).Count > 0;

        public JsonObject Generate(IServiceProvider serviceProvider)
        {
            var setting = serviceProvider.GetService<IOptions<DocumentApiSetting>>()?.Value ?? new DocumentApiSetting();
            var operations = CollectOperations(serviceProvider);
            var activeProtocols = operations
                .Select(o => o.Protocol)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var titleBase = string.IsNullOrWhiteSpace(setting.Title)
                ? "Service"
                : setting.Title;

            var asyncApiTitle = string.IsNullOrWhiteSpace(setting.Scalar?.AsyncApiTitle)
                ? "Async Events"
                : setting.Scalar.AsyncApiTitle.Trim();

            var infoNode = new JsonObject
            {
                ["title"] = $"{titleBase} — {asyncApiTitle}",
                ["version"] = "1.0.0",
                ["description"] = string.IsNullOrWhiteSpace(setting.Description)
                    ? "Auto-generated AsyncAPI 3.0.0 specification for event-driven message channels and consumers."
                    : $"{setting.Description} ({asyncApiTitle})"
            };

            if (!string.IsNullOrWhiteSpace(setting.ContactName) || !string.IsNullOrWhiteSpace(setting.ContactEmail))
            {
                var contact = new JsonObject();
                if (!string.IsNullOrWhiteSpace(setting.ContactName)) contact["name"] = setting.ContactName;
                if (!string.IsNullOrWhiteSpace(setting.ContactEmail)) contact["email"] = setting.ContactEmail;
                if (!string.IsNullOrWhiteSpace(setting.ContactUrl)) contact["url"] = setting.ContactUrl;
                infoNode["contact"] = contact;
            }

            if (!string.IsNullOrWhiteSpace(setting.LicenseName))
            {
                var license = new JsonObject { ["name"] = setting.LicenseName };
                if (!string.IsNullOrWhiteSpace(setting.LicenseUrl)) license["url"] = setting.LicenseUrl;
                infoNode["license"] = license;
            }

            var document = new JsonObject
            {
                ["asyncapi"] = "3.0.0",
                ["info"] = infoNode,
                ["defaultContentType"] = "application/json"
            };

            var serversNode = BuildServersNode(serviceProvider, activeProtocols);
            if (serversNode.Count > 0)
            {
                document["servers"] = serversNode;
            }

            var channelsNode = new JsonObject();
            var operationsNode = new JsonObject();
            var messagesNode = new JsonObject();
            var schemasNode = new JsonObject();
            var allTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var op in operations)
            {
                if (!schemasNode.ContainsKey(op.MessageName))
                {
                    schemasNode[op.MessageName] = AsyncApiSchemaFactory.CreateSchema(op.MessageType);
                }

                if (!messagesNode.ContainsKey(op.MessageName))
                {
                    messagesNode[op.MessageName] = new JsonObject
                    {
                        ["name"] = op.MessageName,
                        ["title"] = op.Title,
                        ["summary"] = op.Summary,
                        ["contentType"] = "application/json",
                        ["payload"] = new JsonObject
                        {
                            ["$ref"] = $"#/components/schemas/{op.MessageName}"
                        }
                    };
                }

                var channelTitle = ResolveChannelTitle(op, setting.Scalar?.ChannelTitleTrimPrefixes);

                if (channelsNode[op.ChannelName] is not JsonObject channelObj)
                {
                    channelObj = new JsonObject
                    {
                        ["address"] = op.ChannelAddress,
                        ["title"] = channelTitle,
                        ["summary"] = op.Summary,
                        ["tags"] = new JsonArray(),
                        ["messages"] = new JsonObject()
                    };
                    channelsNode[op.ChannelName] = channelObj;
                }
                else if (!string.IsNullOrWhiteSpace(op.ChannelTitle))
                {
                    channelObj["title"] = op.ChannelTitle;
                }

                var channelTags = (JsonArray)channelObj["tags"]!;
                var tagsArray = new JsonArray();
                foreach (var tag in op.Tags)
                {
                    if (string.IsNullOrWhiteSpace(tag))
                    {
                        continue;
                    }

                    allTags.Add(tag);
                    tagsArray.Add(new JsonObject { ["name"] = tag });

                    var tagAlreadyOnChannel = channelTags
                        .OfType<JsonObject>()
                        .Any(t => string.Equals(t["name"]?.GetValue<string>(), tag, StringComparison.OrdinalIgnoreCase));
                    if (!tagAlreadyOnChannel)
                    {
                        channelTags.Add(new JsonObject { ["name"] = tag });
                    }
                }

                var channelMessages = (JsonObject)channelObj["messages"]!;
                if (!channelMessages.ContainsKey(op.MessageName))
                {
                    channelMessages[op.MessageName] = new JsonObject
                    {
                        ["$ref"] = $"#/components/messages/{op.MessageName}"
                    };
                }

                operationsNode[op.OperationId] = new JsonObject
                {
                    ["action"] = op.Action,
                    ["channel"] = new JsonObject
                    {
                        ["$ref"] = $"#/channels/{op.ChannelName}"
                    },
                    ["title"] = op.Title,
                    ["summary"] = op.Summary,
                    ["description"] = op.Description,
                    ["tags"] = tagsArray,
                    ["messages"] = new JsonArray
                    {
                        new JsonObject
                        {
                            ["$ref"] = $"#/channels/{op.ChannelName}/messages/{op.MessageName}"
                        }
                    }
                };
            }

            if (allTags.Count > 0)
            {
                var infoTags = new JsonArray();
                foreach (var tagName in allTags.OrderBy(t => t, StringComparer.OrdinalIgnoreCase))
                {
                    infoTags.Add(new JsonObject { ["name"] = tagName });
                }

                infoNode["tags"] = infoTags;
            }

            document["channels"] = channelsNode;
            document["operations"] = operationsNode;
            document["components"] = new JsonObject
            {
                ["messages"] = messagesNode,
                ["schemas"] = schemasNode
            };

            return document;
        }

        private List<AsyncApiOperationDescriptor> CollectOperations(IServiceProvider serviceProvider) =>
            operationProviders
                .SelectMany(p => p.GetOperations(serviceProvider))
                .OrderBy(o => o.ChannelAddress, StringComparer.OrdinalIgnoreCase)
                .ThenBy(o => o.OperationId, StringComparer.OrdinalIgnoreCase)
                .ToList();

        private JsonObject BuildServersNode(IServiceProvider serviceProvider, HashSet<string> activeProtocols)
        {
            var serversNode = new JsonObject();

            foreach (var server in serverProviders.SelectMany(p => p.GetServers(serviceProvider)))
            {
                if (activeProtocols.Count > 0 && !MatchesProtocol(server.Protocol, activeProtocols))
                {
                    continue;
                }

                var serverObj = new JsonObject
                {
                    ["host"] = server.Host,
                    ["protocol"] = server.Protocol
                };

                if (!string.IsNullOrWhiteSpace(server.Pathname))
                {
                    serverObj["pathname"] = server.Pathname;
                }

                if (!string.IsNullOrWhiteSpace(server.Description))
                {
                    serverObj["description"] = server.Description;
                }

                serversNode[server.Name] = serverObj;
            }

            return serversNode;
        }

        private static bool MatchesProtocol(string serverProtocol, HashSet<string> activeProtocols)
        {
            var normalized = serverProtocol.TrimEnd('s');
            return activeProtocols.Contains(serverProtocol) || activeProtocols.Contains(normalized);
        }

        private static string ResolveChannelTitle(AsyncApiOperationDescriptor op, IReadOnlyList<string>? trimPrefixes)
        {
            if (!string.IsNullOrWhiteSpace(op.ChannelTitle))
            {
                return op.ChannelTitle;
            }

            if (trimPrefixes is { Count: > 0 })
            {
                foreach (var prefix in trimPrefixes)
                {
                    if (!string.IsNullOrWhiteSpace(prefix) &&
                        op.ChannelAddress.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                        op.ChannelAddress.Length > prefix.Length)
                    {
                        return op.ChannelAddress[prefix.Length..];
                    }
                }
            }

            return op.ChannelAddress;
        }
    }
}
