using FluentValidation;

namespace Harv.Edc.Application.Approvals;

public sealed class UpdateApprovalRouteInputValidator : AbstractValidator<UpdateApprovalRouteInput>
{
    public UpdateApprovalRouteInputValidator()
    {
        RuleFor(input => input.RouteId).NotEmpty();
        RuleFor(input => input.Name).NotEmpty();
        RuleFor(input => input.Steps).NotEmpty();
        RuleForEach(input => input.Steps).SetValidator(new ApprovalStepDefinitionValidator());
    }
}
