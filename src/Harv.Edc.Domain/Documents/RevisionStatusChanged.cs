using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionStatusChanged(
    Guid RevisionId,
    Guid DocumentId,
    RevisionStatus FromStatus,
    RevisionStatus ToStatus,
    Guid? ActorEmployeeId,
    string? Reason) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}
