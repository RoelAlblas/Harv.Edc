using FluentValidation;

namespace Harv.Edc.Application.Employees;

public sealed class CreateEmployeeInputValidator : AbstractValidator<CreateEmployeeInput>
{
    public CreateEmployeeInputValidator()
    {
        RuleFor(input => input.EmployeeNumber).NotEmpty().WithMessage("Employee number is required.");
        RuleFor(input => input.Name).NotEmpty().WithMessage("Name is required.");
        RuleFor(input => input.UserId).Must(userId => userId != Guid.Empty).WithMessage("User is required.")
            .When(input => input.UserId is not null);
    }
}
