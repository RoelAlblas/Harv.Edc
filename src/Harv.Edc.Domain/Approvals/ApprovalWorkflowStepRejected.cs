using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalWorkflowStepRejected(
    Guid StepId,
    Guid WorkflowId,
    SubjectType SubjectType,
    Guid SubjectId,
    int Order,
    string Name,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => StepId;
}
