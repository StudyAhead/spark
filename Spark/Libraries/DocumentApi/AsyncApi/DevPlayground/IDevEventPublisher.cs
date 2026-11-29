namespace Spark.Libraries.DocumentApi.AsyncApi.DevPlayground
{
    public interface IDevEventPublisher
    {
        bool CanHandle(string protocol);

        Task PublishAsync(
            AsyncApiOperationDescriptor operation,
            object message,
            IServiceProvider serviceProvider,
            CancellationToken cancellationToken);
    }
}
