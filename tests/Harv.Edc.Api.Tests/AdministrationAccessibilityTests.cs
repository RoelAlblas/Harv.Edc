using System.Net;
using System.Net.Http.Json;
using Bunit;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MudBlazor;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class AdministrationAccessibilityTests : BunitContext, IAsyncLifetime
{
    private readonly SiteLanguage _language;
    private readonly StubHandler _handler = new();

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    public AdministrationAccessibilityTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        var http = new HttpClient(_handler) { BaseAddress = new Uri("https://example.test/") };
        _language = new SiteLanguage(JSInterop.JSRuntime);
        var session = new LoginSession();
        session.SignIn(AdministrationTestTokens.Create("admin"), 3600);
        Services.AddSingleton(http);
        Services.AddSingleton(_language);
        Services.AddSingleton(session);
        Services.AddSingleton<AdministrationClient>();
        Services.AddSingleton<SiteBranding>();
        Services.AddMudServices();
        Services.AddScoped<MudLocalizer, AdministrationMudLocalizer>();
        Services.AddScoped<ILocalizationInterceptor>(services =>
            new DefaultLocalizationInterceptor(services.GetRequiredService<ILoggerFactory>(), services.GetRequiredService<MudLocalizer>()) { IgnoreDefaultEnglish = true });
        Render<MudPopoverProvider>();
        Render<MudDialogProvider>();
    }

    [Theory]
    [InlineData("users", "Users", "Gebruikers")]
    [InlineData("roles", "Roles", "Rollen")]
    [InlineData("permissions", "Permissions", "Rechten")]
    [InlineData("user-roles", "User roles", "Gebruikersrollen")]
    [InlineData("role-permissions", "Role permissions", "Rolrechten")]
    public async Task Grids_HaveNamedTablesAndLocalizedPagination(string section, string english, string dutch)
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, section));
        component.WaitForAssertion(() => Assert.Equal(english, component.Find("table").GetAttribute("aria-label")));
        Assert.Contains("Rows per page:", component.Markup);
        Assert.NotEmpty(component.FindAll("button[aria-label='Next page']"));

        await component.InvokeAsync(() => _language.SetAsync("nl"));

        component.WaitForAssertion(() => Assert.Equal(dutch, component.Find("table").GetAttribute("aria-label")));
        Assert.Contains("Rijen per pagina:", component.Markup);
        Assert.NotEmpty(component.FindAll("button[aria-label='Volgende pagina']"));
        Assert.Contains(" van ", component.Find(".mud-table-pagination").TextContent);
        if (section is "users" or "roles" or "permissions")
            Assert.NotEmpty(component.FindAll("th button[aria-label='Sorteren']"));
    }

    [Theory]
    [InlineData("users")]
    [InlineData("roles")]
    [InlineData("permissions")]
    [InlineData("user-roles")]
    [InlineData("role-permissions")]
    public void Editor_ProvidesNamedFormRequiredFieldsAndAlert(string section)
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, section));
        component.WaitForAssertion(() => Assert.False(component.Find(".administration-header button").HasAttribute("disabled")));
        component.Find(".administration-header button").Click();

        Assert.Equal("administration-editor-title", component.Find("form").GetAttribute("aria-labelledby"));
        var requiredFields = component.FindAll("form [aria-required='true']");
        Assert.NotEmpty(requiredFields);
        foreach (var field in requiredFields)
        {
            var id = field.GetAttribute("id");
            var hasAssociatedLabel = !string.IsNullOrEmpty(id) && component.FindAll($"form label[for='{id}']").Count > 0;
            var hasAriaName = !string.IsNullOrEmpty(field.GetAttribute("aria-label")) ||
                !string.IsNullOrEmpty(field.GetAttribute("aria-labelledby"));
            Assert.True(hasAssociatedLabel || hasAriaName,
                $"Required field '{field.GetAttribute("aria-label") ?? id}' has no accessible name.");
        }
        JSInterop.VerifyFocusAsyncInvoke().Arguments[0].ShouldBeElementReferenceTo(component.Find("form h2"));
        Assert.Equal("submit", component.Find("form button[type='submit']").GetAttribute("type"));
        component.Find("form").Submit();
        Assert.Contains("Complete all required fields.", component.Find("form [role='alert']").TextContent);
    }

    [Theory]
    [InlineData("en", "Add", "Save", "Cancel")]
    [InlineData("nl", "Toevoegen", "Opslaan", "Annuleren")]
    public async Task EditorButtons_UseConsistentVariantsAndSentenceCaseLabels(string language, string add, string save, string cancel)
    {
        await _language.SetAsync(language);
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, "roles"));
        component.WaitForAssertion(() => Assert.False(component.Find(".administration-header button").HasAttribute("disabled")));
        var addButton = component.Find(".administration-header button");
        Assert.Equal(add, addButton.TextContent.Trim());
        Assert.Contains("mud-button-filled", addButton.ClassName);
        addButton.Click();

        var saveButton = component.Find("form button[type='submit']");
        var cancelButton = component.FindAll("form button").Single(button => button.TextContent.Trim() == cancel);
        Assert.Equal(save, saveButton.TextContent.Trim());
        Assert.Contains("mud-button-filled", saveButton.ClassName);
        Assert.Contains("mud-button-outlined", cancelButton.ClassName);
        cancelButton.Click();
        Assert.Empty(component.FindAll("form"));
    }

    [Fact]
    public void LoadFailure_IsAnnouncedWithoutAnEmptyResultsMessage()
    {
        _handler.Fail = true;
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, "users"));

        component.WaitForAssertion(() => Assert.Contains("not authorized", component.Find("[role='alert']").TextContent));
        Assert.DoesNotContain("No records found.", component.Markup);
        Assert.Contains("Retry", component.Find("[role='alert']").TextContent);
        _handler.Fail = false;
        component.Find("[role='alert'] button").Click();
        component.WaitForAssertion(() => Assert.Contains("Jane", component.Find("table").TextContent));
        Assert.Empty(component.FindAll("[role='alert']"));
    }

    [Fact]
    public void SortButton_UpdatesServerQueryAndHeaderState()
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, "roles"));
        component.WaitForAssertion(() => Assert.NotEmpty(component.FindAll("th button[aria-label='Sort']")));
        component.Find("th button[aria-label='Sort']").Click();
        component.WaitForAssertion(() => Assert.Contains("sortBy=name", _handler.LastQuery));
        Assert.Equal("ascending", component.Find("th[aria-sort]").GetAttribute("aria-sort"));
    }

    [Theory]
    [InlineData("user-roles")]
    [InlineData("role-permissions")]
    public void AssignmentGrid_OffersSortControls(string section)
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, section));
        component.WaitForAssertion(() => Assert.Equal(2, component.FindAll("th button[aria-label='Sort']").Count));
        component.Find("th button[aria-label='Sort']").Click();
        component.WaitForAssertion(() => Assert.Equal("ascending", component.Find("th[aria-sort]").GetAttribute("aria-sort")));
    }

    [Fact]
    public void Editor_SubmitsValidValues()
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, "roles"));
        component.WaitForAssertion(() => Assert.NotEmpty(component.FindAll("button[aria-label='Edit: Editor - Editors']")));
        component.Find(".administration-header button").Click();
        var inputs = component.FindAll("form input");
        inputs[0].Change("Reviewer");
        inputs[1].Change("Reviews documents");
        component.Find("form").Submit();
        component.WaitForAssertion(() => Assert.Equal(HttpMethod.Post, _handler.LastWriteMethod));
        Assert.Equal("/api/roles", _handler.LastWritePath);
        Assert.Empty(component.FindAll("form"));
    }

    [Fact]
    public void RowActions_UseAccessibleIconsAndIdentifyTheirRecord()
    {
        var component = Render<Administration>(parameters => parameters.Add(x => x.Section, "roles"));
        component.WaitForAssertion(() => Assert.NotEmpty(component.FindAll("button[aria-label='Edit: Editor - Editors']")));
        var editButton = component.Find("button[aria-label='Edit: Editor - Editors']");
        var deleteButton = component.Find("button[aria-label='Delete: Editor - Editors']");

        Assert.NotNull(editButton.QuerySelector("svg"));
        Assert.NotNull(deleteButton.QuerySelector("svg"));
        Assert.Empty(editButton.TextContent.Trim());
        Assert.Empty(deleteButton.TextContent.Trim());
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        public bool Fail { get; set; }
        public string LastQuery { get; private set; } = "";
        public HttpMethod? LastWriteMethod { get; private set; }
        public string? LastWritePath { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (Fail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden));
            if (request.Method != HttpMethod.Get)
            {
                LastWriteMethod = request.Method;
                LastWritePath = request.RequestUri!.AbsolutePath;
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
            }
            LastQuery = request.RequestUri!.Query;
            var userId = Guid.Parse("d97e4903-839c-4c54-a7ac-628d0a646836");
            var roleId = Guid.Parse("2ef20747-cac9-464f-a008-a4d087c4c489");
            var permissionId = Guid.Parse("8e43c4b8-6ab5-4e27-97c4-7113704935ff");
            var content = request.RequestUri!.AbsolutePath switch
            {
                "/api/users" => JsonContent.Create(new { users = new[] { new { id = userId, username = "jane", email = "jane@example.test", displayName = "Jane", isActive = true } }, totalCount = 1 }),
                "/api/roles" => JsonContent.Create(new { roles = new[] { new { id = roleId, name = "Editor", description = "Editors", isSystemRole = false } }, totalCount = 1 }),
                "/api/permissions" => JsonContent.Create(new { permissions = new[] { new { id = permissionId, key = "project.read", description = "Read projects" } }, totalCount = 1 }),
                "/api/user-roles" => JsonContent.Create(new { userRoles = new[] { new { id = Guid.NewGuid(), userId, roleId } }, totalCount = 1 }),
                "/api/role-permissions" => JsonContent.Create(new { rolePermissions = new[] { new { id = Guid.NewGuid(), roleId, permissionId } }, totalCount = 1 }),
                _ => throw new InvalidOperationException(request.RequestUri.AbsolutePath)
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
