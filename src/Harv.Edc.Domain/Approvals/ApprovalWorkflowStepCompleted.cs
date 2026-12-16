using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalWorkflowStepCompleted(
    Guid StepId,
    Guid WorkflowId,
    ApprovalSubjectType SubjectType,
    Guid SubjectId,
    int Order,
    string Name,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => StepId;
}
