using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalWorkflowStarted(
    Guid WorkflowId,
    SubjectType SubjectType,
    Guid SubjectId,
    Guid? RouteId,
    Guid StartedById) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => WorkflowId;
    Guid? IAuditedActorEvent.ActorEmployeeId => StartedById;
}
