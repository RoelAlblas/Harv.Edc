using Harv.Edc.Application.Documents;

namespace Harv.Edc.Api.Features.Documents;

public sealed record DocumentPatchRequest(
    string? DocumentNumber,
    string? Title,
    string? Classification,
    Guid? ProjectId = null,
    Guid? OwnerId = null,
    string? Origin = null,
    DateTimeOffset? NextReviewDate = null,
    bool ClearNextReviewDate = false,
    int? RetentionDays = null,
    Guid? ApprovalRouteId = null,
    bool ClearApprovalRoute = false)
{
    public PatchDocumentInput ToPatchInput(Guid id, Guid? actorUserId = null) =>
        new(id, DocumentNumber, Title, Classification, ProjectId, OwnerId, actorUserId, Origin, NextReviewDate, ClearNextReviewDate, RetentionDays, ApprovalRouteId, ClearApprovalRoute);
}
