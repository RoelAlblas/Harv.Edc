using Harv.Edc.Application.Abstractions;
using System.Text.Json;
using System.Net.Http.Json;
using Harv.Edc.Clients.Blazor.Projects;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Users;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Harv.Edc.Api.Tests;

public sealed class ProjectApiFactory : WebApplicationFactory<Program>
{
    public InMemoryProjectRepository Projects { get; } = new();
    public TestEmailSender Email { get; } = new();
    private readonly string _databaseName = $"ApiTests-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "test-only-key-not-for-production-1234567890",
            ["Security:MasterKey"] = "AAECAwQFBgcICQoLDA0ODxAREhMUFRYXGBkaGxwdHh8=",
            ["ConnectionStrings:Edc"] = "Server=tests;Database=EdcTests",
            ["Email:SendGrid:ApiKey"] = "test-key",
            ["Email:SendGrid:SenderAddress"] = "test@example.com",
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRepository<Project>>();
            services.RemoveAll<IUnitOfWork>();

            services.AddSingleton(Projects);
            services.AddSingleton<IRepository<Project>>(Projects);
            services.AddScoped<IUnitOfWork, UnitOfWork>();
            services.RemoveAll<IEmailService>();
            services.AddSingleton<IEmailService>(Email);
            services.RemoveAll<IDbContextOptionsConfiguration<EdcDbContext>>();
            services.RemoveAll<Microsoft.EntityFrameworkCore.DbContextOptions<EdcDbContext>>();
            services.RemoveAll<EdcDbContext>();
            services.AddDbContext<EdcDbContext>(options => options.UseInMemoryDatabase(_databaseName));
            services.AddSingleton<ProjectsClient>();
            services.AddSingleton<Harv.Edc.Clients.Blazor.Users.UsersClient>();
            services.AddSingleton<Harv.Edc.Clients.Blazor.Employees.EmployeesClient>();
        });
    }

    public async Task<string> GetTokenForAsync(string email, string username, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions, CancellationToken cancellationToken = default)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        await dbContext.Database.EnsureCreatedAsync();
        var user = new User(username, email, username);
        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync();

        var issuer = Services.GetRequiredService<ITokenIssuer>();
        var token = await issuer.CreateTokenAsync(user.Id, username, email, roles, permissions, cancellationToken);
        return token.Token;
    }

    public async Task<string> GetJwtAsync(HttpClient client)
    {
        using var scope = Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        await dbContext.Database.EnsureCreatedAsync();

        var user = await dbContext.Users.SingleOrDefaultAsync(candidate => candidate.Email == "test@example.com");
        if (user is null)
        {
            user = new User("test", "test@example.com", "Test User");
            var adminRole = new Role("admin", "Administrators");
            dbContext.Users.Add(user);
            dbContext.Roles.Add(adminRole);
            dbContext.UserRoles.Add(new UserRole(user.Id, adminRole.Id));

            // Add project permissions to admin role
            var permissions = new[]
            {
                new Permission("projects.view", "View projects"),
                new Permission("projects.create", "Create projects"),
                new Permission("projects.update", "Update projects"),
                new Permission("projects.delete", "Delete projects")
            };
            dbContext.Permissions.AddRange(permissions);
            foreach (var permission in permissions)
            {
                dbContext.RolePermissions.Add(new RolePermission(adminRole.Id, permission.Id));
            }

            await dbContext.SaveChangesAsync();
        }

        Email.Clear();
        var requestResponse = await client.PostAsJsonAsync("/api/auth/login-link", new { email = user.Email });
        requestResponse.EnsureSuccessStatusCode();
        var email = Assert.Single(Email.Messages);
        var loginUri = new Uri(email.Body.Split("\n\n")[1].Trim());
        var rawToken = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(loginUri.Query)["token"].ToString();

        var tokenResponse = await client.PostAsJsonAsync("/api/auth/token", new { token = rawToken });
        tokenResponse.EnsureSuccessStatusCode();
        using var response = await JsonDocument.ParseAsync(await tokenResponse.Content.ReadAsStreamAsync());
        return response.RootElement.GetProperty("token").GetString()!;
    }
}

public sealed class TestEmailSender : IEmailService
{
    public List<(string Recipient, string Subject, string Body, string HtmlBody)> Messages { get; } = [];

    public void Clear() => Messages.Clear();

    public Task SendAsync(string recipient, string subject, string body, string htmlBody, CancellationToken cancellationToken = default)
    {
        Messages.Add((recipient, subject, body, htmlBody));
        return Task.CompletedTask;
    }
}

public sealed class InMemoryProjectRepository : IRepository<Project>, IUnitOfWork
{
    private readonly Dictionary<Guid, Project> _projects = [];

    public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        _projects.TryGetValue(id, out var project);
        return Task.FromResult(project);
    }

    public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Project>>(_projects.Values.ToArray());

    public Task<IReadOnlyList<Project>> FindAsync(
        ISpecification<Project> specification, CancellationToken cancellationToken = default)
    {
        var predicate = specification.ToExpression().Compile();
        return Task.FromResult<IReadOnlyList<Project>>(_projects.Values.Where(predicate).ToArray());
    }

    public Task AddAsync(Project entity, CancellationToken cancellationToken = default)
    {
        _projects.Add(entity.Id, entity);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(Project entity, CancellationToken cancellationToken = default)
    {
        _projects[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_projects.Remove(id));

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(1);
}
