using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Projects;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class RevisionApiTests
{
    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, params string[] permissions)
    {
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(Guid.NewGuid(), "user", "user@example.test", [], permissions, CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
    }

    private static async Task<Guid> CreateDocumentAsync(ProjectApiFactory factory, HttpClient client)
    {
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var response = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1",
            title = "Document",
            classification = "Internal",
            projectId = project.Id
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(created);
        return created.Id;
    }

    [Fact]
    public async Task Revisions_CreateReadPatchDelete()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update", "documents.delete");
        var documentId = await CreateDocumentAsync(factory, client);

        using var createResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId,
            revisionNumber = "A",
            fileReference = "files/a"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(created);
        Assert.Equal(documentId, created.DocumentId);
        Assert.Equal("D-1", created.DocumentNumber);
        Assert.Equal("A", created.RevisionNumber);
        Assert.Equal("Draft", created.Status);

        using var duplicate = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId,
            revisionNumber = "A",
            fileReference = "files/other"
        });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        using var listResponse = await client.GetAsync("/api/revisions");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<ListRevisionsResult>();
        Assert.NotNull(list);
        var item = Assert.Single(list.Revisions);
        Assert.Equal(created.Id, item.Id);
        Assert.Equal("D-1", item.DocumentNumber);

        using var filteredResponse = await client.GetAsync($"/api/revisions?documentId={documentId}");
        var filtered = await filteredResponse.Content.ReadFromJsonAsync<ListRevisionsResult>();
        Assert.NotNull(filtered);
        Assert.Single(filtered.Revisions);
        using var otherDocumentFilter = await client.GetAsync($"/api/revisions?documentId={Guid.NewGuid()}");
        var otherFiltered = await otherDocumentFilter.Content.ReadFromJsonAsync<ListRevisionsResult>();
        Assert.NotNull(otherFiltered);
        Assert.Empty(otherFiltered.Revisions);

        using var getResponse = await client.GetAsync($"/api/revisions/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        var retrieved = await getResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(retrieved);
        Assert.Equal("files/a", retrieved.FileReference);

        using var patchResponse = await client.PatchAsJsonAsync($"/api/revisions/{created.Id}", new
        {
            revisionNumber = "A.1",
            fileReference = "files/a1",
            metadata = "draft-notes"
        });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);
        var patched = await patchResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(patched);
        Assert.Equal("A.1", patched.RevisionNumber);
        Assert.Equal("files/a1", patched.FileReference);
        Assert.Equal("draft-notes", patched.Metadata);

        using var deleteResponse = await client.DeleteAsync($"/api/revisions/{created.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        using var afterDelete = await client.GetAsync($"/api/revisions/{created.Id}");
        Assert.Equal(HttpStatusCode.NotFound, afterDelete.StatusCode);
    }

    [Fact]
    public async Task Revisions_DeleteRejectsNonDraft()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.delete");
        var documentId = await CreateDocumentAsync(factory, client);

        using var createResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId,
            revisionNumber = "A",
            fileReference = "files/a"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(created);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
            var revision = await db.Revisions.FindAsync(created.Id);
            Assert.NotNull(revision);
            revision.StartReview();
            await db.SaveChangesAsync();
        }

        using var deleteResponse = await client.DeleteAsync($"/api/revisions/{created.Id}");
        Assert.Equal(HttpStatusCode.Conflict, deleteResponse.StatusCode);
        using var stillThere = await client.GetAsync($"/api/revisions/{created.Id}");
        Assert.Equal(HttpStatusCode.OK, stillThere.StatusCode);
    }

    [Fact]
    public async Task RevisionEndpoints_RequireTheirOwnPermissions()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view");

        using var read = await client.GetAsync("/api/revisions");
        using var create = await client.PostAsJsonAsync("/api/revisions", new { });
        using var update = await client.PatchAsJsonAsync($"/api/revisions/{Guid.NewGuid()}", new { revisionNumber = "B" });
        using var delete = await client.DeleteAsync($"/api/revisions/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, update.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, delete.StatusCode);
    }

    [Fact]
    public async Task Audit_ListsRecordedEventsForAdminsOnly()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create");
        var documentId = await CreateDocumentAsync(factory, client);

        using var forbidden = await client.GetAsync("/api/audit");
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var admin = await issuer.CreateTokenAsync(Guid.NewGuid(), "admin", "admin@example.test", ["admin"], [], CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);

        using var response = await client.GetAsync("/api/audit");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ListAuditRecordsResult>();
        Assert.NotNull(result);
        var record = Assert.Single(result.Records, r => r.EventType == "DocumentCreated");
        Assert.Equal(documentId, record.SubjectId);
        Assert.Contains(documentId.ToString(), record.Payload, StringComparison.OrdinalIgnoreCase);

        using var filtered = await client.GetAsync($"/api/audit?subjectId={documentId}");
        var filteredResult = await filtered.Content.ReadFromJsonAsync<ListAuditRecordsResult>();
        Assert.NotNull(filteredResult);
        Assert.All(filteredResult.Records, r => Assert.Equal(documentId, r.SubjectId));
    }
}
