using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Compliance;

namespace Harv.Edc.Domain.Documents;

public sealed record RevisionSigned(
    Guid RevisionId,
    Guid DocumentId,
    Guid SignedById,
    SignatureMeaning Meaning,
    string ContentHash) : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => RevisionId;
    Guid? IAuditedActorEvent.ActorEmployeeId => SignedById;
}
