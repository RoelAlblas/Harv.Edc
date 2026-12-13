using FluentValidation;
using FluentValidation.Results;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.Application.Validation;
using Harv.Edc.BuildingBlocks.Validation;

namespace Harv.Edc.Application.Tests;

public sealed class ValidatorExtensionsTests
{
    [Fact]
    public async Task ValidateErrorAsync_ValidInputReturnsNoError()
    {
        var validator = new RecordingValidator(new ValidationResult());
        var input = new object();
        using var source = new CancellationTokenSource();

        var error = await validator.ValidateErrorAsync(input, source.Token);

        Assert.Null(error);
        Assert.Same(input, validator.Input);
        Assert.Equal(source.Token, validator.Token);
    }

    [Fact]
    public async Task ValidateErrorAsync_GroupsMessagesByField()
    {
        var validator = new RecordingValidator(new ValidationResult([
            new ValidationFailure("Name", "first"),
            new ValidationFailure("Email", "invalid"),
            new ValidationFailure("Name", "second")
        ]));

        var error = await validator.ValidateErrorAsync(new object());

        Assert.NotNull(error);
        Assert.Equal(2, error.Errors.Count);
        Assert.Equal(new[] { "first", "second" }, error.Errors["Name"]);
        Assert.Equal(new[] { "invalid" }, error.Errors["Email"]);
    }

    [Fact]
    public async Task ValidateErrorAsync_PropagatesCancellation()
    {
        var validator = new RecordingValidator(new ValidationResult());
        using var source = new CancellationTokenSource();
        source.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => validator.ValidateErrorAsync(new object(), source.Token));
    }

    [Fact]
    public async Task ValidateInputAsync_PreservesExceptionBasedBehavior()
    {
        var validator = new RecordingValidator(new ValidationResult([new ValidationFailure("Name", "required")]));

        var error = await Assert.ThrowsAsync<RequestValidationException>(() => validator.ValidateInputAsync(new object(), CancellationToken.None));

        Assert.Equal(new[] { "required" }, error.Errors["Name"]);
    }

    private sealed class RecordingValidator(ValidationResult result) : AbstractValidator<object>
    {
        public object? Input { get; private set; }
        public CancellationToken Token { get; private set; }

        public override Task<ValidationResult> ValidateAsync(ValidationContext<object> context, CancellationToken cancellation = default)
        {
            Input = context.InstanceToValidate;
            Token = cancellation;
            cancellation.ThrowIfCancellationRequested();
            return Task.FromResult(result);
        }
    }
}
