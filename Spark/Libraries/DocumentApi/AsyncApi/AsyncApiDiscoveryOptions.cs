using System.Reflection;

namespace Spark.Libraries.DocumentApi.AsyncApi
{
    /// <summary>
    /// Optional discovery configuration for <see cref="Core.Attributes.AsyncApiEventAttribute"/> scanning.
    /// When <see cref="Assemblies"/> is empty (default), Spark automatically scans only loaded assemblies
    /// that directly reference the assembly defining <see cref="Core.Attributes.AsyncApiEventAttribute"/>.
    /// </summary>
    public sealed class AsyncApiDiscoveryOptions
    {
        public List<Assembly> Assemblies { get; } = [];

        public AsyncApiDiscoveryOptions AddAssembly(Assembly assembly)
        {
            ArgumentNullException.ThrowIfNull(assembly);
            if (!Assemblies.Contains(assembly))
            {
                Assemblies.Add(assembly);
            }

            return this;
        }

        public AsyncApiDiscoveryOptions AddAssemblyContaining<TMarker>() =>
            AddAssembly(typeof(TMarker).Assembly);
    }
}
