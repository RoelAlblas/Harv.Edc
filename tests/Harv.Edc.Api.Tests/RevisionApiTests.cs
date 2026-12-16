using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class RevisionApiTests
{
    private static async Task<Employee> SeedEmployeeAsync(ProjectApiFactory factory, string name)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
        var user = new User($"user-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.test", name);
        var employee = new Employee($"E-{Guid.NewGuid():N}"[..10], name, user);
        db.Users.Add(user);
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, params string[] permissions)
    {
        var employee = await SeedEmployeeAsync(factory, "Test User");
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(employee.UserId!.Value, "user", "user@example.test", [], permissions, CancellationToken.None);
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

    private static async Task<RevisionResult> CreateRevisionAsync(HttpClient client, Guid documentId, string revisionNumber)
    {
        using var response = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId,
            revisionNumber,
            fileReference = $"files/{revisionNumber}"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(created);
        return created;
    }

    private static async Task ApproveRevisionAsync(ProjectApiFactory factory, Guid revisionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
        var revision = await db.Revisions.FindAsync(revisionId);
        Assert.NotNull(revision);
        revision.StartReview();
        revision.Approve();
        await db.SaveChangesAsync();
    }

    private static async Task<RevisionResult> TransitionAsync(HttpClient client, Guid revisionId, string transition, string reason)
    {
        using var response = await client.PostAsJsonAsync($"/api/revisions/{revisionId}/{transition}", new { reason });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(result);
        return result;
    }

    [Fact]
    public async Task Lifecycle_ReleaseObsoleteArchiveCancel_WithReason()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var documentId = await CreateDocumentAsync(factory, client);
        var revision = await CreateRevisionAsync(client, documentId, "A");
        await ApproveRevisionAsync(factory, revision.Id);

        var released = await TransitionAsync(client, revision.Id, "release", "ready for use");
        Assert.Equal("Released", released.Status);

        var obsoleted = await TransitionAsync(client, revision.Id, "obsolete", "replaced by next revision");
        Assert.Equal("Obsolete", obsoleted.Status);

        var archived = await TransitionAsync(client, revision.Id, "archive", "retention ended");
        Assert.Equal("Archived", archived.Status);

        var draft = await CreateRevisionAsync(client, documentId, "B");
        var cancelled = await TransitionAsync(client, draft.Id, "cancel", "no longer needed");
        Assert.Equal("Cancelled", cancelled.Status);
    }

    [Fact]
    public async Task Lifecycle_TransitionsRequireReason()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var documentId = await CreateDocumentAsync(factory, client);
        var revision = await CreateRevisionAsync(client, documentId, "A");
        await ApproveRevisionAsync(factory, revision.Id);

        foreach (var transition in new[] { "release", "obsolete", "archive", "cancel" })
        {
            using var missing = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/{transition}", new { });
            Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
            using var blank = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/{transition}", new { reason = " " });
            Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        }
    }

    [Fact]
    public async Task Lifecycle_WrongStateReturnsConflict()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var documentId = await CreateDocumentAsync(factory, client);
        var revision = await CreateRevisionAsync(client, documentId, "A");

        foreach (var transition in new[] { "release", "obsolete", "archive" })
        {
            using var response = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/{transition}", new { reason = "test" });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        }

        await ApproveRevisionAsync(factory, revision.Id);
        await TransitionAsync(client, revision.Id, "release", "go live");

        using var cancelled = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/cancel", new { reason = "test" });
        Assert.Equal(HttpStatusCode.Conflict, cancelled.StatusCode);
    }

    [Fact]
    public async Task Lifecycle_OnlyOneReleasedRevisionPerDocument()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var documentId = await CreateDocumentAsync(factory, client);
        var first = await CreateRevisionAsync(client, documentId, "A");
        await ApproveRevisionAsync(factory, first.Id);
        await TransitionAsync(client, first.Id, "release", "first release");

        var second = await CreateRevisionAsync(client, documentId, "B");
        await ApproveRevisionAsync(factory, second.Id);
        var released = await TransitionAsync(client, second.Id, "release", "second release");
        Assert.Equal("Released", released.Status);

        using var getFirst = await client.GetAsync($"/api/revisions/{first.Id}");
        var firstAfter = await getFirst.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(firstAfter);
        Assert.Equal("Obsolete", firstAfter.Status);
    }

    [Fact]
    public async Task Lifecycle_AuditTrailContainsTransitionReason()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var documentId = await CreateDocumentAsync(factory, client);
        var revision = await CreateRevisionAsync(client, documentId, "A");
        await ApproveRevisionAsync(factory, revision.Id);
        await TransitionAsync(client, revision.Id, "release", "approved by QA");

        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var admin = await issuer.CreateTokenAsync(Guid.NewGuid(), "admin", "admin@example.test", ["admin"], [], CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);

        using var response = await client.GetAsync($"/api/audit?subjectId={revision.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ListAuditRecordsResult>();
        Assert.NotNull(result);
        var release = Assert.Single(result.Records,
            r => r.EventType == "RevisionStatusChanged" && r.Payload.Contains("\"toStatus\":\"Released\""));
        Assert.Contains("approved by QA", release.Payload);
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

public sealed class RevisionDetailApiTests
{
    private static async Task<Employee> SeedEmployeeAsync(ProjectApiFactory factory, string name)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
        var user = new User($"user-{Guid.NewGuid():N}", $"{Guid.NewGuid():N}@example.test", name);
        var employee = new Employee($"E-{Guid.NewGuid():N}"[..10], name, user);
        db.Users.Add(user);
        db.Employees.Add(employee);
        await db.SaveChangesAsync();
        return employee;
    }

    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, params string[] permissions)
    {
        var employee = await SeedEmployeeAsync(factory, "Test User");
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(employee.UserId!.Value, "user", "user@example.test", [], permissions, CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
    }

    [Fact]
    public async Task CreateAndRelease_CarryChangeReasonCancelledReasonAndEffectiveDate()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");

        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var docResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-9",
            title = "External document",
            classification = "Internal",
            projectId = project.Id,
            origin = "Supplier ACME"
        });
        Assert.Equal(HttpStatusCode.Created, docResponse.StatusCode);
        var document = await docResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(document);
        Assert.Equal("Supplier ACME", document.Origin);

        using var createResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId = document.Id,
            revisionNumber = "A",
            fileReference = "files/a",
            changeReason = "Adopted from supplier revision 3"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(created);
        Assert.Equal("Adopted from supplier revision 3", created.ChangeReason);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
            var revision = await db.Revisions.FindAsync(created.Id);
            Assert.NotNull(revision);
            revision.StartReview();
            revision.Approve();
            await db.SaveChangesAsync();
        }

        var effective = new DateTimeOffset(2027, 2, 1, 0, 0, 0, TimeSpan.Zero);
        using var releaseResponse = await client.PostAsJsonAsync($"/api/revisions/{created.Id}/release", new
        {
            reason = "ready for use",
            effectiveDate = effective
        });
        Assert.Equal(HttpStatusCode.OK, releaseResponse.StatusCode);
        var released = await releaseResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(released);
        Assert.Equal("Released", released.Status);
        Assert.Equal(effective, released.EffectiveDate);
    }

    [Fact]
    public async Task Cancel_StoresCancelledReason()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");

        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var docResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-10",
            title = "Document",
            classification = "Internal",
            projectId = project.Id
        });
        var document = await docResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(document);

        using var createResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId = document.Id,
            revisionNumber = "A",
            fileReference = "files/a"
        });
        var created = await createResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(created);

        using var cancelResponse = await client.PostAsJsonAsync($"/api/revisions/{created.Id}/cancel", new
        {
            reason = "no longer needed"
        });
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        var cancelled = await cancelResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(cancelled);
        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("no longer needed", cancelled.CancelledReason);
    }
}
