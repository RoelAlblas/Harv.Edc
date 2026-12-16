using System.Linq.Expressions;
using Harv.Edc.Domain.Approvals;

namespace Harv.Edc.Domain.Specifications;

public sealed class ApprovalWorkflowsBySubjectSpecification(ApprovalSubjectType subjectType, Guid subjectId) : Specification<ApprovalWorkflow>
{
    public override Expression<Func<ApprovalWorkflow, bool>> ToExpression() =>
        workflow => workflow.SubjectType == subjectType && workflow.SubjectId == subjectId;
}
