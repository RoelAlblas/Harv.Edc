using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record DocumentStatusChanged(
    Guid DocumentId,
    DocumentStatus FromStatus,
    DocumentStatus ToStatus,
    string? Reason,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => DocumentId;
}
