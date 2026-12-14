using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionCreated(Guid RevisionId, Guid DocumentId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}
