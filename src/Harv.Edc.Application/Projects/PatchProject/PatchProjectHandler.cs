using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class PatchProjectHandler(
    IRepository<Project> repositoryProjects,
    IUnitOfWork unitOfWork,
    IValidator<PatchProjectInput> validator)
    : IRequestHandler<PatchProjectInput, Result<PatchProjectResult>>
{
    public Task<Result<PatchProjectResult>> HandleAsync(
        PatchProjectInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<PatchProjectResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var project = await repositoryProjects.GetByIdAsync(input.Id, cancellationToken);
            if (project is null)
                return new Error.NotFound();

            project.Patch(input);
            await repositoryProjects.UpdateAsync(project, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<PatchProjectResult>.Ok(new PatchProjectResult(project.Id, project.ProjectNumber, project.Name, project.Description));
        });
}
