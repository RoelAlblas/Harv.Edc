using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Distributions;

internal static class DistributionResultMapper
{
    public static DistributionResult Map(Distribution distribution, IReadOnlyDictionary<Guid, Employee> employees) =>
        new(
            distribution.Id,
            distribution.RevisionId,
            distribution.DistributedById,
            Name(distribution.DistributedById, employees),
            distribution.DistributedDate,
            distribution.Note,
            distribution.Recipients
                .Select(recipient => new DistributionReceiptResult(
                    recipient.EmployeeId,
                    Name(recipient.EmployeeId, employees),
                    recipient.ConfirmedDate))
                .ToArray());

    public static IEnumerable<Guid> EmployeeIds(Distribution distribution) =>
        distribution.Recipients.Select(recipient => recipient.EmployeeId)
            .Append(distribution.DistributedById);

    private static string? Name(Guid employeeId, IReadOnlyDictionary<Guid, Employee> employees) =>
        employees.TryGetValue(employeeId, out var employee) ? employee.Name : null;
}
