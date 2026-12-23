using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Distributions;

namespace Harv.Edc.Clients.Blazor.Distributions;

public sealed record CreateDistributionRequest(IReadOnlyList<Guid> RecipientEmployeeIds, string? Note);

public sealed class DistributionsClient(HttpClient http)
{
    private static readonly DistributionsJsonContext Json = DistributionsJsonContext.Default;

    public async Task<IReadOnlyList<DistributionResult>> ListAsync(Guid revisionId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"api/revisions/{revisionId}/distributions", cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.ListDistributionsResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result.Distributions;
    }

    public async Task<DistributionResult> CreateAsync(Guid revisionId, IReadOnlyList<Guid> recipientIds, string? note, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync($"api/revisions/{revisionId}/distributions", new CreateDistributionRequest(recipientIds, note), Json.CreateDistributionRequest, cancellationToken);
        if (!response.IsSuccessStatusCode)
            await ApiException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.DistributionResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<DistributionResult> ConfirmAsync(Guid distributionId, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsync($"api/distributions/{distributionId}/confirm", null, cancellationToken);
        EnsureSuccess(response);
        return await response.Content.ReadFromJsonAsync(Json.DistributionResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new ApiException(response.StatusCode);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(DistributionResult))]
[JsonSerializable(typeof(ListDistributionsResult))]
[JsonSerializable(typeof(CreateDistributionRequest))]
internal partial class DistributionsJsonContext : JsonSerializerContext;
