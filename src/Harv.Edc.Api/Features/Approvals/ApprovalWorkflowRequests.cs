using Harv.Edc.Application.Approvals;

namespace Harv.Edc.Api.Features.Approvals;

public sealed record StartApprovalWorkflowRequest(
    Guid? RouteId = null,
    IReadOnlyList<ApprovalStepRequest>? Steps = null,
    DateTimeOffset? DueDate = null)
{
    public StartApprovalWorkflowInput ToInput(Guid documentId, Guid revisionId, Guid actorUserId) =>
        new(documentId, revisionId, actorUserId, RouteId, Steps?.Select(step => step.ToDefinition()).ToArray(), DueDate);
}
