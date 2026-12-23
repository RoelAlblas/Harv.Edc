using FluentValidation;

namespace Harv.Edc.Application.Approvals;

public sealed class CreateApprovalRouteInputValidator : AbstractValidator<CreateApprovalRouteInput>
{
    public CreateApprovalRouteInputValidator()
    {
        RuleFor(input => input.ProjectId).NotEmpty();
        RuleFor(input => input.Name).NotEmpty();
        RuleFor(input => input.Steps).NotEmpty();
        RuleFor(input => input.OwnerId).NotEqual(Guid.Empty).When(input => input.OwnerId is not null);
        RuleForEach(input => input.Steps).SetValidator(new ApprovalStepDefinitionValidator());
    }
}
