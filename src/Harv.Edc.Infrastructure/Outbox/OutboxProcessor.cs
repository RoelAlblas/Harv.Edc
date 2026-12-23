using Harv.Edc.Application.Abstractions;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Harv.Edc.Infrastructure.Outbox;

public sealed class OutboxProcessor(
    IServiceProvider services,
    IConfiguration configuration,
    ILogger<OutboxProcessor> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (string.Equals(configuration["Outbox:Enabled"], "false", StringComparison.OrdinalIgnoreCase))
            return;

        var interval = TimeSpan.FromSeconds(Math.Max(1, int.TryParse(configuration["Outbox:IntervalSeconds"], out var parsedInterval) ? parsedInterval : 15));
        var batchSize = Math.Max(1, int.TryParse(configuration["Outbox:BatchSize"], out var parsedBatch) ? parsedBatch : 50);
        var maxAttempts = Math.Max(1, int.TryParse(configuration["Outbox:MaxAttempts"], out var parsedMaxAttempts) ? parsedMaxAttempts : 5);
        var retention = TimeSpan.FromDays(Math.Max(1, int.TryParse(configuration["Outbox:RetentionDays"], out var parsedRetention) ? parsedRetention : 7));

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessBatchAsync(batchSize, maxAttempts, retention, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox batch processing failed.");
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

    private async Task ProcessBatchAsync(int batchSize, int maxAttempts, TimeSpan retention, CancellationToken cancellationToken)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<EdcDbContext>();
        var serializer = scope.ServiceProvider.GetRequiredService<IOutboxSerializer>();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDomainEventDispatcher>();

        var messages = await dbContext.OutboxMessages
            .Where(message => message.ProcessedOnUtc == null && message.Attempts < maxAttempts)
            .OrderBy(message => message.OccurredOnUtc)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var domainEvent = serializer.Deserialize(message.Type, message.Content);
                await dispatcher.DispatchAsync(domainEvent, cancellationToken);
                message.MarkProcessed();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                logger.LogError(exception, "Outbox message {MessageId} ({Type}) failed to dispatch.", message.Id, message.Type);
                message.MarkFailed(exception.Message);
            }
        }

        if (messages.Count > 0)
            await dbContext.SaveChangesAsync(cancellationToken);

        var cutoff = DateTimeOffset.UtcNow - retention;
        var purged = await dbContext.OutboxMessages
            .Where(message => message.ProcessedOnUtc != null && message.ProcessedOnUtc < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
        if (purged > 0)
            logger.LogInformation("Purged {PurgedCount} processed outbox messages.", purged);
    }
}
