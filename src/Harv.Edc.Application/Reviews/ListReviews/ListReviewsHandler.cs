using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Reviews;

public sealed class ListReviewsHandler(
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IEnumerable<IReviewSubject> subjects)
    : IRequestHandler<ListReviewsInput, Result<ListReviewsResult>>
{
    public async Task<Result<ListReviewsResult>> HandleAsync(
        ListReviewsInput input,
        CancellationToken cancellationToken = default)
    {
        var subject = subjects.Required(input.SubjectType);
        if (await subject.LoadAsync(input.SubjectId, cancellationToken) is not { } info)
            return Result<ListReviewsResult>.NotFound();
        if (input.ParentId is { } parentId && info.ParentId != parentId)
            return Result<ListReviewsResult>.NotFound();

        var reviews = await repositoryReviews.FindAsync(
            new ReviewsBySubjectSpecification(input.SubjectType, input.SubjectId), cancellationToken);
        var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
            reviews.SelectMany(ReviewResultMapper.EmployeeIds), cancellationToken);

        var results = reviews
            .OrderBy(review => review.StartedDate)
            .Select(review => ReviewResultMapper.Map(review, employees))
            .ToArray();
        return Result<ListReviewsResult>.Ok(new ListReviewsResult(results));
    }
}
