using System.ComponentModel.DataAnnotations;

namespace Harv.Edc.BuildingBlocks.Requests;

public static class RequestValidation
{
    public static IReadOnlyDictionary<string, string[]> Validate<TRequest>(TRequest request)
    {
        var validationResults = new List<ValidationResult>();
        Validator.TryValidateObject(request!, new ValidationContext(request!), validationResults, validateAllProperties: true);
        return validationResults
            .SelectMany(result => result.MemberNames.DefaultIfEmpty("input"), (result, member) => (member, result.ErrorMessage))
            .GroupBy(item => item.member)
            .ToDictionary(
                group => group.Key,
                group => group.Select(item => item.ErrorMessage ?? "The value is invalid.").ToArray());
    }
}