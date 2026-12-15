using FluentValidation;

namespace Harv.Edc.Application.Reviews;

public sealed class AddReviewCommentInputValidator : AbstractValidator<AddReviewCommentInput>
{
    public AddReviewCommentInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.ReviewId).NotEmpty();
        RuleFor(input => input.Text).NotEmpty().MaximumLength(4000);
        RuleFor(input => input.Anchor).MaximumLength(200);
        RuleFor(input => input.ParentCommentId).Must(id => id != Guid.Empty).When(input => input.ParentCommentId is not null);
    }
}
