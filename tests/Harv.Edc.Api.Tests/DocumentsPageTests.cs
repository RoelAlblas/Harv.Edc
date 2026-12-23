using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Bunit;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Documents;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class DocumentsPageTests : BunitContext, IAsyncLifetime
{
    private readonly LoginSession _session = new();
    private readonly DocumentHandler _handler = new();

    public DocumentsPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_handler) { BaseAddress = new Uri("https://example.test/") });
        Services.AddSingleton(_session);
        Services.AddSingleton(new SiteLanguage(JSInterop.JSRuntime));
        Services.AddSingleton<SiteBranding>();
        Services.AddSingleton<DocumentsClient>();
        Services.AddSingleton<ProjectsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public async Task AddDocument_RequiresProjectAndSendsSelectedProjectId()
    {
        var popovers = Render<MudPopoverProvider>();
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\",\"documents.create\",\"projects.view\"]}"), 60);
        var page = Render<Documents>();
        page.Find(".administration-header button").Click();
        var inputs = page.FindAll("form input");
        inputs[0].Change("D-1");
        inputs[1].Change("Document title");
        var classification = page.FindComponent<MudSelect<string>>();
        await page.InvokeAsync(() => classification.Instance.OpenMenu());
        popovers.WaitForAssertion(() => Assert.Contains("Internal", popovers.Markup));
        popovers.FindAll(".mud-list-item").Single(item => item.TextContent.Trim() == "Internal").Click();
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Contains("Complete all required fields", page.Markup));
        Assert.Null(_handler.CreatedProjectId);
        Assert.DoesNotContain(Guid.Empty.ToString(), page.Find("form").TextContent);

        var select = page.FindComponent<MudSelect<Guid?>>();
        await page.InvokeAsync(() => select.Instance.OpenMenu());
        popovers.WaitForAssertion(() => Assert.Contains("P-1 - Project", popovers.Markup));
        popovers.FindAll(".mud-list-item").Single(item => item.TextContent.Contains("P-1 - Project")).Click();
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Equal(_handler.ProjectId, _handler.CreatedProjectId));
    }

    [Fact]
    public async Task AddDocument_ShowsProjectLookupFailureAndAllowsRetry()
    {
        var popovers = Render<MudPopoverProvider>();
        _handler.FailProjects = true;
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\",\"documents.create\",\"projects.view\"]}"), 60);
        var page = Render<Documents>();
        page.Find(".administration-header button").Click();
        page.WaitForAssertion(() => Assert.Contains("The request failed", page.Find("form [role='alert']").TextContent));

        _handler.FailProjects = false;
        page.Find("form [role='alert'] button").Click();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("form [role='alert']")));
        var select = page.FindComponent<MudSelect<Guid?>>();
        await page.InvokeAsync(() => select.Instance.OpenMenu());
        popovers.WaitForAssertion(() => Assert.Contains("P-1 - Project", popovers.Markup));
    }

    [Fact]
    public async Task EditDocument_UpdateOnlyUserCanChangeProject()
    {
        var popovers = Render<MudPopoverProvider>();
        _handler.IncludeDocument = true;
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\",\"documents.update\",\"projects.view\"]}"), 60);
        var page = Render<Documents>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("button[aria-label='Edit: D-1 - Document title']")));
        page.Find("button[aria-label='Edit: D-1 - Document title']").Click();
        var select = page.FindComponent<MudSelect<Guid?>>();
        Assert.Contains("P-1 - Project", page.Find("form").OuterHtml);
        await page.InvokeAsync(() => select.Instance.OpenMenu());
        popovers.WaitForAssertion(() => Assert.Contains("P-2 - Other project", popovers.Markup));
        popovers.FindAll(".mud-list-item").Single(item => item.TextContent.Contains("P-2 - Other project")).Click();
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.Equal(_handler.OtherProjectId, _handler.PatchedProjectId));
        Assert.True(_handler.Patched);
    }

    [Fact]
    public void EditDocument_WithoutProjectViewCanStillUpdateMetadata()
    {
        Render<MudPopoverProvider>();
        _handler.IncludeDocument = true;
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\",\"documents.update\"]}"), 60);
        var page = Render<Documents>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("button[aria-label='Edit: D-1 - Document title']")));
        page.Find("button[aria-label='Edit: D-1 - Document title']").Click();
        Assert.Contains("You need permission to view projects", page.Markup);
        Assert.Empty(page.FindComponents<MudSelect<Guid?>>());
        page.FindAll("form input")[1].Change("Updated title");
        page.Find("form").Submit();
        page.WaitForAssertion(() => Assert.True(_handler.Patched));
        Assert.Null(_handler.PatchedProjectId);
        Assert.Equal("Updated title", _handler.PatchedTitle);
    }

    [Fact]
    public async Task EditDocument_ProjectLookupFailureIsVisibleAndRetryable()
    {
        var popovers = Render<MudPopoverProvider>();
        _handler.IncludeDocument = true;
        _handler.FailProjects = true;
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\",\"documents.update\",\"projects.view\"]}"), 60);
        var page = Render<Documents>();
        page.WaitForAssertion(() => Assert.NotEmpty(page.FindAll("button[aria-label='Edit: D-1 - Document title']")));
        page.Find("button[aria-label='Edit: D-1 - Document title']").Click();
        page.WaitForAssertion(() => Assert.Contains("The request failed", page.Find("form [role='alert']").TextContent));
        _handler.FailProjects = false;
        page.Find("form [role='alert'] button").Click();
        page.WaitForAssertion(() => Assert.Empty(page.FindAll("form [role='alert']")));
        var select = page.FindComponent<MudSelect<Guid?>>();
        await page.InvokeAsync(() => select.Instance.OpenMenu());
        popovers.WaitForAssertion(() => Assert.Contains("P-2 - Other project", popovers.Markup));
    }

    private sealed class DocumentHandler : HttpMessageHandler
    {
        public Guid ProjectId { get; } = Guid.NewGuid();
        public Guid OtherProjectId { get; } = Guid.NewGuid();
        public Guid DocumentId { get; } = Guid.NewGuid();
        public Guid? CreatedProjectId { get; private set; }
        public Guid? PatchedProjectId { get; private set; }
        public string? PatchedTitle { get; private set; }
        public bool Patched { get; private set; }
        public bool IncludeDocument { get; set; }
        public bool FailProjects { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.RequestUri!.AbsolutePath == "/api/projects")
            {
                if (FailProjects) return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { projects = new[] { new { id = ProjectId, projectNumber = "P-1", name = "Project", description = "Description" }, new { id = OtherProjectId, projectNumber = "P-2", name = "Other project", description = "Description" } } }) };
            }
            if (request.RequestUri.AbsolutePath == "/api/documents" && request.Method == HttpMethod.Get)
            {
                var documents = IncludeDocument ? new[] { new { id = DocumentId, documentNumber = "D-1", title = "Document title", classification = "Internal", projectId = ProjectId, projectNumber = "P-1", projectName = "Project", revisionCount = 0 } } : [];
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { documents, totalCount = documents.Length }) };
            }
            if (request.RequestUri.AbsolutePath == $"/api/documents/{DocumentId}" && request.Method == HttpMethod.Patch)
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                var project = json.RootElement.GetProperty("projectId");
                PatchedProjectId = project.ValueKind == JsonValueKind.Null ? null : project.GetGuid();
                PatchedTitle = json.RootElement.GetProperty("title").GetString();
                Patched = true;
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = DocumentId, documentNumber = "D-1", title = PatchedTitle, classification = "Internal", projectId = PatchedProjectId ?? ProjectId, projectNumber = "P-1", projectName = "Project", revisionCount = 0 }) };
            }
            if (request.RequestUri.AbsolutePath == "/api/documents" && request.Method == HttpMethod.Post)
            {
                using var json = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
                CreatedProjectId = json.RootElement.GetProperty("projectId").GetGuid();
                return new HttpResponseMessage(HttpStatusCode.Created) { Content = JsonContent.Create(new { id = Guid.NewGuid(), documentNumber = "D-1", title = "Document title", classification = "Internal", projectId = CreatedProjectId }) };
            }
            throw new InvalidOperationException("Unexpected API request.");
        }
    }
}
