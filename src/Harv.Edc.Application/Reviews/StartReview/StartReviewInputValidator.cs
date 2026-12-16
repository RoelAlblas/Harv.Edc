using FluentValidation;

namespace Harv.Edc.Application.Reviews;

public sealed class StartReviewInputValidator : AbstractValidator<StartReviewInput>
{
    public StartReviewInputValidator()
    {
        RuleFor(input => input.SubjectId).NotEmpty();
        RuleFor(input => input.ReviewerEmployeeIds).NotEmpty();
        RuleForEach(input => input.ReviewerEmployeeIds).NotEmpty();
        RuleFor(input => input.DueDate)
            .Must(dueDate => dueDate > DateTimeOffset.UtcNow)
            .When(input => input.DueDate is not null)
            .WithMessage("The review due date must be in the future.");
    }
}
