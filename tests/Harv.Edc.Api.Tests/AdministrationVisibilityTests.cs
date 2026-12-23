using System.Net;
using System.Net.Http.Json;
using Bunit;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Layout;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class AdministrationVisibilityTests : BunitContext, IAsyncLifetime
{
    private readonly LoginSession _session = new();
    private readonly Handler _handler = new();
    private readonly SiteLanguage _language;

    public AdministrationVisibilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var http = new HttpClient(_handler) { BaseAddress = new Uri("https://example.test/") };
        _language = new SiteLanguage(JSInterop.JSRuntime);
        Services.AddSingleton(http);
        Services.AddSingleton(_session);
        Services.AddSingleton(_language);
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.AuthClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Authentication.SetupState>();
        Services.AddSingleton<AdministrationClient>();
        Services.AddSingleton<ProjectsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Documents.DocumentsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Revisions.RevisionsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Audit.AuditClient>();
        Services.AddSingleton<SiteBranding>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Fact]
    public async Task Menu_TracksRolesAndSignOut()
    {
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        var component = Render<MainLayout>();
        Assert.Empty(component.FindAll("a[href^='/admin/']"));
        Assert.DoesNotContain("Access management", component.Markup);
        Assert.Single(component.FindAll("a[href='/']"));

        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("viewer", "AdMiN"), 60));
        component.WaitForAssertion(() => Assert.Equal(6, component.FindAll("a[href^='/admin/']").Count));
        Assert.Single(component.FindAll("a[href='/admin/settings']"));
        Assert.Contains("Access management", component.Markup);
        await component.InvokeAsync(_session.SignOut);
        component.WaitForAssertion(() => Assert.Empty(component.FindAll("nav")));
    }

    [Fact]
    public async Task Menu_RefreshesLabelsWhenLanguageChanges()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var component = Render<MainLayout>();
        Assert.Contains("Access management", component.Markup);

        await component.InvokeAsync(() => _language.SetAsync("nl"));

        component.WaitForAssertion(() =>
        {
            Assert.Contains("Toegangsbeheer", component.Markup);
            Assert.DoesNotContain("Access management", component.Markup);
        });
    }

    [Theory]
    [InlineData("/", false)]
    [InlineData("/admin/settings", false)]
    [InlineData("/admin/unknown", false)]
    [InlineData("/admin/users", true)]
    [InlineData("/admin/roles", true)]
    [InlineData("/admin/permissions", true)]
    [InlineData("/admin/user-roles", true)]
    [InlineData("/admin/role-permissions", true)]
    [InlineData("/ADMIN/USERS/?page=1", true)]
    public void Menu_OpensAccessManagementOnlyForItsRoutes(string route, bool expectedOpen)
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        Services.GetRequiredService<NavigationManager>().NavigateTo(route);
        var component = Render<MainLayout>();

        Assert.Equal(expectedOpen, component.Find("details.nav-group").HasAttribute("open"));
    }

    [Fact]
    public void Menu_NavigatingFromOverviewToSettingsKeepsAccessManagementClosed()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var component = Render<MainLayout>();
        Assert.False(component.Find("details.nav-group").HasAttribute("open"));

        component.InvokeAsync(() => Services.GetRequiredService<NavigationManager>().NavigateTo("/admin/settings"));
        component.Render();

        Assert.False(component.Find("details.nav-group").HasAttribute("open"));
    }

    [Fact]
    public async Task Dashboard_OnlyRequestsAndShowsUsersForAdmin()
    {
        Render<MudPopoverProvider>();
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        var component = Render<Dashboard>();
        Assert.Equal(0, _handler.Requests);
        Assert.Empty(component.FindAll("a[href='/admin/users']"));
        Assert.Empty(component.FindAll("[role='alert']"));

        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("admin"), 60));
        component.WaitForAssertion(() => Assert.Single(component.FindAll("a[href='/admin/users']")));
        component.WaitForAssertion(() => Assert.Equal(3, _handler.Requests));
        Assert.Contains("7", component.Find(".dashboard-card-value").TextContent);
        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("viewer"), 60));
        component.WaitForAssertion(() => Assert.Empty(component.FindAll("a[href='/admin/users']")));
        Assert.Equal(3, _handler.Requests);
    }

    [Fact]
    public async Task Dashboard_ShowsDocumentCountOnlyWithPermissionAndLocalizes()
    {
        Render<MudPopoverProvider>();
        _session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"documents.view\"]}"), 60);
        var component = Render<Dashboard>();
        component.WaitForAssertion(() => Assert.Equal("2", component.Find(".dashboard-card-value").TextContent.Trim()));
        Assert.Single(component.FindAll("a[href='/documents']"));
        Assert.Equal(2, _handler.Requests);

        await component.InvokeAsync(() => _language.SetAsync("nl"));
        component.WaitForAssertion(() => Assert.Contains("Bekijk documenten", component.Markup));
        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("viewer"), 60));
        component.WaitForAssertion(() => Assert.Empty(component.FindAll("a[href='/documents']")));
        Assert.Equal(2, _handler.Requests);
    }

    [Theory]
    [InlineData("users")]
    [InlineData("roles")]
    [InlineData("permissions")]
    [InlineData("user-roles")]
    [InlineData("role-permissions")]
    public async Task DirectRoute_DeniesNonAdminWithoutRequestsAndLocalizes(string section)
    {
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        var component = Render<Administration>(p => p.Add(x => x.Section, section));
        Assert.Equal("Access denied", component.Find("h1").TextContent);
        Assert.Equal(0, _handler.Requests);
        Assert.Empty(component.FindAll("table"));
        await component.InvokeAsync(() => _language.SetAsync("nl"));
        component.WaitForAssertion(() => Assert.Equal("Toegang geweigerd", component.Find("h1").TextContent));
    }

    [Fact]
    public async Task DirectRoute_ReloadsOnReplacementAndHidesGridForNonAdmin()
    {
        Render<MudPopoverProvider>();
        var token = AdministrationTestTokens.Create("admin");
        _session.SignIn(token, 60);
        var component = Render<Administration>(p => p.Add(x => x.Section, "users"));
        component.WaitForAssertion(() => Assert.Equal(1, _handler.Requests));
        await component.InvokeAsync(() => _session.SignIn(token, 60));
        component.WaitForAssertion(() => Assert.Equal(2, _handler.Requests));
        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("viewer"), 60));
        component.WaitForAssertion(() => Assert.Equal("Access denied", component.Find("h1").TextContent));
        Assert.Empty(component.FindAll("table"));
        Assert.Equal(2, _handler.Requests);
    }

    [Fact]
    public async Task AssignmentLookup_IsCancelledOnSessionChange()
    {
        Render<MudPopoverProvider>();
        _handler.BlockRequests = true;
        _session.SignIn(AdministrationTestTokens.Create("admin"), 60);
        var component = Render<Administration>(p => p.Add(x => x.Section, "user-roles"));
        component.WaitForAssertion(() => Assert.Equal(1, _handler.Requests));
        await component.InvokeAsync(() => _session.SignIn(AdministrationTestTokens.Create("viewer"), 60));
        await _handler.Cancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
        component.WaitForAssertion(() => Assert.Equal("Access denied", component.Find("h1").TextContent));
        Assert.Equal(1, _handler.Requests);
    }

    [Fact]
    public void DirectRoute_UnknownSectionRemainsNotFound()
    {
        _session.SignIn(AdministrationTestTokens.Create("viewer"), 60);
        var component = Render<Administration>(p => p.Add(x => x.Section, "unknown"));
        Assert.Equal("Not found", component.Find("h1").TextContent);
        Assert.Equal(0, _handler.Requests);
    }

    [Fact]
    public void DirectRoute_ExpiredSessionShowsSignIn()
    {
        var component = Render<Administration>(p => p.Add(x => x.Section, "users"));
        Assert.Equal("Sign in", component.Find("h1").TextContent);
        Assert.Equal(0, _handler.Requests);
    }

    [Fact]
    public void Menu_DisappearsWhenSessionExpires()
    {
        _session.SignIn(AdministrationTestTokens.Create("admin"), 1);
        var component = Render<MainLayout>();
        Assert.Equal(6, component.FindAll("a[href^='/admin/']").Count);
        component.WaitForAssertion(() => Assert.Empty(component.FindAll("nav")), TimeSpan.FromSeconds(10));
        Assert.False(_session.IsAdministrator);
    }

    private sealed class Handler : HttpMessageHandler
    {
        public int Requests { get; private set; }
        public bool BlockRequests { get; set; }
        public TaskCompletionSource Cancelled { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests++;
            if (BlockRequests)
            {
                try { await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken); }
                catch (OperationCanceledException) { Cancelled.TrySetResult(); throw; }
            }
            if (request.RequestUri!.AbsolutePath == "/api/users")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { users = Array.Empty<object>(), totalCount = 7 }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/employees")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { employees = new[]
                {
                    new { id = Guid.NewGuid(), employeeNumber = "E-1", name = "First", userId = (Guid?)null, userDisplayName = (string?)null }
                } }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/projects")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { projects = Array.Empty<object>(), totalCount = 0 }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/documents")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { documents = new[]
                {
                    new { id = Guid.NewGuid(), documentNumber = "D-1", title = "First", classification = "Internal", projectId = Guid.NewGuid(), projectNumber = "P-1", projectName = "Project", revisionCount = 0 },
                    new { id = Guid.NewGuid(), documentNumber = "D-2", title = "Second", classification = "Internal", projectId = Guid.NewGuid(), projectNumber = "P-1", projectName = "Project", revisionCount = 0 }
                }, totalCount = 2 }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/revisions")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { revisions = Array.Empty<object>() }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/audit")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { records = Array.Empty<object>() }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/auth/methods")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { loginLink = true, password = true, twoFactor = false }) };
            }
            if (request.RequestUri!.AbsolutePath == "/api/users/me")
            {
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { id = Guid.NewGuid(), username = "admin", email = "admin@example.test", displayName = "Admin", isActive = true, createdAtUtc = DateTimeOffset.UtcNow, employeeId = (Guid?)null, hasPassword = true, twoFactorEnabled = false }) };
            }
            throw new InvalidOperationException("Unexpected API request.");
        }
    }
}
