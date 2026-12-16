using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class DocumentLifecycleApiTests
{
    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, params string[] permissions)
    {
        var token = await factory.GetTokenForAsync($"user-{Guid.NewGuid():N}@example.test", "user", [], permissions);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, Guid userId, params string[] permissions)
    {
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(userId, "user", "user@example.test", [], permissions, CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
    }

    private static async Task<(Guid DocumentId, Guid RevisionId)> SeedDocumentAsync(ProjectApiFactory factory, HttpClient client)
    {
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var createResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1", title = "Document", classification = "Internal", projectId = project.Id
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(created);

        Guid revisionId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var document = await db.ControlledDocuments.SingleAsync(d => d.Id == created.Id);
            var revision = document.AddRevision("A", "files/a");
            db.Revisions.Add(revision);
            await db.SaveChangesAsync();
            revisionId = revision.Id;
        }
        return (created.Id, revisionId);
    }

    [Fact]
    public async Task Classifications_ReturnsControlledList()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view");

        using var response = await client.GetAsync("/api/documents/classifications");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var classifications = await response.Content.ReadFromJsonAsync<List<string>>();
        Assert.NotNull(classifications);
        Assert.Contains("Internal", classifications);
    }

    [Fact]
    public async Task Create_RejectsUnknownClassification()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var project = new Project("P-1", "Project", "Description");
        await factory.Projects.AddAsync(project);

        using var response = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-9", title = "Document", classification = "NotARealType", projectId = project.Id
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Patch_SetsReviewDateAndRetention()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create", "documents.update");
        var (documentId, _) = await SeedDocumentAsync(factory, client);

        var nextReview = DateTimeOffset.UtcNow.AddYears(1);
        using var patch = await client.PatchAsJsonAsync($"/api/documents/{documentId}", new
        {
            nextReviewDate = nextReview, retentionDays = 365
        });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        var patched = await patch.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(patched);
        Assert.Equal(365, patched.RetentionDays);
        Assert.NotNull(patched.NextReviewDate);

        using var clear = await client.PatchAsJsonAsync($"/api/documents/{documentId}", new
        {
            clearNextReviewDate = true, retentionDays = 0
        });
        Assert.Equal(HttpStatusCode.OK, clear.StatusCode);
        var cleared = await clear.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(cleared);
        Assert.Null(cleared.NextReviewDate);
        Assert.Null(cleared.RetentionDays);
    }

    [Fact]
    public async Task WithdrawAndReactivate_ToggleDocumentStatus()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var userId = Guid.NewGuid();
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var user = new User("actor", "actor@example.test", "Actor");
            db.Users.Add(user);
            db.Employees.Add(new Employee("E-1", "Actor", user));
            await db.SaveChangesAsync();
            userId = user.Id;
        }
        await AuthorizeAsync(client, factory, userId, "documents.view", "documents.create", "documents.update");
        var (documentId, _) = await SeedDocumentAsync(factory, client);

        using var withdraw = await client.PostAsJsonAsync($"/api/documents/{documentId}/withdraw", new { reason = "No longer used" });
        Assert.Equal(HttpStatusCode.OK, withdraw.StatusCode);
        var withdrawn = await withdraw.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(withdrawn);
        Assert.Equal("Withdrawn", withdrawn.Status);

        using var duplicateWithdraw = await client.PostAsJsonAsync($"/api/documents/{documentId}/withdraw", new { reason = "again" });
        Assert.Equal(HttpStatusCode.Conflict, duplicateWithdraw.StatusCode);

        using var reactivate = await client.PostAsJsonAsync($"/api/documents/{documentId}/reactivate", new { reason = "needed again" });
        Assert.Equal(HttpStatusCode.OK, reactivate.StatusCode);
        var reactivated = await reactivate.Content.ReadFromJsonAsync<DocumentResult>();
        Assert.NotNull(reactivated);
        Assert.Equal("Active", reactivated.Status);
    }

    [Fact]
    public async Task StartReview_AcceptsDueDate()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        User coordinatorUser = null!;
        Employee coordinator = null!;
        Employee reviewer = null!;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            coordinatorUser = new User("coordinator", "coordinator@example.test", "Coordinator");
            coordinator = new Employee("E-1", "Coordinator", coordinatorUser);
            reviewer = new Employee("E-2", "Reviewer");
            db.Users.Add(coordinatorUser);
            db.Employees.AddRange(coordinator, reviewer);
            await db.SaveChangesAsync();
        }
        await AuthorizeAsync(client, factory, coordinatorUser.Id, "documents.create", "reviews.manage");
        var (documentId, revisionId) = await SeedDocumentAsync(factory, client);

        var due = DateTimeOffset.UtcNow.AddDays(14);
        using var response = await client.PostAsJsonAsync(
            $"/api/documents/{documentId}/revisions/{revisionId}/reviews",
            new { reviewerEmployeeIds = new[] { reviewer.Id }, dueDate = due });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var review = await response.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(review);
        Assert.Equal(due, review.DueDate);

        using var pastDue = await client.PostAsJsonAsync(
            $"/api/documents/{documentId}/revisions/{revisionId}/reviews",
            new { reviewerEmployeeIds = new[] { reviewer.Id }, dueDate = DateTimeOffset.UtcNow.AddDays(-1) });
        Assert.Equal(HttpStatusCode.BadRequest, pastDue.StatusCode);
    }

    [Fact]
    public async Task Comments_RoundTripAnchorAndParent()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        User coordinatorUser = null!;
        User reviewerUser = null!;
        Employee reviewer = null!;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            coordinatorUser = new User("coordinator", "coordinator@example.test", "Coordinator");
            reviewerUser = new User("reviewer", "reviewer@example.test", "Reviewer");
            reviewer = new Employee("E-2", "Reviewer", reviewerUser);
            db.Users.Add(coordinatorUser);
            db.Users.Add(reviewerUser);
            db.Employees.AddRange(new Employee("E-1", "Coordinator", coordinatorUser), reviewer);
            await db.SaveChangesAsync();
        }
        await AuthorizeAsync(client, factory, coordinatorUser.Id, "documents.create", "reviews.manage");
        var (documentId, revisionId) = await SeedDocumentAsync(factory, client);
        var reviewsUrl = $"/api/documents/{documentId}/revisions/{revisionId}/reviews";

        using var startResponse = await client.PostAsJsonAsync(reviewsUrl, new { reviewerEmployeeIds = new[] { reviewer.Id } });
        var review = await startResponse.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(review);

        await AuthorizeAsync(client, factory, reviewerUser.Id, "reviews.manage");
        using var commentResponse = await client.PostAsJsonAsync($"{reviewsUrl}/{review.Id}/comments",
            new { text = "Please revise section 2.", anchor = "page 3" });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<ReviewCommentResult>();
        Assert.NotNull(comment);
        Assert.Equal("page 3", comment.Anchor);

        using var replyResponse = await client.PostAsJsonAsync($"{reviewsUrl}/{review.Id}/comments",
            new { text = "Agreed, will fix.", parentCommentId = comment.Id });
        Assert.Equal(HttpStatusCode.Created, replyResponse.StatusCode);
        var reply = await replyResponse.Content.ReadFromJsonAsync<ReviewCommentResult>();
        Assert.NotNull(reply);
        Assert.Equal(comment.Id, reply.ParentCommentId);

        using var badParent = await client.PostAsJsonAsync($"{reviewsUrl}/{review.Id}/comments",
            new { text = "Dangling", parentCommentId = Guid.NewGuid() });
        Assert.Equal(HttpStatusCode.Conflict, badParent.StatusCode);
    }

    [Fact]
    public async Task UnitOfWork_PersistsProcessedOutboxMessages()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        await SeedDocumentAsync(factory, client);

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        var messages = await db.OutboxMessages.ToListAsync();
        Assert.NotEmpty(messages);
        Assert.All(messages, message => Assert.NotNull(message.ProcessedOnUtc));
    }
}
