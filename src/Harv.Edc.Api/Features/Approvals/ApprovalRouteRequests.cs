using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Approvals;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Api.Features.Approvals;

public sealed record ApprovalAssigneeRequest(ApprovalAssigneeKind Kind, Guid? EmployeeId = null)
{
    public ApprovalAssigneeDefinition ToDefinition() => new(Kind, EmployeeId);
}

public sealed record ApprovalStepRequest(
    [property: NonBlank] string Name,
    ApprovalStepKind Kind,
    ApprovalCompletionRule CompletionRule,
    ApprovalRejectionAction OnRejection,
    int? ReturnToStepOrder,
    IReadOnlyList<ApprovalAssigneeRequest> Assignees)
{
    public ApprovalStepDefinition ToDefinition() =>
        new(Name, Kind, CompletionRule, OnRejection, ReturnToStepOrder, Assignees.Select(assignee => assignee.ToDefinition()).ToArray());
}

public sealed record CreateApprovalRouteRequest(
    [property: NonBlank] string Name,
    IReadOnlyList<ApprovalStepRequest> Steps,
    Guid? OwnerId = null)
{
    public CreateApprovalRouteInput ToInput(Guid projectId, Guid actorUserId) =>
        new(projectId, Name, Steps.Select(step => step.ToDefinition()).ToArray(), actorUserId, OwnerId);
}

public sealed record UpdateApprovalRouteRequest(
    [property: NonBlank] string Name,
    IReadOnlyList<ApprovalStepRequest> Steps,
    Guid? OwnerId = null)
{
    public UpdateApprovalRouteInput ToInput(Guid routeId, Guid projectId, Guid actorUserId) =>
        new(routeId, projectId, Name, Steps.Select(step => step.ToDefinition()).ToArray(), actorUserId, OwnerId);
}
