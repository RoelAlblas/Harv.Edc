using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Revisions;

public sealed class ListRevisionsHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListRevisionsInput, Result<ListRevisionsResult>>
{
    public async Task<Result<ListRevisionsResult>> HandleAsync(
        ListRevisionsInput input,
        CancellationToken cancellationToken = default)
    {
        var documents = input.DocumentId is { } documentId
            ? await repositoryDocuments.FindAsync(new EntitiesByIdsSpecification<ControlledDocument>([documentId]), cancellationToken)
            : await repositoryDocuments.GetAllAsync(cancellationToken);

        var pairs = documents
            .SelectMany(document => document.Revisions.Select(revision => (document, revision)))
            .Where(pair => input.OwnerId is null || pair.revision.OwnerId == input.OwnerId)
            .ToArray();
        var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
            pairs.Select(pair => pair.revision.OwnerId).OfType<Guid>(), cancellationToken);
        var revisions = pairs
            .Select(pair => RevisionResultMapper.Map(
                pair.revision,
                pair.document,
                pair.revision.OwnerId is { } ownerId && employees.TryGetValue(ownerId, out var owner) ? owner.Name : null))
            .OrderByDescending(revision => revision.CreatedDate)
            .ToArray();
        return Result<ListRevisionsResult>.Ok(new ListRevisionsResult(revisions));
    }
}
