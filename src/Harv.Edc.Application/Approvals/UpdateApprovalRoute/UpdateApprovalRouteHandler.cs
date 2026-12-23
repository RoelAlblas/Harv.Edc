using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Approvals;

public sealed class UpdateApprovalRouteHandler(
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<ApprovalRouteStep> repositorySteps,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<UpdateApprovalRouteInput> validator)
    : IRequestHandler<UpdateApprovalRouteInput, Result<ApprovalRouteResult>>
{
    public Task<Result<ApprovalRouteResult>> HandleAsync(
        UpdateApprovalRouteInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ApprovalRouteResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var route = await repositoryRoutes.GetByIdAsync(input.RouteId, cancellationToken);
            if (route is null || route.ScopeType != ApprovalRouteScopeType.Project || route.ScopeId != input.ProjectId)
                return Result<ApprovalRouteResult>.NotFound();

            var employeeIds = ApprovalRouteResultMapper.EmployeeIds(input.Steps)
                .Concat(input.OwnerId is { } id ? [id] : []).ToArray();
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees, employeeIds, cancellationToken);
            if (employeeIds.Any(id => !employees.ContainsKey(id)))
                return Result<ApprovalRouteResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            // Resolve via GetByIdAsync: the employees lookup is untracked, assigning it as Owner would reinsert it.
            var owner = input.OwnerId is { } resolvedOwnerId
                ? await repositoryEmployees.GetByIdAsync(resolvedOwnerId, cancellationToken)
                : null;

            // Remove existing steps first so replacement orders cannot collide with the unique (RouteId, Order) index.
            foreach (var existing in route.Steps.ToList())
                await repositorySteps.DeleteAsync(existing.Id, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            route.Update(input.Name, input.Steps, owner, actor?.Id);
            foreach (var step in route.Steps)
                await repositorySteps.AddAsync(step, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<ApprovalRouteResult>.Ok(ApprovalRouteResultMapper.Map(route, employees));
        });
}
