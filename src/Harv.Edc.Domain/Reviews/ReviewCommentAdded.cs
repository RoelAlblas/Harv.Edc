using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentAdded(Guid CommentId, Guid ReviewId, SubjectType SubjectType, Guid SubjectId, Guid AuthorId)
    : IAuditedActorEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
    Guid? IAuditedActorEvent.ActorEmployeeId => AuthorId;
}
