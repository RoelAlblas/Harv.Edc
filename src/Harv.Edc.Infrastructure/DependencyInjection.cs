using Harv.Edc.Application.Abstractions;
using Harv.Edc.Infrastructure.Auth;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Outbox;
using Harv.Edc.Infrastructure.Persistence;
using Harv.Edc.Infrastructure.Retention;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SendGrid;

namespace Harv.Edc.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddOptions<EdcDatabaseOptions>()
            .Configure(options => options.Edc = configuration.GetConnectionString("Edc") ?? string.Empty)
            .Validate(options => !string.IsNullOrWhiteSpace(options.Edc), "Connection string 'Edc' is not configured.")
            .ValidateOnStart();
        services.AddDbContext<EdcDbContext>((provider, options) =>
            options.UseSqlServer(provider.GetRequiredService<IOptions<EdcDatabaseOptions>>().Value.Edc));
        services.AddSingleton<ITokenIssuer, JwtAuthenticator>();
        services.AddScoped<ILoginLinkService, LoginLinkService>();
        services.AddScoped<IPasswordAuthService, PasswordAuthService>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITotpService, TotpService>();
        services.AddSingleton<ISecretProtector, AesSecretProtector>();
        services.AddScoped<ITokenDenylist, TokenDenylist>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<ISettingsStore, SettingsStore>();
        services.AddScoped<ICompanyNameProvider, CompanyNameProvider>();
        services.AddOptions<BrandingOptions>()
            .Configure(options => options.CompanyName = configuration["Branding:CompanyName"] ?? "Harv EDC")
            .Validate(options => !string.IsNullOrWhiteSpace(options.CompanyName) &&
                options.CompanyName.Length <= 100 && !options.CompanyName.Any(char.IsControl),
                "Branding:CompanyName must be a non-empty single-line name of at most 100 characters.")
            .ValidateOnStart();
        services.AddOptions<EmailThemeOptions>()
            .Configure(options =>
            {
                var section = configuration.GetSection("Branding:Email");
                options.Background = section[nameof(options.Background)] ?? options.Background;
                options.Panel = section[nameof(options.Panel)] ?? options.Panel;
                options.Border = section[nameof(options.Border)] ?? options.Border;
                options.Text = section[nameof(options.Text)] ?? options.Text;
                options.Accent = section[nameof(options.Accent)] ?? options.Accent;
                options.ButtonBackground = section[nameof(options.ButtonBackground)] ?? options.ButtonBackground;
                options.ButtonBorder = section[nameof(options.ButtonBorder)] ?? options.ButtonBorder;
                options.ButtonText = section[nameof(options.ButtonText)] ?? options.ButtonText;
                options.Link = section[nameof(options.Link)] ?? options.Link;
                options.LogoUrl = section[nameof(options.LogoUrl)];
            })
            .Validate(options => options.IsValid(), "Branding:Email colors must be six-digit hex or valid RGB/RGBA values and LogoUrl must be an absolute HTTPS URL.")
            .ValidateOnStart();
        services.AddOptions<SendGridEmailOptions>()
            .Configure(options =>
            {
                var section = configuration.GetSection(SendGridEmailOptions.SectionName);
                options.ApiKey = section[nameof(SendGridEmailOptions.ApiKey)] ?? string.Empty;
                options.SenderAddress = section[nameof(SendGridEmailOptions.SenderAddress)] ?? string.Empty;
            })
            .Validate(options => !string.IsNullOrWhiteSpace(options.ApiKey), "Email:SendGrid:ApiKey is required.")
            .Validate(options => !string.IsNullOrWhiteSpace(options.SenderAddress), "Email:SendGrid:SenderAddress is required.")
            .ValidateOnStart();
        services.AddScoped<ISendGridClient>(provider =>
            new SendGridClient(provider.GetRequiredService<IOptions<SendGridEmailOptions>>().Value.ApiKey));
        services.AddScoped<IEmailService, SendGridEmailService>();
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped(typeof(IPagedReader<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddSingleton<IOutboxSerializer, OutboxSerializer>();
        services.AddHostedService<OutboxProcessor>();
        services.AddHostedService<RetentionSweepService>();

        return services;
    }
}
