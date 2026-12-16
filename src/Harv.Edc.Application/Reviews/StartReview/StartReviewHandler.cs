using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;
using Harv.Edc.Domain.Specifications;

namespace Harv.Edc.Application.Reviews;

public sealed class StartReviewHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<StartReviewInput> validator)
    : IRequestHandler<StartReviewInput, Result<ReviewResult>>
{
    public Task<Result<ReviewResult>> HandleAsync(
        StartReviewInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ReviewResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            if (await ReviewGraph.LoadRevisionAsync(repositoryDocuments, input.DocumentId, input.RevisionId, cancellationToken) is not { } graph)
                return Result<ReviewResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            var reviewerIds = input.ReviewerEmployeeIds.Distinct().ToArray();
            if (graph.Document.OwnerId is { } ownerId && reviewerIds.Contains(ownerId))
                return new Error.DomainRuleViolation("The document owner cannot review their own document.");

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                reviewerIds.Append(actor.Id), cancellationToken);
            if (reviewerIds.Any(id => !employees.ContainsKey(id)))
                return Result<ReviewResult>.NotFound();

            var existing = await repositoryReviews.FindAsync(new ReviewsByRevisionSpecification(input.RevisionId), cancellationToken);
            if (existing.Any(review => review.Status == ReviewStatus.InProgress))
                return new Error.Conflict("The revision already has an active review.");

            graph.Revision.StartReview(actor.Id);
            var review = new Review(input.RevisionId, reviewerIds, actor.Id, input.DueDate);
            await repositoryReviews.AddAsync(review, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            return Result<ReviewResult>.Ok(ReviewResultMapper.Map(review, employees));
        });
}
