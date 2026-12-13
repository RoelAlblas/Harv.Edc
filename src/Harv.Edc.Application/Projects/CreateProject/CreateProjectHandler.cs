using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class CreateProjectHandler(
    IRepository<Project> repositoryProjects,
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

            var project = input.ToProject();
            await repositoryProjects.AddAsync(project, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<CreateProjectResult>.Ok(new CreateProjectResult(project.Id, project.ProjectNumber, project.Name, project.Description));
        });
}
