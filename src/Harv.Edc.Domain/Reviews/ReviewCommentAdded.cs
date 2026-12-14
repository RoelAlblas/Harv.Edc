using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed record ReviewCommentAdded(Guid CommentId, Guid ReviewId, Guid RevisionId, Guid AuthorId)
    : IAuditedEvent
{
    Guid IAuditedEvent.SubjectId => CommentId;
}
