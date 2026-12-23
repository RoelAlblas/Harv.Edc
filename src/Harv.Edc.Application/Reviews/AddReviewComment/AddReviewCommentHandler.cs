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

public sealed class AddReviewCommentHandler(
    IRepository<ControlledDocument> repositoryDocuments,
    IRepository<Review> repositoryReviews,
    IRepository<ReviewComment> repositoryComments,
    IRepository<Employee> repositoryEmployees,
    IUnitOfWork unitOfWork,
    IValidator<AddReviewCommentInput> validator)
    : IRequestHandler<AddReviewCommentInput, Result<ReviewCommentResult>>
{
    public Task<Result<ReviewCommentResult>> HandleAsync(
        AddReviewCommentInput input,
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

            ReviewPolicy.EnsureCanComment(graph.Review, graph.Document.OwnerId, actor.Id);

            var comment = graph.Review.AddComment(actor.Id, input.Text, input.Anchor, input.ParentCommentId);
            await repositoryComments.AddAsync(comment, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);

            var employees = await EmployeeLookup.FindByIdsAsync(repositoryEmployees,
                ReviewResultMapper.CommentEmployeeIds(comment), cancellationToken);
            return Result<ReviewCommentResult>.Ok(ReviewResultMapper.Map(comment, employees));
        });
}
