using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Users;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class DistributionApiTests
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

    private static async Task AuthorizeAsync(HttpClient client, ProjectApiFactory factory, Employee employee, params string[] permissions)
    {
        var issuer = factory.Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(employee.UserId!.Value, "user", "user@example.test", [], permissions, CancellationToken.None);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Token);
    }

    private static async Task<RevisionResult> CreateReleasedRevisionAsync(ProjectApiFactory factory, HttpClient client)
    {
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var documentResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1",
            title = "Document",
            classification = "Internal",
            projectId = project.Id
        });
        Assert.Equal(HttpStatusCode.Created, documentResponse.StatusCode);
        var document = await documentResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(document);

        using var revisionResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId = document.Id,
            revisionNumber = "A",
            fileReference = "files/a"
        });
        Assert.Equal(HttpStatusCode.Created, revisionResponse.StatusCode);
        var revision = await revisionResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(revision);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<Harv.Edc.Infrastructure.Persistence.EdcDbContext>();
            var entity = await db.Revisions.FindAsync(revision.Id);
            Assert.NotNull(entity);
            entity.StartReview();
            entity.Approve();
            await db.SaveChangesAsync();
        }

        using var releaseResponse = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/release", new { reason = "initial release" });
        Assert.Equal(HttpStatusCode.OK, releaseResponse.StatusCode);
        var released = await releaseResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(released);
        Assert.Equal("Released", released.Status);
        return released;
    }

    [Fact]
    public async Task Distributions_CreateListAndConfirmReceipt()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var distributor = await SeedEmployeeAsync(factory, "Distributor");
        var recipient = await SeedEmployeeAsync(factory, "Recipient");
        var outsider = await SeedEmployeeAsync(factory, "Outsider");
        await AuthorizeAsync(client, factory, distributor,
            "documents.view", "documents.create", "documents.update", "distributions.view", "distributions.create");
        var revision = await CreateReleasedRevisionAsync(factory, client);

        using var createResponse = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/distributions", new
        {
            recipientEmployeeIds = new[] { recipient.Id },
            note = "For review"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        var created = await createResponse.Content.ReadFromJsonAsync<DistributionResult>();
        Assert.NotNull(created);
        Assert.Equal(revision.Id, created.RevisionId);
        Assert.Equal(distributor.Id, created.DistributedById);
        var receipt = Assert.Single(created.Recipients);
        Assert.Equal(recipient.Id, receipt.EmployeeId);
        Assert.Null(receipt.ConfirmedDate);

        using var listResponse = await client.GetAsync($"/api/revisions/{revision.Id}/distributions");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var list = await listResponse.Content.ReadFromJsonAsync<ListDistributionsResult>();
        Assert.NotNull(list);
        Assert.Single(list.Distributions);

        // A non-recipient employee cannot confirm receipt.
        await AuthorizeAsync(client, factory, outsider, "distributions.view");
        using var wrongRecipient = await client.PostAsync($"/api/distributions/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, wrongRecipient.StatusCode);

        // The recipient confirms their own receipt.
        await AuthorizeAsync(client, factory, recipient, "distributions.view");
        using var confirmResponse = await client.PostAsync($"/api/distributions/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirmResponse.StatusCode);
        var confirmed = await confirmResponse.Content.ReadFromJsonAsync<DistributionResult>();
        Assert.NotNull(confirmed);
        Assert.NotNull(Assert.Single(confirmed.Recipients).ConfirmedDate);

        // A second confirmation is rejected.
        using var duplicate = await client.PostAsync($"/api/distributions/{created.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
    }

    [Fact]
    public async Task Distributions_RequireReleasedRevisionAndKnownRecipients()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var distributor = await SeedEmployeeAsync(factory, "Distributor");
        var recipient = await SeedEmployeeAsync(factory, "Recipient");
        await AuthorizeAsync(client, factory, distributor,
            "documents.view", "documents.create", "documents.update", "distributions.create");
        var project = new Project("P-1", "Project one", "Description");
        await factory.Projects.AddAsync(project);
        using var documentResponse = await client.PostAsJsonAsync("/api/documents", new
        {
            documentNumber = "D-1",
            title = "Document",
            classification = "Internal",
            projectId = project.Id
        });
        var document = await documentResponse.Content.ReadFromJsonAsync<CreateDocumentResult>();
        Assert.NotNull(document);
        using var revisionResponse = await client.PostAsJsonAsync("/api/revisions", new
        {
            documentId = document.Id,
            revisionNumber = "A",
            fileReference = "files/a"
        });
        var draft = await revisionResponse.Content.ReadFromJsonAsync<RevisionResult>();
        Assert.NotNull(draft);

        // Draft revisions cannot be distributed (BR-010).
        using var draftResponse = await client.PostAsJsonAsync($"/api/revisions/{draft.Id}/distributions", new
        {
            recipientEmployeeIds = new[] { recipient.Id }
        });
        Assert.Equal(HttpStatusCode.Conflict, draftResponse.StatusCode);

        // Unknown recipients are rejected.
        var revision = await CreateReleasedRevisionAsync(factory, client);
        using var unknownResponse = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/distributions", new
        {
            recipientEmployeeIds = new[] { Guid.NewGuid() }
        });
        Assert.Equal(HttpStatusCode.NotFound, unknownResponse.StatusCode);

        // An empty recipient list is rejected.
        using var emptyResponse = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/distributions", new
        {
            recipientEmployeeIds = Array.Empty<Guid>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, emptyResponse.StatusCode);
    }

    [Fact]
    public async Task Distributions_RejectReleasedRevisionOfWithdrawnDocument()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var distributor = await SeedEmployeeAsync(factory, "Distributor");
        var recipient = await SeedEmployeeAsync(factory, "Recipient");
        await AuthorizeAsync(client, factory, distributor,
            "documents.view", "documents.create", "documents.update", "distributions.create");
        var revision = await CreateReleasedRevisionAsync(factory, client);

        using var withdrawResponse = await client.PostAsJsonAsync($"/api/documents/{revision.DocumentId}/withdraw", new { reason = "Superseded" });
        Assert.Equal(HttpStatusCode.OK, withdrawResponse.StatusCode);

        // Withdrawal cascades logically: released revisions stay released but cannot be distributed.
        using var distributeResponse = await client.PostAsJsonAsync($"/api/revisions/{revision.Id}/distributions", new
        {
            recipientEmployeeIds = new[] { recipient.Id }
        });
        Assert.Equal(HttpStatusCode.Conflict, distributeResponse.StatusCode);
    }

    [Fact]
    public async Task DistributionEndpoints_RequireTheirOwnPermissions()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var distributor = await SeedEmployeeAsync(factory, "Distributor");
        await AuthorizeAsync(client, factory, distributor, "documents.view");

        using var read = await client.GetAsync($"/api/revisions/{Guid.NewGuid()}/distributions");
        using var create = await client.PostAsJsonAsync($"/api/revisions/{Guid.NewGuid()}/distributions", new
        {
            recipientEmployeeIds = new[] { Guid.NewGuid() }
        });
        Assert.Equal(HttpStatusCode.Forbidden, read.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }
}
