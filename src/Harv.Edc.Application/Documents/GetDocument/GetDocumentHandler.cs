using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class GetDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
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

        var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
            DocumentResultMapper.EmployeeIds(document), cancellationToken);
        var owner = document.OwnerId is { } ownerId ? employees.GetValueOrDefault(ownerId) : null;
        var project = await repositoryProjects.GetByIdAsync(document.ProjectId, cancellationToken);
        return Result<DocumentResult>.Ok(new DocumentResult(
            document.Id,
            document.DocumentNumber,
            document.Title,
            document.Classification,
            document.Origin,
            document.ProjectId,
            project?.ProjectNumber ?? document.Project?.ProjectNumber ?? string.Empty,
            project?.Name ?? document.Project?.Name ?? string.Empty,
            document.Revisions.Count,
            document.OwnerId,
            owner?.Name,
            owner?.UserId,
            document.Revisions
                .Select(revision => new RevisionItem(revision.Id, revision.RevisionNumber, revision.Status.ToString(), revision.CreatedDate, revision.ReleasedDate,
                    revision.OwnerId,
                    revision.OwnerId is { } revisionOwnerId && employees.TryGetValue(revisionOwnerId, out var revisionOwner) ? revisionOwner.Name : null))
                .ToArray(),
            document.Status.ToString(),
            document.NextReviewDate,
            document.RetentionDays,
            document.ApprovalRouteId));
    }
}
