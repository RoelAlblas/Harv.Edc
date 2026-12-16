using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Distributions;

public sealed class ConfirmReceiptHandler(
    IRepository<Distribution> repositoryDistributions,
    IRepository<Revision> repositoryRevisions,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ConfirmReceiptInput, Result<DistributionResult>>
{
    public Task<Result<DistributionResult>> HandleAsync(
        ConfirmReceiptInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DistributionResult>(async () =>
        {
            var distribution = await repositoryDistributions.GetByIdAsync(input.DistributionId, cancellationToken);
            if (distribution is null)
                return Result<DistributionResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            distribution.ConfirmReceipt(actor.Id);
            await repositoryDistributions.UpdateAsync(distribution, cancellationToken);
            if (await repositoryRevisions.GetByIdAsync(distribution.RevisionId, cancellationToken) is { } revision)
            {
                revision.Sign(actor.Id, SignatureMeaning.ReceiptConfirmation);
                await repositoryRevisions.UpdateAsync(revision, cancellationToken);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                DistributionResultMapper.EmployeeIds(distribution), cancellationToken);
            return Result<DistributionResult>.Ok(DistributionResultMapper.Map(distribution, employees));
        });
}
