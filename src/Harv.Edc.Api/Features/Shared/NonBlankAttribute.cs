using System.ComponentModel.DataAnnotations;
using Harv.Edc.Api.Localization;

namespace Harv.Edc.Api.Features.Shared;

[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class NonBlankAttribute(bool allowNull = false) : ValidationAttribute
{
    public override bool IsValid(object? value) =>
        value is null ? allowNull : value is string text && !string.IsNullOrWhiteSpace(text);

    public override string FormatErrorMessage(string name) => ApiMessages.Translate(base.FormatErrorMessage(name));
}
