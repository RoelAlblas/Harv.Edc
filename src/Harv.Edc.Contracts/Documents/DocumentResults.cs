namespace Harv.Edc.Contracts.Documents;

public sealed record CreateDocumentResult(Guid Id, string DocumentNumber, string Title, string Classification, Guid ProjectId);
public sealed record DocumentResult(
    Guid Id,
    string DocumentNumber,
    string Title,
    string Classification,
    Guid ProjectId,
    string ProjectNumber,
    string ProjectName,
    int RevisionCount);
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
        int RevisionCount);
}
