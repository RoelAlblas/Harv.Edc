using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Reviews;

namespace Harv.Edc.Clients.Blazor.Reviews;

public sealed record StartReviewRequest(IReadOnlyList<Guid> ReviewerEmployeeIds, DateTimeOffset? DueDate = null);
public sealed record AddCommentRequest(string Text, string? Anchor = null, Guid? ParentCommentId = null);
public sealed record CloseCommentRequest(string Status);
public sealed record SubmitDecisionRequest(string Decision);

public sealed class ReviewsClient(HttpClient http)
{
    private static readonly ReviewsJsonContext Json = ReviewsJsonContext.Default;

    public async Task<IReadOnlyList<ReviewResult>> ListAsync(Guid documentId, Guid revisionId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync(Url(documentId, revisionId), cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync(Json.ListReviewsResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result.Reviews;
    }

    public async Task<ReviewResult> StartAsync(Guid documentId, Guid revisionId, IReadOnlyList<Guid> reviewerIds, DateTimeOffset? dueDate = null, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync(Url(documentId, revisionId), new StartReviewRequest(reviewerIds, dueDate), Json.StartReviewRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ReviewResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ReviewCommentResult> AddCommentAsync(Guid documentId, Guid revisionId, Guid reviewId, string text, string? anchor = null, Guid? parentCommentId = null, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync($"{Url(documentId, revisionId)}/{reviewId}/comments", new AddCommentRequest(text, anchor, parentCommentId), Json.AddCommentRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ReviewCommentResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ReviewCommentResult> CloseCommentAsync(Guid documentId, Guid revisionId, Guid reviewId, Guid commentId, string status, CancellationToken cancellationToken = default)
    {
        using var response = await http.PatchAsJsonAsync($"{Url(documentId, revisionId)}/{reviewId}/comments/{commentId}", new CloseCommentRequest(status), Json.CloseCommentRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ReviewCommentResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ReviewResult> SubmitDecisionAsync(Guid documentId, Guid revisionId, Guid reviewId, string decision, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync($"{Url(documentId, revisionId)}/{reviewId}/decision", new SubmitDecisionRequest(decision), Json.SubmitDecisionRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ReviewResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    private static string Url(Guid documentId, Guid revisionId) =>
        $"api/documents/{documentId}/revisions/{revisionId}/reviews";

}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListReviewsResult))]
[JsonSerializable(typeof(ReviewResult))]
[JsonSerializable(typeof(ReviewCommentResult))]
[JsonSerializable(typeof(StartReviewRequest))]
[JsonSerializable(typeof(AddCommentRequest))]
[JsonSerializable(typeof(CloseCommentRequest))]
[JsonSerializable(typeof(SubmitDecisionRequest))]
internal partial class ReviewsJsonContext : JsonSerializerContext;
