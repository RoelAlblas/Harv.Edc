using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Approvals;

internal static class ApprovalWorkflowSteps
{
    public static Review CreateReview(ApprovalWorkflow workflow, DateTimeOffset? dueDate = null)
    {
        var step = workflow.CurrentStep
            ?? throw new DomainException("The approval workflow has no active step.");
        var review = new Review(
            workflow.SubjectType,
            workflow.SubjectId,
            step.Assignees.Select(assignee => assignee.EmployeeId),
            workflow.StartedById,
            dueDate);
        workflow.AttachReview(review.Id);
        return review;
    }
}
