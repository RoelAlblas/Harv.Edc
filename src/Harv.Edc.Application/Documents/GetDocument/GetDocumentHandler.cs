using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Documents;

public sealed class GetDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments)
    : IRequestHandler<GetDocumentInput, Result<DocumentResult>>
{
    public async Task<Result<DocumentResult>> HandleAsync(
        GetDocumentInput input,
        CancellationToken cancellationToken = default)
    {
        var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
        if (document is null)
            return Result<DocumentResult>.NotFound();

        return Result<DocumentResult>.Ok(new DocumentResult(
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.Classification,
            document.ProjectId,
            document.Project.ProjectNumber,
            document.Project.Name,
            document.Revisions.Count));
    }
}
