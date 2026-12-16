using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Compliance;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed class SubmitReviewDecisionHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<SubmitReviewDecisionInput> validator)
    : IRequestHandler<SubmitReviewDecisionInput, Result<ReviewResult>>
{
    public Task<Result<ReviewResult>> HandleAsync(
        SubmitReviewDecisionInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ReviewResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            if (await ReviewGraph.LoadAsync(repositoryDocuments, repositoryReviews, input.DocumentId, input.RevisionId, input.ReviewId, cancellationToken) is not { } graph)
                return Result<ReviewResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            graph.Review.SubmitDecision(actor.Id, input.Decision);
            graph.Revision.Sign(actor.Id, input.Decision == ReviewDecision.Accepted
                ? SignatureMeaning.ReviewAcceptance
                : SignatureMeaning.ReviewRejection);
            if (graph.Review.Status == ReviewStatus.Completed)
                graph.Revision.Approve(actor.Id);
            else if (graph.Review.Status == ReviewStatus.Rejected)
                graph.Revision.Reject(actor.Id);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                ReviewResultMapper.EmployeeIds(graph.Review), cancellationToken);
            return Result<ReviewResult>.Ok(ReviewResultMapper.Map(graph.Review, employees));
        });
}
