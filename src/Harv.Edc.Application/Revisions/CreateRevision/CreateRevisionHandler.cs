using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Revisions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Revisions;

public sealed class CreateRevisionHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Revision> repositoryRevisions,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<CreateRevisionInput> validator)
    : IRequestHandler<CreateRevisionInput, Result<RevisionResult>>
{
    public Task<Result<RevisionResult>> HandleAsync(
        CreateRevisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<RevisionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var document = await repositoryDocuments.GetByIdAsync(input.DocumentId, cancellationToken);
            if (document is null)
                return Result<RevisionResult>.NotFound();

            Employee? owner = null;
            if (input.OwnerId is { } ownerId)
            {
                owner = await repositoryEmployees.GetByIdAsync(ownerId, cancellationToken);
                if (owner is null)
                    return Result<RevisionResult>.NotFound();
            }

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            var revision = document.AddRevision(input.RevisionNumber, input.FileReference, owner, actor?.Id, input.ChangeReason);
            await repositoryRevisions.AddAsync(revision, cancellationToken);
            await repositoryDocuments.UpdateAsync(document, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return Result<RevisionResult>.Ok(RevisionResultMapper.Map(revision, document, owner?.Name));
        });
}
