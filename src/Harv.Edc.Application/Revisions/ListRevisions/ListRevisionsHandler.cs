using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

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
        var documents = await repositoryDocuments.GetAllAsync(cancellationToken);
        var employees = (await repositoryEmployees.GetAllAsync(cancellationToken))
            .ToDictionary(employee => employee.Id);
        var revisions = documents
            .Where(document => input.DocumentId is null || document.Id == input.DocumentId)
            .SelectMany(document => document.Revisions.Select(revision => (document, revision)))
            .Where(pair => input.OwnerId is null || pair.revision.OwnerId == input.OwnerId)
            .Select(pair => RevisionResultMapper.Map(
                pair.revision,
                pair.document,
                pair.revision.OwnerId is { } ownerId && employees.TryGetValue(ownerId, out var owner) ? owner.Name : null))
            .OrderByDescending(revision => revision.CreatedDate)
            .ToArray();
        return Result<ListRevisionsResult>.Ok(new ListRevisionsResult(revisions));
    }
}
