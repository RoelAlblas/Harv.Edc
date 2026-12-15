using System.Text.Json;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Infrastructure.Outbox;

public sealed class OutboxSerializer : IOutboxSerializer
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    public string Serialize(IDomainEvent domainEvent) =>
        JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), Options);

    public IDomainEvent Deserialize(string type, string content)
    {
        var eventType = Type.GetType(type, throwOnError: false)
            ?? throw new InvalidOperationException($"Cannot resolve outbox event type '{type}'.");
        if (!typeof(IDomainEvent).IsAssignableFrom(eventType))
            throw new InvalidOperationException($"Outbox event type '{type}' is not a domain event.");
        return (IDomainEvent)(JsonSerializer.Deserialize(content, eventType, Options)
            ?? throw new InvalidOperationException($"Outbox message content for '{type}' could not be deserialized."));
    }
}
