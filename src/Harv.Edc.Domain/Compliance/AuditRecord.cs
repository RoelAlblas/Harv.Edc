using System.Text.Json;
using System.Text.Json.Serialization;
using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Compliance;

public sealed class AuditRecord : Entity
{
    public string EventType { get; private set; } = string.Empty;
    public Guid? SubjectId { get; private set; }
    public Employees.Employee? Actor { get; private set; }
    public Guid? ActorEmployeeId { get; private set; }
    public string Payload { get; private set; } = string.Empty;
    public DateTimeOffset OccurredAt { get; private set; }

    private AuditRecord() { }

    public static AuditRecord FromEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        return new AuditRecord
        {
            EventType = domainEvent.GetType().Name,
            SubjectId = domainEvent is IAuditedEvent audited ? audited.SubjectId : null,
            ActorEmployeeId = domainEvent is IAuditedActorEvent actor ? actor.ActorEmployeeId : null,
            Payload = JsonSerializer.Serialize(domainEvent, domainEvent.GetType(), SerializerOptions),
            OccurredAt = DateTimeOffset.UtcNow
        };
    }

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}
