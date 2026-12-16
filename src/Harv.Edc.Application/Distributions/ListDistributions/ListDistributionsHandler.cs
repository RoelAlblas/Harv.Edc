using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Distributions;
using Harv.Edc.Domain.Distributions;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Distributions;

public sealed class ListDistributionsHandler(
    IRepository<Distribution> repositoryDistributions,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListDistributionsInput, Result<ListDistributionsResult>>
{
    public Task<Result<ListDistributionsResult>> HandleAsync(
        ListDistributionsInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ListDistributionsResult>(async () =>
        {
            var distributions = await repositoryDistributions.FindAsync(
                new DistributionsByRevisionSpecification(input.RevisionId), cancellationToken);
            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                distributions.SelectMany(DistributionResultMapper.EmployeeIds), cancellationToken);
            return Result<ListDistributionsResult>.Ok(new ListDistributionsResult(
                distributions.Select(distribution => DistributionResultMapper.Map(distribution, employees)).ToArray()));
        });
}
