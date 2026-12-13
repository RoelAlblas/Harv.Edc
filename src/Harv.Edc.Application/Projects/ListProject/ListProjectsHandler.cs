using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class ListProjectsHandler(IRepository<Project> repositoryProjects)
    : IRequestHandler<ListProjectsInput, Result<ListProjectsResult>>
{
    public Task<Result<ListProjectsResult>> HandleAsync(
        ListProjectsInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListProjectsResult>(async () =>
        {
            var projects = input.ProjectNumber is null
                ? await repositoryProjects.GetAllAsync(cancellationToken)
                : await repositoryProjects.FindAsync(new ProjectNumberSpecification(input.ProjectNumber), cancellationToken);
            return Result<ListProjectsResult>.Ok(new ListProjectsResult(projects.Select(project =>
                new ListProjectsResult.Item(project.Id, project.ProjectNumber, project.Name, project.Description)).ToArray()));
        });
}
