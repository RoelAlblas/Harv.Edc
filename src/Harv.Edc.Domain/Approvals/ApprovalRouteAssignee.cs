using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed class ApprovalRouteAssignee : Entity
{
    public Guid StepId { get; private set; }
    public ApprovalAssigneeKind Kind { get; private set; }
    public Guid? EmployeeId { get; private set; }

    private ApprovalRouteAssignee() { }

    internal ApprovalRouteAssignee(Guid stepId, ApprovalAssigneeDefinition definition)
    {
        if (definition.Kind == ApprovalAssigneeKind.Employee && (definition.EmployeeId is null || definition.EmployeeId == Guid.Empty))
            throw new DomainException("An employee assignee requires an employee.");
        if (definition.Kind != ApprovalAssigneeKind.Employee && definition.EmployeeId is not null)
            throw new DomainException("A symbolic assignee cannot reference a specific employee.");

        StepId = stepId;
        Kind = definition.Kind;
        EmployeeId = definition.EmployeeId;
    }
}
