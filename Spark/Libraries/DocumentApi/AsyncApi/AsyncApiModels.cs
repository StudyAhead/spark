namespace Spark.Libraries.DocumentApi.AsyncApi
{
    public sealed record AsyncApiOperationDescriptor(
        string OperationId,
        string Action,
        string ChannelName,
        string ChannelAddress,
        string MessageName,
        Type MessageType,
        string Protocol,
        string Title,
        string Summary,
        string Description,
        IReadOnlyList<string> Tags,
        bool EnableTest = true,
        string? ChannelTitle = null,
        string? ExplicitTag = null);

    public sealed record AsyncApiServerDescriptor(
        string Name,
        string Host,
        string Protocol,
        string? Pathname = null,
        string? Description = null);
}
