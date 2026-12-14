using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Audit;
using Harv.Edc.Domain.Compliance;

namespace Harv.Edc.Application.Audit;

public sealed class ListAuditRecordsHandler(IRepository<AuditRecord> repositoryAuditRecords)
    : IRequestHandler<ListAuditRecordsInput, Result<ListAuditRecordsResult>>
{
    public async Task<Result<ListAuditRecordsResult>> HandleAsync(
        ListAuditRecordsInput input,
        CancellationToken cancellationToken = default)
    {
        var records = await repositoryAuditRecords.GetAllAsync(cancellationToken);
        var items = records
            .Where(record => input.SubjectId is null || record.SubjectId == input.SubjectId)
            .OrderByDescending(record => record.OccurredAt)
            .Select(record => new AuditRecordResult(record.Id, record.EventType, record.SubjectId, record.OccurredAt, record.Payload))
            .ToArray();
        return Result<ListAuditRecordsResult>.Ok(new ListAuditRecordsResult(items));
    }
}
