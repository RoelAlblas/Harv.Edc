using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Revisions;

public sealed class DeleteRevisionHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteRevisionInput, Result<DeleteRevisionResult>>
{
    public Task<Result<DeleteRevisionResult>> HandleAsync(
        DeleteRevisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteRevisionResult>(async () =>
        {
            var revision = await repositoryRevisions.GetByIdAsync(input.Id, cancellationToken);
            if (revision is null)
                return Result<DeleteRevisionResult>.NotFound();

            var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
            if (document is null)
                return Result<DeleteRevisionResult>.NotFound();

            var reviews = await repositoryReviews.FindAsync(new ReviewsBySubjectSpecification(SubjectType.Revision, input.Id), cancellationToken);
            if (reviews.Count > 0)
                return Result<DeleteRevisionResult>.Fail(new Error.Conflict("Cannot delete a revision that has reviews."));

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            document.RemoveRevision(revision, actor?.Id);
            await repositoryRevisions.DeleteAsync(input.Id, cancellationToken);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<DeleteRevisionResult>.Ok(new DeleteRevisionResult(input.Id));
        });
}
