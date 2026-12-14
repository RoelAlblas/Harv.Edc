namespace Harv.Edc.Domain.Common;

public interface IAuditedEvent : IDomainEvent
{
    Guid SubjectId { get; }
}
