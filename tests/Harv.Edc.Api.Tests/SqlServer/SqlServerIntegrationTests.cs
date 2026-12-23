using System.Security.Cryptography;
using System.Text;
using Harv.Edc.Application;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Users;
using Harv.Edc.Infrastructure.Auth;
using Harv.Edc.Infrastructure.Email;
using Harv.Edc.Infrastructure.Persistence;
using Harv.Edc.Infrastructure.Outbox;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Harv.Edc.Api.Tests.SqlServer;

public sealed class SqlServerIntegrationTests
{
    [SqlServerFact]
    public async Task Migrations_ApplyCleanlyOnEmptyDatabase()
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        await using var context = database.CreateContext();

        Assert.True(await context.Database.CanConnectAsync());
        var applied = (await context.Database.GetAppliedMigrationsAsync()).ToList();
        Assert.Contains(applied, migration => migration.Contains("AddDistributions"));
        Assert.Equal(
            context.Database.GetMigrations(),
            applied);
    }

    [SqlServerFact]
    public async Task Constraints_RejectDuplicateEmailAndReportConflict()
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        await using var context = database.CreateContext();
        context.Users.Add(new User("first", "dup@example.test", "First"));
        context.Users.Add(new User("second", "dup@example.test", "Second"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        var sql = Assert.IsType<SqlException>(exception.InnerException);
        Assert.Contains(sql.Number, new[] { 2601, 2627 });

        // Through the UnitOfWork the same violation surfaces as a domain conflict.
        await using var second = database.CreateContext();
        second.Users.Add(new User("existing", "dup@example.test", "Existing"));
        await second.SaveChangesAsync();
        second.Users.Add(new User("third", "dup@example.test", "Third"));
        var unitOfWork = new UnitOfWork(second, new DomainEventDispatcher([]), new OutboxSerializer());
        await Assert.ThrowsAsync<Harv.Edc.Application.Exceptions.ResourceConflictException>(
            () => unitOfWork.SaveChangesAsync());
    }

    [SqlServerFact]
    public async Task Constraints_RejectDuplicateRevisionNumberAcrossContexts()
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        Guid documentId;
        await using (var seed = database.CreateContext())
        {
            var project = new Harv.Edc.Domain.Projects.Project("P-1", "Project", "Description");
            var document = new Harv.Edc.Domain.Documents.ControlledDocument("D-1", "Document", "Internal", project);
            seed.Projects.Add(project);
            seed.ControlledDocuments.Add(document);
            await seed.SaveChangesAsync();
            documentId = document.Id;
        }

        // Both contexts snapshot the document before either revision is saved,
        // so the in-memory duplicate check passes and the unique index decides.
        await using var contextA = database.CreateContext();
        await using var contextB = database.CreateContext();
        var documentA = await contextA.ControlledDocuments.Include(d => d.Revisions).SingleAsync(d => d.Id == documentId);
        var documentB = await contextB.ControlledDocuments.Include(d => d.Revisions).SingleAsync(d => d.Id == documentId);

        var revisionA = documentA.AddRevision("A", "files/a");
        await contextA.Revisions.AddAsync(revisionA);
        await contextA.SaveChangesAsync();

        var revisionB = documentB.AddRevision("A", "files/b");
        await contextB.Revisions.AddAsync(revisionB);
        var rejection = await Record.ExceptionAsync(() => contextB.SaveChangesAsync());
        var update = Assert.IsAssignableFrom<DbUpdateException>(rejection);
        var sql = Assert.IsType<SqlException>(update.InnerException);
        Assert.Contains(sql.Number, new[] { 2601, 2627 });
    }

    [SqlServerFact]
    public async Task TokenExchange_UnderConcurrencyOnlyOneAttemptWins()
    {
        await using var database = await SqlServerTestDatabase.CreateAsync();
        const string rawToken = "concurrent-token";
        var tokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        await using (var context = database.CreateContext())
        {
            var user = new User("concurrent", "concurrent@example.test", "Concurrent User");
            context.Users.Add(user);
            context.LoginLinkTokens.Add(new LoginLinkToken(user.Id, tokenHash, DateTimeOffset.UtcNow.AddMinutes(15)));
            await context.SaveChangesAsync();
        }

        var attempts = Enumerable.Range(0, 4)
            .Select(_ => ExchangeAttemptAsync(database, rawToken))
            .ToArray();
        var results = await Task.WhenAll(attempts);

        Assert.Equal(1, results.Count(token => token is not null));
        await using var verify = database.CreateContext();
        var stored = await verify.LoginLinkTokens.SingleAsync(token => token.TokenHash == tokenHash);
        Assert.NotNull(stored.ConsumedAtUtc);
    }

    private static async Task<AuthToken?> ExchangeAttemptAsync(SqlServerTestDatabase database, string rawToken)
    {
        try
        {
            await using var context = database.CreateContext();
            var service = CreateLoginLinkService(context);
            return await service.ExchangeAsync(rawToken);
        }
        catch (Exception)
        {
            // The losing transaction surfaces as a deadlock victim, a
            // serializable-conflict error, or EF's transient-failure wrapper;
            // either way only one exchange may win.
            return null;
        }
    }

    private static LoginLinkService CreateLoginLinkService(EdcDbContext context)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:LoginUrl"] = "https://localhost/login"
            })
            .Build();
        return new LoginLinkService(
            context,
            new TestEmailSender(),
            new StubTokenIssuer(),
            configuration,
            new StubCompanyNameProvider(),
            new StubSettingsStore(),
            Options.Create(new EmailThemeOptions()),
            new StubPasswordAuthService(),
            new UnitOfWork(context, new DomainEventDispatcher([]), new OutboxSerializer()));
    }

    private sealed class StubTokenIssuer : ITokenIssuer
    {
        public Task<AuthToken> CreateTokenAsync(Guid userId, string username, string email,
            IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new AuthToken("jwt", 3600, userId));
    }

    private sealed class StubCompanyNameProvider : ICompanyNameProvider
    {
        public Task<string> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult("Test");
    }

    private sealed class StubPasswordAuthService : IPasswordAuthService
    {
        public Task<PasswordSignInOutcome> SignInAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AuthToken?> CompleteTwoFactorAsync(Guid challengeId, string code, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<AccountActivationStatus> SendAccountActivationAsync(Guid userId, CancellationToken cancellationToken = default) => Task.FromResult(AccountActivationStatus.MethodDisabled);
        public Task<PasswordResetOutcome?> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> ChangePasswordAsync(Guid userId, string? currentPassword, string newPassword, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TwoFactorSetupOutcome?> BeginTwoFactorSetupAsync(Guid userId, string password, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<TwoFactorConfirmOutcome?> ConfirmTwoFactorSetupAsync(Guid userId, string code, CancellationToken cancellationToken = default) => throw new NotImplementedException();
        public Task<bool> DisableTwoFactorAsync(Guid userId, string code, string password, CancellationToken cancellationToken = default) => throw new NotImplementedException();
    }

    private sealed class StubSettingsStore : ISettingsStore
    {
        public Task<string?> GetAsync(string key, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);
        public Task SetAsync(string key, string value, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task SetManyAsync(IReadOnlyDictionary<string, string> values, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
