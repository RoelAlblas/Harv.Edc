using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Documents;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;

namespace Harv.Edc.Application.Documents;

public sealed class PatchDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Project> repositoryProjects,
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

            Employee? actor = null;
            if (input.ActorUserId is { } actorUserId)
                actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, actorUserId, cancellationToken);
            document.Patch(input.DocumentNumber, input.Title, input.Classification, project, owner, actor?.Id, input.Origin,
                input.NextReviewDate, input.ClearNextReviewDate, input.RetentionDays);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var effectiveOwner = owner ?? (document.OwnerId is { } existingOwnerId
                ? await repositoryEmployees.GetByIdAsync(existingOwnerId, cancellationToken)
                : null);
            var employees = (await repositoryEmployees.GetAllAsync(cancellationToken))
                .ToDictionary(employee => employee.Id);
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
                document.RetentionDays));
        });
}
