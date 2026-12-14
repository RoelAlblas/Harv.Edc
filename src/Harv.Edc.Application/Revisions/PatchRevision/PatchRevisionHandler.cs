using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Revisions;

public sealed class PatchRevisionHandler(
    IRepository<Revision> repositoryRevisions,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<PatchRevisionInput> validator)
    : IRequestHandler<PatchRevisionInput, Result<RevisionResult>>
{
    public Task<Result<RevisionResult>> HandleAsync(
        PatchRevisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<RevisionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var revision = await repositoryRevisions.GetByIdAsync(input.Id, cancellationToken);
            if (revision is null)
                return Result<RevisionResult>.NotFound();

            var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
            if (document is null)
                return Result<RevisionResult>.NotFound();

            if (input.RevisionNumber is { } revisionNumber
                && !string.Equals(revisionNumber.Trim(), revision.RevisionNumber, StringComparison.OrdinalIgnoreCase)
                && document.Revisions.Any(sibling => sibling.Id != revision.Id
                    && string.Equals(sibling.RevisionNumber, revisionNumber.Trim(), StringComparison.OrdinalIgnoreCase)))
                return Result<RevisionResult>.Fail(new Error.Conflict($"Revision {revisionNumber} already exists for document {document.DocumentNumber}."));

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            revision.Patch(input.RevisionNumber, input.FileReference, input.Metadata, actor?.Id);

            await repositoryRevisions.UpdateAsync(revision, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<RevisionResult>.Ok(RevisionResultMapper.Map(revision, document));
        });
}
