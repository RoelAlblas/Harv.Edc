using FluentValidation;

namespace Harv.Edc.Application.Reviews;

public sealed class StartReviewInputValidator : AbstractValidator<StartReviewInput>
{
    public StartReviewInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.ReviewerEmployeeIds).NotEmpty();
        RuleForEach(input => input.ReviewerEmployeeIds).NotEmpty();
    }
}
