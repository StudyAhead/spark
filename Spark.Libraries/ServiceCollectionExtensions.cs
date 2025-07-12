using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace Spark.Libraries.Libraries.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddServicesFromNamespace(
            this IServiceCollection services,
            string @namespace,
            Assembly assembly,
            ServiceLifetime lifetime = ServiceLifetime.Scoped)
        {
            // Assembly will get the current executing assembly

            var serviceTypes = assembly.GetTypes()
                .Where(t => t.IsClass && !t.IsAbstract &&
                            t.Namespace != null &&
                            t.Namespace.StartsWith(@namespace));

            foreach (var serviceType in serviceTypes)
            {
                var interfaces = serviceType.GetInterfaces();

                // Register the service type itself
                foreach (var interfaceType in interfaces)
                {
                    // Only register interfaces that are in the same namespace or follow a naming convention
                    // For example, if the interface is named IMyService, it should be in the same namespace as MyService
                    if (interfaceType.Namespace != null &&
                        interfaceType.Namespace.StartsWith(@namespace))
                    {
                        services.Add(new ServiceDescriptor(interfaceType, serviceType, lifetime));
                    }
                }
            }

            return services;
        }
    }
}
