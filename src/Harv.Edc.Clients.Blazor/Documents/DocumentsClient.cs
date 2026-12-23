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

    private const int MaxPageSize = 100;

    public async Task<DocumentPage> LoadPageAsync(DocumentQuery query, CancellationToken cancellationToken = default)
    {
        if (query.PageSize > MaxPageSize)
        {
            var all = new List<DocumentRow>();
            var total = 0;
            for (var page = 1; ; page++)
            {
                var chunk = await LoadPageAsync(query with { Page = page, PageSize = MaxPageSize }, cancellationToken);
                all.AddRange(chunk.Documents);
                total = chunk.TotalCount;
                if (all.Count >= total || chunk.Documents.Count == 0)
                    break;
            }
            return new DocumentPage(all, total);
        }

        var parameters = new List<string>
        {
            "page=" + query.Page,
            "pageSize=" + query.PageSize
        };
        if (query.ProjectId is { } projectId)
            parameters.Add("projectId=" + projectId);
        if (query.OwnerId is { } ownerId)
            parameters.Add("ownerId=" + ownerId);
        if (query.ApprovalRouteId is { } approvalRouteId)
            parameters.Add("approvalRouteId=" + approvalRouteId);
        if (!string.IsNullOrWhiteSpace(query.Search))
            parameters.Add("search=" + Uri.EscapeDataString(query.Search.Trim()));
        if (query.SortBy is { } sortBy)
            parameters.Add("sortBy=" + Uri.EscapeDataString(sortBy));
        if (query.Descending)
            parameters.Add("descending=true");

        var result = await GetAsync("api/documents?" + string.Join("&", parameters), Json.ListDocumentsResult, cancellationToken);
        if (result.Documents is null)
            throw new JsonException("The API response is missing its document list.");
        var documents = result.Documents.Select(x => new DocumentRow(x.Id, x.DocumentNumber, x.Title, x.Classification, x.Origin, x.ProjectId, x.ProjectNumber, x.ProjectName, x.RevisionCount, x.OwnerId, x.OwnerDisplayName, Status: x.Status, NextReviewDate: x.NextReviewDate, RetentionDays: x.RetentionDays, ApprovalRouteId: x.ApprovalRouteId)).ToList();
        return new(documents, result.TotalCount);
    }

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
            throw new ApiException(response.StatusCode);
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
