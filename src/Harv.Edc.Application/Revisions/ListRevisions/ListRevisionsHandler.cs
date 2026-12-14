using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Revisions;

public sealed class ListRevisionsHandler(
    IRepository<ControlledDocument> repositoryDocuments)
    : IRequestHandler<ListRevisionsInput, Result<ListRevisionsResult>>
{
    public async Task<Result<ListRevisionsResult>> HandleAsync(
        ListRevisionsInput input,
        CancellationToken cancellationToken = default)
    {
        var documents = await repositoryDocuments.GetAllAsync(cancellationToken);
        var revisions = documents
            .Where(document => input.DocumentId is null || document.Id == input.DocumentId)
            .SelectMany(document => document.Revisions.Select(revision => RevisionResultMapper.Map(revision, document)))
            .OrderByDescending(revision => revision.CreatedDate)
            .ToArray();
        return Result<ListRevisionsResult>.Ok(new ListRevisionsResult(revisions));
    }
}
