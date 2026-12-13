using FluentValidation;
using Harv.Edc.BuildingBlocks.Validation;

namespace Harv.Edc.BuildingBlocks.Tests;

public sealed class ValidatorExtensionsTests
{
    [Fact]
    public async Task ValidateErrorAsync_ReportsGroupedErrorsAndAcceptsValidInput()
    {
        var validator = new InputValidator();

        var error = await validator.ValidateErrorAsync(new Input(""));
        var valid = await validator.ValidateErrorAsync(new Input("valid"));

        Assert.NotNull(error);
        Assert.Single(error.Errors);
        Assert.Equal(new[] { "Name is required.", "Name is too short." }, error.Errors[nameof(Input.Name)]);
        Assert.Null(valid);
    }

    private sealed record Input(string Name);

    private sealed class InputValidator : AbstractValidator<Input>
    {
        public InputValidator()
        {
            RuleFor(input => input.Name).NotEmpty().WithMessage("Name is required.")
                .MinimumLength(2).WithMessage("Name is too short.");
        }
    }
}
