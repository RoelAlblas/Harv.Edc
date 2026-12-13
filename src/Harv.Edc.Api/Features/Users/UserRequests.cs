using System.ComponentModel.DataAnnotations;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Api.Localization;
using Harv.Edc.Application.Users;

namespace Harv.Edc.Api.Features.Users;

public sealed record CreateUserRequest(
    [property: NonBlank(ErrorMessage = "Username is required.")] string? Username,
    [property: EmailAddress(ErrorMessageResourceType = typeof(ApiMessages), ErrorMessageResourceName = nameof(ApiMessages.EmailInvalid))] string? Email,
    [property: NonBlank(ErrorMessage = "Display name is required.")] string? DisplayName);

public sealed record UpdateUserRequest(
    [property: NonBlank(ErrorMessage = "Username is required.")] string? Username,
    [property: EmailAddress(ErrorMessageResourceType = typeof(ApiMessages), ErrorMessageResourceName = nameof(ApiMessages.EmailInvalid))] string? Email,
    [property: NonBlank(ErrorMessage = "Display name is required.")] string? DisplayName,
    bool IsActive);

public static class UserRequestMapper
{
    public static CreateUserInput ToInput(this CreateUserRequest request) =>
        new(request.Username!, request.Email!, request.DisplayName!);

    public static UpdateUserInput ToInput(this UpdateUserRequest request, Guid id) =>
        new(id, request.Username!, request.Email!, request.DisplayName!, request.IsActive);
}