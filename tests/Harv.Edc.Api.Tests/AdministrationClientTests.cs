using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Clients.Blazor.Administration;

namespace Harv.Edc.Api.Tests;

public sealed class AdministrationClientTests
{
    private static readonly Guid UserId = Guid.Parse("d97e4903-839c-4c54-a7ac-628d0a646836");
    private static readonly Guid RoleId = Guid.Parse("2ef20747-cac9-464f-a008-a4d087c4c489");
    private static readonly Guid PermissionId = Guid.Parse("8e43c4b8-6ab5-4e27-97c4-7113704935ff");

    [Theory]
    [InlineData("users", "Jane", "jane@example.test")]
    [InlineData("roles", "Editor", "Editors")]
    [InlineData("permissions", "project.read", "Read projects")]
    [InlineData("user-roles", "Jane (jane)", "Editor")]
    [InlineData("role-permissions", "Editor", "project.read")]
    public async Task LoadPageAsync_DeserializesAndResolvesLists(string section, string expectedName, string expectedDetail)
    {
        using var http = new HttpClient(new StubHandler(request => new HttpResponseMessage(HttpStatusCode.OK) { Content = Content(request.RequestUri!.AbsolutePath) })) { BaseAddress = new Uri("https://example.test/") };
        var client = new AdministrationClient(http);
        var options = await client.LoadOptionsAsync(section);
        var result = await client.LoadPageAsync(section, new AdministrationQuery(1, 25), options);
        var row = Assert.Single(result.Rows);
        Assert.Equal(expectedName, row.Name);
        Assert.Equal(expectedDetail, row.Detail);
        Assert.Equal(1, result.TotalCount);
        if (section is "user-roles" or "role-permissions")
        {
            Assert.Single(options.First);
            Assert.Single(options.Second);
        }
    }

    [Fact]
    public async Task LoadPageAsync_SendsPagingSearchAndSortQuery()
    {
        string? query = null;
        using var http = new HttpClient(new StubHandler(request =>
        {
            query = request.RequestUri!.Query;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = Content(request.RequestUri.AbsolutePath) };
        })) { BaseAddress = new Uri("https://example.test/") };
        await new AdministrationClient(http).LoadPageAsync("users", new AdministrationQuery(3, 50, "a&b c", "email", true), AdministrationOptions.Empty);
        Assert.Equal("?page=3&pageSize=50&search=a%26b%20c&sortBy=email&descending=true", query);
    }

    [Fact]
    public async Task LoadOptionsAsync_ReadsEveryPage()
    {
        var requestedPages = new List<string>();
        using var http = new HttpClient(new StubHandler(request =>
        {
            var page = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query)["page"]!;
            requestedPages.Add(request.RequestUri.AbsolutePath + "#" + page);
            if (request.RequestUri.AbsolutePath == "/api/roles")
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = Content("/api/roles") };
            var count = page == "1" ? 100 : 1;
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    users = Enumerable.Range(0, count).Select(_ => new { id = Guid.NewGuid(), username = "u", email = "u@example.test", displayName = "U", isActive = true, createdAtUtc = DateTimeOffset.UtcNow }).ToArray(),
                    totalCount = 101, page = 1, pageSize = 100
                })
            };
        })) { BaseAddress = new Uri("https://example.test/") };
        var options = await new AdministrationClient(http).LoadOptionsAsync("user-roles");
        Assert.Equal(101, options.First.Count);
        Assert.Contains("/api/users#2", requestedPages);
    }

    [Theory]
    [InlineData("user-roles", "Name", false)]
    [InlineData("user-roles", "Detail", true)]
    [InlineData("role-permissions", "Name", false)]
    [InlineData("role-permissions", "Detail", true)]
    public async Task LoadPageAsync_SortsAssignmentLabelsAcrossAllPages(string section, string sortBy, bool descending)
    {
        var firstId = Guid.NewGuid();
        var secondId = Guid.NewGuid();
        var options = new AdministrationOptions(
            [new(firstId, "Zulu"), new(secondId, "Alpha")],
            [new(firstId, "Alpha"), new(secondId, "Zulu")]);
        var paths = new List<string>();
        using var http = new HttpClient(new StubHandler(request =>
        {
            var page = System.Web.HttpUtility.ParseQueryString(request.RequestUri!.Query)["page"];
            paths.Add(page!);
            var ids = page == "1" ? Enumerable.Repeat(firstId, 100).ToArray() : [secondId];
            var content = section == "user-roles"
                ? JsonContent.Create(new { userRoles = ids.Select(id => new { id = Guid.NewGuid(), userId = id, roleId = id }).ToArray(), totalCount = 101 })
                : JsonContent.Create(new { rolePermissions = ids.Select(id => new { id = Guid.NewGuid(), roleId = id, permissionId = id }).ToArray(), totalCount = 101 });
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        })) { BaseAddress = new Uri("https://example.test/") };
        var result = await new AdministrationClient(http).LoadPageAsync(section, new AdministrationQuery(1, 1, SortBy: sortBy, Descending: descending), options);
        Assert.Equal(101, result.TotalCount);
        var row = Assert.Single(result.Rows);
        Assert.Equal(secondId, row.FirstId);
        Assert.Equal(new[] { "1", "2" }, paths);
    }

    [Fact]
    public async Task SaveAsync_SendsCorrectUpdatePayload()
    {
        HttpMethod? method = null;
        string? path = null;
        string? body = null;
        using var http = new HttpClient(new StubHandler(request =>
        {
            method = request.Method;
            path = request.RequestUri!.AbsolutePath;
            body = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return new HttpResponseMessage(HttpStatusCode.OK);
        })) { BaseAddress = new Uri("https://example.test/") };
        var client = new AdministrationClient(http);
        await client.SaveAsync("users", UserId, "Jane", "jane@example.test", "jane", false, false, Guid.Empty, Guid.Empty);
        Assert.Equal(HttpMethod.Put, method);
        Assert.Equal($"/api/users/{UserId}", path);
        using var json = JsonDocument.Parse(body!);
        Assert.Equal("jane", json.RootElement.GetProperty("username").GetString());
        Assert.Equal("Jane", json.RootElement.GetProperty("displayName").GetString());
        Assert.False(json.RootElement.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task LoadPageAsync_ReportsForbidden()
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden))) { BaseAddress = new Uri("https://example.test/") };
        var exception = await Assert.ThrowsAsync<AdministrationException>(() => new AdministrationClient(http).LoadPageAsync("users", new AdministrationQuery(1, 25), AdministrationOptions.Empty));
        Assert.Equal(HttpStatusCode.Forbidden, exception.StatusCode);
    }

    [Fact]
    public async Task LoadPageAsync_RejectsMissingList()
    {
        using var http = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(new { users = (object?)null }) })) { BaseAddress = new Uri("https://example.test/") };
        await Assert.ThrowsAsync<JsonException>(() => new AdministrationClient(http).LoadPageAsync("users", new AdministrationQuery(1, 25), AdministrationOptions.Empty));
    }

    private static JsonContent Content(string path) => path switch
    {
        "/api/users" => JsonContent.Create(new { users = new[] { new { id = UserId, username = "jane", email = "jane@example.test", displayName = "Jane", isActive = true, createdAtUtc = DateTimeOffset.UtcNow } }, totalCount = 1, page = 1, pageSize = 25 }),
        "/api/roles" => JsonContent.Create(new { roles = new[] { new { id = RoleId, name = "Editor", description = "Editors", isSystemRole = false, createdAtUtc = DateTimeOffset.UtcNow } }, totalCount = 1, page = 1, pageSize = 25 }),
        "/api/permissions" => JsonContent.Create(new { permissions = new[] { new { id = PermissionId, key = "project.read", description = "Read projects", createdAtUtc = DateTimeOffset.UtcNow } }, totalCount = 1, page = 1, pageSize = 25 }),
        "/api/user-roles" => JsonContent.Create(new { userRoles = new[] { new { id = Guid.NewGuid(), userId = UserId, roleId = RoleId, assignedAtUtc = DateTimeOffset.UtcNow } }, totalCount = 1, page = 1, pageSize = 25 }),
        "/api/role-permissions" => JsonContent.Create(new { rolePermissions = new[] { new { id = Guid.NewGuid(), roleId = RoleId, permissionId = PermissionId, grantedAtUtc = DateTimeOffset.UtcNow } }, totalCount = 1, page = 1, pageSize = 25 }),
        _ => throw new InvalidOperationException(path)
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => Task.FromResult(response(request));
    }
}
