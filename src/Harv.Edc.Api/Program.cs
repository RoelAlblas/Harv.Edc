using System.Net;
using System.Text;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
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
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpOverrides;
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
            .AllowAnyMethod()
            .AllowCredentials()));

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
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                try
                {
                    var services = context.HttpContext.RequestServices;
                    var jti = context.Principal?.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Jti)?.Value;
                    if (jti is not null &&
                        await services.GetRequiredService<ITokenDenylist>()
                            .IsRevokedAsync(jti, context.HttpContext.RequestAborted))
                    {
                        context.Fail("The token has been revoked.");
                        return;
                    }

                    if (context.Principal is null ||
                        !AuthorizationPolicies.TryGetUserId(context.Principal, out var userId) ||
                        !await services.GetRequiredService<EdcDbContext>().Users
                            .AnyAsync(user => user.Id == userId && user.IsActive, context.HttpContext.RequestAborted))
                        context.Fail("The user is no longer active.");
                }
                catch (OperationCanceledException) when (context.HttpContext.RequestAborted.IsCancellationRequested)
                {
                    context.NoResult();
                }
            }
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
    foreach (var permission in new[] { "documents.view", "documents.create", "documents.update", "documents.delete", "reviews.view", "reviews.manage", "distributions.view", "distributions.create" })
        options.AddPolicy(permission, policy => policy
            .RequireAuthenticatedUser()
            .RequireAssertion(context => context.User.Claims.Any(claim => claim.Type == "permission" &&
                string.Equals(claim.Value, permission, StringComparison.OrdinalIgnoreCase))));
});

var rateLimiting = builder.Configuration.GetSection("RateLimiting");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login-link", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rateLimiting.GetValue("LoginLinkPermitLimit", 10),
            Window = TimeSpan.FromSeconds(rateLimiting.GetValue("LoginLinkWindowSeconds", 60)),
            QueueLimit = 0
        }));
    options.AddPolicy("token-exchange", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = rateLimiting.GetValue("TokenExchangePermitLimit", 30),
            Window = TimeSpan.FromSeconds(rateLimiting.GetValue("TokenExchangeWindowSeconds", 60)),
            QueueLimit = 0
        }));
});

builder.Services.AddHealthChecks()
    .AddDbContextCheck<EdcDbContext>("database", tags: ["ready"]);

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    foreach (var proxy in builder.Configuration.GetSection("Proxy:KnownProxies").Get<string[]>() ?? [])
        options.KnownProxies.Add(IPAddress.Parse(proxy));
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
app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    var headers = context.Response.Headers;
    headers["X-Content-Type-Options"] = "nosniff";
    headers["X-Frame-Options"] = "DENY";
    headers["Referrer-Policy"] = "no-referrer";
    headers["X-Correlation-Id"] = context.TraceIdentifier;
    if (!context.Request.Path.StartsWithSegments("/openapi") && !context.Request.Path.StartsWithSegments("/scalar"))
        headers["Content-Security-Policy"] = "default-src 'none'; frame-ancestors 'none'";
    await next();
});
app.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);
app.Services.GetRequiredService<ISecretProtector>();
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
app.UseRateLimiter();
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
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = check => check.Tags.Contains("ready") }).AllowAnonymous();

app.Run();

public partial class Program;
