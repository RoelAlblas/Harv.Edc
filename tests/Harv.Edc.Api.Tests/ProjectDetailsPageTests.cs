using System.Net;
using System.Text;
using Bunit;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Components;
using Harv.Edc.Clients.Blazor.Documents;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class ProjectDetailsPageTests : BunitContext, IAsyncLifetime
{
    private static readonly Guid ProjectId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private readonly LoginSession _session = new();
    private readonly DetailsHandler _handler = new();

    public ProjectDetailsPageTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton(new HttpClient(_handler) { BaseAddress = new Uri("https://example.test/") });
        Services.AddSingleton(_session);
        Services.AddSingleton(new SiteLanguage(JSInterop.JSRuntime));
        Services.AddSingleton<SiteBranding>();
        Services.AddSingleton<DocumentsClient>();
        Services.AddSingleton<ProjectsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Approvals.ApprovalsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public void ShowsProjectDetailsAndDocumentRelation()
    {
        Render<MudPopoverProvider>();
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"projects.view\",\"documents.view\"]}"), 60);
        var page = Render<ProjectDetails>(p => p.Add(x => x.Id, ProjectId));
        page.WaitForAssertion(() => Assert.Contains("Project description", page.Markup));
        var relationIcon = page.Find(".relation-icon");
        Assert.Contains("Documents", relationIcon.GetAttribute("title"));
        Assert.Contains("1", relationIcon.TextContent);
        relationIcon.Click();
        page.WaitForAssertion(() => Assert.Contains("D-1", page.Markup));
        Assert.Equal($"documents?page=1&pageSize=1000&projectId={ProjectId}", _handler.LastDocumentsQuery);
    }

    [Fact]
    public void WithoutDocumentPermission_HidesDocumentRelation()
    {
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"projects.view\"]}"), 60);
        var page = Render<ProjectDetails>(p => p.Add(x => x.Id, ProjectId));
        page.WaitForAssertion(() => Assert.Contains("Project description", page.Markup));
        var icons = page.FindAll(".relation-icon");
        var icon = Assert.Single(icons);
        Assert.Contains("Approval routes", icon.GetAttribute("title"));
        Assert.Null(_handler.LastDocumentsQuery);
    }

    [Fact]
    public void UnknownProject_ShowsErrorWithRetry()
    {
        _handler.FailProject = true;
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"projects.view\"]}"), 60);
        var page = Render<ProjectDetails>(p => p.Add(x => x.Id, ProjectId));
        page.WaitForAssertion(() => Assert.Contains("Not found", page.Find("[role='alert']").TextContent));
    }

    [Fact]
    public void ProjectsGrid_CanBeRendered()
    {
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"projects.view\"]}"), 60);
        var page = Render<Projects>();
        page.WaitForAssertion(() => Assert.Contains("Projects", page.Markup));
        Assert.NotNull(page);
    }

    private sealed class MockNavigationManager : NavigationManager
    {
        public string? LastNavigateTo { get; set; }
        protected override void NavigateToCore(string uri, NavigationOptions options) => LastNavigateTo = uri;
    }

    private sealed class DetailsHandler : HttpMessageHandler
    {
        public bool FailProject { get; set; }
        public string? LastDocumentsQuery { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath.TrimStart('/');
            var project = $"{{\"id\":\"{ProjectId}\",\"projectNumber\":\"P-1\",\"name\":\"Project\",\"description\":\"Project description\"}}";
            string body;
            if (path == "api/projects")
            {
                body = $"{{\"projects\":[{project}]}}";
            }
            else if (path.StartsWith("api/approval-routes", StringComparison.Ordinal))
            {
                body = "{\"routes\":[]}";
            }
            else if (path.StartsWith("api/projects/", StringComparison.Ordinal))
            {
                if (FailProject) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
                body = project;
            }
            else
            {
                LastDocumentsQuery = $"documents{request.RequestUri.Query}";
                body = $"{{\"documents\":[{{\"id\":\"{Guid.NewGuid()}\",\"documentNumber\":\"D-1\",\"title\":\"Document title\",\"classification\":\"Internal\",\"projectId\":\"{ProjectId}\",\"projectNumber\":\"P-1\",\"projectName\":\"Project\",\"revisions\":[]}}]}}";
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
