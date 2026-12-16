using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Approvals;

public sealed class ListApprovalRoutesHandler(
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListApprovalRoutesInput, Result<ListApprovalRoutesResult>>
{
    public Task<Result<ListApprovalRoutesResult>> HandleAsync(
        ListApprovalRoutesInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListApprovalRoutesResult>(async () =>
        {
            var routes = input.ProjectId is { } projectId
                ? await repositoryRoutes.FindAsync(
                    new ApprovalRoutesByScopeSpecification(ApprovalRouteScopeType.Project, projectId), cancellationToken)
                : await repositoryRoutes.FindAsync(
                    new ApprovalRoutesByScopeTypeSpecification(ApprovalRouteScopeType.Project), cancellationToken);
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                routes.SelectMany(ApprovalRouteResultMapper.EmployeeIds), cancellationToken);
            var result = routes
                .OrderBy(route => route.Name, StringComparer.CurrentCultureIgnoreCase)
                .Select(route => ApprovalRouteResultMapper.Map(route, employees))
                .ToArray();
            return Result<ListApprovalRoutesResult>.Ok(new ListApprovalRoutesResult(result));
        });
}
