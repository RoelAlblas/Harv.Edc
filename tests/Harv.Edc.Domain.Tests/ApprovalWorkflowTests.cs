using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Tests;

public sealed class ApprovalWorkflowTests
{
    private static readonly Guid RevisionId = Guid.NewGuid();
    private static readonly Guid RouteId = Guid.NewGuid();
    private static readonly Guid Starter = Guid.NewGuid();
    private static readonly Guid ReviewerOne = Guid.NewGuid();
    private static readonly Guid ReviewerTwo = Guid.NewGuid();

    private static ResolvedApprovalStep Step(
        string name = "QA review",
        ApprovalRejectionAction onRejection = ApprovalRejectionAction.ReturnToDraft,
        int? returnToStepOrder = null,
        params Guid[] assignees) =>
        new(name, ApprovalStepKind.Review, ApprovalCompletionRule.All, onRejection, returnToStepOrder,
            assignees.Length > 0 ? assignees : [ReviewerOne]);

    private static ApprovalWorkflow NewWorkflow(params ResolvedApprovalStep[] steps) =>
        new(ApprovalSubjectType.Revision, RevisionId, RouteId, steps, Starter);

    [Fact]
    public void Constructor_RequiresSubjectStarterAndSteps()
    {
        Assert.Throws<DomainException>(() => new ApprovalWorkflow(ApprovalSubjectType.Revision, Guid.Empty, null, [Step()], Starter));
        Assert.Throws<DomainException>(() => new ApprovalWorkflow(ApprovalSubjectType.Revision, RevisionId, null, [Step()], Guid.Empty));
        Assert.Throws<DomainException>(() => new ApprovalWorkflow(ApprovalSubjectType.Revision, RevisionId, null, [], Starter));
    }

    [Fact]
    public void Constructor_ActivatesFirstStepAndRaisesEvents()
    {
        var workflow = NewWorkflow(Step("First"), Step("Second"));

        Assert.Equal(ApprovalWorkflowStatus.InProgress, workflow.Status);
        Assert.Equal(ApprovalStepStatus.InProgress, workflow.Steps[0].Status);
        Assert.Equal(ApprovalStepStatus.Pending, workflow.Steps[1].Status);
        Assert.Equal(workflow.Steps[0], workflow.CurrentStep);
        Assert.IsType<ApprovalWorkflowStarted>(Assert.Single(workflow.DomainEvents, e => e is ApprovalWorkflowStarted));
        Assert.IsType<ApprovalWorkflowStepStarted>(Assert.Single(workflow.DomainEvents, e => e is ApprovalWorkflowStepStarted));
    }

    [Fact]
    public void Step_DeduplicatesAssignees()
    {
        var workflow = NewWorkflow(Step(assignees: [ReviewerOne, ReviewerOne, ReviewerTwo]));

        Assert.Equal(2, workflow.Steps[0].Assignees.Count);
    }

    [Fact]
    public void AttachReview_LinksReviewToCurrentStep()
    {
        var workflow = NewWorkflow(Step());
        var reviewId = Guid.NewGuid();

        workflow.AttachReview(reviewId);

        Assert.Equal(reviewId, workflow.CurrentStep!.ReviewId);
        Assert.Equal(workflow.CurrentStep, workflow.StepForReview(reviewId));
    }

    [Fact]
    public void AttachReview_ThrowsWithoutActiveStep()
    {
        var workflow = NewWorkflow(Step());
        var reviewId = Guid.NewGuid();
        workflow.AttachReview(reviewId);
        workflow.AdvanceOnReviewCompleted(reviewId, Starter);

        Assert.Throws<DomainException>(() => workflow.AttachReview(Guid.NewGuid()));
    }

    [Fact]
    public void AdvanceOnReviewCompleted_StartsNextStep()
    {
        var workflow = NewWorkflow(Step("First"), Step("Second"));
        var reviewId = Guid.NewGuid();
        workflow.AttachReview(reviewId);

        var advancement = workflow.AdvanceOnReviewCompleted(reviewId, Starter);

        Assert.Equal(ApprovalAdvancement.NextStepStarted, advancement);
        Assert.Equal(ApprovalStepStatus.Completed, workflow.Steps[0].Status);
        Assert.Equal(ApprovalStepStatus.InProgress, workflow.Steps[1].Status);
        Assert.Equal(ApprovalWorkflowStatus.InProgress, workflow.Status);
        Assert.IsType<ApprovalWorkflowStepCompleted>(Assert.Single(workflow.DomainEvents, e => e is ApprovalWorkflowStepCompleted));
    }

    [Fact]
    public void AdvanceOnReviewCompleted_CompletesAfterLastStep()
    {
        var workflow = NewWorkflow(Step("First"), Step("Second"));
        var first = Guid.NewGuid();
        workflow.AttachReview(first);
        workflow.AdvanceOnReviewCompleted(first, Starter);
        var second = Guid.NewGuid();
        workflow.AttachReview(second);

        var advancement = workflow.AdvanceOnReviewCompleted(second, Starter);

        Assert.Equal(ApprovalAdvancement.WorkflowCompleted, advancement);
        Assert.Equal(ApprovalWorkflowStatus.Completed, workflow.Status);
        Assert.NotNull(workflow.CompletedDate);
        Assert.IsType<ApprovalWorkflowCompleted>(Assert.Single(workflow.DomainEvents, e => e is ApprovalWorkflowCompleted));
    }

    [Fact]
    public void AdvanceOnReviewRejected_ReturnToDraftRejectsWorkflow()
    {
        var workflow = NewWorkflow(Step(onRejection: ApprovalRejectionAction.ReturnToDraft));
        var reviewId = Guid.NewGuid();
        workflow.AttachReview(reviewId);

        var advancement = workflow.AdvanceOnReviewRejected(reviewId, Starter);

        Assert.Equal(ApprovalAdvancement.ReturnedToDraft, advancement);
        Assert.Equal(ApprovalWorkflowStatus.Rejected, workflow.Status);
        Assert.NotNull(workflow.CompletedDate);
        Assert.IsType<ApprovalWorkflowRejected>(Assert.Single(workflow.DomainEvents, e => e is ApprovalWorkflowRejected));
    }

    [Fact]
    public void AdvanceOnReviewRejected_TerminateRejectsWorkflow()
    {
        var workflow = NewWorkflow(Step(onRejection: ApprovalRejectionAction.Terminate));
        var reviewId = Guid.NewGuid();
        workflow.AttachReview(reviewId);

        var advancement = workflow.AdvanceOnReviewRejected(reviewId, Starter);

        Assert.Equal(ApprovalAdvancement.Terminated, advancement);
        Assert.Equal(ApprovalWorkflowStatus.Rejected, workflow.Status);
    }

    [Fact]
    public void AdvanceOnReviewRejected_RestartWorkflowReactivatesFirstStep()
    {
        var workflow = NewWorkflow(
            Step("First"),
            Step("Second", ApprovalRejectionAction.RestartWorkflow));
        var first = Guid.NewGuid();
        workflow.AttachReview(first);
        workflow.AdvanceOnReviewCompleted(first, Starter);
        var second = Guid.NewGuid();
        workflow.AttachReview(second);

        var advancement = workflow.AdvanceOnReviewRejected(second, Starter);

        Assert.Equal(ApprovalAdvancement.Restarted, advancement);
        Assert.Equal(ApprovalWorkflowStatus.InProgress, workflow.Status);
        Assert.Equal(ApprovalStepStatus.InProgress, workflow.Steps[0].Status);
        Assert.Null(workflow.Steps[0].ReviewId);
        Assert.Equal(ApprovalStepStatus.Pending, workflow.Steps[1].Status);
        Assert.Null(workflow.Steps[1].ReviewId);
    }

    [Fact]
    public void AdvanceOnReviewRejected_ReturnToStepReactivatesTarget()
    {
        var workflow = NewWorkflow(
            Step("First"),
            Step("Second"),
            Step("Third", ApprovalRejectionAction.ReturnToStep, 2));
        var first = Guid.NewGuid();
        workflow.AttachReview(first);
        workflow.AdvanceOnReviewCompleted(first, Starter);
        var second = Guid.NewGuid();
        workflow.AttachReview(second);
        workflow.AdvanceOnReviewCompleted(second, Starter);
        var third = Guid.NewGuid();
        workflow.AttachReview(third);

        var advancement = workflow.AdvanceOnReviewRejected(third, Starter);

        Assert.Equal(ApprovalAdvancement.ReturnedToStep, advancement);
        Assert.Equal(ApprovalStepStatus.Completed, workflow.Steps[0].Status);
        Assert.Equal(ApprovalStepStatus.InProgress, workflow.Steps[1].Status);
        Assert.Equal(ApprovalStepStatus.Pending, workflow.Steps[2].Status);
        Assert.Null(workflow.Steps[2].ReviewId);
    }

    [Fact]
    public void Advance_RequiresMatchingActiveStep()
    {
        var workflow = NewWorkflow(Step());
        var otherReview = Guid.NewGuid();

        Assert.Throws<DomainException>(() => workflow.AdvanceOnReviewCompleted(otherReview, Starter));
        Assert.Throws<DomainException>(() => workflow.AdvanceOnReviewRejected(otherReview, Starter));
    }

    [Fact]
    public void CompletedWorkflow_IsImmutable()
    {
        var workflow = NewWorkflow(Step());
        var reviewId = Guid.NewGuid();
        workflow.AttachReview(reviewId);
        workflow.AdvanceOnReviewCompleted(reviewId, Starter);

        Assert.Throws<DomainException>(() => workflow.AttachReview(Guid.NewGuid()));
        Assert.Throws<DomainException>(() => workflow.AdvanceOnReviewCompleted(reviewId, Starter));
    }
}
