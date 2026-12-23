using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalWorkflow : AggregateRoot
{
    private readonly List<ApprovalWorkflowStep> _steps = new();

    public SubjectType SubjectType { get; private set; }
    public Guid SubjectId { get; private set; }
    public Guid? RouteId { get; private set; }
    public ApprovalWorkflowStatus Status { get; private set; }
    public Guid StartedById { get; private set; }
    public DateTimeOffset StartedDate { get; private set; }
    public DateTimeOffset? CompletedDate { get; private set; }
    public IReadOnlyList<ApprovalWorkflowStep> Steps => _steps;

    private ApprovalWorkflow() { }

    public ApprovalWorkflow(SubjectType subjectType, Guid subjectId, Guid? routeId, IEnumerable<ResolvedApprovalStep> steps, Guid startedByEmployeeId)
    {
        if (subjectId == Guid.Empty)
            throw new DomainException("An approval subject is required.");
        if (startedByEmployeeId == Guid.Empty)
            throw new DomainException("The employee starting the approval workflow is required.");

        var definitions = (steps ?? []).ToList();
        if (definitions.Count == 0)
            throw new DomainException("An approval workflow requires at least one step.");

        SubjectType = subjectType;
        SubjectId = subjectId;
        RouteId = routeId;
        Status = ApprovalWorkflowStatus.InProgress;
        StartedById = startedByEmployeeId;
        StartedDate = DateTimeOffset.UtcNow;
        _steps.AddRange(definitions
            .Select((step, index) => new ApprovalWorkflowStep(Id, index + 1, step)));

        var first = _steps[0];
        first.Activate();
        RaiseDomainEvent(new ApprovalWorkflowStarted(Id, subjectType, subjectId, routeId, startedByEmployeeId));
        RaiseDomainEvent(new ApprovalWorkflowStepStarted(first.Id, Id, subjectType, subjectId, first.Order, first.Name, startedByEmployeeId));
    }

    public ApprovalWorkflowStep? CurrentStep =>
        Steps.FirstOrDefault(step => step.Status == ApprovalStepStatus.InProgress);

    public ApprovalWorkflowStep? StepForReview(Guid reviewId) =>
        Steps.FirstOrDefault(step => step.ReviewId == reviewId);

    public void AttachReview(Guid reviewId)
    {
        EnsureInProgress();
        var step = CurrentStep ?? throw new DomainException("The approval workflow has no active step.");
        step.AttachReview(reviewId);
    }

    public ApprovalAdvancement AdvanceOnReviewCompleted(Guid reviewId, Guid actorEmployeeId)
    {
        EnsureInProgress();
        var step = RequireActiveStep(reviewId);
        step.Complete();
        RaiseDomainEvent(new ApprovalWorkflowStepCompleted(step.Id, Id, SubjectType, SubjectId, step.Order, step.Name, actorEmployeeId));

        var next = Steps.Where(candidate => candidate.Status == ApprovalStepStatus.Pending)
            .OrderBy(candidate => candidate.Order)
            .FirstOrDefault();
        if (next is not null)
        {
            next.Activate();
            RaiseDomainEvent(new ApprovalWorkflowStepStarted(next.Id, Id, SubjectType, SubjectId, next.Order, next.Name, actorEmployeeId));
            return ApprovalAdvancement.NextStepStarted;
        }

        Status = ApprovalWorkflowStatus.Completed;
        CompletedDate = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ApprovalWorkflowCompleted(Id, SubjectType, SubjectId, actorEmployeeId));
        return ApprovalAdvancement.WorkflowCompleted;
    }

    public ApprovalAdvancement AdvanceOnReviewRejected(Guid reviewId, Guid actorEmployeeId)
    {
        EnsureInProgress();
        var step = RequireActiveStep(reviewId);
        step.Reject();
        RaiseDomainEvent(new ApprovalWorkflowStepRejected(step.Id, Id, SubjectType, SubjectId, step.Order, step.Name, actorEmployeeId));

        switch (step.OnRejection)
        {
            case ApprovalRejectionAction.RestartWorkflow:
                return RestartFrom(Steps.OrderBy(candidate => candidate.Order).First(), actorEmployeeId, ApprovalAdvancement.Restarted);
            case ApprovalRejectionAction.ReturnToStep:
                var target = Steps.First(candidate => candidate.Order == step.ReturnToStepOrder);
                return RestartFrom(target, actorEmployeeId, ApprovalAdvancement.ReturnedToStep);
            case ApprovalRejectionAction.Terminate:
                return Reject(actorEmployeeId, ApprovalAdvancement.Terminated);
            default:
                return Reject(actorEmployeeId, ApprovalAdvancement.ReturnedToDraft);
        }
    }

    private ApprovalAdvancement RestartFrom(ApprovalWorkflowStep target, Guid actorEmployeeId, ApprovalAdvancement advancement)
    {
        foreach (var step in Steps.Where(candidate => candidate.Order >= target.Order))
            step.Reset();

        target.Activate();
        RaiseDomainEvent(new ApprovalWorkflowStepStarted(target.Id, Id, SubjectType, SubjectId, target.Order, target.Name, actorEmployeeId));
        return advancement;
    }

    private ApprovalAdvancement Reject(Guid actorEmployeeId, ApprovalAdvancement advancement)
    {
        Status = ApprovalWorkflowStatus.Rejected;
        CompletedDate = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ApprovalWorkflowRejected(Id, SubjectType, SubjectId, actorEmployeeId));
        return advancement;
    }

    private ApprovalWorkflowStep RequireActiveStep(Guid reviewId)
    {
        var step = StepForReview(reviewId)
            ?? throw new DomainException("The review does not belong to this approval workflow.");
        if (step.Status != ApprovalStepStatus.InProgress)
            throw new DomainException("The review does not belong to the active approval step.");
        return step;
    }

    private void EnsureInProgress()
    {
        if (Status != ApprovalWorkflowStatus.InProgress)
            throw new DomainException($"Cannot modify an approval workflow in {Status} status.");
    }
}
