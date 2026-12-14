using System.Text;
using System.Security.Claims;
using System.Text.Json.Serialization;
using Harv.Edc.Api;
using Harv.Edc.Api.Features;
using Harv.Edc.Api.Features.Settings;
using Harv.Edc.Api.Features.Shared;
using Harv.Edc.Api.Localization;
using Harv.Edc.Application;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Settings;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.BuildingBlocks;
using Harv.Edc.Infrastructure;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddValidation();
var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
for (var index = 0; index < corsOrigins.Length; index++)
{
    var origin = corsOrigins[index];
    if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) || !uri.IsWellFormedOriginalString() ||
        (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) ||
        !string.IsNullOrEmpty(uri.UserInfo) || origin.Any(char.IsWhiteSpace))
        throw new InvalidOperationException("Invalid CORS origin. Configure an HTTP(S) origin without credentials, a path, or a trailing slash.");

    var authorityStart = origin.IndexOf("://", StringComparison.Ordinal);
    if (authorityStart < 0 || origin.AsSpan(authorityStart + 3).IndexOfAny("/\\?#") >= 0)
        throw new InvalidOperationException("Invalid CORS origin. Configure an HTTP(S) origin without credentials, a path, or a trailing slash.");

    corsOrigins[index] = uri.GetLeftPart(UriPartial.Authority);
}
builder.Services.AddCors(options =>
    options.AddPolicy("BlazorClient", policy =>
        policy.WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()));

var jwt = builder.Configuration.GetSection("Jwt");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtKey = jwt["Key"];
        if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
            throw new InvalidOperationException("Jwt:Key must be configured with at least 32 UTF-8 bytes.");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwt["Issuer"],
            ValidAudience = jwt["Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
        };
    });
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme).ValidateOnStart();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(AuthorizationPolicies.AdminOnly, policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == ClaimTypes.Role &&
            string.Equals(claim.Value, "admin", StringComparison.OrdinalIgnoreCase))));
    options.AddPolicy(AuthorizationPolicies.SelfService, policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => AuthorizationPolicies.TryGetUserId(context.User, out _)));
    options.AddPolicy("projects.view", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
            string.Equals(claim.Value, "projects.view", StringComparison.OrdinalIgnoreCase))));
    options.AddPolicy("projects.create", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
            string.Equals(claim.Value, "projects.create", StringComparison.OrdinalIgnoreCase))));
    options.AddPolicy("projects.update", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
            string.Equals(claim.Value, "projects.update", StringComparison.OrdinalIgnoreCase))));
    options.AddPolicy("projects.delete", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
            string.Equals(claim.Value, "projects.delete", StringComparison.OrdinalIgnoreCase))));
    foreach (var permission in new[] { "documents.view", "documents.create", "documents.update", "documents.delete", "reviews.view", "reviews.manage" })
        options.AddPolicy(permission, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
                string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase))));
});

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
{
    var problem = context.ProblemDetails;
    if (problem.Title is not null)
        problem.Title = ApiMessages.Translate(problem.Title);
    if (problem.Detail is not null)
        problem.Detail = ApiMessages.Translate(problem.Detail);
    if (problem is Microsoft.AspNetCore.Mvc.ValidationProblemDetails validation)
    {
        foreach (var key in validation.Errors.Keys.ToArray())
            validation.Errors[key] = validation.Errors[key].Select(ApiMessages.Translate).ToArray();
    }
    else if (problem is Microsoft.AspNetCore.Http.HttpValidationProblemDetails httpValidation)
    {
        foreach (var key in httpValidation.Errors.Keys.ToArray())
            httpValidation.Errors[key] = httpValidation.Errors[key].Select(ApiMessages.Translate).ToArray();
    }
});
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer(async (document, context, cancellationToken) =>
    {
        var companyName = await context.ApplicationServices.GetRequiredService<ICompanyNameProvider>().GetAsync(cancellationToken);
        document.Info = new OpenApiInfo
        {
            Title = $"{companyName} API",
            Version = "v1",
            Description = $"API for the {companyName} application.",
            Contact = new OpenApiContact { Name = companyName },
            License = new OpenApiLicense { Name = "MIT" },
        };
    });
});

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddFeatures();

var app = builder.Build();
app.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
    if (db.Database.IsRelational())
        await db.Database.MigrateAsync();
}
app.Services.ValidateRequestHandlers();
var localization = new RequestLocalizationOptions()
    .SetDefaultCulture("en")
    .AddSupportedCultures("en", "nl")
    .AddSupportedUICultures("en", "nl");
localization.RequestCultureProviders =
[
    new Microsoft.AspNetCore.Localization.AcceptLanguageHeaderRequestCultureProvider(),
    new StoredDefaultLanguageCultureProvider(),
];
localization.ApplyCurrentCultureToResponseHeaders = true;
app.UseRequestLocalization(localization);
app.Use(async (context, next) =>
{
    context.Response.Headers.Append("Vary", "Accept-Language");
    await next();
});
app.UseCors("BlazorClient");

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/branding", async (HttpContext context,
        IRequestHandler<GetSiteSettingsInput, Result<GetSiteSettingsResult>> handler,
        CancellationToken cancellationToken) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return (await handler.HandleAsync(new GetSiteSettingsInput(), cancellationToken))
        .ToOk(result => SettingsEndpoints.ToResponse(result));
}).AllowAnonymous();
app.MapApiEndpoints();

app.Run();

public partial class Program;
