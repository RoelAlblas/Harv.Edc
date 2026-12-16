namespace Harv.Edc.Domain.Approvals;

public sealed record ResolvedApprovalStep(
    string Name,
    ApprovalStepKind Kind,
    ApprovalCompletionRule CompletionRule,
    ApprovalRejectionAction OnRejection,
    int? ReturnToStepOrder,
    IReadOnlyList<Guid> AssigneeEmployeeIds);
