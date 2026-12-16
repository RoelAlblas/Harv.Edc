using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Reviews;

public sealed class Review : AggregateRoot
{
    public Guid RevisionId { get; private set; }
    public ReviewStatus Status { get; private set; }
    public Guid StartedById { get; private set; }
    public DateTimeOffset StartedDate { get; private set; }
    public DateTimeOffset? CompletedDate { get; private set; }
    public DateTimeOffset? DueDate { get; private set; }
    public List<Reviewer> Reviewers { get; private set; } = new();
    public List<ReviewComment> Comments { get; private set; } = new();

    private Review() { }

    public Review(Guid revisionId, IEnumerable<Guid> reviewerIds, Guid startedByEmployeeId, DateTimeOffset? dueDate = null)
    {
        if (revisionId == Guid.Empty)
            throw new DomainException("Revision is required.");
        if (startedByEmployeeId == Guid.Empty)
            throw new DomainException("The employee starting the review is required.");

        var distinctReviewerIds = (reviewerIds ?? []).Distinct().ToList();
        if (distinctReviewerIds.Count == 0)
            throw new DomainException("At least one reviewer is required.");

        RevisionId = revisionId;
        Status = ReviewStatus.InProgress;
        StartedById = startedByEmployeeId;
        StartedDate = DateTimeOffset.UtcNow;
        DueDate = dueDate;
        Reviewers = distinctReviewerIds.Select(employeeId => new Reviewer(Id, employeeId)).ToList();

        RaiseDomainEvent(new ReviewStarted(Id, revisionId, startedByEmployeeId, distinctReviewerIds));
    }

    public ReviewComment AddComment(Guid authorEmployeeId, string text, string? anchor = null, Guid? parentCommentId = null)
    {
        EnsureInProgress();
        if (parentCommentId is { } parentId && !Comments.Any(comment => comment.Id == parentId))
            throw new DomainException("The parent comment does not belong to this review.");

        var comment = new ReviewComment(Id, authorEmployeeId, text, anchor, parentCommentId);
        Comments.Add(comment);
        RaiseDomainEvent(new ReviewCommentAdded(comment.Id, Id, RevisionId, authorEmployeeId));
        return comment;
    }

    public void CloseComment(Guid commentId, ReviewCommentStatus status, Guid actorEmployeeId)
    {
        EnsureInProgress();
        var comment = Comments.FirstOrDefault(candidate => candidate.Id == commentId)
            ?? throw new DomainException("Review comment was not found.");

        comment.Close(status, actorEmployeeId);
        RaiseDomainEvent(new ReviewCommentClosed(comment.Id, Id, RevisionId, status, actorEmployeeId));
        EvaluateCompletion(actorEmployeeId);
    }

    public void SubmitDecision(Guid employeeId, ReviewDecision decision)
    {
        EnsureInProgress();
        if (decision is not (ReviewDecision.Accepted or ReviewDecision.Rejected))
            throw new DomainException("A review decision must be 'Accepted' or 'Rejected'.");

        var reviewer = Reviewers.FirstOrDefault(candidate => candidate.EmployeeId == employeeId)
            ?? throw new DomainException("The employee is not an assigned reviewer.");

        reviewer.RecordDecision(decision);
        RaiseDomainEvent(new ReviewDecisionSubmitted(Id, RevisionId, employeeId, decision));

        if (decision == ReviewDecision.Rejected)
        {
            Status = ReviewStatus.Rejected;
            CompletedDate = DateTimeOffset.UtcNow;
            RaiseDomainEvent(new ReviewRejected(Id, RevisionId, employeeId));
            return;
        }

        EvaluateCompletion(employeeId);
    }

    public void Conclude(Guid actorEmployeeId)
    {
        EnsureInProgress();
        if (Reviewers.All(reviewer => reviewer.Decision != ReviewDecision.Accepted))
            throw new DomainException("Cannot conclude a review before at least one reviewer accepted.");
        if (Comments.Any(comment => comment.Status == ReviewCommentStatus.Open))
            throw new DomainException("Cannot conclude a review with open comments.");

        Status = ReviewStatus.Completed;
        CompletedDate = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ReviewCompleted(Id, RevisionId, actorEmployeeId));
    }

    private void EvaluateCompletion(Guid? actorEmployeeId)
    {
        if (Status != ReviewStatus.InProgress)
            return;
        if (Reviewers.Any(reviewer => reviewer.Decision != ReviewDecision.Accepted))
            return;
        if (Comments.Any(comment => comment.Status == ReviewCommentStatus.Open))
            return;

        Status = ReviewStatus.Completed;
        CompletedDate = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new ReviewCompleted(Id, RevisionId, actorEmployeeId));
    }

    private void EnsureInProgress()
    {
        if (Status != ReviewStatus.InProgress)
            throw new DomainException($"Cannot modify a review in {Status} status.");
    }
}
