using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Documents;

public sealed class ListDocumentsHandler(
    IRepository<ControlledDocument> repositoryDocuments)
    : IRequestHandler<ListDocumentsInput, Result<ListDocumentsResult>>
{
    public async Task<Result<ListDocumentsResult>> HandleAsync(
        ListDocumentsInput input,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<ControlledDocument> documents;

        if (input.ProjectId.HasValue)
        {
            var specification = new DocumentByProjectSpecification(input.ProjectId.Value);
            documents = await repositoryDocuments.FindAsync(specification, cancellationToken);
        }
        else
        {
            documents = await repositoryDocuments.GetAllAsync(cancellationToken);
        }

        var results = documents.Select(d => new ListDocumentsResult.Item(
            d.Id,
            d.DocumentNumber,
            d.Title,
            d.Classification,
            d.ProjectId,
            d.Project.ProjectNumber,
            d.Project.Name,
            d.Revisions.Count)).ToArray();

        return Result<ListDocumentsResult>.Ok(new ListDocumentsResult(results));
    }
}
