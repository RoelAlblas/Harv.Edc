using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewRejected(Guid ReviewId, Guid RevisionId, Guid RejectedById)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
    Guid? IAuditedActorEvent.ActorEmployeeId => RejectedById;
}
