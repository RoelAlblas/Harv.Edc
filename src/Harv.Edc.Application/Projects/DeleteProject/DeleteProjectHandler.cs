using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Projects;

public sealed class DeleteProjectHandler(IRepository<Project> repositoryProjects, IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteProjectInput, Result<DeleteProjectResult>>
{
    public Task<Result<DeleteProjectResult>> HandleAsync(DeleteProjectInput input, CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteProjectResult>(async () =>
        {
            var project = await repositoryProjects.GetByIdAsync(input.Id, cancellationToken);
            if (project is null)
                return new Error.NotFound();
            project.MarkDeleted();
            if (!await repositoryProjects.DeleteAsync(input.Id, cancellationToken))
                return new Error.NotFound();

            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteProjectResult>.Ok(new DeleteProjectResult(input.Id));
        });
}
