namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalAssigneeDefinition(ApprovalAssigneeKind Kind, Guid? EmployeeId = null);
