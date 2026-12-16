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
        if (input.ApprovalRouteId is { } routeId)
            specification = specification?.And(new DocumentsByApprovalRouteSpecification(routeId)) ?? new DocumentsByApprovalRouteSpecification(routeId);

        var documents = specification is null
            ? await repositoryDocuments.GetAllAsync(cancellationToken)
            : await repositoryDocuments.FindAsync(specification, cancellationToken);

        var ownerIds = documents.Select(document => document.OwnerId).OfType<Guid>().ToArray();
        var ownerNames = ownerIds.Length > 0
            ? (await repositoryEmployees.FindAsync(new EntitiesByIdsSpecification<Employee>(ownerIds), cancellationToken))
                .ToDictionary(employee => employee.Id, employee => employee.Name)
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
            d.RetentionDays,
            d.ApprovalRouteId)).ToArray();

        return Result<ListDocumentsResult>.Ok(new ListDocumentsResult(results));
    }
}
