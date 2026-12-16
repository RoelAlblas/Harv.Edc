using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.Application.Reviews;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Approvals;

public sealed class ListApprovalWorkflowsHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<ApprovalWorkflow> repositoryWorkflows,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListApprovalWorkflowsInput, Result<ListApprovalWorkflowsResult>>
{
    public Task<Result<ListApprovalWorkflowsResult>> HandleAsync(
        ListApprovalWorkflowsInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListApprovalWorkflowsResult>(async () =>
        {
            if (await ReviewGraph.LoadRevisionAsync(repositoryDocuments, input.DocumentId, input.RevisionId, cancellationToken) is null)
                return Result<ListApprovalWorkflowsResult>.NotFound();

            var workflows = await repositoryWorkflows.FindAsync(
                new ApprovalWorkflowsBySubjectSpecification(ApprovalSubjectType.Revision, input.RevisionId), cancellationToken);

            var routeIds = workflows.Where(workflow => workflow.RouteId is not null).Select(workflow => workflow.RouteId!.Value).ToArray();
            var routes = (await repositoryRoutes.FindAsync(new EntitiesByIdsSpecification<ApprovalRoute>(routeIds), cancellationToken))
                .ToDictionary(route => route.Id);
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                workflows.SelectMany(ApprovalWorkflowResultMapper.EmployeeIds), cancellationToken);

            var result = workflows
                .OrderByDescending(workflow => workflow.StartedDate)
                .Select(workflow => ApprovalWorkflowResultMapper.Map(
                    workflow,
                    employees,
                    workflow.RouteId is { } routeId && routes.TryGetValue(routeId, out var route) ? route.Name : null))
                .ToArray();
            return Result<ListApprovalWorkflowsResult>.Ok(new ListApprovalWorkflowsResult(result));
        });
}
