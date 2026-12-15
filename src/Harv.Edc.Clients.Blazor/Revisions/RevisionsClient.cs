using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Revisions;

namespace Harv.Edc.Clients.Blazor.Revisions;

public sealed record RevisionListRow(
    Guid Id,
    Guid DocumentId,
    string DocumentNumber,
    string DocumentTitle,
    Guid? DocumentOwnerId,
    string RevisionNumber,
    string Status,
    string FileReference,
    string? Metadata,
    string? ChangeReason,
    string? CancelledReason,
    DateTimeOffset CreatedDate,
    DateTimeOffset? ReleasedDate,
    DateTimeOffset? EffectiveDate,
    DateTimeOffset? ArchivedDate,
    Guid? OwnerId,
    string? OwnerDisplayName,
    DateTimeOffset? ObsoletedDate = null,
    Guid? ReplacesRevisionId = null);

public sealed record RevisionRequest(Guid DocumentId, string RevisionNumber, string FileReference, Guid? OwnerId, string? ChangeReason = null);
public sealed record RevisionPatchRequest(string? RevisionNumber, string? FileReference, string? Metadata, Guid? OwnerId, string? ChangeReason = null);
public sealed record RevisionTransitionRequest(string Reason, DateTimeOffset? EffectiveDate = null);

public sealed class RevisionsClient(HttpClient http)
{
    private static readonly RevisionsJsonContext Json = RevisionsJsonContext.Default;

    public async Task<IReadOnlyList<RevisionListRow>> ListAsync(Guid? documentId = null, Guid? ownerId = null, CancellationToken cancellationToken = default)
    {
        var path = "api/revisions";
        if (documentId is { } docId) path += $"?documentId={docId}";
        if (ownerId is { } ownId) path += $"{(path.Contains('?') ? "&" : "?")}ownerId={ownId}";
        var result = await GetAsync(path, Json.ListRevisionsResult, cancellationToken);
        return result.Revisions.Select(ToRow).ToList();
    }

    public async Task<RevisionListRow> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        ToRow(await GetAsync($"api/revisions/{id}", Json.RevisionResult, cancellationToken));

    public async Task<RevisionListRow> CreateAsync(RevisionRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/revisions", request, Json.RevisionRequest, cancellationToken);
        EnsureSuccess(response);
        return ToRow(await ReadResultAsync(response, cancellationToken));
    }

    public async Task<RevisionListRow> UpdateAsync(Guid id, RevisionPatchRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PatchAsJsonAsync($"api/revisions/{id}", request, Json.RevisionPatchRequest, cancellationToken);
        EnsureSuccess(response);
        return ToRow(await ReadResultAsync(response, cancellationToken));
    }

    private static async Task<RevisionResult> ReadResultAsync(HttpResponseMessage response, CancellationToken cancellationToken) =>
        await response.Content.ReadFromJsonAsync(Json.RevisionResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");

    private static RevisionListRow ToRow(RevisionResult x) =>
        new(x.Id, x.DocumentId, x.DocumentNumber, x.DocumentTitle, x.DocumentOwnerId, x.RevisionNumber, x.Status, x.FileReference, x.Metadata, x.ChangeReason, x.CancelledReason, x.CreatedDate, x.ReleasedDate, x.EffectiveDate, x.ArchivedDate, x.OwnerId, x.OwnerDisplayName, x.ObsoletedDate, x.ReplacesRevisionId);

    public async Task<RevisionListRow> TransitionAsync(Guid id, string transition, string reason, DateTimeOffset? effectiveDate = null, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync($"api/revisions/{id}/{transition}", new RevisionTransitionRequest(reason, effectiveDate), Json.RevisionTransitionRequest, cancellationToken);
        EnsureSuccess(response);
        return ToRow(await ReadResultAsync(response, cancellationToken));
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/revisions/{id}", cancellationToken);
        EnsureSuccess(response);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListRevisionsResult))]
[JsonSerializable(typeof(RevisionResult))]
[JsonSerializable(typeof(RevisionRequest))]
[JsonSerializable(typeof(RevisionPatchRequest))]
[JsonSerializable(typeof(RevisionTransitionRequest))]
internal partial class RevisionsJsonContext : JsonSerializerContext;
