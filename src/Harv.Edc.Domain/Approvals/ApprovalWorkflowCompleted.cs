using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalWorkflowCompleted(
    Guid WorkflowId,
    ApprovalSubjectType SubjectType,
    Guid SubjectId,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => WorkflowId;
}
