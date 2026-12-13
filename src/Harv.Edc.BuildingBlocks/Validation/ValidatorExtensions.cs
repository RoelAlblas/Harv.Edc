using FluentValidation;
using Harv.Edc.BuildingBlocks.Results;

namespace Harv.Edc.BuildingBlocks.Validation;

public static class ValidatorExtensions
{
    public static async Task<Error.Validation?> ValidateErrorAsync<TInput>(this IValidator<TInput> validator, TInput input, CancellationToken cancellationToken = default)
    {
        var validation = await validator.ValidateAsync(input, cancellationToken);
        return validation.IsValid ? null : new Error.Validation(new Dictionary<string, string[]>(validation.ToDictionary()));
    }
}
