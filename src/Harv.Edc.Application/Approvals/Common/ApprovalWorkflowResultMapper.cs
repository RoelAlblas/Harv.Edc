using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Approvals;

internal static class ApprovalWorkflowResultMapper
{
    public static ApprovalWorkflowResult Map(
        ApprovalWorkflow workflow,
        IReadOnlyDictionary<Guid, Employee> employees,
        string? routeName = null) =>
        new(
            workflow.Id,
            workflow.SubjectType.ToString(),
            workflow.SubjectId,
            workflow.RouteId,
            routeName,
            workflow.Status.ToString(),
            workflow.StartedById,
            Name(workflow.StartedById, employees),
            workflow.StartedDate,
            workflow.CompletedDate,
            workflow.Steps
                .OrderBy(step => step.Order)
                .Select(step => new ApprovalWorkflowStepResult(
                    step.Id,
                    step.Order,
                    step.Name,
                    step.Kind.ToString(),
                    step.CompletionRule.ToString(),
                    step.OnRejection.ToString(),
                    step.ReturnToStepOrder,
                    step.Status.ToString(),
                    step.ReviewId,
                    step.Assignees
                        .Select(assignee => new ApprovalWorkflowAssigneeResult(
                            assignee.EmployeeId,
                            Name(assignee.EmployeeId, employees)))
                        .ToArray()))
                .ToArray());

    public static IEnumerable<Guid> EmployeeIds(ApprovalWorkflow workflow) =>
        workflow.Steps.SelectMany(step => step.Assignees.Select(assignee => assignee.EmployeeId))
            .Append(workflow.StartedById);

    private static string? Name(Guid employeeId, IReadOnlyDictionary<Guid, Employee> employees) =>
        employees.TryGetValue(employeeId, out var employee) ? employee.Name : null;
}
