using MediatR;

namespace Spark.Core.SeedWorks.Events
{
    public class BaseEvent : INotification
    {
        public DateTime DateOccurred { get; protected set; } = DateTime.UtcNow;
    }
}
