using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Audit;

public sealed class ListAuditRecordsHandler(
    IRepository<AuditRecord> repositoryAuditRecords,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListAuditRecordsInput, Result<ListAuditRecordsResult>>
{
    public async Task<Result<ListAuditRecordsResult>> HandleAsync(
        ListAuditRecordsInput input,
        CancellationToken cancellationToken = default)
    {
        var records = await repositoryAuditRecords.GetAllAsync(cancellationToken);
        var employees = (await repositoryEmployees.GetAllAsync(cancellationToken))
            .ToDictionary(employee => employee.Id);
        var items = records
            .Where(record => (input.SubjectId is null || record.SubjectId == input.SubjectId)
                && (input.ActorEmployeeId is null || record.ActorEmployeeId == input.ActorEmployeeId))
            .OrderByDescending(record => record.OccurredAt)
            .Select(record => new AuditRecordResult(
                record.Id,
                record.EventType,
                record.SubjectId,
                record.ActorEmployeeId,
                record.ActorEmployeeId is { } actorId && employees.TryGetValue(actorId, out var actor) ? actor.Name : null,
                record.OccurredAt,
                record.Payload))
            .ToArray();
        return Result<ListAuditRecordsResult>.Ok(new ListAuditRecordsResult(items));
    }
}
