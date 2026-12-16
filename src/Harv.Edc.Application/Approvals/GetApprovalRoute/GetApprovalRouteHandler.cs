using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Approvals;

public sealed class GetApprovalRouteHandler(
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<GetApprovalRouteInput, Result<ApprovalRouteResult>>
{
    public Task<Result<ApprovalRouteResult>> HandleAsync(
        GetApprovalRouteInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ApprovalRouteResult>(async () =>
        {
            var route = await repositoryRoutes.GetByIdAsync(input.RouteId, cancellationToken);
            if (route is null || route.ScopeType != ApprovalRouteScopeType.Project ||
                (input.ProjectId is { } projectId && route.ScopeId != projectId))
                return Result<ApprovalRouteResult>.NotFound();

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                ApprovalRouteResultMapper.EmployeeIds(route), cancellationToken);
            return Result<ApprovalRouteResult>.Ok(ApprovalRouteResultMapper.Map(route, employees));
        });
}
