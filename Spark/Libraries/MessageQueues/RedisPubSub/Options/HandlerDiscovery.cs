using Microsoft.Extensions.DependencyInjection;
using Spark.Core.Attributes;
using Spark.Core.SeedWorks.Abstractions;
using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;
using System.Reflection;

namespace Spark.Libraries.MessageQueues.RedisPubSub.Options
{
    internal static class HandlerDiscovery
    {
        public static void DiscoverAndRegisterHandlers(IServiceCollection services, Assembly[] assemblies)
        {
            var handlerTypes = new List<Type>();

            foreach (var assembly in assemblies)
            {
                var types = assembly.GetTypes()
                    .Where(t => t.IsClass && !t.IsAbstract)
                    .Where(t => t.GetCustomAttributes<RedisMessageHandlerAttribute>(true).Any() ||
                                typeof(IRedisMessageHandler).IsAssignableFrom(t) ||
                                t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>)));

                handlerTypes.AddRange(types);
            }

            foreach (var handlerType in handlerTypes.Distinct())
            {
                services.AddScoped(handlerType);

                foreach (var interfaceType in handlerType.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>)))
                {
                    services.AddScoped(interfaceType, handlerType);
                }

                if (typeof(IRedisMessageHandler).IsAssignableFrom(handlerType))
                {
                    services.AddScoped(typeof(IRedisMessageHandler), handlerType);
                }
            }
        }

        public static Dictionary<string, List<HandlerInfo>> GetChannelHandlers(IServiceProvider _)
        {
            var result = new Dictionary<string, List<HandlerInfo>>(StringComparer.Ordinal);

            var allTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => { try { return a.GetTypes(); } catch { return Type.EmptyTypes; } })
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t => t.GetCustomAttributes<RedisMessageHandlerAttribute>(true).Any() ||
                            typeof(IRedisMessageHandler).IsAssignableFrom(t) ||
                            t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>)))
                .Distinct()
                .ToList();

            foreach (var handlerType in allTypes)
            {
                var attributes = handlerType.GetCustomAttributes<RedisMessageHandlerAttribute>(true).ToList();

                if (attributes.Count == 0)
                {
                    if (!result.ContainsKey("default"))
                        result["default"] = new List<HandlerInfo>();

                    result["default"].Add(new HandlerInfo
                    {
                        Type = handlerType,
                        MessageType = "*"
                    });
                    continue;
                }

                foreach (var attr in attributes)
                {
                    if (!result.ContainsKey(attr.Channel))
                        result[attr.Channel] = new List<HandlerInfo>();

                    result[attr.Channel].Add(new HandlerInfo
                    {
                        Type = handlerType,
                        MessageType = attr.MessageType,
                        PipelineName = attr.Pipeline
                    });
                }
            }

            return result;
        }
    }

    internal class HandlerInfo
    {
        public Type Type { get; set; } = null!;
        public string MessageType { get; set; } = "*";
        public string? PipelineName { get; set; }
    }
}
