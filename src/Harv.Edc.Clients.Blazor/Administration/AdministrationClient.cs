using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Contracts;

namespace Harv.Edc.Clients.Blazor.Administration;

public sealed record AdministrationRow(Guid Id, string Name, string Detail, string Extra, bool Active = true, bool IsSystemRole = false, Guid FirstId = default, Guid SecondId = default);
public sealed record AdministrationOption(Guid Id, string Label);
public sealed record AdministrationOptions(IReadOnlyList<AdministrationOption> First, IReadOnlyList<AdministrationOption> Second)
{
    public static AdministrationOptions Empty { get; } = new([], []);
}
public sealed record AdministrationPage(IReadOnlyList<AdministrationRow> Rows, int TotalCount);
public sealed record AdministrationQuery(int Page, int PageSize, string? Search = null, string? SortBy = null, bool Descending = false);
public sealed record UserRequest(string Username, string Email, string DisplayName, bool IsActive);
public sealed record RoleRequest(string Name, string Description, bool IsSystemRole);
public sealed record PermissionRequest(string Key, string Description);
public sealed record UserRoleRequest(Guid UserId, Guid RoleId);
public sealed record RolePermissionRequest(Guid RoleId, Guid PermissionId);

public sealed class AdministrationException(HttpStatusCode statusCode, string? detail = null)
    : Exception(detail ?? $"Administration request failed with HTTP {(int)statusCode}.")
{
    public HttpStatusCode StatusCode { get; } = statusCode;
    public string? Detail { get; } = detail;

    public static async Task ThrowAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string? detail = null;
        try
        {
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (document.RootElement.TryGetProperty("detail", out var detailElement))
                detail = detailElement.GetString();
            if (detail is null && document.RootElement.TryGetProperty("errors", out var errors) && errors.ValueKind == JsonValueKind.Object)
                detail = string.Join(" ", errors.EnumerateObject()
                    .SelectMany(property => property.Value.EnumerateArray())
                    .Select(element => element.GetString()));
        }
        catch (Exception exception) when (exception is not OperationCanceledException) { }
        throw new AdministrationException(response.StatusCode, detail);
    }
}

public sealed class AdministrationClient(HttpClient http)
{
    private static readonly AdministrationJsonContext Json = AdministrationJsonContext.Default;

    private const int LookupPageSize = 100;

    // Assignment grids show names instead of ids, and their forms need every candidate, so these lookups read all pages.
    public async Task<AdministrationOptions> LoadOptionsAsync(string section, CancellationToken cancellationToken = default)
    {
        switch (section)
        {
            case "user-roles":
            {
                var users = await ReadAllAsync("api/users", Json.ListUsersResult, result => result.Users, cancellationToken);
                var roles = await ReadAllAsync("api/roles", Json.ListRolesResult, result => result.Roles, cancellationToken);
                return new(users.Select(x => new AdministrationOption(x.Id, x.DisplayName + " (" + x.Username + ")")).ToArray(),
                    roles.Select(x => new AdministrationOption(x.Id, x.Name)).ToArray());
            }
            case "role-permissions":
            {
                var roles = await ReadAllAsync("api/roles", Json.ListRolesResult, result => result.Roles, cancellationToken);
                var permissions = await ReadAllAsync("api/permissions", Json.ListPermissionsResult, result => result.Permissions, cancellationToken);
                return new(roles.Select(x => new AdministrationOption(x.Id, x.Name)).ToArray(),
                    permissions.Select(x => new AdministrationOption(x.Id, x.Key)).ToArray());
            }
            default:
                return AdministrationOptions.Empty;
        }
    }

    public async Task<AdministrationPage> LoadPageAsync(string section, AdministrationQuery query, AdministrationOptions options, CancellationToken cancellationToken = default)
    {
        switch (section)
        {
            case "users":
            {
                var result = await GetAsync("api/users" + QueryString(query, true), Json.ListUsersResult, cancellationToken);
                return new(result.Users.Select(x => new AdministrationRow(x.Id, x.DisplayName, x.Email, x.Username, x.IsActive)).ToArray(), result.TotalCount);
            }
            case "roles":
            {
                var result = await GetAsync("api/roles" + QueryString(query, true), Json.ListRolesResult, cancellationToken);
                return new(result.Roles.Select(x => new AdministrationRow(x.Id, x.Name, x.Description, "", IsSystemRole: x.IsSystemRole)).ToArray(), result.TotalCount);
            }
            case "permissions":
            {
                var result = await GetAsync("api/permissions" + QueryString(query, true), Json.ListPermissionsResult, cancellationToken);
                return new(result.Permissions.Select(x => new AdministrationRow(x.Id, x.Key, x.Description, "")).ToArray(), result.TotalCount);
            }
            case "user-roles":
            {
                if (query.SortBy is not null)
                {
                    var assignments = await ReadAllAsync("api/user-roles", Json.ListUserRolesResult, result => result.UserRoles, cancellationToken);
                    return SortAssignments(assignments.Select(x => new AdministrationRow(x.Id, Label(options.First, x.UserId), Label(options.Second, x.RoleId), "", FirstId: x.UserId, SecondId: x.RoleId)), query);
                }
                var result = await GetAsync("api/user-roles" + QueryString(query, false), Json.ListUserRolesResult, cancellationToken);
                return new(result.UserRoles.Select(x => new AdministrationRow(x.Id, Label(options.First, x.UserId), Label(options.Second, x.RoleId), "", FirstId: x.UserId, SecondId: x.RoleId)).ToArray(), result.TotalCount);
            }
            case "role-permissions":
            {
                if (query.SortBy is not null)
                {
                    var assignments = await ReadAllAsync("api/role-permissions", Json.ListRolePermissionsResult, result => result.RolePermissions, cancellationToken);
                    return SortAssignments(assignments.Select(x => new AdministrationRow(x.Id, Label(options.First, x.RoleId), Label(options.Second, x.PermissionId), "", FirstId: x.RoleId, SecondId: x.PermissionId)), query);
                }
                var result = await GetAsync("api/role-permissions" + QueryString(query, false), Json.ListRolePermissionsResult, cancellationToken);
                return new(result.RolePermissions.Select(x => new AdministrationRow(x.Id, Label(options.First, x.RoleId), Label(options.Second, x.PermissionId), "", FirstId: x.RoleId, SecondId: x.PermissionId)).ToArray(), result.TotalCount);
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(section));
        }
    }

    public async Task<int> CountUsersAsync(CancellationToken cancellationToken = default) =>
        (await GetAsync("api/users?page=1&pageSize=1", Json.ListUsersResult, cancellationToken)).TotalCount;

    private static AdministrationPage SortAssignments(IEnumerable<AdministrationRow> rows, AdministrationQuery query)
    {
        Func<AdministrationRow, string> key = query.SortBy switch
        {
            nameof(AdministrationRow.Name) => row => row.Name,
            nameof(AdministrationRow.Detail) => row => row.Detail,
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.SortBy, "Unsupported assignment sort field.")
        };
        var all = rows.ToArray();
        var sorted = (query.Descending ? all.OrderByDescending(key, StringComparer.CurrentCultureIgnoreCase) : all.OrderBy(key, StringComparer.CurrentCultureIgnoreCase))
            .ThenBy(row => row.Id);
        return new(sorted.Skip((query.Page - 1) * query.PageSize).Take(query.PageSize).ToArray(), all.Length);
    }

    private async Task<IReadOnlyList<TItem>> ReadAllAsync<TResult, TItem>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<TResult> type, Func<TResult, IReadOnlyList<TItem>> items, CancellationToken cancellationToken)
    {
        var all = new List<TItem>();
        for (var page = 1; ; page++)
        {
            var result = await GetAsync($"{path}?page={page}&pageSize={LookupPageSize}", type, cancellationToken);
            var batch = items(result);
            all.AddRange(batch);
            if (batch.Count < LookupPageSize)
                return all;
        }
    }

    private static string QueryString(AdministrationQuery query, bool searchable)
    {
        var text = $"?page={query.Page}&pageSize={query.PageSize}";
        if (!searchable)
            return text;
        if (!string.IsNullOrWhiteSpace(query.Search))
            text += "&search=" + Uri.EscapeDataString(query.Search.Trim());
        if (!string.IsNullOrEmpty(query.SortBy))
            text += "&sortBy=" + Uri.EscapeDataString(query.SortBy) + "&descending=" + (query.Descending ? "true" : "false");
        return text;
    }

    public async Task SaveAsync(string section, Guid? id, string name, string detail, string extra, bool active, bool isSystemRole, Guid firstId, Guid secondId, CancellationToken cancellationToken = default)
    {
        var path = $"api/{section}" + (id is null ? "" : $"/{id}");
        using var request = new HttpRequestMessage(id is null ? HttpMethod.Post : HttpMethod.Put, path);
        request.Content = section switch
        {
            "users" => JsonContent.Create(new UserRequest(extra, detail, name, active), Json.UserRequest),
            "roles" => JsonContent.Create(new RoleRequest(name, detail, isSystemRole), Json.RoleRequest),
            "permissions" => JsonContent.Create(new PermissionRequest(name, detail), Json.PermissionRequest),
            "user-roles" => JsonContent.Create(new UserRoleRequest(firstId, secondId), Json.UserRoleRequest),
            "role-permissions" => JsonContent.Create(new RolePermissionRequest(firstId, secondId), Json.RolePermissionRequest),
            _ => throw new ArgumentOutOfRangeException(nameof(section))
        };
        using var response = await http.SendAsync(request, cancellationToken);
        EnsureSuccess(response);
    }

    public async Task DeleteAsync(string section, Guid id, CancellationToken cancellationToken = default)
    {
        if (section is not ("roles" or "permissions" or "user-roles" or "role-permissions"))
            throw new ArgumentOutOfRangeException(nameof(section));
        using var response = await http.DeleteAsync($"api/{section}/{id}", cancellationToken);
        EnsureSuccess(response);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        if (result is ListUsersResult { Users: null } or ListRolesResult { Roles: null } or
            ListPermissionsResult { Permissions: null } or ListUserRolesResult { UserRoles: null } or
            ListRolePermissionsResult { RolePermissions: null })
            throw new JsonException("The API response is missing its record list.");
        return result;
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }

    private static string Label(IEnumerable<AdministrationOption> options, Guid id) =>
        options.FirstOrDefault(x => x.Id == id)?.Label ?? id.ToString();
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListUsersResult))]
[JsonSerializable(typeof(ListRolesResult))]
[JsonSerializable(typeof(ListPermissionsResult))]
[JsonSerializable(typeof(ListUserRolesResult))]
[JsonSerializable(typeof(ListRolePermissionsResult))]
[JsonSerializable(typeof(IReadOnlyList<ListUsersResult.Item>), TypeInfoPropertyName = "UserItems")]
[JsonSerializable(typeof(IReadOnlyList<ListRolesResult.Item>), TypeInfoPropertyName = "RoleItems")]
[JsonSerializable(typeof(IReadOnlyList<ListPermissionsResult.Item>), TypeInfoPropertyName = "PermissionItems")]
[JsonSerializable(typeof(IReadOnlyList<ListUserRolesResult.Item>), TypeInfoPropertyName = "UserRoleItems")]
[JsonSerializable(typeof(IReadOnlyList<ListRolePermissionsResult.Item>), TypeInfoPropertyName = "RolePermissionItems")]
[JsonSerializable(typeof(ListUsersResult.Item), TypeInfoPropertyName = "UserItem")]
[JsonSerializable(typeof(ListRolesResult.Item), TypeInfoPropertyName = "RoleItem")]
[JsonSerializable(typeof(ListPermissionsResult.Item), TypeInfoPropertyName = "PermissionItem")]
[JsonSerializable(typeof(ListUserRolesResult.Item), TypeInfoPropertyName = "UserRoleItem")]
[JsonSerializable(typeof(ListRolePermissionsResult.Item), TypeInfoPropertyName = "RolePermissionItem")]
[JsonSerializable(typeof(UserRequest))]
[JsonSerializable(typeof(RoleRequest))]
[JsonSerializable(typeof(PermissionRequest))]
[JsonSerializable(typeof(UserRoleRequest))]
[JsonSerializable(typeof(RolePermissionRequest))]
internal partial class AdministrationJsonContext : JsonSerializerContext;
