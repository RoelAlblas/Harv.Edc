using System.ComponentModel.DataAnnotations;

namespace Harv.Edc.Api.Features.Auth.IssueToken;

public sealed record IssueTokenRequest(
    [property: Required(ErrorMessage = "Token is required.")]
    string? Token);
