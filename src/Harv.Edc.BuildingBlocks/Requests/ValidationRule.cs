namespace Harv.Edc.BuildingBlocks.Requests;

public sealed record ValidationRule<TRequest>(
    string MemberName,
    Func<TRequest, bool> IsValid,
    string ErrorMessage)
{
    public static ValidationRule<TRequest> For<TValue>(
        string memberName,
        Func<TRequest, TValue> select,
        Func<TValue, bool> isValid,
        string errorMessage) =>
        new(memberName, request => isValid(select(request)), errorMessage);

    public static ValidationRule<TRequest> ForRequest(
        string memberName,
        Func<TRequest, bool> isValid,
        string errorMessage) =>
        new(memberName, isValid, errorMessage);
}
