using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Approvals;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Approvals;

public sealed class DeleteApprovalRouteHandler(
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteApprovalRouteInput, Result<DeleteApprovalRouteResult>>
{
    public Task<Result<DeleteApprovalRouteResult>> HandleAsync(
        DeleteApprovalRouteInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteApprovalRouteResult>(async () =>
        {
            var route = await repositoryRoutes.GetByIdAsync(input.RouteId, cancellationToken);
            if (route is null || route.ScopeType != ApprovalRouteScopeType.Project || route.ScopeId != input.ProjectId)
                return new Error.NotFound();

            var assigned = await repositoryDocuments.FindAsync(new DocumentsByApprovalRouteSpecification(input.RouteId), cancellationToken);
            if (assigned.Count > 0)
                return new Error.Conflict("The approval route is still assigned to documents.");

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            route.MarkDeleted(actor?.Id);
            if (!await repositoryRoutes.DeleteAsync(input.RouteId, cancellationToken))
                return new Error.NotFound();

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteApprovalRouteResult>.Ok(new DeleteApprovalRouteResult(input.RouteId));
        });
}
