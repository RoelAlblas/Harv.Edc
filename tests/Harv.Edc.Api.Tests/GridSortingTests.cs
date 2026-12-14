using System.Net;
using System.Net.Http.Json;
using Bunit;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Documents;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Pages;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Harv.Edc.Api.Tests;

public sealed class GridSortingTests : BunitContext, IAsyncLifetime
{
    private static readonly Guid[] Ids = [Guid.Parse("00000000-0000-0000-0000-000000000001"), Guid.Parse("00000000-0000-0000-0000-000000000002"), Guid.Parse("00000000-0000-0000-0000-000000000003")];
    private readonly SortHandler _handler = new();
    private readonly HttpClient _http;

    public GridSortingTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _http = new HttpClient(_handler) { BaseAddress = new Uri("https://example.test/") };
        var session = new LoginSession();
        session.SignIn(AdministrationTestTokens.WithPayload("{\"permission\":[\"projects.view\",\"documents.view\"]}"), 60);
        Services.AddSingleton(_http);
        Services.AddSingleton(session);
        Services.AddSingleton(new SiteLanguage(JSInterop.JSRuntime));
        Services.AddSingleton<SiteBranding>();
        Services.AddSingleton<ProjectsClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
        Services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        Services.AddSingleton<DocumentsClient>();
        Services.AddMudServices();
    }

    Task IAsyncLifetime.InitializeAsync() => Task.CompletedTask;
    async Task IAsyncLifetime.DisposeAsync() => await DisposeAsync();

    [Theory]
    [InlineData("ProjectNumber", "P-A", "P-C")]
    [InlineData("Name", "Alpha", "Zulu")]
    [InlineData("Description", "First", "Third")]
    public async Task Projects_SortBeforePagingInBothDirections(string sortBy, string ascending, string descending)
    {
        var client = new ProjectsClient(_http);
        var first = await client.LoadPageAsync(new ProjectQuery(1, 1, SortBy: sortBy));
        var last = await client.LoadPageAsync(new ProjectQuery(1, 1, SortBy: sortBy, Descending: true));
        var second = await client.LoadPageAsync(new ProjectQuery(2, 1, SortBy: sortBy));
        Assert.Equal(3, first.TotalCount);
        Assert.Contains(ascending, new[] { first.Projects[0].ProjectNumber, first.Projects[0].Name, first.Projects[0].Description });
        Assert.Contains(descending, new[] { last.Projects[0].ProjectNumber, last.Projects[0].Name, last.Projects[0].Description });
        Assert.NotEqual(first.Projects[0].Id, second.Projects[0].Id);
    }

    [Theory]
    [InlineData("DocumentNumber", "D-A", "D-C")]
    [InlineData("Title", "Alpha", "Zulu")]
    [InlineData("Classification", "First", "Third")]
    [InlineData("ProjectNumber", "P-A", "P-C")]
    [InlineData("RevisionCount", "2", "10")]
    public async Task Documents_SortBeforePagingInBothDirections(string sortBy, string ascending, string descending)
    {
        var client = new DocumentsClient(_http);
        var first = await client.LoadPageAsync(new DocumentQuery(1, 1, SortBy: sortBy));
        var last = await client.LoadPageAsync(new DocumentQuery(1, 1, SortBy: sortBy, Descending: true));
        var second = await client.LoadPageAsync(new DocumentQuery(2, 1, SortBy: sortBy));
        Assert.Equal(3, first.TotalCount);
        static string[] Values(DocumentRow row) => [row.DocumentNumber, row.Title, row.Classification, row.ProjectNumber, row.RevisionCount.ToString()];
        Assert.Contains(ascending, Values(first.Documents[0]));
        Assert.Contains(descending, Values(last.Documents[0]));
        Assert.NotEqual(first.Documents[0].Id, second.Documents[0].Id);
    }

    [Theory]
    [InlineData(1, 0, "P-A", "P-C")]
    [InlineData(2, 1, "Alpha", "Zulu")]
    [InlineData(3, 2, "First", "Third")]
    public async Task ProjectGridHeaders_SortVisibleRowsInBothDirections(int column, int sortButtonIndex, string ascending, string descending) =>
        await AssertGridSorting(Render<Projects>(), column, sortButtonIndex, ascending, descending);

    [Theory]
    [InlineData(0, "D-A", "D-C")]
    [InlineData(1, "Alpha", "Zulu")]
    [InlineData(2, "First", "Third")]
    [InlineData(3, "P-A", "P-C")]
    [InlineData(4, "2", "10")]
    public async Task DocumentGridHeaders_SortVisibleRowsInBothDirections(int column, string ascending, string descending) =>
        await AssertGridSorting(Render<Documents>(), column + 1, column, ascending, descending);

    private static async Task AssertGridSorting<T>(IRenderedComponent<T> page, int column, int sortButtonIndex, string ascending, string descending) where T : Microsoft.AspNetCore.Components.IComponent
    {
        page.WaitForAssertion(() => Assert.Equal(3, page.FindAll("tbody tr").Count));
        await page.InvokeAsync(() => page.FindAll("th button[aria-label='Sort']")[sortButtonIndex].Click());
        page.WaitForAssertion(() => Assert.Equal(ascending, page.FindAll("tbody tr:first-child td")[column].TextContent.Trim()));
        await page.InvokeAsync(() => page.FindAll("th button[aria-label='Sort']")[sortButtonIndex].Click());
        page.WaitForAssertion(() => Assert.Equal(descending, page.FindAll("tbody tr:first-child td")[column].TextContent.Trim()));
        await page.InvokeAsync(() => page.FindAll("th button[aria-label='Sort']")[sortButtonIndex].Click());
        page.WaitForAssertion(() => Assert.Equal(ascending, page.FindAll("tbody tr:first-child td")[column].TextContent.Trim()));
    }

    private sealed class SortHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var content = request.RequestUri!.AbsolutePath switch
            {
                "/api/projects" => JsonContent.Create(new { projects = new[]
                {
                    new { id = Ids[0], projectNumber = "P-C", name = "Alpha", description = "Second" },
                    new { id = Ids[1], projectNumber = "P-A", name = "Zulu", description = "Third" },
                    new { id = Ids[2], projectNumber = "P-B", name = "Middle", description = "First" }
                } }),
                "/api/documents" => JsonContent.Create(new { documents = new[]
                {
                    new { id = Ids[0], documentNumber = "D-C", title = "Alpha", classification = "Second", projectId = Ids[0], projectNumber = "P-B", projectName = "Project", revisionCount = 10 },
                    new { id = Ids[1], documentNumber = "D-A", title = "Zulu", classification = "Third", projectId = Ids[0], projectNumber = "P-C", projectName = "Project", revisionCount = 2 },
                    new { id = Ids[2], documentNumber = "D-B", title = "Middle", classification = "First", projectId = Ids[0], projectNumber = "P-A", projectName = "Project", revisionCount = 3 }
                } }),
                _ => throw new InvalidOperationException(request.RequestUri.AbsolutePath)
            };
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }
    }
}
