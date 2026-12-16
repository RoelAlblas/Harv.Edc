using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Employees;

public sealed record EmployeeDeleted(Guid EmployeeId, Guid? ActorEmployeeId, string EmployeeNumber) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => EmployeeId;
}
