using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Domain.Tests;

public sealed class RevisionLifecycleTests
{
    private static Revision NewRevision()
    {
        var project = new Project("P-1", "Project", "Description");
        var document = new ControlledDocument("D-1", "Document", "Internal", project);
        return document.AddRevision("A", "files/a");
    }

    [Fact]
    public void StartReview_RaisesStatusChangedWithActor()
    {
        var revision = NewRevision();
        var actor = Guid.NewGuid();

        revision.StartReview(actor);

        Assert.Equal(RevisionStatus.InReview, revision.Status);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            Assert.Single(revision.DomainEvents, e => e is RevisionStatusChanged));
        Assert.Equal(RevisionStatus.Draft, statusChanged.FromStatus);
        Assert.Equal(RevisionStatus.InReview, statusChanged.ToStatus);
        Assert.Equal(actor, statusChanged.ActorEmployeeId);
    }

    [Fact]
    public void Reject_FromInReview_ReturnsToDraft()
    {
        var revision = NewRevision();
        revision.StartReview();

        revision.Reject();

        Assert.Equal(RevisionStatus.Draft, revision.Status);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            revision.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal(RevisionStatus.InReview, statusChanged.FromStatus);
        Assert.Equal(RevisionStatus.Draft, statusChanged.ToStatus);
    }

    [Fact]
    public void Reject_RequiresInReview() =>
        Assert.Throws<DomainException>(() => NewRevision().Reject());

    [Fact]
    public void Approve_RequiresInReview() =>
        Assert.Throws<DomainException>(() => NewRevision().Approve());

    [Fact]
    public void StartReview_RequiresDraft()
    {
        var revision = NewRevision();
        revision.StartReview();

        Assert.Throws<DomainException>(() => revision.StartReview());
    }

    [Fact]
    public void Release_RequiresApprovedAndReason()
    {
        var revision = NewRevision();
        Assert.Throws<DomainException>(() => revision.Release("reason"));

        revision.StartReview();
        revision.Approve();

        Assert.Throws<DomainException>(() => revision.Release(" "));
        revision.Release("Ready for operational use");

        Assert.Equal(RevisionStatus.Released, revision.Status);
        Assert.NotNull(revision.ReleasedDate);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            revision.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal("Ready for operational use", statusChanged.Reason);
    }

    [Fact]
    public void ObsoleteArchiveCancel_RequireReason()
    {
        var revision = NewRevision();
        revision.StartReview();
        revision.Approve();
        revision.Release("release");

        Assert.Throws<DomainException>(() => revision.Obsolete(""));
        revision.Obsolete("replaced");
        Assert.Equal(RevisionStatus.Obsolete, revision.Status);

        Assert.Throws<DomainException>(() => revision.Archive(null!));
        revision.Archive("retention ended");
        Assert.Equal(RevisionStatus.Archived, revision.Status);
        Assert.NotNull(revision.ArchivedDate);

        var cancelled = NewRevision();
        Assert.Throws<DomainException>(() => cancelled.Cancel(" "));
        cancelled.Cancel("no longer needed");
        Assert.Equal(RevisionStatus.Cancelled, cancelled.Status);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            cancelled.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal("no longer needed", statusChanged.Reason);
    }

    [Fact]
    public void ReleaseRevision_SupersedesReleasedRevisionWithReason()
    {
        var project = new Project("P-1", "Project", "Description");
        var document = new ControlledDocument("D-1", "Document", "Internal", project);
        var first = document.AddRevision("A", "files/a");
        first.StartReview();
        first.Approve();
        document.ReleaseRevision(first.Id, "release A");
        var second = document.AddRevision("B", "files/b");
        second.StartReview();
        second.Approve();

        document.ReleaseRevision(second.Id, "release B");

        Assert.Equal(RevisionStatus.Obsolete, first.Status);
        Assert.Equal(RevisionStatus.Released, second.Status);
        var obsoleteEvent = Assert.IsType<RevisionStatusChanged>(
            first.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal(RevisionStatus.Obsolete, obsoleteEvent.ToStatus);
        Assert.Contains("Superseded", obsoleteEvent.Reason);
    }

    [Fact]
    public void Patch_RecordsPreviousValues()
    {
        var revision = NewRevision();

        revision.Patch("A.1", "files/a1", "notes");

        var updated = Assert.IsType<RevisionUpdated>(
            Assert.Single(revision.DomainEvents, e => e is RevisionUpdated));
        Assert.Equal("A.1", updated.RevisionNumber);
        Assert.Equal("files/a1", updated.FileReference);
        Assert.Equal("notes", updated.Metadata);
        Assert.Equal("A", updated.PreviousRevisionNumber);
        Assert.Equal("files/a", updated.PreviousFileReference);
        Assert.Null(updated.PreviousMetadata);
    }
}
