namespace Harv.Edc.BuildingBlocks.Requests;

public sealed class RuleBasedRequestValidator<TRequest>(
    IEnumerable<ValidationRule<TRequest>> rules) : IRequestValidator<TRequest>
{
    private readonly ValidationRule<TRequest>[] _rules = [.. rules];

    public IReadOnlyDictionary<string, string[]> Validate(TRequest request) =>
        _rules
            .Where(rule => !rule.IsValid(request))
            .GroupBy(rule => rule.MemberName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(rule => rule.ErrorMessage).ToArray());
}
