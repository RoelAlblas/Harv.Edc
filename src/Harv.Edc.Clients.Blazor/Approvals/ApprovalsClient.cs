using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Approvals;

namespace Harv.Edc.Clients.Blazor.Approvals;

public sealed record ApprovalAssigneeRequest(string Kind, Guid? EmployeeId = null);
public sealed record ApprovalStepRequest(string Name, string Kind, string CompletionRule, string OnRejection, int? ReturnToStepOrder, IReadOnlyList<ApprovalAssigneeRequest> Assignees);
public sealed record ApprovalRouteRequest(string Name, IReadOnlyList<ApprovalStepRequest> Steps);
public sealed record StartWorkflowRequest(Guid? RouteId = null, IReadOnlyList<ApprovalStepRequest>? Steps = null, DateTimeOffset? DueDate = null);

public sealed class ApprovalsClient(HttpClient http)
{
    private static readonly ApprovalsJsonContext Json = ApprovalsJsonContext.Default;

    public async Task<IReadOnlyList<ApprovalRouteResult>> ListRoutesAsync(Guid? projectId = null, CancellationToken cancellationToken = default)
    {
        var query = projectId is { } id ? $"?projectId={id}" : "";
        using var response = await http.GetAsync($"api/approval-routes{query}", cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync(Json.ListApprovalRoutesResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result.Routes;
    }

    public async Task<ApprovalRouteResult> GetRouteAsync(Guid routeId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"api/approval-routes/{routeId}", cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ApprovalRouteResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ApprovalRouteResult> GetRouteAsync(Guid projectId, Guid routeId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"api/projects/{projectId}/approval-routes/{routeId}", cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ApprovalRouteResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ApprovalRouteResult> CreateRouteAsync(Guid projectId, ApprovalRouteRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync($"api/projects/{projectId}/approval-routes", request, Json.ApprovalRouteRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ApprovalRouteResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task<ApprovalRouteResult> UpdateRouteAsync(Guid projectId, Guid routeId, ApprovalRouteRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PatchAsJsonAsync($"api/projects/{projectId}/approval-routes/{routeId}", request, Json.ApprovalRouteRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ApprovalRouteResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    public async Task DeleteRouteAsync(Guid projectId, Guid routeId, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/projects/{projectId}/approval-routes/{routeId}", cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovalWorkflowResult>> ListWorkflowsAsync(Guid documentId, Guid revisionId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync(Url(documentId, revisionId), cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        var result = await response.Content.ReadFromJsonAsync(Json.ListApprovalWorkflowsResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result.Workflows;
    }

    public async Task<ApprovalWorkflowResult> StartWorkflowAsync(Guid documentId, Guid revisionId, StartWorkflowRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync(Url(documentId, revisionId), request, Json.StartWorkflowRequest, cancellationToken);
        if (!response.IsSuccessStatusCode) await AdministrationException.ThrowAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync(Json.ApprovalWorkflowResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
    }

    private static string Url(Guid documentId, Guid revisionId) =>
        $"api/documents/{documentId}/revisions/{revisionId}/approval-workflows";

}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListApprovalRoutesResult))]
[JsonSerializable(typeof(ApprovalRouteResult))]
[JsonSerializable(typeof(ListApprovalWorkflowsResult))]
[JsonSerializable(typeof(ApprovalWorkflowResult))]
[JsonSerializable(typeof(ApprovalRouteRequest))]
[JsonSerializable(typeof(StartWorkflowRequest))]
internal partial class ApprovalsJsonContext : JsonSerializerContext;
