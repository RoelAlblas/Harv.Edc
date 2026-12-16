using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Api.Tests;

public sealed class UserAdministrationTests
{
    [Fact]
    public async Task Admin_CanCreateReadAndDeactivateUser()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var created = await client.PostAsJsonAsync("/api/users", new { username = "newuser", email = "new@example.test", displayName = "New User" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.NotNull(created.Headers.Location);
        using var user = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.True(user.RootElement.GetProperty("isActive").GetBoolean());
        using var read = await client.GetAsync(created.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        using var updated = await client.PutAsJsonAsync(created.Headers.Location, new { username = "newuser", email = "new@example.test", displayName = "New User", isActive = false });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        using var updateResult = JsonDocument.Parse(await updated.Content.ReadAsStringAsync());
        Assert.False(updateResult.RootElement.GetProperty("isActive").GetBoolean());
    }

    [Fact]
    public async Task Admin_CanCreateAndReadPermissionAndUserRole()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var permission = await client.PostAsJsonAsync("/api/permissions", new { key = "projects.read", description = "Read projects" });
        Assert.Equal(HttpStatusCode.Created, permission.StatusCode);
        using var readPermission = await client.GetAsync(permission.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, readPermission.StatusCode);

        using var role = await client.PostAsJsonAsync("/api/roles", new { name = "viewer", description = "Viewer", isSystemRole = false });
        Assert.Equal(HttpStatusCode.Created, role.StatusCode);
        using var roleResult = JsonDocument.Parse(await role.Content.ReadAsStringAsync());
        using var user = await client.PostAsJsonAsync("/api/users", new { username = "viewer", email = "viewer@example.test", displayName = "Viewer" });
        Assert.Equal(HttpStatusCode.Created, user.StatusCode);
        using var userResult = JsonDocument.Parse(await user.Content.ReadAsStringAsync());
        using var assignment = await client.PostAsJsonAsync("/api/user-roles", new { userId = userResult.RootElement.GetProperty("id").GetGuid(), roleId = roleResult.RootElement.GetProperty("id").GetGuid() });
        Assert.Equal(HttpStatusCode.Created, assignment.StatusCode);
        using var readAssignment = await client.GetAsync(assignment.Headers.Location);
        Assert.Equal(HttpStatusCode.OK, readAssignment.StatusCode);
    }

    [Theory]
    [InlineData("/api/users")]
    [InlineData("/api/roles")]
    [InlineData("/api/permissions")]
    [InlineData("/api/user-roles")]
    [InlineData("/api/role-permissions")]
    public async Task Administration_RejectsAnonymousAndNonAdmin(string path)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        using var anonymous = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        var token = await factory.GetTokenForAsync("user@example.test", "user", [], []);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var forbidden = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }

    [Theory]
    [InlineData("POST", "/api/users")]
    [InlineData("PUT", "/api/users/5c408006-1d1b-47ff-978b-b620f3257f64")]
    [InlineData("POST", "/api/user-roles")]
    public async Task Administration_RejectsNonAdminWrites(string method, string path)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        var token = await factory.GetTokenForAsync("user@example.test", "user", [], []);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) };
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CreateUser_RejectsInvalidInput()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var response = await client.PostAsJsonAsync("/api/users", new { username = "", email = "invalid", displayName = "" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_CreateUserRole_RejectsEmptyIds()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var response = await client.PostAsJsonAsync("/api/user-roles", new { userId = Guid.Empty, roleId = Guid.Empty });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Admin_ListUsers_PagesSearchesAndSortsOnTheServer()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        for (var i = 1; i <= 5; i++)
        {
            using var created = await client.PostAsJsonAsync("/api/users", new { username = $"paging{i}", email = $"paging{i}@example.test", displayName = $"Paging {i}" });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        }

        using var secondPage = await client.GetAsync("/api/users?search=Paging&pageSize=2&page=2&sortBy=displayName&descending=true");
        Assert.Equal(HttpStatusCode.OK, secondPage.StatusCode);
        using var json = JsonDocument.Parse(await secondPage.Content.ReadAsStringAsync());
        Assert.Equal(5, json.RootElement.GetProperty("totalCount").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("page").GetInt32());
        Assert.Equal(2, json.RootElement.GetProperty("pageSize").GetInt32());
        Assert.Equal(["Paging 3", "Paging 2"], json.RootElement.GetProperty("users").EnumerateArray().Select(user => user.GetProperty("displayName").GetString()));

        using var lastPage = await client.GetAsync("/api/users?search=Paging&pageSize=2&page=3&sortBy=displayName");
        using var last = JsonDocument.Parse(await lastPage.Content.ReadAsStringAsync());
        Assert.Equal(["Paging 5"], last.RootElement.GetProperty("users").EnumerateArray().Select(user => user.GetProperty("displayName").GetString()));
    }

    [Fact]
    public async Task Admin_CanDeleteUser_RemovingAuthArtifacts()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var authMethods = await client.PutAsJsonAsync("/api/settings/auth-methods", new { loginLink = true, password = true, twoFactor = false });
        Assert.Equal(HttpStatusCode.OK, authMethods.StatusCode);

        using var created = await client.PostAsJsonAsync("/api/users", new { username = "leaver", email = "leaver@example.test", displayName = "Leaver" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var userId = createdBody.RootElement.GetProperty("id").GetGuid();

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            Assert.True(await db.PasswordResetTokens.AnyAsync(token => token.UserId == userId));
        }

        using var removed = await client.DeleteAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        using var read = await client.GetAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.NotFound, read.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
            Assert.False(await db.Users.AnyAsync(user => user.Id == userId));
            Assert.False(await db.PasswordResetTokens.AnyAsync(token => token.UserId == userId));
            Assert.False(await db.UserRoles.AnyAsync(assignment => assignment.UserId == userId));
        }
    }

    [Fact]
    public async Task DeleteUser_LinkedEmployee_ReturnsConflict()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var created = await client.PostAsJsonAsync("/api/users", new { username = "linked", email = "linked@example.test", displayName = "Linked" });
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var userId = createdBody.RootElement.GetProperty("id").GetGuid();

        using var employee = await client.PostAsJsonAsync("/api/employees", new { employeeNumber = "E-409", name = "Linked", userId });
        Assert.Equal(HttpStatusCode.Created, employee.StatusCode);

        using var removed = await client.DeleteAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.Conflict, removed.StatusCode);

        using var read = await client.GetAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
    }

    [Fact]
    public async Task DeleteUser_LastAdministrator_ReturnsConflict()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var me = await client.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var meBody = JsonDocument.Parse(await me.Content.ReadAsStringAsync());
        var adminId = meBody.RootElement.GetProperty("id").GetGuid();

        using var removed = await client.DeleteAsync($"/api/users/{adminId}");
        Assert.Equal(HttpStatusCode.Conflict, removed.StatusCode);
    }

    [Fact]
    public async Task DeletedUser_TokenIsRejectedImmediately()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var authMethods = await client.PutAsJsonAsync("/api/settings/auth-methods", new { loginLink = true, password = true, twoFactor = false });
        Assert.Equal(HttpStatusCode.OK, authMethods.StatusCode);
        factory.Email.Clear();

        using var created = await client.PostAsJsonAsync("/api/users", new { username = "temp", email = "temp@example.test", displayName = "Temp" });
        using var createdBody = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        var userId = createdBody.RootElement.GetProperty("id").GetGuid();

        var message = Assert.Single(factory.Email.Messages);
        var link = new Uri(message.Body.Split("\n\n")[1].Trim());
        var activationToken = QueryHelpers.ParseQuery(link.Query)["token"].ToString();
        using var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new { token = activationToken, newPassword = "Str0ng!Passw0rdX" });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        using var resetBody = JsonDocument.Parse(await reset.Content.ReadAsStringAsync());
        var userJwt = resetBody.RootElement.GetProperty("token").GetString()!;

        using var userClient = factory.CreateClient();
        userClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", userJwt);
        using var beforeDelete = await userClient.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.OK, beforeDelete.StatusCode);

        using var removed = await client.DeleteAsync($"/api/users/{userId}");
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);

        using var afterDelete = await userClient.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, afterDelete.StatusCode);
    }

    [Theory]
    [InlineData("/api/users?page=0")]
    [InlineData("/api/users?pageSize=101")]
    [InlineData("/api/users?sortBy=isActive")]
    [InlineData("/api/roles?pageSize=0")]
    [InlineData("/api/permissions?sortBy=bogus")]
    [InlineData("/api/user-roles?page=-1")]
    [InlineData("/api/role-permissions?pageSize=1000")]
    public async Task Admin_List_RejectsInvalidPaging(string path)
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
