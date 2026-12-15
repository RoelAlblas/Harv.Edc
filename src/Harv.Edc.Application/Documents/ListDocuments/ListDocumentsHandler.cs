using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Documents;

public sealed class ListDocumentsHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListDocumentsInput, Result<ListDocumentsResult>>
{
    public async Task<Result<ListDocumentsResult>> HandleAsync(
        ListDocumentsInput input,
        CancellationToken cancellationToken = default)
    {
        Specification<ControlledDocument>? specification = null;
        if (input.ProjectId.HasValue)
            specification = new DocumentByProjectSpecification(input.ProjectId.Value);
        if (input.OwnerId is { } ownerId)
            specification = specification?.And(new DocumentsByOwnerSpecification(ownerId)) ?? new DocumentsByOwnerSpecification(ownerId);

        var documents = specification is null
            ? await repositoryDocuments.GetAllAsync(cancellationToken)
            : await repositoryDocuments.FindAsync(specification, cancellationToken);

        var ownerNames = documents.Any(document => document.OwnerId is not null)
            ? (await repositoryEmployees.GetAllAsync(cancellationToken)).ToDictionary(employee => employee.Id, employee => employee.Name)
            : [];
        var results = documents.Select(d => new ListDocumentsResult.Item(
            d.Id,
            d.DocumentNumber,
            d.Title,
            d.Classification,
            d.Origin,
            d.ProjectId,
            d.Project.ProjectNumber,
            d.Project.Name,
            d.Revisions.Count,
            d.OwnerId,
            d.OwnerId is { } id && ownerNames.TryGetValue(id, out var name) ? name : null,
            d.Status.ToString(),
            d.NextReviewDate,
            d.RetentionDays)).ToArray();

        return Result<ListDocumentsResult>.Ok(new ListDocumentsResult(results));
    }
}
