using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentAdded(Guid CommentId, Guid ReviewId, Guid RevisionId, Guid AuthorId)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
    Guid? IAuditedActorEvent.ActorEmployeeId => AuthorId;
}
