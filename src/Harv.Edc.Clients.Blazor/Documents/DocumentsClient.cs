using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Documents;

namespace Harv.Edc.Clients.Blazor.Documents;

public sealed record RevisionRow(Guid Id, string RevisionNumber, string Status, DateTimeOffset CreatedDate, DateTimeOffset? ReleasedDate, Guid? OwnerId, string? OwnerDisplayName);
public sealed record DocumentRow(Guid Id, string DocumentNumber, string Title, string Classification, string Origin, Guid ProjectId, string ProjectNumber, string ProjectName, int RevisionCount, Guid? OwnerId = null, string? OwnerDisplayName = null, Guid? OwnerUserId = null, IReadOnlyList<RevisionRow> Revisions = null!, string Status = "Active", DateTimeOffset? NextReviewDate = null, int? RetentionDays = null, Guid? ApprovalRouteId = null);
public sealed record DocumentPage(IReadOnlyList<DocumentRow> Documents, int TotalCount);
public sealed record DocumentQuery(int Page, int PageSize, Guid? ProjectId = null, string? Search = null, string? SortBy = null, bool Descending = false, Guid? OwnerId = null, Guid? ApprovalRouteId = null);
public sealed record DocumentRequest(string? DocumentNumber, string? Title, string? Classification, Guid ProjectId, Guid? OwnerId = null, string? Origin = null);
public sealed record DocumentPatchRequest(string? DocumentNumber, string? Title, string? Classification, Guid? ProjectId = null, Guid? OwnerId = null, string? Origin = null, DateTimeOffset? NextReviewDate = null, bool ClearNextReviewDate = false, int? RetentionDays = null, Guid? ApprovalRouteId = null, bool ClearApprovalRoute = false);
public sealed record DocumentStatusTransitionRequest(string? Reason);

public sealed class DocumentsClient(HttpClient http)
{
    private static readonly DocumentsJsonContext Json = DocumentsJsonContext.Default;

    public async Task<DocumentPage> LoadPageAsync(DocumentQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = new List<string>();
        if (query.ProjectId is { } projectId)
            parameters.Add("projectId=" + projectId);
        if (query.OwnerId is { } ownerId)
            parameters.Add("ownerId=" + ownerId);
        if (query.ApprovalRouteId is { } approvalRouteId)
            parameters.Add("approvalRouteId=" + approvalRouteId);
        var queryString = parameters.Count == 0 ? "" : "?" + string.Join("&", parameters);
        var result = await GetAsync("api/documents" + queryString, Json.ListDocumentsResult, cancellationToken);
        if (result.Documents is null)
            throw new JsonException("The API response is missing its document list.");
        var allDocuments = result.Documents.Select(x => new DocumentRow(x.Id, x.DocumentNumber, x.Title, x.Classification, x.Origin, x.ProjectId, x.ProjectNumber, x.ProjectName, x.RevisionCount, x.OwnerId, x.OwnerDisplayName, Status: x.Status, NextReviewDate: x.NextReviewDate, RetentionDays: x.RetentionDays, ApprovalRouteId: x.ApprovalRouteId)).ToList();

        // Client-side pagination since API doesn't support it yet
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            allDocuments = allDocuments.Where(x => x.DocumentNumber.Contains(query.Search!, StringComparison.OrdinalIgnoreCase) ||
                                                  x.Title.Contains(query.Search!, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var totalCount = allDocuments.Count;
        IEnumerable<DocumentRow> ordered = query.SortBy switch
        {
            null => allDocuments,
            nameof(DocumentRow.DocumentNumber) => SortText(allDocuments, row => row.DocumentNumber, query.Descending),
            nameof(DocumentRow.Title) => SortText(allDocuments, row => row.Title, query.Descending),
            nameof(DocumentRow.Classification) => SortText(allDocuments, row => row.Classification, query.Descending),
            nameof(DocumentRow.ProjectNumber) => SortText(allDocuments, row => row.ProjectNumber, query.Descending),
            nameof(DocumentRow.OwnerDisplayName) => SortText(allDocuments, row => row.OwnerDisplayName ?? "", query.Descending),
            nameof(DocumentRow.RevisionCount) => (query.Descending ? allDocuments.OrderByDescending(row => row.RevisionCount) : allDocuments.OrderBy(row => row.RevisionCount)).ThenBy(row => row.Id),
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.SortBy, "Unsupported document sort field.")
        };
        var pagedDocuments = ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return new(pagedDocuments, totalCount);
    }

    private static IOrderedEnumerable<DocumentRow> SortText(IEnumerable<DocumentRow> rows, Func<DocumentRow, string> key, bool descending) =>
        (descending ? rows.OrderByDescending(key, StringComparer.CurrentCultureIgnoreCase) : rows.OrderBy(key, StringComparer.CurrentCultureIgnoreCase))
            .ThenBy(row => row.Id);

    public async Task<DocumentRow> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync($"api/documents/{id}", Json.DocumentResult, cancellationToken);
        return ToRow(result);
    }

    private static DocumentRow ToRow(DocumentResult result) =>
        new(result.Id, result.DocumentNumber, result.Title, result.Classification, result.Origin, result.ProjectId, result.ProjectNumber, result.ProjectName, result.RevisionCount, result.OwnerId, result.OwnerDisplayName, result.OwnerUserId,
            result.Revisions?.Select(x => new RevisionRow(x.Id, x.RevisionNumber, x.Status, x.CreatedDate, x.ReleasedDate, x.OwnerId, x.OwnerDisplayName)).ToList() ?? [],
            result.Status, result.NextReviewDate, result.RetentionDays, result.ApprovalRouteId);

    public async Task<IReadOnlyList<string>> GetClassificationsAsync(CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync("api/documents/classifications", cancellationToken);
        EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync(Json.StringList, cancellationToken) ?? [];
    }

    public Task WithdrawAsync(Guid id, string? reason, CancellationToken cancellationToken = default) =>
        TransitionAsync(id, "withdraw", reason, cancellationToken);

    public Task ReactivateAsync(Guid id, string? reason, CancellationToken cancellationToken = default) =>
        TransitionAsync(id, "reactivate", reason, cancellationToken);

    private async Task TransitionAsync(Guid id, string action, string? reason, CancellationToken cancellationToken)
    {
        using var response = await http.PostAsJsonAsync($"api/documents/{id}/{action}", new DocumentStatusTransitionRequest(reason), Json.DocumentStatusTransitionRequest, cancellationToken);
        EnsureSuccess(response);
    }

    public async Task<DocumentRow> CreateAsync(DocumentRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/documents", request, Json.DocumentRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.CreateDocumentResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return new DocumentRow(result.Id, result.DocumentNumber, result.Title, result.Classification, result.Origin, result.ProjectId, "", "", 0, result.OwnerId);
    }

    public async Task<DocumentRow> UpdateAsync(Guid id, DocumentPatchRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PatchAsJsonAsync($"api/documents/{id}", request, Json.DocumentPatchRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.DocumentResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return ToRow(result);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/documents/{id}", cancellationToken);
        EnsureSuccess(response);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result;
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(Harv.Edc.Contracts.Documents.ListDocumentsResult), TypeInfoPropertyName = "ListDocumentsResult")]
[JsonSerializable(typeof(Harv.Edc.Contracts.Documents.DocumentResult), TypeInfoPropertyName = "DocumentResult")]
[JsonSerializable(typeof(Harv.Edc.Contracts.Documents.CreateDocumentResult), TypeInfoPropertyName = "CreateDocumentResult")]
[JsonSerializable(typeof(DocumentRequest), TypeInfoPropertyName = "DocumentRequest")]
[JsonSerializable(typeof(DocumentPatchRequest), TypeInfoPropertyName = "DocumentPatchRequest")]
[JsonSerializable(typeof(DocumentStatusTransitionRequest), TypeInfoPropertyName = "DocumentStatusTransitionRequest")]
[JsonSerializable(typeof(List<string>), TypeInfoPropertyName = "StringList")]
internal partial class DocumentsJsonContext : JsonSerializerContext;
