using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Abstractions;

public interface IDomainEventHandler
{
    bool CanHandle(IDomainEvent domainEvent);
    Task HandleAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default);
}
