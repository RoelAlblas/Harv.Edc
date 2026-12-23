using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class ReviewApiTests
{
    private sealed class Fixture
    {
        public required User CoordinatorUser { get; init; }
        public required Employee Coordinator { get; init; }
        public required User ReviewerUser { get; init; }
        public required Employee Reviewer { get; init; }
        public required Employee Owner { get; init; }
        public required Guid DocumentId { get; init; }
        public required Guid RevisionId { get; init; }
        public required Guid ProjectId { get; init; }
    }

    private static async Task<Fixture> SeedAsync(ProjectApiFactory factory, HttpClient client, bool ownerIsReviewer = false)
    {
        User coordinatorUser = null!;
        User reviewerUser = null!;
        Employee coordinator = null!;
        Employee reviewer = null!;
        Employee owner = null!;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            coordinatorUser = new User("coordinator", "coordinator@example.test", "Coordinator");
            reviewerUser = new User("reviewer", "reviewer@example.test", "Reviewer");
            coordinator = new Employee("E-1", "Coordinator", coordinatorUser);
            reviewer = new Employee("E-2", "Reviewer", reviewerUser);
            owner = new Employee("E-3", "Document Owner");
            db.Employees.AddRange(coordinator, reviewer, owner);
            await db.SaveChangesAsync();
        }

        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var createResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1",
            title = "Document",
            classification = "Internal",
            projectId = project.Id,
            ownerId = ownerIsReviewer ? reviewer.Id : owner.Id
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(created);

        var revisionId = Guid.Empty;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            var document = await db.ControlledDocuments.SingleAsync(d => d.Id == created.Id);
            var revision = document.AddRevision("A", "files/a");
            db.Revisions.Add(revision);
            await db.SaveChangesAsync();
            revisionId = revision.Id;
        }

        return new Fixture
        {
            CoordinatorUser = coordinatorUser,
            Coordinator = coordinator,
            ReviewerUser = reviewerUser,
            Reviewer = reviewer,
            Owner = owner,
            DocumentId = created.Id,
            RevisionId = revisionId,
            ProjectId = project.Id
        };
    }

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

    private static string ReviewsUrl(Fixture fixture) =>
        $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/reviews";

    private static async Task<ReviewResult> StartReviewAsync(HttpClient client, Fixture fixture)
    {
        using var response = await client.PostAsJsonAsync(ReviewsUrl(fixture), new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var review = await response.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(review);
        return review;
    }

    private static async Task<RevisionStatus> RevisionStatusAsync(ProjectApiFactory factory, Guid revisionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        return (await db.Revisions.SingleAsync(revision => revision.Id == revisionId)).Status;
    }

    [Fact]
    public async Task Reviews_AcceptCompletesReviewAndApprovesRevision()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.view", "documents.create");
        var fixture = await SeedAsync(factory, client);

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        var review = await StartReviewAsync(client, fixture);
        Assert.Equal("InProgress", review.Status);
        Assert.Equal(fixture.RevisionId, review.SubjectId);
        Assert.Equal(fixture.Coordinator.Id, review.StartedById);
        var reviewerEntry = Assert.Single(review.Reviewers);
        Assert.Equal(fixture.Reviewer.Id, reviewerEntry.EmployeeId);
        Assert.Equal("Reviewer", reviewerEntry.EmployeeName);
        Assert.Equal("Pending", reviewerEntry.Decision);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));

        using var duplicate = await client.PostAsJsonAsync(ReviewsUrl(fixture), new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage", "reviews.view");
        using var commentResponse = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/comments", new { text = "Please revise section 2." });
        Assert.Equal(HttpStatusCode.Created, commentResponse.StatusCode);
        var comment = await commentResponse.Content.ReadFromJsonAsync<ReviewCommentResult>();
        Assert.NotNull(comment);
        Assert.Equal("Open", comment.Status);
        Assert.Equal(fixture.Reviewer.Id, comment.AuthorId);

        using var closeResponse = await client.PatchAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/comments/{comment.Id}", new { status = "Closed" });
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);

        using var decisionResponse = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/decision", new { decision = "Accepted" });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);
        var completed = await decisionResponse.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(completed);
        Assert.Equal("Completed", completed.Status);
        Assert.NotNull(completed.CompletedDate);
        Assert.Equal("Accepted", Assert.Single(completed.Reviewers).Decision);
        Assert.Equal(RevisionStatus.Approved, await RevisionStatusAsync(factory, fixture.RevisionId));

        using var listResponse = await client.GetAsync(ReviewsUrl(fixture));
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<ListReviewsResult>();
        Assert.NotNull(list);
        var listed = Assert.Single(list.Reviews);
        Assert.Equal("Completed", listed.Status);
        Assert.Equal("Coordinator", listed.StartedByName);
        Assert.Equal("Reviewer", Assert.Single(listed.Reviewers).EmployeeName);
        Assert.Equal("Closed", Assert.Single(listed.Comments).Status);

        using var auditScope = factory.Services.CreateScope();
        var auditDb = auditScope.ServiceProvider.GetRequiredService<EdcDbContext>();
        var auditTypes = await auditDb.AuditRecords
            .OrderBy(record => record.OccurredAt)
            .Select(record => record.EventType)
            .ToListAsync();
        Assert.Contains(nameof(DocumentCreated), auditTypes);
        Assert.Contains(nameof(ReviewStarted), auditTypes);
        Assert.Contains(nameof(ReviewCommentAdded), auditTypes);
        Assert.Contains(nameof(ReviewCommentClosed), auditTypes);
        Assert.Contains(nameof(ReviewDecisionSubmitted), auditTypes);
        Assert.Contains(nameof(ReviewCompleted), auditTypes);
        Assert.Equal(2, auditTypes.Count(type => type == nameof(RevisionStatusChanged)));
    }

    [Fact]
    public async Task Reviews_RejectMarksRevisionRejectedAndAllowsNewReview()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        var review = await StartReviewAsync(client, fixture);

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage");
        using var decisionResponse = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/decision", new { decision = "Rejected" });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);
        var rejected = await decisionResponse.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(rejected);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal(RevisionStatus.Rejected, await RevisionStatusAsync(factory, fixture.RevisionId));

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        var secondReview = await StartReviewAsync(client, fixture);
        Assert.Equal("InProgress", secondReview.Status);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task Reviews_OpenCommentBlocksApprovalUntilClosed()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        var review = await StartReviewAsync(client, fixture);

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage");
        using var commentResponse = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/comments", new { text = "Open issue." });
        var comment = await commentResponse.Content.ReadFromJsonAsync<ReviewCommentResult>();
        Assert.NotNull(comment);

        using var decisionResponse = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/decision", new { decision = "Accepted" });
        var pending = await decisionResponse.Content.ReadFromJsonAsync<ReviewResult>();
        Assert.NotNull(pending);
        Assert.Equal("InProgress", pending.Status);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));

        using var closeResponse = await client.PatchAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/comments/{comment.Id}", new { status = "Accepted" });
        Assert.Equal(HttpStatusCode.OK, closeResponse.StatusCode);
        Assert.Equal(RevisionStatus.Approved, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task Reviews_OwnerCannotReviewOwnDocument()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client, ownerIsReviewer: true);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");

        using var response = await client.PostAsJsonAsync(ReviewsUrl(fixture), new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reviews_ManualStartRejectedWhenProjectHasRoute()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create", "projects.update");
        var fixture = await SeedAsync(factory, client);

        using var routeResponse = await client.PostAsJsonAsync($"/api/projects/{fixture.ProjectId}/approval-routes", new
        {
            name = "Route",
            steps = new[]
            {
                new
                {
                    name = "Review",
                    kind = "Review",
                    completionRule = "All",
                    onRejection = "ReturnForRevision",
                    returnToStepOrder = (int?)null,
                    assignees = new[] { new { kind = "Employee", employeeId = fixture.Reviewer.Id } }
                }
            }
        });
        Assert.Equal(HttpStatusCode.Created, routeResponse.StatusCode);

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        using var response = await client.PostAsJsonAsync(ReviewsUrl(fixture), new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Reviews_NonReviewerCannotSubmitDecision()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        var review = await StartReviewAsync(client, fixture);

        using var response = await client.PostAsJsonAsync($"{ReviewsUrl(fixture)}/{review.Id}/decision", new { decision = "Accepted" });
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task Reviews_RequirePermissionsAndLinkedEmployee()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        var url = ReviewsUrl(fixture);

        client.DefaultRequestHeaders.Authorization = null;
        using var anonymous = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "documents.view");
        using var forbidden = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        using var forbiddenStart = await client.PostAsJsonAsync(url, new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenStart.StatusCode);

        await AuthorizeAsync(client, factory, "reviews.manage", "reviews.view");
        using var unlinked = await client.PostAsJsonAsync(url, new { reviewerEmployeeIds = new[] { fixture.Reviewer.Id } });
        Assert.Equal(HttpStatusCode.Conflict, unlinked.StatusCode);
    }
}
