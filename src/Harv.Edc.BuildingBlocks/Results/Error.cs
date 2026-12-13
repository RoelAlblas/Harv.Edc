namespace Harv.Edc.BuildingBlocks.Results;

public abstract record Error(string Code, string Message)
{
    public sealed record Validation(IReadOnlyDictionary<string, string[]> Errors)
        : Error("validation_failed", "Request validation failed.");

    public sealed record NotFound()
        : Error("not_found", "Not found.");

    public sealed record InvalidCredentials()
        : Error("invalid_credentials", "Invalid credentials.");

    public sealed record NotSupportedOperation(string Operation, string EntityName)
        : Error("not_supported", $"{EntityName} does not support '{Operation}'.");

    public sealed record Conflict(string Message)
        : Error("conflict", Message);

    public sealed record DomainRuleViolation(string Message)
        : Error("domain_rule_violation", Message);
}
