using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Documents;

public sealed class GetDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<GetDocumentInput, Result<DocumentResult>>
{
    public async Task<Result<DocumentResult>> HandleAsync(
        GetDocumentInput input,
        CancellationToken cancellationToken = default)
    {
        var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
        if (document is null)
            return Result<DocumentResult>.NotFound();

        var owner = document.OwnerId is { } ownerId
            ? await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken)
            : null;
        var employees = (await repositoryEmployees.GetAllAsync(cancellationToken))
            .ToDictionary(employee => employee.Id);
        return Result<DocumentResult>.Ok(new DocumentResult(
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.Classification,
            document.ProjectId,
            document.Project.ProjectNumber,
            document.Project.Name,
            document.Revisions.Count,
            document.OwnerId,
            owner?.Name,
            owner?.UserId,
            document.Revisions
                .Select(revision => new RevisionItem(revision.Id, revision.RevisionNumber, revision.Status.ToString(), revision.CreatedDate, revision.ReleasedDate,
                    revision.OwnerId,
                    revision.OwnerId is { } revisionOwnerId && employees.TryGetValue(revisionOwnerId, out var revisionOwner) ? revisionOwner.Name : null))
                .ToArray()));
    }
}
