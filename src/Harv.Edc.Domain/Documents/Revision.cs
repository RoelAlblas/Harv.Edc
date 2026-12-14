using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Documents;

public sealed class Revision : Entity
{
    public Guid ControlledDocumentId { get; private set; }
    public string RevisionNumber { get; private set; } = string.Empty;
    public RevisionStatus Status { get; private set; }
    public string FileReference { get; private set; } = string.Empty;
    public DateTimeOffset CreatedDate { get; private set; }
    public DateTimeOffset? ReleasedDate { get; private set; }
    public DateTimeOffset? ArchivedDate { get; private set; }
    public string? Metadata { get; private set; }

    private Revision() { }

    internal Revision(Guid controlledDocumentId, string revisionNumber, string fileReference)
    {
        ControlledDocumentId = controlledDocumentId;
        RevisionNumber = Required(revisionNumber, "Revision number");
        FileReference = Required(fileReference, "File reference");
        Status = RevisionStatus.Draft;
        CreatedDate = DateTimeOffset.UtcNow;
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

    public void StartReview()
    {
        EnsureDraft();
        if (string.IsNullOrWhiteSpace(FileReference))
            throw new DomainException("Cannot start review: file reference is required.");

        Status = RevisionStatus.InReview;
    }

    public void Approve()
    {
        if (Status != RevisionStatus.InReview)
            throw new DomainException("Cannot approve revision: must be in review.");

        Status = RevisionStatus.Approved;
    }

    public void Release()
    {
        if (Status != RevisionStatus.Approved)
            throw new DomainException("Cannot release revision: must be approved.");

        Status = RevisionStatus.Released;
        ReleasedDate = DateTimeOffset.UtcNow;
    }

    public void Obsolete()
    {
        if (Status != RevisionStatus.Released)
            throw new DomainException("Cannot obsolete revision: must be released.");

        Status = RevisionStatus.Obsolete;
    }

    public void Archive()
    {
        if (Status != RevisionStatus.Obsolete)
            throw new DomainException("Cannot archive revision: must be obsolete.");

        Status = RevisionStatus.Archived;
        ArchivedDate = DateTimeOffset.UtcNow;
    }

    public void Cancel()
    {
        if (Status != RevisionStatus.Draft)
            throw new DomainException("Cannot cancel revision: must be in draft.");

        Status = RevisionStatus.Cancelled;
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

public enum RevisionStatus
{
    Draft,
    Cancelled,
    InReview,
    Approved,
    Released,
    Obsolete,
    Archived
}
