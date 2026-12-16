using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed record DocumentUpdated(
    Guid DocumentId,
    Guid? ActorEmployeeId,
    string DocumentNumber,
    string Title,
    string Classification,
    string Origin,
    Guid ProjectId,
    Guid? OwnerId,
    DateTimeOffset? NextReviewDate,
    int? RetentionDays,
    Guid? ApprovalRouteId,
    string PreviousDocumentNumber,
    string PreviousTitle,
    string PreviousClassification,
    string PreviousOrigin,
    Guid PreviousProjectId,
    Guid? PreviousOwnerId,
    DateTimeOffset? PreviousNextReviewDate,
    int? PreviousRetentionDays,
    Guid? PreviousApprovalRouteId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => DocumentId;
}
