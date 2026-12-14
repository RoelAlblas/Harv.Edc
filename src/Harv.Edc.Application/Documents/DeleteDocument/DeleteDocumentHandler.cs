using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Documents;

namespace Harv.Edc.Application.Documents;

public sealed class DeleteDocumentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteDocumentInput, Result<DeleteDocumentResult>>
{
    public Task<Result<DeleteDocumentResult>> HandleAsync(
        DeleteDocumentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DeleteDocumentResult>(async () =>
        {
            var document = await repositoryDocuments.GetByIdAsync(input.Id, cancellationToken);
            if (document is null)
                return Result<DeleteDocumentResult>.NotFound();

            // Per ADR-003: Documents are never permanently deleted
            // This operation should archive or cancel, not delete
            // For now, we'll return an error indicating deletion is not allowed
            return Result<DeleteDocumentResult>.Fail(new Error.DomainRuleViolation("Documents cannot be deleted. Use archive or cancel operations instead."));
        });
}
