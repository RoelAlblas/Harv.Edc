using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class CreateProjectHandler(
    IRepository<Project> repositoryProjects,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<CreateProjectInput> validator)
    : IRequestHandler<CreateProjectInput, Result<CreateProjectResult>>
{
    public Task<Result<CreateProjectResult>> HandleAsync(
        CreateProjectInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<CreateProjectResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            Employee? owner = null;
            if (input.OwnerId is { } ownerId)
            {
                owner = await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken);
                if (owner is null)
                    return Result<CreateProjectResult>.NotFound();
            }

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            var project = input.ToProject(owner, actor?.Id);
            await repositoryProjects.AddAsync(project, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateProjectResult>.Ok(new CreateProjectResult(project.Id, project.ProjectNumber, project.Name, project.Description, project.OwnerId));
        });
}
