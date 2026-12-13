using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application;

public sealed class DomainEventDispatcher(IEnumerable<IDomainEventHandler> handlers) : IDomainEventDispatcher
{
    public async Task DispatchAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        foreach (var handler in handlers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (handler.CanHandle(domainEvent))
                await handler.HandleAsync(domainEvent, cancellationToken);
        }
    }
}
