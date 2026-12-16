using System.Linq.Expressions;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Domain.Specifications;

public sealed class ApprovalWorkflowByReviewSpecification(Guid reviewId) : Specification<ApprovalWorkflow>
{
    public override Expression<Func<ApprovalWorkflow, bool>> ToExpression() =>
        workflow => workflow.Steps.Any(step => step.ReviewId == reviewId);
}
