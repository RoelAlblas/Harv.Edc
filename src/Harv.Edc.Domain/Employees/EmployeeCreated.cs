using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Employees;

public sealed record EmployeeCreated(Guid EmployeeId, Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => EmployeeId;
}
