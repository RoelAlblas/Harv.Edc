using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Application.Projects;
using Harv.Edc.Contracts;

namespace Harv.Edc.Api.Tests;

public sealed class ProjectApiTests(ProjectApiFactory factory) : IClassFixture<ProjectApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task ProjectCrudEndpoints_CreateReadUpdateAndDeleteProject()
    {
        await AuthenticateAsync();

        var createResponse = await _client.PostAsJsonAsync("/api/projects", new
        {
            projectNumber = "P-100",
            name = "Project",
            description = "Description",
        });

        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateProjectResult>();
        Assert.NotNull(created);
        Assert.Equal("P-100", created.ProjectNumber);

        var getResponse = await _client.GetAsync($"/api/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<GetProjectResult>();
        Assert.NotNull(retrieved);
        Assert.Equal(created.Id, retrieved.Id);

        var listResponse = await _client.GetAsync("/api/projects");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var projects = await listResponse.Content.ReadFromJsonAsync<ListProjectsResult>();
        Assert.NotNull(projects);
        Assert.Contains(projects.Projects, project => project.Id == created.Id);

        var filteredResponse = await _client.GetAsync("/api/projects?projectNumber=P-100");
        Assert.Equal(HttpStatusCode.OK, filteredResponse.StatusCode);
        var filtered = await filteredResponse.Content.ReadFromJsonAsync<ListProjectsResult>();
        Assert.NotNull(filtered);
        Assert.Equal(created.Id, Assert.Single(filtered.Projects).Id);
        var missingResponse = await _client.GetAsync("/api/projects?projectNumber=not-present");
        var missing = await missingResponse.Content.ReadFromJsonAsync<ListProjectsResult>();
        Assert.NotNull(missing);
        Assert.Empty(missing.Projects);

        var updateResponse = await _client.PatchAsJsonAsync($"/api/projects/{created.Id}", new
        {
            projectNumber = "P-101",
            name = "Updated project",
            description = "Updated description",
        });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);
        var updated = await updateResponse.Content.ReadFromJsonAsync<PatchProjectResult>();
        Assert.NotNull(updated);
        Assert.Equal("P-101", updated.ProjectNumber);
        Assert.Equal("Updated project", updated.Name);

        var deleteResponse = await _client.DeleteAsync($"/api/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var getDeletedResponse = await _client.GetAsync($"/api/projects/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, getDeletedResponse.StatusCode);
    }

    [Fact]
    public async Task PatchProject_UpdatesOnlyProvidedFields()
    {
        await AuthenticateAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/projects", new
        {
            projectNumber = "P-200",
            name = "Original name",
            description = "Original description",
        });
        var created = await createResponse.Content.ReadFromJsonAsync<CreateProjectResult>();
        Assert.NotNull(created);

        var patchResponse = await _client.PatchAsJsonAsync($"/api/projects/{created.Id}", new
        {
            name = "Updated name",
        });

        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var updated = await patchResponse.Content.ReadFromJsonAsync<PatchProjectResult>();
        Assert.NotNull(updated);
        Assert.Equal("P-200", updated.ProjectNumber);
        Assert.Equal("Updated name", updated.Name);
        Assert.Equal("Original description", updated.Description);
    }

    [Theory]
    [InlineData("\" \"")]
    [InlineData("42")]
    public async Task PatchProject_RejectsInvalidProvidedValues(string value)
    {
        await AuthenticateAsync();
        var request = new StringContent($"{{\"name\":{value}}}", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PatchAsync($"/api/projects/{Guid.NewGuid()}", request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PatchProject_TreatsNullAsOmitted()
    {
        await AuthenticateAsync();
        var createResponse = await _client.PostAsJsonAsync("/api/projects", new
        {
            projectNumber = "P-201",
            name = "Original name",
            description = "Original description",
        });
        var created = await createResponse.Content.ReadFromJsonAsync<CreateProjectResult>();
        Assert.NotNull(created);

        var patchResponse = await _client.PatchAsJsonAsync($"/api/projects/{created.Id}", new
        {
            name = "Updated name",
            description = (string?)null,
        });

        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var updated = await patchResponse.Content.ReadFromJsonAsync<PatchProjectResult>();
        Assert.NotNull(updated);
        Assert.Equal("Updated name", updated.Name);
        Assert.Equal("Original description", updated.Description);
    }

    [Fact]
    public async Task PatchProject_RejectsEmptyPatch()
    {
        await AuthenticateAsync();

        var response = await _client.PatchAsJsonAsync($"/api/projects/{Guid.NewGuid()}", new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(body.RootElement.GetProperty("errors").TryGetProperty("body", out _));
    }

    [Fact]
    public async Task ProjectEndpoints_RequireAuthentication()
    {
        var response = await _client.GetAsync("/api/projects");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateProject_ReturnsValidationProblemForMissingFields()
    {
        await AuthenticateAsync();

        var response = await _client.PostAsJsonAsync("/api/projects", new
        {
            projectNumber = " ",
            name = "",
            description = "",
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.True(body.RootElement.TryGetProperty("errors", out var errors));
        Assert.True(errors.TryGetProperty("ProjectNumber", out _));
        Assert.True(errors.TryGetProperty("Name", out _));
        Assert.True(errors.TryGetProperty("Description", out _));
    }

    [Fact]
    public async Task CreateProject_ReturnsBadRequestWhenBodyIsMissing()
    {
        await AuthenticateAsync();

        var response = await _client.PostAsync("/api/projects", content: null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetProject_ReturnsNotFoundForUnknownId()
    {
        await AuthenticateAsync();

        var response = await _client.GetAsync($"/api/projects/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        using var body = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("not_found", body.RootElement.GetProperty("code").GetString());
    }

    private async Task AuthenticateAsync()
    {
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", await factory.GetJwtAsync(_client));
    }
}
