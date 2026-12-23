using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Application.Settings;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Infrastructure.Email;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Api.Features.Settings;

public static class SettingsEndpoints
{
    public static void Map(IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/settings").WithTags("Settings").RequireAuthorization(AuthorizationPolicies.AdminOnly);
        group.MapGet("/", GetSiteSettings);
        group.MapPut("/", UpdateSiteSettings);
        group.MapPut("/company-name", UpdateCompanyName);
    }

    public static SettingsResponse ToResponse(GetSiteSettingsResult result) =>
        new(result.CompanyName, result.FaviconUrl, result.LoginBackgroundUrl, result.DefaultLanguage,
            result.ThemeText, result.ThemePanel, result.ThemeAccent, result.ThemeSurface, result.ThemePage,
            result.ThemeDarkText, result.ThemeDarkPanel, result.ThemeDarkAccent, result.ThemeDarkSurface, result.ThemeDarkPage);

    private static async Task<Results<Ok<SettingsResponse>, ProblemHttpResult>> GetSiteSettings(
        IRequestHandler<GetSiteSettingsInput, Result<GetSiteSettingsResult>> handler,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "no-store";
        return (await handler.HandleAsync(new GetSiteSettingsInput(), cancellationToken))
            .ToOk(result => ToResponse(result));
    }

    private static async Task<Results<Ok<UpdateSiteSettingsResult>, ProblemHttpResult>> UpdateSiteSettings(
        [FromBody] UpdateSiteSettingsRequest request,
        IRequestHandler<UpdateSiteSettingsInput, Result<UpdateSiteSettingsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(), cancellationToken)).ToOk();

    private static async Task<Results<Ok<UpdateCompanySettingsResult>, ProblemHttpResult>> UpdateCompanyName(
        [FromBody] UpdateCompanyNameRequest request,
        IRequestHandler<UpdateCompanySettingsInput, Result<UpdateCompanySettingsResult>> handler,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request.ToInput(), cancellationToken)).ToOk();
}
