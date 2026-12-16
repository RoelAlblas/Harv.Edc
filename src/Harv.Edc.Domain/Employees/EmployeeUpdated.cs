using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Employees;

public sealed record EmployeeUpdated(
    Guid EmployeeId, Guid? ActorEmployeeId,
    string EmployeeNumber, string Name, Guid? UserId,
    string PreviousEmployeeNumber, string PreviousName, Guid? PreviousUserId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => EmployeeId;
}
