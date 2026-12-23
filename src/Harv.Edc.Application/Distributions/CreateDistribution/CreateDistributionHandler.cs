using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Distributions;

public sealed class CreateDistributionHandler(
    IRepository<Revision> repositoryRevisions,
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Distribution> repositoryDistributions,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<CreateDistributionInput> validator)
    : IRequestHandler<CreateDistributionInput, Result<DistributionResult>>
{
    public Task<Result<DistributionResult>> HandleAsync(
        CreateDistributionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<DistributionResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            var revision = await repositoryRevisions.GetByIdAsync(input.RevisionId, cancellationToken);
            if (revision is null)
                return Result<DistributionResult>.NotFound();
            var document = await repositoryDocuments.GetByIdAsync(revision.ControlledDocumentId, cancellationToken);
            if (document is null)
                return Result<DistributionResult>.NotFound();
            DistributionPolicy.EnsureDistributable(document, revision);

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            var recipientIds = input.RecipientEmployeeIds.Distinct().ToList();
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                recipientIds.Append(actor.Id), cancellationToken);
            if (recipientIds.Any(id => !employees.ContainsKey(id)))
                return Result<DistributionResult>.NotFound();

            var distribution = new Distribution(revision.Id, actor.Id, recipientIds, input.Note);
            await repositoryDistributions.AddAsync(distribution, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<DistributionResult>.Ok(DistributionResultMapper.Map(distribution, employees));
        });
}
