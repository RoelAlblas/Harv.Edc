using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Compliance;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class UnitOfWork(EdcDbContext dbContext, IDomainEventDispatcher dispatcher, IOutboxSerializer outboxSerializer) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var events = dbContext.ChangeTracker.Entries<AggregateRoot>()
            .SelectMany(entry => entry.Entity.DomainEvents.Select(domainEvent => (entry.Entity, Event: domainEvent)))
            .ToArray();

        var outboxMessages = new List<OutboxMessage>(events.Length);
        foreach (var (_, domainEvent) in events)
        {
            dbContext.AuditRecords.Add(AuditRecord.FromEvent(domainEvent));
            var message = OutboxMessage.Create(domainEvent, outboxSerializer.Serialize(domainEvent));
            dbContext.OutboxMessages.Add(message);
            outboxMessages.Add(message);
        }

        int saved;
        try
        {
            saved = await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sql && ConflictMessage(sql) is not null)
        {
            throw new ResourceConflictException(ConflictMessage((SqlException)exception.InnerException!)!);
        }
        foreach (var (aggregate, domainEvent) in events)
            aggregate.RemoveDomainEvent(domainEvent);

        Exception? dispatchFailure = null;
        for (var index = 0; index < events.Length; index++)
        {
            if (dispatchFailure is not null)
                break;

            try
            {
                await dispatcher.DispatchAsync(events[index].Event, cancellationToken);
                outboxMessages[index].MarkProcessed();
            }
            catch (Exception exception)
            {
                outboxMessages[index].MarkFailed(exception.Message);
                dispatchFailure = exception;
            }
        }

        if (outboxMessages.Count > 0)
            await dbContext.SaveChangesAsync(CancellationToken.None);
        if (dispatchFailure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(dispatchFailure);
        return saved;
    }

    private static string? ConflictMessage(SqlException exception)
    {
        foreach (SqlError error in exception.Errors)
        {
            if (error.Number is 2601 or 2627)
            {
                if (error.Message.Contains("UX_Users_Username", StringComparison.Ordinal)) return "Username is already in use.";
                if (error.Message.Contains("UX_Users_Email", StringComparison.Ordinal)) return "Email is already in use.";
                if (error.Message.Contains("UX_Permissions_Key", StringComparison.Ordinal)) return "Permission key is already in use.";
                if (error.Message.Contains("UX_UserRoles_UserId_RoleId", StringComparison.Ordinal)) return "User already has this role.";
                if (error.Message.Contains("UX_Reviews_ActiveRevision", StringComparison.Ordinal)) return "The revision already has an active review.";
                if (error.Message.Contains("UX_Reviewers_ReviewId_EmployeeId", StringComparison.Ordinal)) return "The employee is already a reviewer on this review.";
                if (error.Message.Contains("UX_DistributionReceipts_DistributionId_EmployeeId", StringComparison.Ordinal)) return "The employee is already a recipient of this distribution.";
            }
            if (error.Number == 547 && (error.Message.Contains("FK_UserRoles_Users_UserId", StringComparison.Ordinal) ||
                error.Message.Contains("FK_UserRoles_Roles_RoleId", StringComparison.Ordinal) ||
                error.Message.Contains("FK_RolePermissions_Permissions_PermissionId", StringComparison.Ordinal)))
                return "The operation conflicts with a related record.";
        }
        return null;
    }
}
