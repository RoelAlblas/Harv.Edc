using System.ComponentModel.DataAnnotations;
using Harv.Edc.Api.Localization;

namespace Harv.Edc.Api.Features.Auth.RequestLoginLink;

public sealed record RequestLoginLinkRequest(
    [property: Required(ErrorMessageResourceType = typeof(ApiMessages), ErrorMessageResourceName = nameof(ApiMessages.EmailRequired))]
    [property: EmailAddress(ErrorMessageResourceType = typeof(ApiMessages), ErrorMessageResourceName = nameof(ApiMessages.EmailInvalid))]
    string? Email);
