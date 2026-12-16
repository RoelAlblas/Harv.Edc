using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Approvals;

public sealed record ApprovalRouteUpdated(
    Guid RouteId,
    Guid? ActorEmployeeId,
    string Name,
    string PreviousName,
    int StepCount,
    int PreviousStepCount) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RouteId;
}
