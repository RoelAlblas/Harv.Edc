using FluentValidation;

namespace Harv.Edc.Application.Approvals;

public sealed class UpdateApprovalRouteInputValidator : AbstractValidator<UpdateApprovalRouteInput>
{
    public UpdateApprovalRouteInputValidator()
    {
        RuleFor(input => input.RouteId).NotEmpty();
        RuleFor(input => input.Name).NotEmpty();
        RuleFor(input => input.Steps).NotEmpty();
        RuleFor(input => input.OwnerId).NotEqual(Guid.Empty).When(input => input.OwnerId is not null);
        RuleForEach(input => input.Steps).SetValidator(new ApprovalStepDefinitionValidator());
    }
}
