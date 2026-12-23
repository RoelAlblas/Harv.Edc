using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Harv.Edc.Api.Tests;

public sealed class DocumentApiTests
{
    [Fact]
    public async Task Documents_CreateAndReadWithProjectAndRevisions()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var token = await factory.GetTokenForAsync("user@example.test", "user", [],
            ["documents.view", "documents.create", "documents.update"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);

        using var invalid = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1", title = "Document", classification = "Internal", projectId = Guid.Empty
        });
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);

        using var response = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1", title = "Document", classification = "Internal", projectId = project.Id
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(created);
        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(project.Id, created.ProjectId);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var document = await db.ControlledDocuments.SingleAsync(d => d.Id == created.Id);
            db.Revisions.Add(document.AddRevision("A", "files/a"));
            await db.SaveChangesAsync();
        }

        using var listResponse = await client.GetAsync("/api/documents");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(list);
        var item = Assert.Single(list.Documents);
        Assert.Equal(created.Id, item.Id);
        Assert.Equal("P-1", item.ProjectNumber);
        Assert.Equal("Project one", item.ProjectName);
        Assert.Equal(1, item.RevisionCount);

        using var filteredResponse = await client.GetAsync($"/api/documents?projectId={project.Id}");
        Assert.Equal(HttpStatusCode.OK, filteredResponse.StatusCode);
        var filtered = await filteredResponse.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(filtered);
        Assert.Equal(created.Id, Assert.Single(filtered.Documents).Id);

        using var getResponse = await client.GetAsync($"/api/documents/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(retrieved);
        Assert.Equal("Project one", retrieved.ProjectName);
        Assert.Equal(1, retrieved.RevisionCount);

        using var patchResponse = await client.PatchAsJsonAsync($"/api/documents/{created.Id}", new { title = "Updated" });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var updated = await patchResponse.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(updated);
        Assert.Equal("Updated", updated.Title);
        Assert.Equal("P-1", updated.ProjectNumber);
        Assert.Equal(1, updated.RevisionCount);

        var otherProject = new Project("P-2", "Project two", "Description");
        await factory.Projects.AddAsync(otherProject);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Projects.Add(otherProject);
            await db.SaveChangesAsync();
        }

        using var emptyProject = await client.PatchAsJsonAsync($"/api/documents/{created.Id}", new { projectId = Guid.Empty, title = "Invalid" });
        Assert.Equal(HttpStatusCode.BadRequest, emptyProject.StatusCode);
        using var missingProject = await client.PatchAsJsonAsync($"/api/documents/{created.Id}", new { projectId = Guid.NewGuid(), title = "Invalid" });
        Assert.Equal(HttpStatusCode.NotFound, missingProject.StatusCode);
        using var afterInvalid = await client.GetAsync($"/api/documents/{created.Id}");
        var unchanged = await afterInvalid.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(unchanged);
        Assert.Equal(project.Id, unchanged.ProjectId);
        Assert.Equal("Updated", unchanged.Title);

        using var moveResponse = await client.PatchAsJsonAsync($"/api/documents/{created.Id}", new { projectId = otherProject.Id });
        Assert.Equal(HttpStatusCode.OK, moveResponse.StatusCode);
        var moved = await moveResponse.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(moved);
        Assert.Equal(otherProject.Id, moved.ProjectId);
        Assert.Equal("P-2", moved.ProjectNumber);
        Assert.Equal("Project two", moved.ProjectName);
        Assert.Equal("Updated", moved.Title);
        Assert.Equal(1, moved.RevisionCount);

        using var movedRead = await client.GetAsync($"/api/documents/{created.Id}");
        var persisted = await movedRead.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(persisted);
        Assert.Equal(otherProject.Id, persisted.ProjectId);
        Assert.Equal(1, persisted.RevisionCount);
        using var oldProjectList = await client.GetAsync($"/api/documents?projectId={project.Id}");
        var oldDocuments = await oldProjectList.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(oldDocuments);
        Assert.Empty(oldDocuments.Documents);
        using var newProjectList = await client.GetAsync($"/api/documents?projectId={otherProject.Id}");
        var newDocuments = await newProjectList.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(newDocuments);
        Assert.Equal(created.Id, Assert.Single(newDocuments.Documents).Id);
    }

    [Fact]
    public async Task Documents_ListSupportsServerSidePagingSearchAndSort()
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRepository<Project>>();
            services.AddScoped<IRepository<Project>, GenericRepository<Project>>();
        }));
        using var client = factory.CreateClient();
        var token = await root.GetTokenForAsync("user@example.test", "user", [],
            ["documents.view", "documents.create"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var project = new Project("P-1", "Project one", "Description");
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Projects.Add(project);
            await db.SaveChangesAsync();
        }

        foreach (var (number, title) in new[] { ("D-A", "Alpha"), ("D-B", "Middle"), ("D-C", "Zulu") })
        {
            using var response = await client.PostAsJsonAsync("/api/documents", new
            {
                documentNumber = number, title, classification = "Internal", projectId = project.Id
            });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var pageResponse = await client.GetAsync("/api/documents?page=2&pageSize=2&sortBy=documentnumber");
        Assert.Equal(HttpStatusCode.OK, pageResponse.StatusCode);
        var page = await pageResponse.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(page);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
        Assert.Equal("D-C", Assert.Single(page.Documents).DocumentNumber);

        using var sortedResponse = await client.GetAsync("/api/documents?sortBy=title&descending=true");
        var sorted = await sortedResponse.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(sorted);
        Assert.Equal("Zulu", sorted.Documents[0].Title);

        using var searchResponse = await client.GetAsync("/api/documents?search=Alpha");
        var searched = await searchResponse.Content.ReadFromJsonAsync<ListDocumentsResult>();
        Assert.NotNull(searched);
        Assert.Equal(1, searched.TotalCount);
        Assert.Equal("D-A", Assert.Single(searched.Documents).DocumentNumber);

        using var invalidSort = await client.GetAsync("/api/documents?sortBy=bogus");
        Assert.Equal(HttpStatusCode.BadRequest, invalidSort.StatusCode);
        using var invalidPage = await client.GetAsync("/api/documents?page=0");
        Assert.Equal(HttpStatusCode.BadRequest, invalidPage.StatusCode);
    }

    [Fact]
    public async Task PatchDocument_ReassignsProjectWithEfRepositories()
    {
        using var root = new ProjectApiFactory();
        using var factory = root.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRepository<Project>>();
            services.AddScoped<IRepository<Project>, GenericRepository<Project>>();
        }));
        using var client = factory.CreateClient();
        var first = new Project("P-1", "First", "Description");
        var second = new Project("P-2", "Second", "Description");
        var document = new ControlledDocument("D-1", "Title", "Internal", first);
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            db.Projects.AddRange(first, second);
            db.ControlledDocuments.Add(document);
            await db.SaveChangesAsync();
        }
        var token = await root.GetTokenForAsync("user@example.test", "user", [],
            ["documents.view", "documents.update"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.PatchAsJsonAsync($"/api/documents/{document.Id}", new { projectId = second.Id });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(result);
        Assert.Equal(second.Id, result.ProjectId);
        Assert.Equal("P-2", result.ProjectNumber);
        using var verifyScope = factory.Services.CreateScope();
        var stored = await verifyScope.ServiceProvider.GetRequiredService<EdcDbContext>().ControlledDocuments.SingleAsync();
        Assert.Equal(second.Id, stored.ProjectId);
        Assert.Equal("Second", stored.Project.Name);
    }

    [Fact]
    public async Task DocumentEndpoints_RequireTheirOwnPermissions()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var token = await factory.GetTokenForAsync("user@example.test", "user", [],
            ["documents.view"]);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var read = await client.GetAsync("/api/documents");
        using var create = await client.PostAsJsonAsync("/api/documents", new { });
        using var update = await client.PatchAsJsonAsync($"/api/documents/{Guid.NewGuid()}", new { title = "Title" });
        using var delete = await client.DeleteAsync($"/api/documents/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }
}
