using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Clients.Blazor.Administration;
using Harv.Edc.Contracts.Audit;

namespace Harv.Edc.Clients.Blazor.Audit;

public sealed record AuditRow(Guid Id, string EventType, Guid? SubjectId, string? SubjectType, string? SubjectName, Guid? ActorEmployeeId, string? ActorName, DateTimeOffset OccurredAt, string Payload);

public sealed class AuditClient(HttpClient http)
{
    private static readonly AuditJsonContext Json = AuditJsonContext.Default;

    public async Task<IReadOnlyList<AuditRow>> ListAsync(Guid? subjectId = null, Guid? actorEmployeeId = null, CancellationToken cancellationToken = default)
    {
        var path = "api/audit";
        if (subjectId is { } id) path += $"?subjectId={id}";
        if (actorEmployeeId is { } actorId) path += $"{(path.Contains('?') ? "&" : "?")}actorEmployeeId={actorId}";
        using var response = await http.GetAsync(path, cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new AdministrationException(response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync(Json.ListAuditRecordsResult, cancellationToken) ?? throw new JsonException("The API returned an empty response.");
        return result.Records
            .Select(x => new AuditRow(x.Id, x.EventType, x.SubjectId, x.SubjectType, x.SubjectName, x.ActorEmployeeId, x.ActorName, x.OccurredAt, x.Payload))
            .ToList();
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(ListAuditRecordsResult))]
internal partial class AuditJsonContext : JsonSerializerContext;
