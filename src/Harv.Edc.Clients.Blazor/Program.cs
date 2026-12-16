using Harv.Edc.Clients.Blazor;
using Harv.Edc.Clients.Blazor.Authentication;
using Harv.Edc.Clients.Blazor.Branding;
using Harv.Edc.Clients.Blazor.Documents;
using Harv.Edc.Clients.Blazor.Localization;
using Harv.Edc.Clients.Blazor.Projects;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? builder.HostEnvironment.BaseAddress;
builder.Services.AddScoped<SiteLanguage>();
builder.Services.AddScoped<LoginSession>();
builder.Services.AddScoped(serviceProvider =>
{
    var apiUri = new Uri(apiBaseUrl);
    var handler = new ApiAuthorizationHandler(serviceProvider.GetRequiredService<LoginSession>(), apiUri,
        serviceProvider.GetRequiredService<SiteLanguage>())
    {
        InnerHandler = new HttpClientHandler(),
    };
    return new HttpClient(handler) { BaseAddress = apiUri };
});
builder.Services.AddScoped<LoginClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Authentication.AuthClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Authentication.SetupState>();
builder.Services.AddScoped<SiteBranding>();
builder.Services.AddScoped<SettingsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Administration.AdministrationClient>();
builder.Services.AddScoped<ProjectsClient>();
builder.Services.AddScoped<DocumentsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Users.UsersClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Reviews.ReviewsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Approvals.ApprovalsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Revisions.RevisionsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Distributions.DistributionsClient>();
builder.Services.AddScoped<Harv.Edc.Clients.Blazor.Audit.AuditClient>();
builder.Services.AddMudServices();
builder.Services.AddScoped<MudBlazor.MudLocalizer, AdministrationMudLocalizer>();
builder.Services.AddScoped<MudBlazor.ILocalizationInterceptor>(services =>
    new MudBlazor.DefaultLocalizationInterceptor(services.GetRequiredService<ILoggerFactory>(), services.GetRequiredService<MudBlazor.MudLocalizer>()) { IgnoreDefaultEnglish = true });

var host = builder.Build();
await host.Services.GetRequiredService<SiteLanguage>().InitializeAsync();
await host.RunAsync();
