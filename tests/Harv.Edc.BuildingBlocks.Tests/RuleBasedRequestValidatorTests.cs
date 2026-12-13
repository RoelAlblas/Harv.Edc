using Harv.Edc.BuildingBlocks.Requests;

namespace Harv.Edc.BuildingBlocks.Tests;

public sealed class RuleBasedRequestValidatorTests
{
    [Fact]
    public void Validate_ReturnsErrorsForInvalidPropertiesAndRequestRules()
    {
        var validator = new RuleBasedRequestValidator<SampleRequest>(
        [
            ValidationRule<SampleRequest>.For(
                nameof(SampleRequest.Name), request => request.Name,
                name => !string.IsNullOrWhiteSpace(name), "Name is required."),
            ValidationRule<SampleRequest>.ForRequest(
                "request", request => request.Name != request.Confirmation,
                "Name and confirmation must differ."),
        ]);

        var errors = validator.Validate(new SampleRequest(" ", " "));

        Assert.Equal("Name is required.", Assert.Single(errors[nameof(SampleRequest.Name)]));
        Assert.Equal("Name and confirmation must differ.", Assert.Single(errors["request"]));
    }

    [Fact]
    public void Validate_GroupsMultipleErrorsForTheSameMember()
    {
        var validator = new RuleBasedRequestValidator<SampleRequest>(
        [
            ValidationRule<SampleRequest>.For(
                nameof(SampleRequest.Name), request => request.Name,
                name => name.Length > 2, "Name is too short."),
            ValidationRule<SampleRequest>.For(
                nameof(SampleRequest.Name), request => request.Name,
                name => name.Length > 20, "Name is too long."),
        ]);

        var errors = validator.Validate(new SampleRequest("x", "y"));

        Assert.Equal(["Name is too short.", "Name is too long."], errors[nameof(SampleRequest.Name)]);
    }

    private sealed record SampleRequest(string Name, string Confirmation);
}
