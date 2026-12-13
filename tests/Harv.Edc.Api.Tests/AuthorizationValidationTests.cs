using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace Harv.Edc.Api.Tests;

public sealed class AuthorizationValidationTests
{
    [Fact]
    public async Task CreateRolePermission_EmptyIdsReturnValidationProblem()
    {
        using var factory = new ProjectApiFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", await factory.GetJwtAsync(client));

        using var response = await client.PostAsJsonAsync("/api/role-permissions", new { roleId = Guid.Empty, permissionId = Guid.Empty });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        Assert.Equal("validation_failed", document.RootElement.GetProperty("code").GetString());
        var errors = document.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("RoleId", out _));
        Assert.True(errors.TryGetProperty("PermissionId", out _));
    }
}
