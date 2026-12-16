using FluentValidation;

namespace Harv.Edc.Application.Approvals;

public sealed class StartApprovalWorkflowInputValidator : AbstractValidator<StartApprovalWorkflowInput>
{
    public StartApprovalWorkflowInputValidator()
    {
        RuleFor(input => input.DocumentId).NotEmpty();
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.ActorUserId).NotEmpty();
        RuleForEach(input => input.Steps)
            .SetValidator(new ApprovalStepDefinitionValidator())
            .When(input => input.Steps is not null);
        RuleFor(input => input.DueDate)
            .Must(dueDate => dueDate > DateTimeOffset.UtcNow)
            .When(input => input.DueDate is not null)
            .WithMessage("The review due date must be in the future.");
    }
}
