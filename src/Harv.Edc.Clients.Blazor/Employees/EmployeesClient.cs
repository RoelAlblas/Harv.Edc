using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts;

namespace Harv.Edc.Clients.Blazor.Employees;

public sealed record EmployeeRow(Guid Id, string EmployeeNumber, string Name, Guid? UserId, string? UserDisplayName);
public sealed record EmployeePage(IReadOnlyList<EmployeeRow> Employees, int TotalCount);
public sealed record EmployeeQuery(int Page, int PageSize, string? Search = null, string? SortBy = null, bool Descending = false, Guid? UserId = null);
public sealed record EmployeeRequest(string? EmployeeNumber, string? Name, Guid? UserId = null);

public sealed class EmployeesClient(HttpClient http)
{
    private static readonly EmployeesJsonContext Json = EmployeesJsonContext.Default;

    public async Task<EmployeePage> LoadPageAsync(EmployeeQuery query, CancellationToken cancellationToken = default)
    {
        var queryString = query.UserId is { } userId ? $"?userId={userId}" : "";
        var result = await GetAsync("api/employees" + queryString, Json.ListEmployeesResult, cancellationToken);
        var allEmployees = result.Employees.Select(x => new EmployeeRow(x.Id, x.EmployeeNumber, x.Name, x.UserId, x.UserDisplayName)).ToList();

        // Client-side pagination since API doesn't support it yet
        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            allEmployees = allEmployees.Where(x => x.EmployeeNumber.Contains(query.Search!, StringComparison.OrdinalIgnoreCase) ||
                                                  x.Name.Contains(query.Search!, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var totalCount = allEmployees.Count;
        Func<EmployeeRow, string>? sortKey = query.SortBy switch
        {
            nameof(EmployeeRow.EmployeeNumber) => row => row.EmployeeNumber,
            nameof(EmployeeRow.Name) => row => row.Name,
            nameof(EmployeeRow.UserDisplayName) => row => row.UserDisplayName ?? "",
            null => null,
            _ => throw new ArgumentOutOfRangeException(nameof(query), query.SortBy, "Unsupported employee sort field.")
        };
        IEnumerable<EmployeeRow> ordered = sortKey is null ? allEmployees :
            (query.Descending ? allEmployees.OrderByDescending(sortKey, StringComparer.CurrentCultureIgnoreCase) : allEmployees.OrderBy(sortKey, StringComparer.CurrentCultureIgnoreCase))
                .ThenBy(row => row.Id);
        var pagedEmployees = ordered
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToList();

        return new(pagedEmployees, totalCount);
    }

    public async Task<IReadOnlyList<EmployeeRow>> LookupAsync(CancellationToken cancellationToken = default)
    {
        var result = await GetAsync("api/employees/lookup", Json.EmployeeLookupResult, cancellationToken);
        return result.Employees
            .Select(x => new EmployeeRow(x.Id, x.EmployeeNumber, x.Name, null, null))
            .ToList();
    }

    public async Task<EmployeeRow?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync($"api/employees?userId={userId}", Json.ListEmployeesResult, cancellationToken);
        return result.Employees
            .Select(x => new EmployeeRow(x.Id, x.EmployeeNumber, x.Name, x.UserId, x.UserDisplayName))
            .FirstOrDefault();
    }

    public async Task<EmployeeRow> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await GetAsync($"api/employees/{id}", Json.GetEmployeeResult, cancellationToken);
        return new EmployeeRow(result.Id, result.EmployeeNumber, result.Name, result.UserId, result.UserDisplayName);
    }

    public async Task<EmployeeRow> CreateAsync(EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PostAsJsonAsync("api/employees", request, Json.EmployeeRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.CreateEmployeeResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return new EmployeeRow(result.Id, result.EmployeeNumber, result.Name, result.UserId, null);
    }

    public async Task<EmployeeRow> UpdateAsync(Guid id, EmployeeRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await http.PutAsJsonAsync($"api/employees/{id}", request, Json.EmployeeRequest, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(Json.UpdateEmployeeResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return new EmployeeRow(result.Id, result.EmployeeNumber, result.Name, result.UserId, null);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using var response = await http.DeleteAsync($"api/employees/{id}", cancellationToken);
        EnsureSuccess(response);
    }

    private async Task<T> GetAsync<T>(string path, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type, CancellationToken cancellationToken)
    {
        using var response = await http.GetAsync(path, cancellationToken);
        EnsureSuccess(response);
        var result = await response.Content.ReadFromJsonAsync(type, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        if (result is ListEmployeesResult { Employees: null })
            throw new JsonException("The API response is missing its record list.");
        return result;
    }

    private static void EnsureSuccess(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListEmployeesResult))]
[JsonSerializable(typeof(EmployeeLookupResult))]
[JsonSerializable(typeof(GetEmployeeResult))]
[JsonSerializable(typeof(CreateEmployeeResult))]
[JsonSerializable(typeof(UpdateEmployeeResult))]
[JsonSerializable(typeof(IReadOnlyList<ListEmployeesResult.Item>), TypeInfoPropertyName = "EmployeeItems")]
[JsonSerializable(typeof(ListEmployeesResult.Item), TypeInfoPropertyName = "EmployeeItem")]
[JsonSerializable(typeof(EmployeeRequest))]
internal partial class EmployeesJsonContext : JsonSerializerContext;
