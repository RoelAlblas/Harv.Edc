using System.Linq.Expressions;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Specifications;

public sealed class ApprovalWorkflowsBySubjectSpecification(SubjectType subjectType, Guid subjectId) : Specification<ApprovalWorkflow>
{
    public override Expression<Func<ApprovalWorkflow, bool>> ToExpression() =>
        workflow => workflow.SubjectType == subjectType && workflow.SubjectId == subjectId;
}
