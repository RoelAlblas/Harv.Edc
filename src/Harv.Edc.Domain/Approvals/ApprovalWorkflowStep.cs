using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalWorkflowStep : Entity
{
    private readonly List<ApprovalWorkflowAssignee> _assignees = new();

    public Guid WorkflowId { get; private set; }
    public int Order { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public ApprovalStepKind Kind { get; private set; }
    public ApprovalCompletionRule CompletionRule { get; private set; }
    public ApprovalRejectionAction OnRejection { get; private set; }
    public int? ReturnToStepOrder { get; private set; }
    public ApprovalStepStatus Status { get; private set; }
    public Guid? ReviewId { get; private set; }
    public IReadOnlyCollection<ApprovalWorkflowAssignee> Assignees => _assignees;

    private ApprovalWorkflowStep() { }

    internal ApprovalWorkflowStep(Guid workflowId, int order, ResolvedApprovalStep step)
    {
        if (string.IsNullOrWhiteSpace(step.Name))
            throw new DomainException("An approval step name is required.");
        if (step.OnRejection == ApprovalRejectionAction.ReturnToStep &&
            (step.ReturnToStepOrder is null || step.ReturnToStepOrder < 1 || step.ReturnToStepOrder >= order))
            throw new DomainException("'ReturnToStep' requires the order of an earlier step.");

        var assigneeIds = (step.AssigneeEmployeeIds ?? []).Distinct().ToList();
        if (assigneeIds.Count == 0)
            throw new DomainException("Each approval step requires at least one assignee.");

        WorkflowId = workflowId;
        Order = order;
        Name = step.Name.Trim();
        Kind = step.Kind;
        CompletionRule = step.CompletionRule;
        OnRejection = step.OnRejection;
        ReturnToStepOrder = step.OnRejection == ApprovalRejectionAction.ReturnToStep
            ? step.ReturnToStepOrder
            : null;
        Status = ApprovalStepStatus.Pending;
        _assignees.AddRange(assigneeIds.Select(employeeId => new ApprovalWorkflowAssignee(Id, employeeId)));
    }

    internal void Activate()
    {
        if (Status != ApprovalStepStatus.Pending)
            throw new DomainException("Only a pending approval step can be activated.");

        Status = ApprovalStepStatus.InProgress;
    }

    internal void Reset()
    {
        Status = ApprovalStepStatus.Pending;
        ReviewId = null;
    }

    internal void AttachReview(Guid reviewId)
    {
        if (Status != ApprovalStepStatus.InProgress)
            throw new DomainException("A review can only be attached to the active approval step.");
        if (reviewId == Guid.Empty)
            throw new DomainException("Review is required.");

        ReviewId = reviewId;
    }

    internal void Complete()
    {
        if (Status != ApprovalStepStatus.InProgress)
            throw new DomainException("Only the active approval step can be completed.");

        Status = ApprovalStepStatus.Completed;
    }

    internal void Reject()
    {
        if (Status != ApprovalStepStatus.InProgress)
            throw new DomainException("Only the active approval step can be rejected.");

        Status = ApprovalStepStatus.Rejected;
    }
}
