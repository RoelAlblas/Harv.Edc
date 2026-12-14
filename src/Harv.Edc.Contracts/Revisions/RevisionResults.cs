namespace Harv.Edc.Contracts.Revisions;

public sealed record RevisionResult(
    Guid Id,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentTitle,
    string RevisionNumber,
    string Status,
    string FileReference,
    string? Metadata,
    DateTimeOffset CreatedDate,
    DateTimeOffset? ReleasedDate,
    DateTimeOffset? ArchivedDate);

public sealed record DeleteRevisionResult(Guid Id);
public sealed record ListRevisionsResult(IReadOnlyList<RevisionResult> Revisions);
