using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewStarted(Guid ReviewId, Guid RevisionId, Guid StartedById, IReadOnlyList<Guid> ReviewerIds)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ReviewId;
    Guid? IAuditedActorEvent.ActorEmployeeId => StartedById;
}
