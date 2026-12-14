namespace Harv.Edc.Contracts.Audit;

public sealed record AuditRecordResult(
    Guid Id,
    string EventType,
    Guid? SubjectId,
    Guid? ActorEmployeeId,
    string? ActorName,
    DateTimeOffset OccurredAt,
    string Payload);

public sealed record ListAuditRecordsResult(IReadOnlyList<AuditRecordResult> Records);
