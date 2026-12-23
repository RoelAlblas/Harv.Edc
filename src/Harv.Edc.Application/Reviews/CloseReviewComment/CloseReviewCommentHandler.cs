using FluentValidation;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Employees;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts.Reviews;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed class CloseReviewCommentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<Employee> repositoryEmployees,
    IEnumerable<IReviewSubject> subjects,
    IUnitOfWork unitOfWork,
    IValidator<CloseReviewCommentInput> validator)
    : IRequestHandler<CloseReviewCommentInput, Result<ReviewCommentResult>>
{
    public Task<Result<ReviewCommentResult>> HandleAsync(
        CloseReviewCommentInput input,
        CancellationToken cancellationToken = default) =>
        ResultExceptionBoundary.ExecuteAsync<ReviewCommentResult>(async () =>
        {
            if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
                return error;

            if (await ReviewGraph.LoadAsync(repositoryDocuments, repositoryReviews, input.DocumentId, input.RevisionId, input.ReviewId, cancellationToken) is not { } graph)
                return Result<ReviewCommentResult>.NotFound();

            var actor = await EmployeeLookup.FindByUserAsync(repositoryEmployees, input.ActorUserId, cancellationToken);
            if (actor is null)
                return new Error.DomainRuleViolation("The current user is not linked to an employee.");

            var comment = graph.Review.Comments.FirstOrDefault(candidate => candidate.Id == input.CommentId);
            if (comment is null)
                return Result<ReviewCommentResult>.NotFound();
            ReviewPolicy.EnsureCanCloseComment(comment, graph.Document.OwnerId, actor.Id);

            graph.Review.CloseComment(input.CommentId, input.Status, actor.Id);
            if (graph.Review.Status == ReviewStatus.Completed)
                await subjects.Required(graph.Review.SubjectType).OnReviewCompletedAsync(graph.Review.SubjectId, actor.Id, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                ReviewResultMapper.CommentEmployeeIds(comment), cancellationToken);
            return Result<ReviewCommentResult>.Ok(ReviewResultMapper.Map(comment, employees));
        });
}
