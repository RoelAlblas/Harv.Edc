using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts;

namespace Harv.Edc.Clients.Blazor.Projects;

public sealed record ProjectRow(Guid Id, string ProjectNumber, string Name, string Description);
public sealed record ProjectPage(IReadOnlyList<ProjectRow> Projects, int TotalCount);
public sealed record ProjectQuery(int Page, int PageSize, string? Search = null, string? SortBy = null, bool Descending = false);
public sealed record ProjectRequest(string? ProjectNumber, string? Name, string? Description);
public sealed record ProjectPatchRequest(string? ProjectNumber, string? Name, string? Description);

public sealed class ProjectsClient(HttpClient http)
{
    private static readonly ProjectsJsonContext Json = ProjectsJsonContext.Default;

    public async Task<ProjectPage> LoadPageAsync(ProjectQuery query, CancellationToken cancellationToken = default)
    {
        var queryString = string.IsNullOrWhiteSpace(query.Search) ? "" : "?projectNumber=" + Uri.EscapeDataString(query.Search.Trim());
        var result = await GetAsync("api/projects" + queryString, Json.ListProjectsResult, cancellationToken);
        var allProjects = result.Projects.Select(x => new ProjectRow(x.Id, x.ProjectNumber, x.Name, x.Description)).ToList();

        // Client-side pagination since API doesn't support it yet
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            allProjects = allProjects.Where(x => x.ProjectNumber.Contains(query.Search!, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var totalCount = allProjects.Count;
        var pagedProjects = allProjects
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return new(pagedProjects, totalCount);
    }

    public async Task<ProjectRow> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync($"api/projects/{id}", Json.GetProjectResult, cancellationToken);
        return new ProjectRow(result.Id, result.ProjectNumber, result.Name, result.Description);
    }

    public async Task<ProjectRow> CreateAsync(ProjectRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/projects", request, Json.ProjectRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.CreateProjectResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return new ProjectRow(result.Id, result.ProjectNumber, result.Name, result.Description);
    }

    public async Task<ProjectRow> UpdateAsync(Guid id, ProjectPatchRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PatchAsJsonAsync($"api/projects/{id}", request, Json.ProjectPatchRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.PatchProjectResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return new ProjectRow(result.Id, result.ProjectNumber, result.Name, result.Description);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/projects/{id}", cancellationToken);
        EnsureSuccess(response);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        if (result is ListProjectsResult { Projects: null })
            throw new JsonException("The API response is missing its record list.");
        return result;
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListProjectsResult))]
[JsonSerializable(typeof(GetProjectResult))]
[JsonSerializable(typeof(CreateProjectResult))]
[JsonSerializable(typeof(PatchProjectResult))]
[JsonSerializable(typeof(IReadOnlyList<ListProjectsResult.Item>), TypeInfoPropertyName = "ProjectItems")]
[JsonSerializable(typeof(ListProjectsResult.Item), TypeInfoPropertyName = "ProjectItem")]
[JsonSerializable(typeof(ProjectRequest))]
[JsonSerializable(typeof(ProjectPatchRequest))]
internal partial class ProjectsJsonContext : JsonSerializerContext;
