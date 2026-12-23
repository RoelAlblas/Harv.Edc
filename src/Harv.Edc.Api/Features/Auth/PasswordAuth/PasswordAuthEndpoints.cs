using System.Security.Claims;
using Harv.Edc.Api.Features.Settings;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Auth;
using Harv.Edc.Application.Settings;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Harv.Edc.Api.Features.Auth.PasswordAuth;

public static class PasswordAuthEndpoints
{
    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/password", PasswordSignIn)
            .WithSummary("Sign in with username/email and password")
            .RequireRateLimiting("token-exchange");
        group.MapPost("/two-factor", TwoFactorSignIn)
            .WithSummary("Complete a two-factor sign-in challenge")
            .RequireRateLimiting("token-exchange");
        group.MapPost("/forgot-password", ForgotPassword)
            .WithSummary("Request a password-reset email")
            .RequireRateLimiting("login-link");
        group.MapPost("/reset-password", ResetPassword)
            .WithSummary("Set a new password using a password-reset token")
            .RequireRateLimiting("login-link");
    }

    public static void MapMethods(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/auth/methods", GetMethods)
            .WithTags("Auth")
            .AllowAnonymous();

        var settings = routes.MapGroup("/api/settings/auth-methods")
            .WithTags("Settings")
            .RequireAuthorization(AuthorizationPolicies.AdminOnly);
        settings.MapPut("/", UpdateMethods);

        var me = routes.MapGroup("/api/users/me")
            .WithTags("Users")
            .RequireAuthorization(AuthorizationPolicies.SelfService);
        me.MapPost("/password", ChangePassword);
        me.MapPost("/two-factor/setup", BeginTwoFactorSetup);
        me.MapPost("/two-factor/confirm", ConfirmTwoFactorSetup);
        me.MapDelete("/two-factor", DisableTwoFactor);

        routes.MapPost("/api/auth/refresh", Refresh)
            .WithTags("Auth")
            .AllowAnonymous()
            .RequireRateLimiting("token-exchange");

        routes.MapPost("/api/auth/logout", Logout)
            .WithTags("Auth")
            .AllowAnonymous();
    }

    private static async Task<Results<Ok<PasswordSignInResult>, UnauthorizedHttpResult, ProblemHttpResult>> PasswordSignIn(
        [FromBody] PasswordSignInRequest request,
        IRequestHandler<PasswordSignInInput, Result<PasswordSignInResult>> handler,
        IRefreshTokenService refreshTokens,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new PasswordSignInInput(request.UsernameOrEmail!, request.Password!), cancellationToken);
        if (result is Result<PasswordSignInResult>.Success { Value.RequiresTwoFactor: false, Value.Token: not null } success)
            RefreshSessionCookies.Set(context.Response, await refreshTokens.IssueAsync(success.Value.UserId, cancellationToken));
        return result switch
        {
            Result<PasswordSignInResult>.Success ok => TypedResults.Ok(ok.Value),
            Result<PasswordSignInResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<PasswordSignInResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<Results<Ok<ExchangeLoginLinkResult>, UnauthorizedHttpResult, ProblemHttpResult>> TwoFactorSignIn(
        [FromBody] TwoFactorSignInRequest request,
        IRequestHandler<TwoFactorSignInInput, Result<ExchangeLoginLinkResult>> handler,
        IRefreshTokenService refreshTokens,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new TwoFactorSignInInput(request.ChallengeId, request.Code!), cancellationToken);
        if (result is Result<ExchangeLoginLinkResult>.Success success)
            RefreshSessionCookies.Set(context.Response, await refreshTokens.IssueAsync(success.Value.UserId, cancellationToken));
        return result switch
        {
            Result<ExchangeLoginLinkResult>.Success ok => TypedResults.Ok(ok.Value),
            Result<ExchangeLoginLinkResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<ExchangeLoginLinkResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<IResult> Refresh(
        HttpContext context,
        IRefreshTokenService refreshTokens,
        CancellationToken cancellationToken)
    {
        var raw = context.Request.Cookies[RefreshSessionCookies.CookieName];
        var outcome = raw is null ? null : await refreshTokens.RefreshAsync(raw, cancellationToken);
        if (outcome is null)
        {
            RefreshSessionCookies.Clear(context.Response);
            return TypedResults.Unauthorized();
        }
        RefreshSessionCookies.Set(context.Response, outcome.Refresh);
        return TypedResults.Ok(new ExchangeLoginLinkResult(outcome.AccessToken.Token, outcome.AccessToken.ExpiresInSeconds));
    }

    private static async Task<Results<Ok, ProblemHttpResult>> ForgotPassword(
        [FromBody] RequestPasswordResetRequest request,
        IRequestHandler<RequestPasswordResetInput, Result<RequestPasswordResetResult>> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new RequestPasswordResetInput(request.Email!), cancellationToken);
        return result switch
        {
            Result<RequestPasswordResetResult>.Success => TypedResults.Ok(),
            Result<RequestPasswordResetResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<Results<Ok<ResetPasswordResult>, UnauthorizedHttpResult, ProblemHttpResult>> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        IRequestHandler<ResetPasswordInput, Result<ResetPasswordResult>> handler,
        IRefreshTokenService refreshTokens,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new ResetPasswordInput(request.Token!, request.NewPassword!), cancellationToken);
        if (result is Result<ResetPasswordResult>.Success { Value.Token: not null } success)
            RefreshSessionCookies.Set(context.Response, await refreshTokens.IssueAsync(success.Value.UserId, cancellationToken));
        return result switch
        {
            Result<ResetPasswordResult>.Success ok => TypedResults.Ok(ok.Value),
            Result<ResetPasswordResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<ResetPasswordResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<Results<Ok<AuthMethodsResult>, ProblemHttpResult>> GetMethods(
        IRequestHandler<GetAuthMethodsInput, Result<AuthMethodsResult>> handler,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        return (await handler.HandleAsync(new GetAuthMethodsInput(), cancellationToken)).ToOk();
    }

    private static async Task<Results<Ok<AuthMethodsResult>, ProblemHttpResult>> UpdateMethods(
        [FromBody] UpdateAuthMethodsRequest request,
        IRequestHandler<UpdateAuthMethodsInput, Result<AuthMethodsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateAuthMethodsInput(request.LoginLink, request.Password, request.TwoFactor), cancellationToken)).ToOk();

    private static async Task<Results<Ok, UnauthorizedHttpResult, ForbidHttpResult, ProblemHttpResult>> ChangePassword(
        ClaimsPrincipal principal,
        [FromBody] ChangePasswordRequest request,
        IRequestHandler<ChangePasswordInput, Result<ChangePasswordResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        var result = await handler.HandleAsync(new ChangePasswordInput(userId, request.CurrentPassword, request.NewPassword!), cancellationToken);
        return result switch
        {
            Result<ChangePasswordResult>.Success => TypedResults.Ok(),
            Result<ChangePasswordResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<ChangePasswordResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<IResult> BeginTwoFactorSetup(
        ClaimsPrincipal principal,
        [FromBody] TwoFactorSetupRequest request,
        IRequestHandler<BeginTwoFactorSetupInput, Result<TwoFactorSetupResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        var result = await handler.HandleAsync(new BeginTwoFactorSetupInput(userId, request.Password!), cancellationToken);
        return result switch
        {
            Result<TwoFactorSetupResult>.Success success => TypedResults.Ok(success.Value),
            Result<TwoFactorSetupResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<TwoFactorSetupResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<IResult> ConfirmTwoFactorSetup(
        ClaimsPrincipal principal,
        [FromBody] TwoFactorCodeRequest request,
        IRequestHandler<ConfirmTwoFactorSetupInput, Result<TwoFactorConfirmResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        return (await handler.HandleAsync(new ConfirmTwoFactorSetupInput(userId, request.Code!), cancellationToken)).ToOk();
    }

    private static async Task<IResult> DisableTwoFactor(
        ClaimsPrincipal principal,
        [FromBody] TwoFactorDisableRequest request,
        IRequestHandler<DisableTwoFactorInput, Result<DisableTwoFactorResult>> handler,
        CancellationToken cancellationToken)
    {
        if (!AuthorizationPolicies.TryGetUserId(principal, out var userId))
            return TypedResults.Forbid();
        var result = await handler.HandleAsync(new DisableTwoFactorInput(userId, request.Code!, request.Password!), cancellationToken);
        return result switch
        {
            Result<DisableTwoFactorResult>.Success => TypedResults.Ok(),
            Result<DisableTwoFactorResult>.Failure { Error: Error.InvalidCredentials } => TypedResults.Unauthorized(),
            Result<DisableTwoFactorResult>.Failure failure => failure.Error.ToHttpResult(),
            _ => throw new System.Diagnostics.UnreachableException(),
        };
    }

    private static async Task<IResult> Logout(
        ClaimsPrincipal principal,
        HttpContext context,
        ITokenDenylist tokenDenylist,
        IRefreshTokenService refreshTokens,
        CancellationToken cancellationToken)
    {
        if (context.Request.Cookies[RefreshSessionCookies.CookieName] is { } raw)
            await refreshTokens.RevokeAsync(raw, cancellationToken);
        RefreshSessionCookies.Clear(context.Response);

        var jti = principal.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
        var expires = principal.FindFirst("exp")?.Value;
        if (jti is not null && long.TryParse(expires, out var expSeconds))
            await tokenDenylist.RevokeAsync(jti, DateTimeOffset.FromUnixTimeSeconds(expSeconds), cancellationToken);
        return TypedResults.Ok();
    }
}

public sealed record PasswordSignInRequest(string? UsernameOrEmail, string? Password);

public sealed record TwoFactorSignInRequest(Guid ChallengeId, string? Code);

public sealed record RequestPasswordResetRequest(string? Email);

public sealed record ResetPasswordRequest(string? Token, string? NewPassword);

public sealed record UpdateAuthMethodsRequest(bool LoginLink, bool Password, bool TwoFactor);

public sealed record ChangePasswordRequest(string? CurrentPassword, string? NewPassword);

public sealed record TwoFactorSetupRequest(string? Password);

public sealed record TwoFactorCodeRequest(string? Code);

public sealed record TwoFactorDisableRequest(string? Code, string? Password);
