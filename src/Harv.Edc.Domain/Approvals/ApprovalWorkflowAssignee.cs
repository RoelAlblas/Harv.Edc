using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalWorkflowAssignee : Entity
{
    public Guid StepId { get; private set; }
    public Guid EmployeeId { get; private set; }

    private ApprovalWorkflowAssignee() { }

    internal ApprovalWorkflowAssignee(Guid stepId, Guid employeeId)
    {
        if (employeeId == Guid.Empty)
            throw new DomainException("Assignee employee is required.");

        StepId = stepId;
        EmployeeId = employeeId;
    }
}
