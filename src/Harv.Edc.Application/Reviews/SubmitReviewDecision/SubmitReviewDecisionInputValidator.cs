using FluentValidation;
using Harv.Edc.Domain.Reviews;

namespace Harv.Edc.Application.Reviews;

public sealed class SubmitReviewDecisionInputValidator : AbstractValidator<SubmitReviewDecisionInput>
{
    public SubmitReviewDecisionInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.ReviewId).NotEmpty();
        RuleFor(input => input.Decision)
            .IsInEnum()
            .NotEqual(ReviewDecision.Pending)
            .WithMessage("A review decision must be 'Accepted' or 'Rejected'.");
    }
}
