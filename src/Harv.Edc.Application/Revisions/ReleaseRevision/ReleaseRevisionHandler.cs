using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Revisions;

public sealed class ReleaseRevisionHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ReleaseRevisionInput, Result<RevisionResult>>
{
    public Task<Result<RevisionResult>> HandleAsync(
        ReleaseRevisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<RevisionResult>(async () =>
        {
            var revision = await repositoryRevisions.GetByIdAsync(input.Id, cancellationToken);
            if (revision is null)
                return Result<RevisionResult>.NotFound();

            var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
            if (document is null)
                return Result<RevisionResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            document.ReleaseRevision(revision.Id, actor?.Id);
            await repositoryRevisions.UpdateAsync(revision, cancellationToken);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var ownerName = revision.OwnerId is { } ownerId
                ? (await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken))?.Name
                : null;
            return Result<RevisionResult>.Ok(RevisionResultMapper.Map(revision, document, ownerName));
        });
}
