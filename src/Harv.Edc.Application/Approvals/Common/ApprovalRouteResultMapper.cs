using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Approvals;

internal static class ApprovalRouteResultMapper
{
    public static ApprovalRouteResult Map(ApprovalRoute route, IReadOnlyDictionary<Guid, Employee> employees) =>
        new(
            route.Id,
            route.ScopeType.ToString(),
            route.ScopeId,
            route.Name,
            route.OwnerId,
            route.OwnerId is { } ownerId ? Name(ownerId, employees) : null,
            route.Steps
                .OrderBy(step => step.Order)
                .Select(step => new ApprovalRouteStepResult(
                    step.Id,
                    step.Order,
                    step.Name,
                    step.Kind.ToString(),
                    step.CompletionRule.ToString(),
                    step.OnRejection.ToString(),
                    step.ReturnToStepOrder,
                    step.Assignees
                        .Select(assignee => new ApprovalRouteAssigneeResult(
                            assignee.Id,
                            assignee.Kind.ToString(),
                            assignee.EmployeeId,
                            assignee.EmployeeId is { } employeeId ? Name(employeeId, employees) : null))
                        .ToArray()))
                .ToArray());

    public static IEnumerable<Guid> EmployeeIds(ApprovalRoute route) =>
        route.Steps.SelectMany(step => step.Assignees)
            .Where(assignee => assignee.EmployeeId is not null)
            .Select(assignee => assignee.EmployeeId!.Value)
            .Concat(route.OwnerId is { } ownerEmployeeId ? [ownerEmployeeId] : []);

    public static IEnumerable<Guid> EmployeeIds(IEnumerable<ApprovalStepDefinition> steps) =>
        (steps ?? []).SelectMany(step => step.Assignees)
            .Where(assignee => assignee.EmployeeId is not null)
            .Select(assignee => assignee.EmployeeId!.Value);

    private static string? Name(Guid employeeId, IReadOnlyDictionary<Guid, Employee> employees) =>
        employees.TryGetValue(employeeId, out var employee) ? employee.Name : null;
}
