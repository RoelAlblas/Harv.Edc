using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Domain.Tests;

public sealed class ReviewTests
{
    private static readonly Guid RevisionId = Guid.NewGuid();
    private static readonly Guid Starter = Guid.NewGuid();
    private static readonly Guid ReviewerOne = Guid.NewGuid();
    private static readonly Guid ReviewerTwo = Guid.NewGuid();

    private static Review NewReview(params Guid[] reviewerIds) => new(SubjectType.Revision, RevisionId, reviewerIds, Starter);

    [Fact]
    public void Constructor_RequiresRevision() =>
        Assert.Throws<DomainException>(() => new Review(SubjectType.Revision, Guid.Empty, [ReviewerOne], Starter));

    [Fact]
    public void Constructor_RequiresAtLeastOneReviewer() =>
        Assert.Throws<DomainException>(() => new Review(SubjectType.Revision, RevisionId, [], Starter));

    [Fact]
    public void Constructor_RequiresStartingEmployee() =>
        Assert.Throws<DomainException>(() => new Review(SubjectType.Revision, RevisionId, [ReviewerOne], Guid.Empty));

    [Fact]
    public void Constructor_DeduplicatesReviewersAndRaisesReviewStarted()
    {
        var review = NewReview(ReviewerOne, ReviewerOne);

        var reviewer = Assert.Single(review.Reviewers);
        Assert.Equal(ReviewerOne, reviewer.EmployeeId);
        Assert.Equal(ReviewDecision.Pending, reviewer.Decision);
        Assert.Equal(ReviewStatus.InProgress, review.Status);
        Assert.IsType<ReviewStarted>(Assert.Single(review.DomainEvents));
    }

    [Fact]
    public void Constructor_RejectsRestrictedReviewer() =>
        Assert.Throws<DomainException>(() =>
            new Review(SubjectType.Revision, RevisionId, [ReviewerOne, ReviewerTwo], Starter, restrictedReviewerId: ReviewerTwo));

    [Fact]
    public void ReviewPolicy_CommentRequiresReviewerOrDocumentOwner()
    {
        var review = NewReview(ReviewerOne);

        ReviewPolicy.EnsureCanComment(review, documentOwnerId: Starter, actorEmployeeId: ReviewerOne);
        ReviewPolicy.EnsureCanComment(review, documentOwnerId: Starter, actorEmployeeId: Starter);
        Assert.Throws<DomainException>(() =>
            ReviewPolicy.EnsureCanComment(review, documentOwnerId: Starter, actorEmployeeId: ReviewerTwo));
    }

    [Fact]
    public void ReviewPolicy_CloseCommentRequiresAuthorOrDocumentOwner()
    {
        var review = NewReview(ReviewerOne);
        var comment = review.AddComment(ReviewerOne, "Fix the typo.");

        ReviewPolicy.EnsureCanCloseComment(comment, documentOwnerId: Starter, actorEmployeeId: ReviewerOne);
        ReviewPolicy.EnsureCanCloseComment(comment, documentOwnerId: Starter, actorEmployeeId: Starter);
        Assert.Throws<DomainException>(() =>
            ReviewPolicy.EnsureCanCloseComment(comment, documentOwnerId: Starter, actorEmployeeId: ReviewerTwo));
    }

    [Fact]
    public void AddComment_AppendsOpenCommentAndRaisesEvent()
    {
        var review = NewReview(ReviewerOne);

        var comment = review.AddComment(ReviewerOne, "Please revise section 2.");

        Assert.Equal(ReviewCommentStatus.Open, comment.Status);
        Assert.Equal(ReviewerOne, comment.AuthorId);
        Assert.Single(review.Comments);
        Assert.IsType<ReviewCommentAdded>(Assert.Single(review.DomainEvents, e => e is ReviewCommentAdded));
    }

    [Fact]
    public void AddComment_RequiresText() =>
        Assert.Throws<DomainException>(() => NewReview(ReviewerOne).AddComment(ReviewerOne, " "));

    [Fact]
    public void SubmitDecision_RejectsUnassignedEmployee()
    {
        var review = NewReview(ReviewerOne);

        Assert.Throws<DomainException>(() => review.SubmitDecision(ReviewerTwo, ReviewDecision.Accepted));
    }

    [Fact]
    public void SubmitDecision_RejectsPendingDecision() =>
        Assert.Throws<DomainException>(() => NewReview(ReviewerOne).SubmitDecision(ReviewerOne, ReviewDecision.Pending));

    [Fact]
    public void SubmitDecision_IsImmutable()
    {
        var review = NewReview(ReviewerOne, ReviewerTwo);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        Assert.Throws<DomainException>(() => review.SubmitDecision(ReviewerOne, ReviewDecision.Rejected));
    }

    [Fact]
    public void SubmitDecision_CompletesWhenAllReviewersAccepted()
    {
        var review = NewReview(ReviewerOne, ReviewerTwo);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);
        Assert.Equal(ReviewStatus.InProgress, review.Status);

        review.SubmitDecision(ReviewerTwo, ReviewDecision.Accepted);

        Assert.Equal(ReviewStatus.Completed, review.Status);
        Assert.NotNull(review.CompletedDate);
        Assert.IsType<ReviewCompleted>(Assert.Single(review.DomainEvents, e => e is ReviewCompleted));
        Assert.Equal(2, review.DomainEvents.Count(e => e is ReviewDecisionSubmitted));
    }

    [Fact]
    public void SubmitDecision_OpenCommentBlocksCompletion()
    {
        var review = NewReview(ReviewerOne);
        review.AddComment(ReviewerOne, "Fix the typo.");

        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        Assert.Equal(ReviewStatus.InProgress, review.Status);
    }

    [Fact]
    public void CloseComment_CompletesReviewWhenLastOpenCommentCloses()
    {
        var review = NewReview(ReviewerOne);
        var comment = review.AddComment(ReviewerOne, "Fix the typo.");
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        review.CloseComment(comment.Id, ReviewCommentStatus.Accepted, ReviewerOne);

        Assert.Equal(ReviewCommentStatus.Accepted, comment.Status);
        Assert.NotNull(comment.ClosedDate);
        Assert.Equal(ReviewerOne, comment.ClosedById);
        Assert.Equal(ReviewStatus.Completed, review.Status);
        Assert.IsType<ReviewCommentClosed>(Assert.Single(review.DomainEvents, e => e is ReviewCommentClosed));
    }

    [Fact]
    public void CloseComment_RejectsUnknownComment() =>
        Assert.Throws<DomainException>(() =>
            NewReview(ReviewerOne).CloseComment(Guid.NewGuid(), ReviewCommentStatus.Closed, ReviewerOne));

    [Fact]
    public void CloseComment_RejectsOpenTargetStatus()
    {
        var review = NewReview(ReviewerOne);
        var comment = review.AddComment(ReviewerOne, "Fix the typo.");

        Assert.Throws<DomainException>(() => review.CloseComment(comment.Id, ReviewCommentStatus.Open, ReviewerOne));
    }

    [Fact]
    public void CloseComment_RejectsAlreadyClosedComment()
    {
        var review = NewReview(ReviewerOne);
        var comment = review.AddComment(ReviewerOne, "Fix the typo.");
        review.CloseComment(comment.Id, ReviewCommentStatus.Closed, ReviewerOne);

        Assert.Throws<DomainException>(() => review.CloseComment(comment.Id, ReviewCommentStatus.Accepted, ReviewerOne));
    }

    [Fact]
    public void SubmitDecision_RejectsEntireReviewOnRejection()
    {
        var review = NewReview(ReviewerOne, ReviewerTwo);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        review.SubmitDecision(ReviewerTwo, ReviewDecision.Rejected);

        Assert.Equal(ReviewStatus.Rejected, review.Status);
        Assert.NotNull(review.CompletedDate);
        Assert.IsType<ReviewRejected>(Assert.Single(review.DomainEvents, e => e is ReviewRejected));
    }

    [Fact]
    public void Conclude_CompletesWithPartialAcceptance()
    {
        var review = NewReview(ReviewerOne, ReviewerTwo);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        review.Conclude(Starter);

        Assert.Equal(ReviewStatus.Completed, review.Status);
        Assert.NotNull(review.CompletedDate);
        Assert.IsType<ReviewCompleted>(Assert.Single(review.DomainEvents, e => e is ReviewCompleted));
    }

    [Fact]
    public void Conclude_RequiresAtLeastOneAcceptance() =>
        Assert.Throws<DomainException>(() => NewReview(ReviewerOne).Conclude(Starter));

    [Fact]
    public void Conclude_BlocksOnOpenComments()
    {
        var review = NewReview(ReviewerOne, ReviewerTwo);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);
        review.AddComment(ReviewerOne, "Still open.");

        Assert.Throws<DomainException>(() => review.Conclude(Starter));
    }

    [Fact]
    public void CompletedReview_IsImmutable()
    {
        var review = NewReview(ReviewerOne);
        review.SubmitDecision(ReviewerOne, ReviewDecision.Accepted);

        Assert.Throws<DomainException>(() => review.AddComment(ReviewerOne, "Too late."));
        Assert.Throws<DomainException>(() => review.SubmitDecision(ReviewerTwo, ReviewDecision.Accepted));
        Assert.Throws<DomainException>(() => review.CloseComment(Guid.NewGuid(), ReviewCommentStatus.Closed, ReviewerOne));
    }
}
