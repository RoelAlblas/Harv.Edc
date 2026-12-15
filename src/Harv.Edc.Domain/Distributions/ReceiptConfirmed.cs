using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Distributions;

public sealed record ReceiptConfirmed(
    Guid DistributionId,
    Guid RevisionId,
    Guid EmployeeId,
    Guid? ActorEmployeeId) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
}
