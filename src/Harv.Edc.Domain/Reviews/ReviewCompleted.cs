using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCompleted(Guid ReviewId, Guid RevisionId, Guid? ActorEmployeeId)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
}
