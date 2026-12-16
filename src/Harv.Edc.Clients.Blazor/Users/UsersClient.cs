using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts;

namespace Harv.Edc.Clients.Blazor.Users;

public sealed record UserRow(Guid Id, string Username, string Email, string DisplayName, bool IsActive, DateTimeOffset CreatedAtUtc, Guid? EmployeeId = null, bool HasPassword = false, bool TwoFactorEnabled = false);

public sealed class UsersClient(HttpClient http)
{
    private static readonly UsersJsonContext Json = UsersJsonContext.Default;

    private const int LookupPageSize = 100;

    public async Task<UserRow> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync($"api/users/{id}", Json.GetUserResult, cancellationToken);
        return new UserRow(result.Id, result.Username, result.Email, result.DisplayName, result.IsActive, result.CreatedAtUtc, result.EmployeeId, result.HasPassword, result.TwoFactorEnabled);
    }

    public async Task<UserRow> GetMeAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetAsync("api/users/me", Json.GetUserResult, cancellationToken);
        return new UserRow(result.Id, result.Username, result.Email, result.DisplayName, result.IsActive, result.CreatedAtUtc, result.EmployeeId, result.HasPassword, result.TwoFactorEnabled);
    }

    public async Task<IReadOnlyList<UserRow>> LoadUsersAsync(CancellationToken cancellationToken = default)
    {
        var all = new List<UserRow>();
        for (var page = 1; ; page++)
        {
            var result = await GetAsync($"api/users?page={page}&pageSize={LookupPageSize}", Json.ListUsersResult, cancellationToken);
            all.AddRange(result.Users.Select(x => new UserRow(x.Id, x.Username, x.Email, x.DisplayName, x.IsActive, x.CreatedAtUtc)));
            if (result.Users.Count < LookupPageSize)
                return all;
        }
    }

    public async Task<bool> ResendActivationAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsync($"api/users/{id}/activation", null, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent)
            return true;
        if (response.StatusCode is HttpStatusCode.Conflict)
            return false;
        throw new AdministrationException(response.StatusCode);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/users/{id}", cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        if (result is ListUsersResult { Users: null })
            throw new JsonException("The API response is missing its record list.");
        return result;
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(GetUserResult))]
[JsonSerializable(typeof(ListUsersResult))]
[JsonSerializable(typeof(IReadOnlyList<ListUsersResult.Item>), TypeInfoPropertyName = "UserItems")]
[JsonSerializable(typeof(ListUsersResult.Item), TypeInfoPropertyName = "UserItem")]
internal partial class UsersJsonContext : JsonSerializerContext;
