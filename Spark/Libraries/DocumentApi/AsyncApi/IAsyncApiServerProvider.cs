namespace Spark.Libraries.DocumentApi.AsyncApi
{
    public interface IAsyncApiServerProvider
    {
        IEnumerable<AsyncApiServerDescriptor> GetServers(IServiceProvider serviceProvider);
    }
}
