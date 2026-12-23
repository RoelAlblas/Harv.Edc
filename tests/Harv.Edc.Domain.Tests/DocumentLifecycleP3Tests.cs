using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Domain.Tests;

public sealed class DocumentLifecycleP3Tests
{
    private static ControlledDocument NewDocument(string classification = "Internal") =>
        new("D-1", "Document", classification, new Project("P-1", "Project", "Description"));

    [Fact]
    public void Withdraw_RaisesDocumentStatusChanged()
    {
        var document = NewDocument();
        var actor = Guid.NewGuid();

        document.Withdraw("No longer needed", actor);

        Assert.Equal(DocumentStatus.Withdrawn, document.Status);
        var statusChanged = Assert.IsType<DocumentStatusChanged>(
            Assert.Single(document.DomainEvents, e => e is DocumentStatusChanged));
        Assert.Equal(DocumentStatus.Active, statusChanged.FromStatus);
        Assert.Equal(DocumentStatus.Withdrawn, statusChanged.ToStatus);
        Assert.Equal("No longer needed", statusChanged.Reason);
        Assert.Equal(actor, statusChanged.ActorEmployeeId);
    }

    [Fact]
    public void Withdraw_Twice_Throws()
    {
        var document = NewDocument();
        document.Withdraw("first");

        Assert.Throws<DomainException>(() => document.Withdraw("again"));
    }

    [Fact]
    public void Reactivate_RestoresActiveStatus()
    {
        var document = NewDocument();
        document.Withdraw("temporary");

        document.Reactivate("needed again");

        Assert.Equal(DocumentStatus.Active, document.Status);
        var statusChanged = Assert.IsType<DocumentStatusChanged>(
            document.DomainEvents.OfType<DocumentStatusChanged>().Last());
        Assert.Equal(DocumentStatus.Withdrawn, statusChanged.FromStatus);
        Assert.Equal(DocumentStatus.Active, statusChanged.ToStatus);
    }

    [Fact]
    public void Reactivate_ActiveDocument_Throws()
    {
        var document = NewDocument();

        Assert.Throws<DomainException>(() => document.Reactivate("not withdrawn"));
    }

    [Fact]
    public void AddRevision_OnWithdrawnDocument_Throws()
    {
        var document = NewDocument();
        document.Withdraw("stopped");

        Assert.Throws<DomainException>(() => document.AddRevision("A", "files/a"));
    }

    [Fact]
    public void CreateDocument_RejectsUnknownClassification()
    {
        var project = new Project("P-1", "Project", "Description");

        Assert.Throws<DomainException>(() => new ControlledDocument("D-1", "Doc", "NotARealType", project));
    }

    [Fact]
    public void Patch_RejectsUnknownClassification()
    {
        var document = NewDocument();

        Assert.Throws<DomainException>(() => document.Patch(null, null, "NotARealType"));
    }

    [Fact]
    public void Patch_SetsAndClearsReviewDateAndRetention()
    {
        var document = NewDocument();
        var nextReview = DateTimeOffset.UtcNow.AddYears(1);

        document.Patch(null, null, null, nextReviewDate: nextReview, retentionDays: 365);

        Assert.Equal(nextReview, document.NextReviewDate);
        Assert.Equal(365, document.RetentionDays);

        document.Patch(null, null, null, clearNextReviewDate: true, retentionDays: 0);

        Assert.Null(document.NextReviewDate);
        Assert.Null(document.RetentionDays);
    }

    [Fact]
    public void ReleaseRevision_LinksReplacesRevisionAndSetsObsoletedDate()
    {
        var document = NewDocument();
        var actor = Guid.NewGuid();
        var first = document.AddRevision("A", "files/a");
        var second = document.AddRevision("B", "files/b");
        first.StartReview();
        first.Approve();
        document.ReleaseRevision(first.Id, "initial release", actor);
        second.StartReview();
        second.Approve();

        document.ReleaseRevision(second.Id, "second release", actor);

        Assert.Equal(RevisionStatus.Obsolete, first.Status);
        Assert.NotNull(first.ObsoletedDate);
        Assert.Equal(first.Id, second.ReplacesRevisionId);
    }

    [Fact]
    public void DistributionPolicy_RejectsUnreleasedAndWithdrawn()
    {
        var document = NewDocument();
        var actor = Guid.NewGuid();
        var revision = document.AddRevision("A", "files/a");
        revision.StartReview();
        revision.Approve();
        document.ReleaseRevision(revision.Id, "initial release", actor);

        // Released revisions of an active document are distributable.
        DistributionPolicy.EnsureDistributable(document, revision);

        // Withdrawal cascades logically: the released revision can no longer be distributed.
        document.Withdraw("superseded", actor);
        Assert.Throws<DomainException>(() => DistributionPolicy.EnsureDistributable(document, revision));

        // Non-released revisions are never distributable.
        document.Reactivate("needed again", actor);
        var draft = document.AddRevision("B", "files/b");
        Assert.Throws<DomainException>(() => DistributionPolicy.EnsureDistributable(document, draft));
    }

    [Fact]
    public void Review_StoresDueDate()
    {
        var due = DateTimeOffset.UtcNow.AddDays(14);
        var review = new Review(SubjectType.Revision, Guid.NewGuid(), [Guid.NewGuid()], Guid.NewGuid(), due);

        Assert.Equal(due, review.DueDate);
    }

    [Fact]
    public void AddComment_StoresAnchorAndParent()
    {
        var review = new Review(SubjectType.Revision, Guid.NewGuid(), [Guid.NewGuid()], Guid.NewGuid());
        var parent = review.AddComment(Guid.NewGuid(), "First comment");

        var reply = review.AddComment(Guid.NewGuid(), "Reply", anchor: "page 3", parentCommentId: parent.Id);

        Assert.Equal("page 3", reply.Anchor);
        Assert.Equal(parent.Id, reply.ParentCommentId);
    }

    [Fact]
    public void AddComment_RejectsParentFromAnotherReview()
    {
        var review = new Review(SubjectType.Revision, Guid.NewGuid(), [Guid.NewGuid()], Guid.NewGuid());

        Assert.Throws<DomainException>(() =>
            review.AddComment(Guid.NewGuid(), "Reply", parentCommentId: Guid.NewGuid()));
    }
}
