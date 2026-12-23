namespace Harv.Edc.Contracts.Approvals;

public sealed record ApprovalRouteAssigneeResult(
    Guid Id,
    string Kind,
    Guid? EmployeeId,
    string? EmployeeName);

public sealed record ApprovalRouteStepResult(
    Guid Id,
    int Order,
    string Name,
    string Kind,
    string CompletionRule,
    string OnRejection,
    int? ReturnToStepOrder,
    IReadOnlyList<ApprovalRouteAssigneeResult> Assignees);

public sealed record ApprovalRouteResult(
    Guid Id,
    string ScopeType,
    Guid ScopeId,
    string Name,
    Guid? OwnerId,
    string? OwnerDisplayName,
    IReadOnlyList<ApprovalRouteStepResult> Steps);

public sealed record ListApprovalRoutesResult(IReadOnlyList<ApprovalRouteResult> Routes);

public sealed record DeleteApprovalRouteResult(Guid Id);

public sealed record ApprovalWorkflowAssigneeResult(Guid EmployeeId, string? EmployeeName);

public sealed record ApprovalWorkflowStepResult(
    Guid Id,
    int Order,
    string Name,
    string Kind,
    string CompletionRule,
    string OnRejection,
    int? ReturnToStepOrder,
    string Status,
    Guid? ReviewId,
    IReadOnlyList<ApprovalWorkflowAssigneeResult> Assignees);

public sealed record ApprovalWorkflowResult(
    Guid Id,
    string SubjectType,
    Guid SubjectId,
    Guid? RouteId,
    string? RouteName,
    string Status,
    Guid StartedById,
    string? StartedByName,
    DateTimeOffset StartedDate,
    DateTimeOffset? CompletedDate,
    IReadOnlyList<ApprovalWorkflowStepResult> Steps);

public sealed record ListApprovalWorkflowsResult(IReadOnlyList<ApprovalWorkflowResult> Workflows);
