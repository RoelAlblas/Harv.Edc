using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalRouteCreated(
    Guid RouteId,
    ApprovalRouteScopeType ScopeType,
    Guid ScopeId,
    Guid? ActorEmployeeId,
    string Name) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RouteId;
}
