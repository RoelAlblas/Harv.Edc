using FluentValidation;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed class CloseReviewCommentInputValidator : AbstractValidator<CloseReviewCommentInput>
{
    public CloseReviewCommentInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.ReviewId).NotEmpty();
        RuleFor(input => input.CommentId).NotEmpty();
        RuleFor(input => input.Status)
            .IsInEnum()
            .NotEqual(ReviewCommentStatus.Open)
            .WithMessage("A review comment cannot be closed with status 'Open'.");
    }
}
