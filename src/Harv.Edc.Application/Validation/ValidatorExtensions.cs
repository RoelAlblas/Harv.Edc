using FluentValidation;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.BuildingBlocks.Validation;

namespace Harv.Edc.Application.Validation;

public static class ValidatorExtensions
{
    public static async Task ValidateInputAsync<TInput>(this IValidator<TInput> validator, TInput input, CancellationToken cancellationToken)
    {
        if (await validator.ValidateErrorAsync(input, cancellationToken) is { } error)
            throw new RequestValidationException(error.Errors);
    }
}
