namespace Spark.Libraries.DocumentApi.AsyncApi
{
    public interface IAsyncApiOperationProvider
    {
        IEnumerable<AsyncApiOperationDescriptor> GetOperations(IServiceProvider serviceProvider);
    }
}
