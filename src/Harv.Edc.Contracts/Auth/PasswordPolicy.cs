namespace Harv.Edc.Contracts;

public static class PasswordPolicy
{
    public const int MinimumLength = 12;

    public static bool IsStrongEnough(string? password) =>
        password is { Length: >= MinimumLength }
        && password.Any(char.IsUpper)
        && password.Any(char.IsLower)
        && password.Any(char.IsDigit);
}
