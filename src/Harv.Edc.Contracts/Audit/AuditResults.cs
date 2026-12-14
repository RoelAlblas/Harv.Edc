namespace Harv.Edc.Contracts.Audit;

public sealed record AuditRecordResult(
    Guid Id,
    string EventType,
    Guid? SubjectId,
    DateTimeOffset OccurredAt,
    string Payload);

public sealed record ListAuditRecordsResult(IReadOnlyList<AuditRecordResult> Records);
