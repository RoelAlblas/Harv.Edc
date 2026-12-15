namespace Harv.Edc.Contracts.Distributions;

public sealed record DistributionResult(
    Guid Id,
    Guid RevisionId,
    Guid DistributedById,
    string? DistributedByName,
    DateTimeOffset DistributedDate,
    string? Note,
    IReadOnlyList<DistributionReceiptResult> Recipients);

public sealed record DistributionReceiptResult(
    Guid EmployeeId,
    string? EmployeeName,
    DateTimeOffset? ConfirmedDate);

public sealed record ListDistributionsResult(IReadOnlyList<DistributionResult> Distributions);
