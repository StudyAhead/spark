using Spark.Libraries.MessageQueues.RedisPubSub.Subscriber;
using Microsoft.Extensions.DependencyInjection;
using Spark.Core.Attributes;
using Spark.Core.SeedWorks.Abstractions;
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
                                t.GetInterfaces().Any(i => i == typeof(IRedisMessageHandler)) ||
                                t.GetInterfaces().Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>)));

                handlerTypes.AddRange(types);
            }

            foreach (var handlerType in handlerTypes)
            {
                // Register handler to DI
                services.AddScoped(handlerType);

                // Register generic interfaces
                foreach (var interfaceType in handlerType.GetInterfaces()
                    .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(ITypedMessageHandler<>)))
                {
                    services.AddScoped(interfaceType, handlerType);
                }

                // Register IRedisMessageHandler interface
                if (typeof(IRedisMessageHandler).IsAssignableFrom(handlerType))
                {
                    services.AddScoped(typeof(IRedisMessageHandler), handlerType);
                }
            }
        }

        public static Dictionary<string, List<HandlerInfo>> GetChannelHandlers(IServiceProvider serviceProvider)
        {
            var result = new Dictionary<string, List<HandlerInfo>>();
            // Tìm tất cả các handler types trong tất cả assemblies đã load
            var allTypes = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(a => {
                    try { return a.GetTypes(); } catch { return Type.EmptyTypes; }
                })
                .Where(t => t.IsClass && !t.IsAbstract)
                .Where(t => t.GetCustomAttributes<RedisMessageHandlerAttribute>(true).Any())
                .ToList();

            // Thêm các handler implement IRedisMessageHandler
            var redisHandlerTypes = serviceProvider.GetServices<IRedisMessageHandler>().Select(h => h.GetType()).ToList();
            allTypes.AddRange(redisHandlerTypes.Where(t => !allTypes.Contains(t)));

            foreach (var handlerType in allTypes)
            {
                var attributes = handlerType.GetCustomAttributes<RedisMessageHandlerAttribute>(true).ToList();

                // Nếu không có attribute, đăng ký vào channel "default"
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

                // Đăng ký handler cho mỗi channel và message type
                foreach (var attr in attributes)
                {
                    if (!result.ContainsKey(attr.Channel))
                        result[attr.Channel] = new List<HandlerInfo>();

                    result[attr.Channel].Add(new HandlerInfo
                    {
                        Type = handlerType,
                        MessageType = attr.MessageType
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
    }
}
