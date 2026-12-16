using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Harv.Edc.Api.Tests;

public sealed class AdministrationBehaviorTests
{
    [Fact]
    public async Task Users_EnforceUniqueIdentityAndRetainDeactivatedAccounts()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var first = await CreateAsync(client, "/api/users", new { username = "first", email = "first@example.test", displayName = "First" });
        var second = await CreateAsync(client, "/api/users", new { username = "second", email = "second@example.test", displayName = "Second" });

        await AssertProblemAsync(await client.PostAsJsonAsync("/api/users", new { username = " first ", email = "new@example.test", displayName = "New" }), HttpStatusCode.Conflict, "Username is already in use.");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/users", new { username = "new", email = " first@example.test ", displayName = "New" }), HttpStatusCode.Conflict, "Email is already in use.");
        await AssertProblemAsync(await client.PutAsJsonAsync($"/api/users/{second}", new { username = "first", email = "second@example.test", displayName = "Second", isActive = true }), HttpStatusCode.Conflict, "Username is already in use.");
        await AssertProblemAsync(await client.PutAsJsonAsync($"/api/users/{second}", new { username = "second", email = "first@example.test", displayName = "Second", isActive = true }), HttpStatusCode.Conflict, "Email is already in use.");
        using var unchanged = await client.PutAsJsonAsync($"/api/users/{second}", new { username = "second", email = "second@example.test", displayName = "Second", isActive = true });
        Assert.Equal(HttpStatusCode.OK, unchanged.StatusCode);
        using var deactivate = await client.PutAsJsonAsync($"/api/users/{first}", new { username = "first", email = "first@example.test", displayName = "First", isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/users", new { username = "first", email = "new@example.test", displayName = "New" }), HttpStatusCode.Conflict, "Username is already in use.");
        using var read = await client.GetAsync($"/api/users/{first}");
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        using var body = JsonDocument.Parse(await read.Content.ReadAsStringAsync());
        Assert.False(body.RootElement.GetProperty("isActive").GetBoolean());
        using var delete = await client.DeleteAsync($"/api/users/{first}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var deletedRead = await client.GetAsync($"/api/users/{first}");
        Assert.Equal(HttpStatusCode.NotFound, deletedRead.StatusCode);
        using var missing = await client.PutAsJsonAsync($"/api/users/{Guid.NewGuid()}", new { username = "x", email = "x@example.test", displayName = "X", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Permissions_EnforceUniqueKeysAndCannotDeleteAssignedPermission()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var first = await CreateAsync(client, "/api/permissions", new { key = "read", description = "Read" });
        var second = await CreateAsync(client, "/api/permissions", new { key = "write", description = "Write" });
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/permissions", new { key = " read ", description = "Read" }), HttpStatusCode.Conflict, "Permission key is already in use.");
        await AssertProblemAsync(await client.PutAsJsonAsync($"/api/permissions/{second}", new { key = "read", description = "Write" }), HttpStatusCode.Conflict, "Permission key is already in use.");
        using var unchanged = await client.PutAsJsonAsync($"/api/permissions/{second}", new { key = "write", description = "Updated" });
        Assert.Equal(HttpStatusCode.OK, unchanged.StatusCode);
        var role = await CreateAsync(client, "/api/roles", new { name = "reader", description = "Reader", isSystemRole = false });
        var assignment = await CreateAsync(client, "/api/role-permissions", new { roleId = role, permissionId = first });
        await AssertProblemAsync(await client.DeleteAsync($"/api/permissions/{first}"), HttpStatusCode.Conflict, "Permission is assigned to a role.");
        using var removeAssignment = await client.DeleteAsync($"/api/role-permissions/{assignment}");
        Assert.Equal(HttpStatusCode.NoContent, removeAssignment.StatusCode);
        using var delete = await client.DeleteAsync($"/api/permissions/{first}");
        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        using var missing = await client.GetAsync($"/api/permissions/{first}");
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var deleteMissing = await client.DeleteAsync($"/api/permissions/{first}");
        Assert.Equal(HttpStatusCode.NotFound, deleteMissing.StatusCode);
    }

    [Fact]
    public async Task UserRoles_ValidateReferencesAndDuplicateAssignmentsOnCreateAndUpdate()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var user = await CreateAsync(client, "/api/users", new { username = "member", email = "member@example.test", displayName = "Member" });
        var role = await CreateAsync(client, "/api/roles", new { name = "viewer", description = "Viewer", isSystemRole = false });
        var otherRole = await CreateAsync(client, "/api/roles", new { name = "editor", description = "Editor", isSystemRole = false });
        var missing = Guid.NewGuid();
        using var missingUser = await client.PostAsJsonAsync("/api/user-roles", new { userId = missing, roleId = role });
        using var missingRole = await client.PostAsJsonAsync("/api/user-roles", new { userId = user, roleId = missing });
        Assert.Equal(HttpStatusCode.NotFound, missingUser.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingRole.StatusCode);
        var first = await CreateAsync(client, "/api/user-roles", new { userId = user, roleId = role });
        var second = await CreateAsync(client, "/api/user-roles", new { userId = user, roleId = otherRole });
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/user-roles", new { userId = user, roleId = role }), HttpStatusCode.Conflict, "User already has this role.");
        await AssertProblemAsync(await client.PutAsJsonAsync($"/api/user-roles/{second}", new { userId = user, roleId = role }), HttpStatusCode.Conflict, "User already has this role.");
        using var missingUpdateUser = await client.PutAsJsonAsync($"/api/user-roles/{second}", new { userId = missing, roleId = otherRole });
        using var missingUpdateRole = await client.PutAsJsonAsync($"/api/user-roles/{second}", new { userId = user, roleId = missing });
        using var missingAssignment = await client.PutAsJsonAsync($"/api/user-roles/{missing}", new { userId = user, roleId = role });
        Assert.Equal(HttpStatusCode.NotFound, missingUpdateUser.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingUpdateRole.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingAssignment.StatusCode);
        using var unchanged = await client.PutAsJsonAsync($"/api/user-roles/{second}", new { userId = user, roleId = otherRole });
        Assert.Equal(HttpStatusCode.OK, unchanged.StatusCode);
        using var remove = await client.DeleteAsync($"/api/user-roles/{first}");
        Assert.Equal(HttpStatusCode.NoContent, remove.StatusCode);
        using var readDeleted = await client.GetAsync($"/api/user-roles/{first}");
        Assert.Equal(HttpStatusCode.NotFound, readDeleted.StatusCode);
        using var reassign = await client.PutAsJsonAsync($"/api/user-roles/{second}", new { userId = user, roleId = role });
        Assert.Equal(HttpStatusCode.OK, reassign.StatusCode);
        using var body = JsonDocument.Parse(await reassign.Content.ReadAsStringAsync());
        Assert.Equal(role, body.RootElement.GetProperty("roleId").GetGuid());
    }

    [Fact]
    public async Task Administration_RejectsOversizedFields()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var userId = await CreateAsync(client, "/api/users", new { username = new string('u', 100), email = "x@example.test", displayName = new string('d', 200) });
        var permissionId = await CreateAsync(client, "/api/permissions", new { key = new string('k', 200), description = new string('d', 500) });
        using var user = await client.PostAsJsonAsync("/api/users", new { username = new string('u', 101), email = "x@example.test", displayName = "X" });
        using var userEmail = await client.PutAsJsonAsync($"/api/users/{userId}", new { username = "user", email = new string('e', 309) + "@example.test", displayName = "X", isActive = true });
        using var userDisplay = await client.PutAsJsonAsync($"/api/users/{userId}", new { username = "user", email = "x@example.test", displayName = new string('d', 201), isActive = true });
        using var permission = await client.PostAsJsonAsync("/api/permissions", new { key = new string('k', 201), description = "X" });
        using var description = await client.PutAsJsonAsync($"/api/permissions/{permissionId}", new { key = "valid", description = new string('d', 501) });
        Assert.Equal(HttpStatusCode.BadRequest, user.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, userEmail.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, userDisplay.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, permission.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, description.StatusCode);
    }

    [Fact]
    public async Task Administration_LocalizesDuplicateErrors()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        await CreateAsync(client, "/api/permissions", new { key = "read", description = "Read" });
        client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("nl");
        await AssertProblemAsync(await client.PostAsJsonAsync("/api/permissions", new { key = "read", description = "Read" }), HttpStatusCode.Conflict, "Permissiesleutel is al in gebruik.");
    }

    [Fact]
    public async Task RolesAndRolePermissions_ReturnUpdatedResultsAndCanBeReadAndDeleted()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));
        var role = await CreateAsync(client, "/api/roles", new { name = "reader", description = "Reader", isSystemRole = false });
        var firstPermission = await CreateAsync(client, "/api/permissions", new { key = "read", description = "Read" });
        var secondPermission = await CreateAsync(client, "/api/permissions", new { key = "write", description = "Write" });
        var assignment = await CreateAsync(client, "/api/role-permissions", new { roleId = role, permissionId = firstPermission });

        using var updatedRole = await client.PutAsJsonAsync($"/api/roles/{role}", new { name = "editor", description = "Editor", isSystemRole = false });
        Assert.Equal(HttpStatusCode.OK, updatedRole.StatusCode);
        using var roleJson = JsonDocument.Parse(await updatedRole.Content.ReadAsStringAsync());
        Assert.Equal(role, roleJson.RootElement.GetProperty("id").GetGuid());
        Assert.Equal("editor", roleJson.RootElement.GetProperty("name").GetString());
        using var readRole = await client.GetAsync($"/api/roles/{role}");
        Assert.Equal(HttpStatusCode.OK, readRole.StatusCode);
        using var roles = await client.GetAsync("/api/roles?search=editor");
        Assert.Equal(HttpStatusCode.OK, roles.StatusCode);
        using var rolesJson = JsonDocument.Parse(await roles.Content.ReadAsStringAsync());
        Assert.Equal(role, Assert.Single(rolesJson.RootElement.GetProperty("roles").EnumerateArray()).GetProperty("id").GetGuid());

        using var updatedAssignment = await client.PutAsJsonAsync($"/api/role-permissions/{assignment}", new { roleId = role, permissionId = secondPermission });
        Assert.Equal(HttpStatusCode.OK, updatedAssignment.StatusCode);
        using var assignmentJson = JsonDocument.Parse(await updatedAssignment.Content.ReadAsStringAsync());
        Assert.Equal(assignment, assignmentJson.RootElement.GetProperty("id").GetGuid());
        Assert.Equal(secondPermission, assignmentJson.RootElement.GetProperty("permissionId").GetGuid());
        using var readAssignment = await client.GetAsync($"/api/role-permissions/{assignment}");
        Assert.Equal(HttpStatusCode.OK, readAssignment.StatusCode);
        using var assignments = await client.GetAsync("/api/role-permissions");
        Assert.Equal(HttpStatusCode.OK, assignments.StatusCode);
        using var assignmentsJson = JsonDocument.Parse(await assignments.Content.ReadAsStringAsync());
        Assert.Contains(assignmentsJson.RootElement.GetProperty("rolePermissions").EnumerateArray(), item =>
            item.GetProperty("id").GetGuid() == assignment && item.GetProperty("permissionId").GetGuid() == secondPermission);
        using var deleteAssignment = await client.DeleteAsync($"/api/role-permissions/{assignment}");
        Assert.Equal(HttpStatusCode.NoContent, deleteAssignment.StatusCode);
        using var deleteRole = await client.DeleteAsync($"/api/roles/{role}");
        Assert.Equal(HttpStatusCode.NoContent, deleteRole.StatusCode);
        using var missingRole = await client.GetAsync($"/api/roles/{role}");
        Assert.Equal(HttpStatusCode.NotFound, missingRole.StatusCode);
    }

    private static async Task<Guid> CreateAsync(HttpClient client, string path, object payload)
    {
        using var response = await client.PostAsJsonAsync(path, payload);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("id").GetGuid();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string detail)
    {
        using (response)
        {
            Assert.Equal(status, response.StatusCode);
            using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("conflict", body.RootElement.GetProperty("code").GetString());
            Assert.Equal(detail, body.RootElement.GetProperty("detail").GetString());
        }
    }
}
