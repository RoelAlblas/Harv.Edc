using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Approvals;

public sealed class CreateApprovalRouteHandler(
    IRepository<Project> repositoryProjects,
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<CreateApprovalRouteInput> validator)
    : IRequestHandler<CreateApprovalRouteInput, Result<ApprovalRouteResult>>
{
    public Task<Result<ApprovalRouteResult>> HandleAsync(
        CreateApprovalRouteInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ApprovalRouteResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            if (await repositoryProjects.GetByIdAsync(input.ProjectId, cancellationToken) is null)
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
            var route = new ApprovalRoute(ApprovalRouteScopeType.Project, input.ProjectId, input.Name, input.Steps, owner, actor?.Id);
            await repositoryRoutes.AddAsync(route, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<ApprovalRouteResult>.Ok(ApprovalRouteResultMapper.Map(route, employees));
        });
}
