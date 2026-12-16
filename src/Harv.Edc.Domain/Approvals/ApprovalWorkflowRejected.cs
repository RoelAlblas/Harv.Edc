using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalWorkflowRejected(
    Guid WorkflowId,
    SubjectType SubjectType,
    Guid SubjectId,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => WorkflowId;
}
