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
    public void Reject_FromInReview_MarksRejected()
    {
        var revision = NewRevision();
        revision.StartReview();

        revision.Reject();

        Assert.Equal(RevisionStatus.Rejected, revision.Status);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            revision.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal(RevisionStatus.InReview, statusChanged.FromStatus);
        Assert.Equal(RevisionStatus.Rejected, statusChanged.ToStatus);
    }

    [Fact]
    public void StartReview_FromRejected_AllowsNewReview()
    {
        var revision = NewRevision();
        revision.StartReview();
        revision.Reject();

        revision.StartReview();

        Assert.Equal(RevisionStatus.InReview, revision.Status);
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
        var actor = Guid.NewGuid();
        Assert.Throws<DomainException>(() => revision.Release("reason", actor));

        revision.StartReview();
        revision.Approve();

        Assert.Throws<DomainException>(() => revision.Release(" ", actor));
        revision.Release("Ready for operational use", actor);

        Assert.Equal(RevisionStatus.Released, revision.Status);
        Assert.NotNull(revision.ReleasedDate);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            revision.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal("Ready for operational use", statusChanged.Reason);
    }

    [Fact]
    public void Release_RequiresSigner()
    {
        var revision = NewRevision();
        revision.StartReview();
        revision.Approve();

        Assert.Throws<DomainException>(() => revision.Release("reason"));
        Assert.Throws<DomainException>(() => revision.Release("reason", Guid.Empty));

        var signed = NewRevision();
        signed.StartReview();
        signed.Approve();
        signed.Release("reason", Guid.NewGuid());
        Assert.Single(signed.DomainEvents, e => e is RevisionSigned);
    }

    [Fact]
    public void ObsoleteArchiveCancel_RequireReason()
    {
        var revision = NewRevision();
        revision.StartReview();
        revision.Approve();
        revision.Release("release", Guid.NewGuid());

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
        var actor = Guid.NewGuid();
        first.StartReview();
        first.Approve();
        document.ReleaseRevision(first.Id, "release A", actor);
        var second = document.AddRevision("B", "files/b");
        second.StartReview();
        second.Approve();

        document.ReleaseRevision(second.Id, "release B", actor);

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

public sealed class RevisionDetailTests
{
    private static ControlledDocument NewDocument()
    {
        var project = new Project("P-1", "Project", "Description");
        return new ControlledDocument("D-1", "Document", "Internal", project);
    }

    [Fact]
    public void AddRevision_StoresChangeReason()
    {
        var document = NewDocument();

        var revision = document.AddRevision("B", "files/b", changeReason: "Updated for new regulation");

        Assert.Equal("Updated for new regulation", revision.ChangeReason);
    }

    [Fact]
    public void Patch_ChangeReason_UpdatesValueAndAuditsBeforeAfter()
    {
        var document = NewDocument();
        var revision = document.AddRevision("B", "files/b", changeReason: "initial reason");

        revision.Patch(null, null, null, changeReason: "better reason");

        Assert.Equal("better reason", revision.ChangeReason);
        var updated = Assert.IsType<RevisionUpdated>(
            Assert.Single(revision.DomainEvents, e => e is RevisionUpdated));
        Assert.Equal("initial reason", updated.PreviousChangeReason);
        Assert.Equal("better reason", updated.ChangeReason);
    }

    [Fact]
    public void Cancel_FromInReview_SetsCancelled()
    {
        var document = NewDocument();
        var revision = document.AddRevision("B", "files/b");
        revision.StartReview();

        revision.Cancel("terminated by approval workflow");

        Assert.Equal(RevisionStatus.Cancelled, revision.Status);
        Assert.Equal("terminated by approval workflow", revision.CancelledReason);
        var statusChanged = Assert.IsType<RevisionStatusChanged>(
            revision.DomainEvents.Last(e => e is RevisionStatusChanged));
        Assert.Equal(RevisionStatus.InReview, statusChanged.FromStatus);
        Assert.Equal(RevisionStatus.Cancelled, statusChanged.ToStatus);
    }

    [Fact]
    public void Cancel_StoresCancelledReason()
    {
        var document = NewDocument();
        var revision = document.AddRevision("B", "files/b");

        revision.Cancel("superseded by scope change");

        Assert.Equal(RevisionStatus.Cancelled, revision.Status);
        Assert.Equal("superseded by scope change", revision.CancelledReason);
    }

    [Fact]
    public void Release_StoresEffectiveDate()
    {
        var document = NewDocument();
        var revision = document.AddRevision("B", "files/b");
        revision.StartReview();
        revision.Approve();
        var effective = new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);

        document.ReleaseRevision(revision.Id, "approved for use", Guid.NewGuid(), effective);

        Assert.Equal(RevisionStatus.Released, revision.Status);
        Assert.Equal(effective, revision.EffectiveDate);
    }

    [Fact]
    public void Document_OriginDefaultsToInternal_AndPatchUpdatesIt()
    {
        var project = new Project("P-1", "Project", "Description");
        var document = new ControlledDocument("D-1", "Document", "Internal", project);
        Assert.Equal("Internal", document.Origin);

        var external = new ControlledDocument("D-2", "External doc", "Internal", project, origin: "Supplier ACME");
        Assert.Equal("Supplier ACME", external.Origin);

        document.Patch(null, null, null, origin: "Customer-provided");
        Assert.Equal("Customer-provided", document.Origin);
        var updated = Assert.IsType<DocumentUpdated>(
            Assert.Single(document.DomainEvents, e => e is DocumentUpdated));
        Assert.Equal("Internal", updated.PreviousOrigin);
        Assert.Equal("Customer-provided", updated.Origin);
    }
}
