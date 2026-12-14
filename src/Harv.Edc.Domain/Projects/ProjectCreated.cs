using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Projects;

public sealed record ProjectCreated(Guid ProjectId) : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => ProjectId;
}
