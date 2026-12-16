using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Documents;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Harv.Edc.Infrastructure.Retention;

public sealed class RetentionSweepService(
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<RetentionSweepService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.Equals(configuration["Retention:Enabled"], "false", StringComparison.OrdinalIgnoreCase))
            return;

        var interval = TimeSpan.FromHours(Math.Max(1, int.TryParse(configuration["Retention:SweepIntervalHours"], out var parsedSweep) ? parsedSweep : 24));
        var initialDelay = TimeSpan.FromSeconds(Math.Max(0, int.TryParse(configuration["Retention:InitialDelaySeconds"], out var parsedDelay) ? parsedDelay : 60));
        try
        {
            await Task.Delay(initialDelay, stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await SweepAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Retention sweep failed.");
            }

            try
            {
                await Task.Delay(interval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        var now = DateTimeOffset.UtcNow;
        var documents = await dbContext.ControlledDocuments
            .Where(document => document.RetentionDays != null)
            .ToListAsync(cancellationToken);

        var archived = 0;
        foreach (var document in documents)
        {
            var retention = TimeSpan.FromDays(document.RetentionDays!.Value);
            foreach (var revision in document.Revisions.Where(revision =>
                         revision.Status == RevisionStatus.Obsolete &&
                         revision.ObsoletedDate is { } obsoleted &&
                         obsoleted + retention <= now))
            {
                revision.Archive("Retention period elapsed.");
                archived++;
            }
        }

        var expiredTokens = await dbContext.RevokedTokens
            .Where(token => token.ExpiresAtUtc <= now)
            .ToListAsync(cancellationToken);
        dbContext.RevokedTokens.RemoveRange(expiredTokens);

        if (archived > 0 || expiredTokens.Count > 0)
            await unitOfWork.SaveChangesAsync(cancellationToken);
        if (archived > 0)
            logger.LogInformation("Retention sweep archived {Count} obsolete revision(s).", archived);
        if (expiredTokens.Count > 0)
            logger.LogInformation("Retention sweep purged {Count} expired revoked token(s).", expiredTokens.Count);
    }
}
