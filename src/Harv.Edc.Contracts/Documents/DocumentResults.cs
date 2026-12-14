namespace Harv.Edc.Contracts.Documents;

public sealed record CreateDocumentResult(Guid Id, string DocumentNumber, string Title, string Classification, Guid ProjectId, Guid? OwnerId);
public sealed record RevisionItem(
    Guid Id,
    string RevisionNumber,
    string Status,
    DateTimeOffset CreatedDate,
    DateTimeOffset? ReleasedDate,
    Guid? OwnerId,
    string? OwnerDisplayName);

public sealed record DocumentResult(
    Guid Id,
    string DocumentNumber,
    string Title,
    string Classification,
    Guid ProjectId,
    string ProjectNumber,
    string ProjectName,
    int RevisionCount,
    Guid? OwnerId,
    string? OwnerDisplayName,
    Guid? OwnerUserId,
    IReadOnlyList<RevisionItem> Revisions);
public sealed record ListDocumentsResult(IReadOnlyList<ListDocumentsResult.Item> Documents)
{
    public sealed record Item(
        Guid Id,
        string DocumentNumber,
        string Title,
        string Classification,
        Guid ProjectId,
        string ProjectNumber,
        string ProjectName,
        int RevisionCount,
        Guid? OwnerId,
        string? OwnerDisplayName);
}
