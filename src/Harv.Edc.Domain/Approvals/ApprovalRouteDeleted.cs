using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalRouteDeleted(Guid RouteId, Guid? ActorEmployeeId, string Name)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RouteId;
}
