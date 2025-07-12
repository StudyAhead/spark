namespace Spark.Core.SeedWorks.Abstractions
{
    /// <summary>
    /// Define handler to process message specify
    /// </summary>
    /// <typeparam name="T">Type of payload</typeparam>
    public interface ITypedMessageHandler<T>
    {
        Task HandleMessageAsync(T payload, string messageType, CancellationToken cancellationToken);
    }
}
