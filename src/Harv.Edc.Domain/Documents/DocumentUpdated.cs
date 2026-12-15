using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record DocumentUpdated(
    Guid DocumentId,
    Guid? ActorEmployeeId,
    string DocumentNumber,
    string Title,
    string Classification,
    Guid ProjectId,
    Guid? OwnerId,
    string PreviousDocumentNumber,
    string PreviousTitle,
    string PreviousClassification,
    Guid PreviousProjectId,
    Guid? PreviousOwnerId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => DocumentId;
}
