namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalStepDefinition(
    string Name,
    ApprovalStepKind Kind,
    ApprovalCompletionRule CompletionRule,
    ApprovalRejectionAction OnRejection,
    int? ReturnToStepOrder,
    IReadOnlyList<ApprovalAssigneeDefinition> Assignees);
