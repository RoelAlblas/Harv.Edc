using Harv.Edc.Domain.Common;

namespace Harv.Edc.Application.Abstractions;

public abstract class DomainEventHandler<TEvent> : IDomainEventHandler where TEvent : IDomainEvent
{
    public bool CanHandle(IDomainEvent domainEvent) => domainEvent is TEvent;

    public Task HandleAsync(IDomainEvent domainEvent, CancellationToken cancellationToken = default) =>
        domainEvent is TEvent typedEvent
            ? HandleAsync(typedEvent, cancellationToken)
            : throw new ArgumentException($"Expected a {typeof(TEvent).Name} event.", nameof(domainEvent));

    protected abstract Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
