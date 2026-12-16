using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Approvals;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class PatchDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
    IRepository<ApprovalRoute> repositoryRoutes,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<PatchDocumentInput> validator)
    : IRequestHandler<PatchDocumentInput, Result<DocumentResult>>
{
    public Task<Result<DocumentResult>> HandleAsync(
        PatchDocumentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DocumentResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
            if (document is null)
                return Result<DocumentResult>.NotFound();

            Project? project = null;
            if (input.ProjectId is { } projectId && projectId != document.ProjectId)
            {
                project = await repositoryProjects.GetByIdAsync(projectId, cancellationToken);
                if (project is null)
                    return Result<DocumentResult>.NotFound();
            }

            Employee? owner = null;
            if (input.OwnerId is { } ownerId)
            {
                owner = await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken);
                if (owner is null)
                    return Result<DocumentResult>.NotFound();
            }

            if (input.ApprovalRouteId is { } routeId)
            {
                var route = await repositoryRoutes.GetByIdAsync(routeId, cancellationToken);
                if (route is null)
                    return Result<DocumentResult>.NotFound();
                if (route.ScopeType != ApprovalRouteScopeType.Project || route.ScopeId != document.ProjectId)
                    return new Error.DomainRuleViolation("The approval route does not belong to the document's project.");
            }

            Employee? actor = null;
            if (input.ActorUserId is { } actorUserId)
                actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, actorUserId, cancellationToken);
            document.Patch(input.DocumentNumber, input.Title, input.Classification, project, owner, actor?.Id, input.Origin,
                input.NextReviewDate, input.ClearNextReviewDate, input.RetentionDays, input.ApprovalRouteId, input.ClearApprovalRoute);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                DocumentResultMapper.EmployeeIds(document), cancellationToken);
            var effectiveOwner = owner ?? (document.OwnerId is { } existingOwnerId
                ? employees.GetValueOrDefault(existingOwnerId)
                : null);
            var effectiveProject = project ?? document.Project
                ?? await repositoryProjects.GetByIdAsync(document.ProjectId, cancellationToken);
            return Result<DocumentResult>.Ok(new DocumentResult(
                document.Id,
                document.DocumentNumber,
                document.Title,
                document.Classification,
                document.Origin,
                document.ProjectId,
                effectiveProject?.ProjectNumber ?? string.Empty,
                effectiveProject?.Name ?? string.Empty,
                document.Revisions.Count,
                document.OwnerId,
                effectiveOwner?.Name,
                effectiveOwner?.UserId,
                document.Revisions
                    .Select(revision => new RevisionItem(revision.Id, revision.RevisionNumber, revision.Status.ToString(), revision.CreatedDate, revision.ReleasedDate,
                        revision.OwnerId,
                        revision.OwnerId is { } revisionOwnerId && employees.TryGetValue(revisionOwnerId, out var revisionOwner) ? revisionOwner.Name : null))
                    .ToArray(),
                document.Status.ToString(),
                document.NextReviewDate,
                document.RetentionDays,
                document.ApprovalRouteId));
        });
}
