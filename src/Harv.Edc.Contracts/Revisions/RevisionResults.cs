namespace Harv.Edc.Contracts.Revisions;

public sealed record RevisionResult(
    Guid Id,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentTitle,
    Guid? DocumentOwnerId,
    string RevisionNumber,
    string Status,
    string FileReference,
    string? Metadata,
    DateTimeOffset CreatedDate,
    DateTimeOffset? ReleasedDate,
    DateTimeOffset? ArchivedDate,
    Guid? OwnerId,
    string? OwnerDisplayName);

public sealed record DeleteRevisionResult(Guid Id);
public sealed record ListRevisionsResult(IReadOnlyList<RevisionResult> Revisions);
