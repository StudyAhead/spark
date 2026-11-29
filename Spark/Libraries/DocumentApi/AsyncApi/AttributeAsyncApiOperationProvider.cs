using System.Collections.Concurrent;
using System.Reflection;
using MassTransit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Spark.Core.Attributes;
using Spark.Core.SeedWorks.Abstractions;
using Spark.Libraries.DocumentApi.Settings;
using Spark.Libraries.MessageQueues.RedisPubSub.Settings;
using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    internal sealed class AttributeAsyncApiOperationProvider : IAsyncApiOperationProvider
    {
        private static readonly Assembly AttributeAssembly = typeof(AsyncApiEventAttribute).Assembly;
        private static readonly string AttributeAssemblyName = AttributeAssembly.GetName().Name ?? string.Empty;

        private readonly ConcurrentDictionary<Assembly, IReadOnlyList<AsyncApiOperationDescriptor>> _assemblyCache = new();

        public IEnumerable<AsyncApiOperationDescriptor> GetOperations(IServiceProvider serviceProvider)
        {
            var discoveryOptions = serviceProvider.GetService<IOptions<AsyncApiDiscoveryOptions>>()?.Value;
            var autoGroupByFirstWord = serviceProvider.GetService<IOptions<DocumentApiSetting>>()?.Value?.Scalar?.AutoGroupEventsByFirstWord ?? true;

            IEnumerable<Assembly> candidateAssemblies = discoveryOptions is { Assemblies.Count: > 0 }
                ? discoveryOptions.Assemblies
                : AppDomain.CurrentDomain.GetAssemblies();

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var assembly in candidateAssemblies)
            {
                var descriptors = _assemblyCache.GetOrAdd(assembly, ScanAssembly);
                foreach (var descriptor in descriptors)
                {
                    var key = $"{descriptor.Protocol}|{descriptor.Action}|{descriptor.ChannelAddress}|{descriptor.MessageType.FullName}";
                    if (seen.Add(key))
                    {
                        yield return ResolveGrouping(descriptor, autoGroupByFirstWord);
                    }
                }
            }
        }

        private static AsyncApiOperationDescriptor ResolveGrouping(
            AsyncApiOperationDescriptor descriptor,
            bool autoGroupByFirstWord)
        {
            if (!string.IsNullOrWhiteSpace(descriptor.ExplicitTag))
            {
                return descriptor;
            }

            if (autoGroupByFirstWord)
            {
                var inferredGroup = AsyncApiNamingHelper.ExtractFirstWord(descriptor.Title);
                if (!string.IsNullOrWhiteSpace(inferredGroup))
                {
                    return descriptor with { Tags = [inferredGroup] };
                }
            }

            return descriptor;
        }

        private static IReadOnlyList<AsyncApiOperationDescriptor> ScanAssembly(Assembly assembly)
        {
            if (!CanContainAsyncApiAttribute(assembly))
            {
                return [];
            }

            Type[] types;
            try
            {
                types = assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException ex)
            {
                types = ex.Types.Where(t => t is not null).Cast<Type>().ToArray();
            }
            catch
            {
                return [];
            }

            var results = new List<AsyncApiOperationDescriptor>();

            foreach (var type in types)
            {
                if (type.IsAbstract || type.IsGenericTypeDefinition)
                {
                    continue;
                }

                if (!type.IsDefined(typeof(AsyncApiEventAttribute), inherit: false))
                {
                    continue;
                }

                foreach (var attr in type.GetCustomAttributes<AsyncApiEventAttribute>(inherit: false))
                {
                    results.AddRange(BuildDescriptors(type, attr));
                }
            }

            return results;
        }

        /// <summary>
        /// Zero-hardcode filter: an assembly can only apply <see cref="AsyncApiEventAttribute"/>
        /// if it directly references the assembly defining that attribute.
        /// </summary>
        private static bool CanContainAsyncApiAttribute(Assembly assembly)
        {
            if (assembly.IsDynamic || assembly == AttributeAssembly)
            {
                return false;
            }

            try
            {
                return assembly
                    .GetReferencedAssemblies()
                    .Any(r => string.Equals(r.Name, AttributeAssemblyName, StringComparison.OrdinalIgnoreCase));
            }
            catch
            {
                return false;
            }
        }

        private static IEnumerable<AsyncApiOperationDescriptor> BuildDescriptors(Type annotatedType, AsyncApiEventAttribute attr)
        {
            var massTransitMessages = annotatedType.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IConsumer<>))
                .Select(i => i.GetGenericArguments()[0])
                .Where(t => !t.IsGenericParameter)
                .ToList();

            if (massTransitMessages.Count > 0)
            {
                foreach (var messageType in massTransitMessages)
                {
                    var protocol = ResolveProtocol(attr.Protocol, "amqp");
                    var channel = ResolveChannelAddress(attr.Channel, messageType);
                    yield return CreateDescriptor(
                        attr,
                        messageType,
                        channel,
                        protocol,
                        defaultTag: "RabbitMQ",
                        defaultDescription: $"Handled by {annotatedType.Name} on '{channel}'.");
                }

                yield break;
            }

            var redisTypedMessages = annotatedType.GetInterfaces()
                .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>))
                .Select(i => i.GetGenericArguments()[0])
                .Where(t => !t.IsGenericParameter)
                .ToList();

            var isRedisHandler = redisTypedMessages.Count > 0 ||
                typeof(IRedisMessageHandler).IsAssignableFrom(annotatedType) ||
                annotatedType.GetCustomAttributes<RedisMessageHandlerAttribute>(inherit: true).Any();

            if (isRedisHandler)
            {
                var messageType = redisTypedMessages.FirstOrDefault() ?? typeof(RedisMessage);
                var protocol = ResolveProtocol(attr.Protocol, "redis");
                var redisAttrChannel = annotatedType.GetCustomAttribute<RedisMessageHandlerAttribute>(inherit: true)?.Channel;
                var channel = ResolveChannelAddress(attr.Channel ?? redisAttrChannel, messageType);

                yield return CreateDescriptor(
                    attr,
                    messageType,
                    channel,
                    protocol,
                    defaultTag: "Redis Pub/Sub",
                    defaultDescription: $"Handled by {annotatedType.Name} on Redis channel '{channel}'.");
                yield break;
            }

            var dtoProtocol = ResolveProtocol(attr.Protocol, "amqp");
            var dtoChannel = ResolveChannelAddress(attr.Channel, annotatedType);
            yield return CreateDescriptor(
                attr,
                annotatedType,
                dtoChannel,
                dtoProtocol,
                defaultTag: FormatProtocolTag(dtoProtocol),
                defaultDescription: $"Async event '{annotatedType.Name}' on channel '{dtoChannel}'.");
        }

        private static AsyncApiOperationDescriptor CreateDescriptor(
            AsyncApiEventAttribute attr,
            Type messageType,
            string channelAddress,
            string protocol,
            string defaultTag,
            string defaultDescription)
        {
            var action = attr.Action == AsyncApiAction.Send ? "send" : "receive";
            var channelKey = AsyncApiNamingHelper.SanitizeKey(channelAddress);
            var messageName = messageType.Name;
            var operationId = $"{action}{messageName}";
            var title = string.IsNullOrWhiteSpace(attr.Title)
                ? AsyncApiNamingHelper.FormatEventTitle(messageName)
                : attr.Title.Trim();
            var channelTitle = string.IsNullOrWhiteSpace(attr.ChannelTitle)
                ? null
                : attr.ChannelTitle.Trim();
            var summary = string.IsNullOrWhiteSpace(attr.Summary)
                ? $"{(action == "send" ? "Publish" : "Consume")} {messageName}"
                : attr.Summary;
            var description = string.IsNullOrWhiteSpace(attr.Description) ? defaultDescription : attr.Description;
            var explicitTag = string.IsNullOrWhiteSpace(attr.Tag) ? null : attr.Tag.Trim();
            var tag = explicitTag ?? defaultTag;

            return new AsyncApiOperationDescriptor(
                OperationId: operationId,
                Action: action,
                ChannelName: channelKey,
                ChannelAddress: channelAddress,
                MessageName: messageName,
                MessageType: messageType,
                Protocol: protocol,
                Title: title,
                Summary: summary,
                Description: description,
                Tags: [tag],
                EnableTest: attr.EnableTest,
                ChannelTitle: channelTitle,
                ExplicitTag: explicitTag);
        }

        private static string ResolveProtocol(AsyncApiProtocol configured, string defaultProtocol) =>
            configured switch
            {
                AsyncApiProtocol.Amqp => "amqp",
                AsyncApiProtocol.Redis => "redis",
                AsyncApiProtocol.Kafka => "kafka",
                AsyncApiProtocol.WebSocket => "ws",
                _ => defaultProtocol
            };

        private static string FormatProtocolTag(string protocol) =>
            protocol.ToLowerInvariant() switch
            {
                "amqp" or "amqps" => "RabbitMQ",
                "redis" or "rediss" => "Redis Pub/Sub",
                "kafka" => "Kafka",
                "ws" or "wss" => "WebSocket",
                _ => protocol.ToUpperInvariant()
            };

        private static string ResolveChannelAddress(string? explicitChannel, Type messageType)
        {
            if (!string.IsNullOrWhiteSpace(explicitChannel))
            {
                return explicitChannel;
            }

            var entityAttr = messageType.GetCustomAttribute<EntityNameAttribute>(inherit: true);
            if (!string.IsNullOrWhiteSpace(entityAttr?.EntityName))
            {
                return entityAttr.EntityName;
            }

            var entityNameField = messageType.GetField(
                "EventEntityName",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (entityNameField?.GetValue(null) is string fieldValue && !string.IsNullOrWhiteSpace(fieldValue))
            {
                return fieldValue;
            }

            var entityNameProp = messageType.GetProperty(
                "EventEntityName",
                BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            if (entityNameProp?.GetValue(null) is string propValue && !string.IsNullOrWhiteSpace(propValue))
            {
                return propValue;
            }

            return AsyncApiNamingHelper.ToKebabCase(messageType.Name);
        }
    }
}
