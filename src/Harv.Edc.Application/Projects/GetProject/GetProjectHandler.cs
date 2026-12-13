using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class GetProjectHandler(IRepository<Project> repositoryProjects)
    : IRequestHandler<GetProjectInput, Result<GetProjectResult>>
{
    public Task<Result<GetProjectResult>> HandleAsync(
        GetProjectInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<GetProjectResult>(async () =>
        {
            var project = await repositoryProjects.GetByIdAsync(input.Id, cancellationToken);
            if (project is null)
                return new Error.NotFound();

            return Result<GetProjectResult>.Ok(new GetProjectResult(project.Id, project.ProjectNumber, project.Name, project.Description));
        });
}
