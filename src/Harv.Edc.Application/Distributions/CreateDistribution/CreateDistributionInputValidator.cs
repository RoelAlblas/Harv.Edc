using FluentValidation;

namespace Harv.Edc.Application.Distributions;

public sealed class CreateDistributionInputValidator : AbstractValidator<CreateDistributionInput>
{
    public CreateDistributionInputValidator()
    {
        RuleFor(input => input.RevisionId).NotEmpty();
        RuleFor(input => input.RecipientEmployeeIds).NotEmpty();
        RuleForEach(input => input.RecipientEmployeeIds).NotEmpty();
    }
}
