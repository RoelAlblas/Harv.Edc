using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Projects;

public sealed record ProjectUpdated(
    Guid ProjectId, Guid? ActorEmployeeId,
    string ProjectNumber, string Name, string Description, Guid? OwnerId,
    string PreviousProjectNumber, string PreviousName, string PreviousDescription, Guid? PreviousOwnerId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => ProjectId;
}
