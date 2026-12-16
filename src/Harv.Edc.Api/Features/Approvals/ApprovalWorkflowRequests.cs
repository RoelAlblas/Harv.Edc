using Harv.Edc.Application.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Api.Features.Approvals;

public sealed record StartApprovalWorkflowRequest(
    Guid? RouteId = null,
    IReadOnlyList<ApprovalStepRequest>? Steps = null,
    DateTimeOffset? DueDate = null)
{
    public StartApprovalWorkflowInput ToInput(Guid documentId, Guid revisionId, Guid actorUserId) =>
        new(SubjectType.Revision, revisionId, documentId, actorUserId, RouteId, Steps?.Select(step => step.ToDefinition()).ToArray(), DueDate);
}
