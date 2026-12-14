using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class PatchDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
    IUnitOfWork unitOfWork,
    IValidator<PatchDocumentInput> validator)
    : IRequestHandler<PatchDocumentInput, Result<DocumentResult>>
{
    public Task<Result<DocumentResult>> HandleAsync(
        PatchDocumentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DocumentResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
            if (document is null)
                return Result<DocumentResult>.NotFound();

            Project? project = null;
            if (input.ProjectId is { } projectId && projectId != document.ProjectId)
            {
                project = await repositoryProjects.GetByIdAsync(projectId, cancellationToken);
                if (project is null)
                    return Result<DocumentResult>.NotFound();
            }

            document.Patch(input.DocumentNumber, input.Title, input.Classification, project);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<DocumentResult>.Ok(new DocumentResult(
                document.Id,
                document.DocumentNumber,
                document.Title,
                document.Classification,
                document.ProjectId,
                document.Project.ProjectNumber,
                document.Project.Name,
                document.Revisions.Count));
        });
}
