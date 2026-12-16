using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Employees;

public sealed class DeleteEmployeeHandler(
    IRepository<Employee> repositoryEmployees,
    IRepository<Project> repositoryProjects,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteEmployeeInput, Result<DeleteEmployeeResult>>
{
    public Task<Result<DeleteEmployeeResult>> HandleAsync(
        DeleteEmployeeInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteEmployeeResult>(async () =>
        {
            var ownedProjects = await repositoryProjects.FindAsync(new ProjectsByOwnerSpecification(input.Id), cancellationToken);
            if (ownedProjects.Count > 0)
                return new Error.Conflict("The employee still owns projects.");

            var employee = await repositoryEmployees.GetByIdAsync(input.Id, cancellationToken);
            if (employee is null)
                return new Error.NotFound();
            employee.MarkDeleted();
            if (!await repositoryEmployees.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteEmployeeResult>.Ok(new DeleteEmployeeResult(input.Id));
        });
}
