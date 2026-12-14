using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Domain.Documents;

public sealed class Revision : AggregateRoot
{
    public Guid ControlledDocumentId { get; private set; }
    public string RevisionNumber { get; private set; } = string.Empty;
    public RevisionStatus Status { get; private set; }
    public string FileReference { get; private set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; private set; }
    public DateTimeOffset? ReleasedDate { get; private set; }
    public DateTimeOffset? ArchivedDate { get; private set; }
    public string? Metadata { get; private set; }
    public Employee? Owner { get; private set; }
    public Guid? OwnerId { get; private set; }

    private Revision() { }

    internal Revision(Guid controlledDocumentId, string revisionNumber, string fileReference, Employee? owner)
    {
        ControlledDocumentId = controlledDocumentId;
        RevisionNumber = Required(revisionNumber, "Revision number");
        FileReference = Required(fileReference, "File reference");
        Owner = owner;
        OwnerId = owner?.Id;
        Status = RevisionStatus.Draft;
        CreatedDate = DateTimeOffset.UtcNow;
    }

    public void AssignOwner(Employee? owner, Guid? actorEmployeeId = null)
    {
        EnsureDraft();
        if (OwnerId == owner?.Id) return;
        Owner = owner;
        OwnerId = owner?.Id;
        RaiseDomainEvent(new RevisionUpdated(Id, ControlledDocumentId, actorEmployeeId, RevisionNumber, FileReference, Metadata, OwnerId));
    }

    public void UpdateRevisionNumber(string revisionNumber)
    {
        EnsureDraft();
        RevisionNumber = Required(revisionNumber, "Revision number");
    }

    public void UpdateFileReference(string fileReference)
    {
        EnsureDraft();
        FileReference = Required(fileReference, "File reference");
    }

    public void UpdateMetadata(string? metadata)
    {
        EnsureDraft();
        Metadata = metadata;
    }

    public void Patch(string? revisionNumber, string? fileReference, string? metadata, Guid? actorEmployeeId = null)
    {
        var changed = false;
        if (revisionNumber is not null && revisionNumber.Trim() != RevisionNumber) { UpdateRevisionNumber(revisionNumber); changed = true; }
        if (fileReference is not null && fileReference.Trim() != FileReference) { UpdateFileReference(fileReference); changed = true; }
        if (metadata is not null && metadata != Metadata) { UpdateMetadata(metadata); changed = true; }
        if (changed)
            RaiseDomainEvent(new RevisionUpdated(Id, ControlledDocumentId, actorEmployeeId, RevisionNumber, FileReference, Metadata, OwnerId));
    }

    public void StartReview(Guid? actorEmployeeId = null)
    {
        EnsureDraft();
        if (string.IsNullOrWhiteSpace(FileReference))
            throw new DomainException("Cannot start review: file reference is required.");

        TransitionTo(RevisionStatus.InReview, actorEmployeeId);
    }

    public void Approve(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.InReview)
            throw new DomainException("Cannot approve revision: must be in review.");

        TransitionTo(RevisionStatus.Approved, actorEmployeeId);
    }

    public void Reject(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.InReview)
            throw new DomainException("Cannot reject revision: must be in review.");

        TransitionTo(RevisionStatus.Draft, actorEmployeeId);
    }

    public void Release(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Approved)
            throw new DomainException("Cannot release revision: must be approved.");

        TransitionTo(RevisionStatus.Released, actorEmployeeId);
        ReleasedDate = DateTimeOffset.UtcNow;
    }

    public void Obsolete(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Released)
            throw new DomainException("Cannot obsolete revision: must be released.");

        TransitionTo(RevisionStatus.Obsolete, actorEmployeeId);
    }

    public void Archive(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Obsolete)
            throw new DomainException("Cannot archive revision: must be obsolete.");

        TransitionTo(RevisionStatus.Archived, actorEmployeeId);
        ArchivedDate = DateTimeOffset.UtcNow;
    }

    public void Cancel(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Draft)
            throw new DomainException("Cannot cancel revision: must be in draft.");

        TransitionTo(RevisionStatus.Cancelled, actorEmployeeId);
    }

    private void TransitionTo(RevisionStatus status, Guid? actorEmployeeId)
    {
        var from = Status;
        Status = status;
        RaiseDomainEvent(new RevisionStatusChanged(Id, ControlledDocumentId, from, status, actorEmployeeId));
    }

    private void EnsureDraft()
    {
        if (Status != RevisionStatus.Draft)
            throw new DomainException($"Cannot modify revision in {Status} status.");
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
