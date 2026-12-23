namespace Harv.Edc.Contracts.Documents;

public sealed record CreateDocumentResult(Guid Id, string DocumentNumber, string Title, string Classification, string Origin, Guid ProjectId, Guid? OwnerId);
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
    string Origin,
    Guid ProjectId,
    string ProjectNumber,
    string ProjectName,
    int RevisionCount,
    Guid? OwnerId,
    string? OwnerDisplayName,
    Guid? OwnerUserId,
    IReadOnlyList<RevisionItem> Revisions,
    string Status,
    DateTimeOffset? NextReviewDate,
    int? RetentionDays,
    Guid? ApprovalRouteId);
public sealed record ListDocumentsResult(IReadOnlyList<ListDocumentsResult.Item> Documents, int TotalCount, int Page, int PageSize)
{
    public sealed record Item(
        Guid Id,
        string DocumentNumber,
        string Title,
        string Classification,
        string Origin,
        Guid ProjectId,
        string ProjectNumber,
        string ProjectName,
        int RevisionCount,
        Guid? OwnerId,
        string? OwnerDisplayName,
        string Status,
        DateTimeOffset? NextReviewDate,
        int? RetentionDays,
        Guid? ApprovalRouteId);
}
