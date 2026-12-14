using Harv.Edc.Application.Abstractions;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Reviews;

public sealed class ListReviewsHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees)
    : IRequestHandler<ListReviewsInput, Result<ListReviewsResult>>
{
    public async Task<Result<ListReviewsResult>> HandleAsync(
        ListReviewsInput input,
        CancellationToken cancellationToken = default)
    {
        if (await ReviewGraph.LoadRevisionAsync(repositoryDocuments, input.DocumentId, input.RevisionId, cancellationToken) is null)
            return Result<ListReviewsResult>.NotFound();

        var reviews = await repositoryReviews.FindAsync(new ReviewsByRevisionSpecification(input.RevisionId), cancellationToken);
        var employees = (await repositoryEmployees.GetAllAsync(cancellationToken)).ToDictionary(employee => employee.Id);

        var results = reviews
            .OrderBy(review => review.StartedDate)
            .Select(review => ReviewResultMapper.Map(review, employees))
            .ToArray();
        return Result<ListReviewsResult>.Ok(new ListReviewsResult(results));
    }
}
