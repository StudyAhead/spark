namespace Spark.Core.Attributes
{
    public enum AsyncApiAction
    {
        Receive,
        Send
    }

    public enum AsyncApiProtocol
    {
        Auto,
        Amqp,
        Redis,
        Kafka,
        WebSocket
    }

    /// <summary>
    /// Marks a message consumer, Redis handler, or event DTO to be included in the generated AsyncAPI 3.0.0 documentation
    /// and optionally exposed as an interactive test endpoint in the Development-only Dev Events Playground.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
    public sealed class AsyncApiEventAttribute : Attribute
    {
        /// <summary>
        /// Real broker channel/exchange/topic address (e.g. "asb.event.document.changed").
        /// </summary>
        public string? Channel { get; }

        /// <summary>
        /// Optional short display label for the channel in the AsyncAPI sidebar (e.g. "conversation.summary").
        /// Keeps the full <see cref="Channel"/> intact in channel.address.
        /// </summary>
        public string? ChannelTitle { get; set; }

        public AsyncApiAction Action { get; set; } = AsyncApiAction.Receive;

        public AsyncApiProtocol Protocol { get; set; } = AsyncApiProtocol.Auto;

        /// <summary>
        /// Short display name for the event/operation shown in both AsyncAPI and Dev Events Playground sidebars
        /// (e.g. "Document Created"). Defaults to a humanized form of the event type name.
        /// </summary>
        public string? Title { get; set; }

        public string? Summary { get; set; }

        public string? Description { get; set; }

        public string? Tag { get; set; }

        /// <summary>
        /// When true (default) and running in Development, exposes a test publish endpoint
        /// in Scalar's Dev Events Playground. Set to false to document the event read-only.
        /// </summary>
        public bool EnableTest { get; set; } = true;

        public AsyncApiEventAttribute(string? channel = null)
        {
            Channel = channel;
        }
    }
}
