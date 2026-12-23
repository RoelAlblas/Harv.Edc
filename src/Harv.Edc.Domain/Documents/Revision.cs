using System.Security.Cryptography;
using System.Text;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Compliance;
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
    public DateTimeOffset? EffectiveDate { get; private set; }
    public DateTimeOffset? ObsoletedDate { get; private set; }
    public DateTimeOffset? ArchivedDate { get; private set; }
    public Guid? ReplacesRevisionId { get; private set; }
    public string? ChangeReason { get; private set; }
    public string? CancelledReason { get; private set; }
    public string? Metadata { get; private set; }
    public Employee? Owner { get; private set; }
    public Guid? OwnerId { get; private set; }

    private Revision() { }

    internal Revision(Guid controlledDocumentId, string revisionNumber, string fileReference, Employee? owner, string? changeReason = null)
    {
        ControlledDocumentId = controlledDocumentId;
        RevisionNumber = Required(revisionNumber, "Revision number");
        FileReference = Required(fileReference, "File reference");
        Owner = owner;
        OwnerId = owner?.Id;
        Status = RevisionStatus.Draft;
        CreatedDate = DateTimeOffset.UtcNow;
        ChangeReason = string.IsNullOrWhiteSpace(changeReason) ? null : changeReason.Trim();
    }

    public void AssignOwner(Employee? owner, Guid? actorEmployeeId = null)
    {
        EnsureDraft();
        if (OwnerId == owner?.Id) return;
        var previousOwnerId = OwnerId;
        Owner = owner;
        OwnerId = owner?.Id;
        RaiseDomainEvent(new RevisionUpdated(Id, ControlledDocumentId, actorEmployeeId,
            RevisionNumber, FileReference, Metadata, OwnerId, ChangeReason,
            RevisionNumber, FileReference, Metadata, previousOwnerId, ChangeReason));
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

    public void Patch(string? revisionNumber, string? fileReference, string? metadata, Guid? actorEmployeeId = null, string? changeReason = null)
    {
        var previous = (RevisionNumber, FileReference, Metadata, OwnerId, ChangeReason);
        var changed = false;
        if (revisionNumber is not null && revisionNumber.Trim() != RevisionNumber) { UpdateRevisionNumber(revisionNumber); changed = true; }
        if (fileReference is not null && fileReference.Trim() != FileReference) { UpdateFileReference(fileReference); changed = true; }
        if (metadata is not null && metadata != Metadata) { UpdateMetadata(metadata); changed = true; }
        if (changeReason is not null && changeReason.Trim() != (ChangeReason ?? "")) { UpdateChangeReason(changeReason); changed = true; }
        if (changed)
            RaiseDomainEvent(new RevisionUpdated(Id, ControlledDocumentId, actorEmployeeId,
                RevisionNumber, FileReference, Metadata, OwnerId, ChangeReason,
                previous.RevisionNumber, previous.FileReference, previous.Metadata, previous.OwnerId, previous.ChangeReason));
    }

    public void UpdateChangeReason(string? changeReason)
    {
        EnsureDraft();
        ChangeReason = string.IsNullOrWhiteSpace(changeReason) ? null : changeReason.Trim();
    }

    public void StartReview(Guid? actorEmployeeId = null)
    {
        EnsureDraft();
        EnsureFileAttached("start review");

        TransitionTo(RevisionStatus.InReview, actorEmployeeId, null);
    }

    public void Approve(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.InReview)
            throw new DomainException("Cannot approve revision: must be in review.");

        TransitionTo(RevisionStatus.Approved, actorEmployeeId, null);
    }

    public void Reject(Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.InReview)
            throw new DomainException("Cannot reject revision: must be in review.");

        TransitionTo(RevisionStatus.Rejected, actorEmployeeId, null);
    }

    public void Release(string reason, Guid? actorEmployeeId = null, DateTimeOffset? effectiveDate = null)
    {
        if (Status != RevisionStatus.Approved)
            throw new DomainException("Cannot release revision: must be approved.");
        EnsureFileAttached("release");

        if (actorEmployeeId is null || actorEmployeeId == Guid.Empty)
            throw new DomainException("Cannot release revision: a signer is required.");

        TransitionTo(RevisionStatus.Released, actorEmployeeId, RequiredReason(reason, "release"));
        ReleasedDate = DateTimeOffset.UtcNow;
        EffectiveDate = effectiveDate;
        Sign(actorEmployeeId.Value, SignatureMeaning.Release);
    }

    /// <summary>
    /// Hash over the revision's identifying metadata (not the file bytes — file hashing lands with file storage).
    /// </summary>
    public string ComputeMetadataHash()
    {
        var material = string.Join('|', Id, ControlledDocumentId, RevisionNumber, FileReference, Metadata ?? "");
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(material)));
    }

    public void Sign(Guid signedById, SignatureMeaning meaning)
    {
        if (signedById == Guid.Empty)
            throw new DomainException("A signer is required for signing.");
        RaiseDomainEvent(new RevisionSigned(Id, ControlledDocumentId, signedById, meaning, ComputeMetadataHash()));
    }

    internal void MarkReplaces(Guid previousReleasedRevisionId)
    {
        if (previousReleasedRevisionId == Guid.Empty || previousReleasedRevisionId == Id)
            throw new DomainException("The replaced revision is invalid.");

        ReplacesRevisionId = previousReleasedRevisionId;
    }

    public void Obsolete(string reason, Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Released)
            throw new DomainException("Cannot obsolete revision: must be released.");

        TransitionTo(RevisionStatus.Obsolete, actorEmployeeId, RequiredReason(reason, "obsolete"));
        ObsoletedDate = DateTimeOffset.UtcNow;
    }

    public void Archive(string reason, Guid? actorEmployeeId = null)
    {
        if (Status != RevisionStatus.Obsolete)
            throw new DomainException("Cannot archive revision: must be obsolete.");

        TransitionTo(RevisionStatus.Archived, actorEmployeeId, RequiredReason(reason, "archive"));
        ArchivedDate = DateTimeOffset.UtcNow;
    }

    public void Cancel(string reason, Guid? actorEmployeeId = null)
    {
        if (Status is not (RevisionStatus.Draft or RevisionStatus.InReview or RevisionStatus.Rejected))
            throw new DomainException("Cannot cancel revision: must be in draft, in review or rejected.");

        var reasonText = RequiredReason(reason, "cancel");
        TransitionTo(RevisionStatus.Cancelled, actorEmployeeId, reasonText);
        CancelledReason = reasonText;
    }

    private void TransitionTo(RevisionStatus status, Guid? actorEmployeeId, string? reason)
    {
        var from = Status;
        Status = status;
        RaiseDomainEvent(new RevisionStatusChanged(Id, ControlledDocumentId, from, status, actorEmployeeId, reason));
    }

    private void EnsureDraft()
    {
        if (Status is not (RevisionStatus.Draft or RevisionStatus.Rejected))
            throw new DomainException($"Cannot modify revision in {Status} status.");
    }

    private void EnsureFileAttached(string action)
    {
        if (string.IsNullOrWhiteSpace(FileReference))
            throw new DomainException($"Cannot {action}: file reference is required.");
    }

    private static string RequiredReason(string reason, string action)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new DomainException($"Cannot {action}: a reason is required.");

        return reason.Trim();
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
