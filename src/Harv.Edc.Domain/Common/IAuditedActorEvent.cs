namespace Harv.Edc.Domain.Common;

public interface IAuditedActorEvent : IAuditedEvent
{
    Guid? ActorEmployeeId { get; }
}
