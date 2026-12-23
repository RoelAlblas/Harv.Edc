using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class ApprovalApiTests
{
    private sealed class Fixture
    {
        public required Project Project { get; init; }
        public required User CoordinatorUser { get; init; }
        public required Employee Coordinator { get; init; }
        public required User ReviewerUser { get; init; }
        public required Employee Reviewer { get; init; }
        public required Employee Owner { get; init; }
        public required Guid DocumentId { get; init; }
        public required Guid RevisionId { get; init; }
    }

    private static async Task<Fixture> SeedAsync(ProjectApiFactory factory, HttpClient client)
    {
        User coordinatorUser = null!;
        User reviewerUser = null!;
        Employee coordinator = null!;
        Employee reviewer = null!;
        Employee owner = null!;
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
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

        using var createResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1",
            title = "Document",
            classification = "Internal",
            projectId = project.Id,
            ownerId = owner.Id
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
            Project = project,
            CoordinatorUser = coordinatorUser,
            Coordinator = coordinator,
            ReviewerUser = reviewerUser,
            Reviewer = reviewer,
            Owner = owner,
            DocumentId = created.Id,
            RevisionId = revisionId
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

    private static string RoutesUrl(Fixture fixture) => $"/api/projects/{fixture.Project.Id}/approval-routes";

    private static string WorkflowsUrl(Fixture fixture) =>
        $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/approval-workflows";

    private static object RouteBody(string name, params object[] steps) => new { name, steps };

    private static object Step(string name, string kind, object[] assignees, string onRejection = "ReturnForRevision", int? returnToStepOrder = null, string completionRule = "All") =>
        new { name, kind, completionRule, onRejection, returnToStepOrder, assignees };

    private static object EmployeeAssignee(Guid employeeId) => new { kind = "Employee", employeeId };

    private static object SymbolicAssignee(string kind) => new { kind, employeeId = (Guid?)null };

    private static async Task<ApprovalRouteResult> CreateRouteAsync(HttpClient client, Fixture fixture, params object[] steps)
    {
        using var response = await client.PostAsJsonAsync(RoutesUrl(fixture), RouteBody("Standard route", steps));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var route = await response.Content.ReadFromJsonAsync<ApprovalRouteResult>();
        Assert.NotNull(route);
        return route;
    }

    private static async Task<RevisionStatus> RevisionStatusAsync(ProjectApiFactory factory, Guid revisionId)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        return (await db.Revisions.SingleAsync(revision => revision.Id == revisionId)).Status;
    }

    private static async Task<ApprovalWorkflowResult> GetWorkflowAsync(HttpClient client, Fixture fixture)
    {
        var list = await client.GetFromJsonAsync<ListApprovalWorkflowsResult>(WorkflowsUrl(fixture));
        Assert.NotNull(list);
        return Assert.Single(list.Workflows);
    }

    [Fact]
    public async Task ApprovalRoutes_CrudFlow()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create", "projects.update", "projects.view");
        var fixture = await SeedAsync(factory, client);

        var route = await CreateRouteAsync(client, fixture,
            Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)]),
            Step("Owner sign-off", "Approval", [SymbolicAssignee("Initiator")]));
        Assert.Equal("Standard route", route.Name);
        Assert.Equal("Project", route.ScopeType);
        Assert.Equal(fixture.Project.Id, route.ScopeId);
        Assert.Equal(2, route.Steps.Count);
        Assert.Equal("Review", route.Steps[0].Kind);
        Assert.Equal("Approval", route.Steps[1].Kind);
        Assert.Equal("Initiator", route.Steps[1].Assignees[0].Kind);

        using var listResponse = await client.GetAsync(RoutesUrl(fixture));
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<ListApprovalRoutesResult>();
        Assert.NotNull(list);
        Assert.Single(list.Routes);

        using var globalResponse = await client.GetAsync("/api/approval-routes");
        Assert.Equal(HttpStatusCode.OK, globalResponse.StatusCode);
        var global = await globalResponse.Content.ReadFromJsonAsync<ListApprovalRoutesResult>();
        Assert.NotNull(global);
        Assert.Contains(global.Routes, listed => listed.Id == route.Id);

        using var getResponse = await client.GetAsync($"{RoutesUrl(fixture)}/{route.Id}");
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        using var updateResponse = await client.PatchAsJsonAsync($"{RoutesUrl(fixture)}/{route.Id}",
            RouteBody("Renamed route", Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)])));
        Assert.True(updateResponse.StatusCode == HttpStatusCode.OK, await updateResponse.Content.ReadAsStringAsync());
        var updated = await updateResponse.Content.ReadFromJsonAsync<ApprovalRouteResult>();
        Assert.NotNull(updated);
        Assert.Equal("Renamed route", updated.Name);
        Assert.Single(updated.Steps);

        using var deleteResponse = await client.DeleteAsync($"{RoutesUrl(fixture)}/{route.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        using var goneResponse = await client.GetAsync($"{RoutesUrl(fixture)}/{route.Id}");
        Assert.Equal(HttpStatusCode.NotFound, goneResponse.StatusCode);
    }

    [Fact]
    public async Task ApprovalRoutes_RequirePermissions()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create", "projects.update", "projects.view");
        var fixture = await SeedAsync(factory, client);
        var route = await CreateRouteAsync(client, fixture, Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)]));

        client.DefaultRequestHeaders.Authorization = null;
        using var anonymous = await client.GetAsync(RoutesUrl(fixture));
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        await AuthorizeAsync(client, factory, "documents.view");
        using var forbiddenList = await client.GetAsync(RoutesUrl(fixture));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenList.StatusCode);
        using var forbiddenCreate = await client.PostAsJsonAsync(RoutesUrl(fixture), RouteBody("Route", Step("Step", "Review", [EmployeeAssignee(fixture.Reviewer.Id)])));
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        await AuthorizeAsync(client, factory, "projects.view");
        using var forbiddenDelete = await client.DeleteAsync($"{RoutesUrl(fixture)}/{route.Id}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDelete.StatusCode);
    }

    [Fact]
    public async Task ApprovalWorkflow_RunsStepsSequentiallyUntilApproved()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "projects.update", "projects.view");
        var route = await CreateRouteAsync(client, fixture,
            Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)]),
            Step("Initiator sign-off", "Approval", [SymbolicAssignee("Initiator")]));

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage", "reviews.view");
        using var startResponse = await client.PostAsJsonAsync(WorkflowsUrl(fixture), new { routeId = route.Id });
        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
        var workflow = await startResponse.Content.ReadFromJsonAsync<ApprovalWorkflowResult>();
        Assert.NotNull(workflow);
        Assert.Equal("InProgress", workflow.Status);
        Assert.Equal("Standard route", workflow.RouteName);
        Assert.Equal(2, workflow.Steps.Count);
        Assert.Equal("InProgress", workflow.Steps[0].Status);
        Assert.NotNull(workflow.Steps[0].ReviewId);
        Assert.Equal("Pending", workflow.Steps[1].Status);
        Assert.Null(workflow.Steps[1].ReviewId);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage", "reviews.view");
        using var decisionResponse = await client.PostAsJsonAsync(
            $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/reviews/{workflow.Steps[0].ReviewId}/decision",
            new { decision = "Accepted" });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);

        var afterFirst = await GetWorkflowAsync(client, fixture);
        Assert.Equal("Completed", afterFirst.Steps[0].Status);
        Assert.Equal("InProgress", afterFirst.Steps[1].Status);
        Assert.NotNull(afterFirst.Steps[1].ReviewId);
        Assert.NotEqual(afterFirst.Steps[0].ReviewId, afterFirst.Steps[1].ReviewId);
        Assert.Equal(RevisionStatus.InReview, await RevisionStatusAsync(factory, fixture.RevisionId));

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage", "reviews.view");
        using var finalDecision = await client.PostAsJsonAsync(
            $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/reviews/{afterFirst.Steps[1].ReviewId}/decision",
            new { decision = "Accepted" });
        Assert.Equal(HttpStatusCode.OK, finalDecision.StatusCode);

        var completed = await GetWorkflowAsync(client, fixture);
        Assert.Equal("Completed", completed.Status);
        Assert.NotNull(completed.CompletedDate);
        Assert.All(completed.Steps, step => Assert.Equal("Completed", step.Status));
        Assert.Equal(RevisionStatus.Approved, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task ApprovalWorkflow_RejectionMarksRevisionRejected()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "projects.update", "projects.view");
        var route = await CreateRouteAsync(client, fixture,
            Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)]));

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage", "reviews.view");
        using var startResponse = await client.PostAsJsonAsync(WorkflowsUrl(fixture), new { routeId = route.Id });
        var workflow = await startResponse.Content.ReadFromJsonAsync<ApprovalWorkflowResult>();
        Assert.NotNull(workflow);

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage", "reviews.view");
        using var decisionResponse = await client.PostAsJsonAsync(
            $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/reviews/{workflow.Steps[0].ReviewId}/decision",
            new { decision = "Rejected" });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);

        var rejected = await GetWorkflowAsync(client, fixture);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal("Rejected", rejected.Steps[0].Status);
        Assert.Equal(RevisionStatus.Rejected, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task ApprovalWorkflow_TerminateCancelsRevision()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "projects.update", "projects.view");
        var route = await CreateRouteAsync(client, fixture,
            Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)], onRejection: "Terminate"));

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage", "reviews.view");
        using var startResponse = await client.PostAsJsonAsync(WorkflowsUrl(fixture), new { routeId = route.Id });
        var workflow = await startResponse.Content.ReadFromJsonAsync<ApprovalWorkflowResult>();
        Assert.NotNull(workflow);

        await AuthorizeAsync(client, factory, fixture.ReviewerUser.Id, "reviews.manage", "reviews.view");
        using var decisionResponse = await client.PostAsJsonAsync(
            $"/api/documents/{fixture.DocumentId}/revisions/{fixture.RevisionId}/reviews/{workflow.Steps[0].ReviewId}/decision",
            new { decision = "Rejected", reason = "Withdrawn permanently" });
        Assert.Equal(HttpStatusCode.OK, decisionResponse.StatusCode);

        var rejected = await GetWorkflowAsync(client, fixture);
        Assert.Equal("Rejected", rejected.Status);
        Assert.Equal(RevisionStatus.Cancelled, await RevisionStatusAsync(factory, fixture.RevisionId));
    }

    [Fact]
    public async Task ApprovalWorkflow_UsesDocumentDefaultRoute()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "projects.update", "projects.view", "documents.update");
        var route = await CreateRouteAsync(client, fixture,
            Step("QA review", "Review", [EmployeeAssignee(fixture.Reviewer.Id)]));

        using var patchResponse = await client.PatchAsJsonAsync($"/api/documents/{fixture.DocumentId}", new { approvalRouteId = route.Id });
        Assert.Equal(HttpStatusCode.OK, patchResponse.StatusCode);

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage", "reviews.view");
        using var startResponse = await client.PostAsJsonAsync(WorkflowsUrl(fixture), new { });
        Assert.Equal(HttpStatusCode.Created, startResponse.StatusCode);
        var workflow = await startResponse.Content.ReadFromJsonAsync<ApprovalWorkflowResult>();
        Assert.NotNull(workflow);
        Assert.Equal(route.Id, workflow.RouteId);
    }

    [Fact]
    public async Task ApprovalWorkflow_RequiresRouteOrSteps()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);

        await AuthorizeAsync(client, factory, fixture.CoordinatorUser.Id, "reviews.manage");
        using var startResponse = await client.PostAsJsonAsync(WorkflowsUrl(fixture), new { });
        Assert.Equal(HttpStatusCode.Conflict, startResponse.StatusCode);
    }

    [Fact]
    public async Task ApprovalWorkflow_RequiresPermissionsAndLinkedEmployee()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        await AuthorizeAsync(client, factory, "documents.create");
        var fixture = await SeedAsync(factory, client);
        var url = WorkflowsUrl(fixture);

        client.DefaultRequestHeaders.Authorization = null;
        using var anonymous = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        await AuthorizeAsync(client, factory, "documents.view");
        using var forbidden = await client.GetAsync(url);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        await AuthorizeAsync(client, factory, "reviews.manage", "reviews.view");
        using var unlinked = await client.PostAsJsonAsync(url, new { });
        Assert.Equal(HttpStatusCode.Conflict, unlinked.StatusCode);
    }
}
