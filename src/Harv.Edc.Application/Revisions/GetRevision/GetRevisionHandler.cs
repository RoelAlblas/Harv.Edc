using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Revisions;

public sealed class GetRevisionHandler(
    IRepository<Revision> repositoryRevisions,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<GetRevisionInput, Result<RevisionResult>>
{
    public async Task<Result<RevisionResult>> HandleAsync(
        GetRevisionInput input,
        CancellationToken cancellationToken = default)
    {
        var revision = await repositoryRevisions.GetByIdAsync(input.Id, cancellationToken);
        if (revision is null)
            return Result<RevisionResult>.NotFound();

        var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
        if (document is null)
            return Result<RevisionResult>.NotFound();

        var owner = revision.OwnerId is { } ownerId
            ? await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken)
            : null;
        return Result<RevisionResult>.Ok(RevisionResultMapper.Map(revision, document, owner?.Name));
    }
}
