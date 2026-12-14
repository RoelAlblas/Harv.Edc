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
}
