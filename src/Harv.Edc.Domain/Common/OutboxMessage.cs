namespace Harv.Edc.Domain.Common;

public sealed class OutboxMessage : Entity
{
    private OutboxMessage()
    {
    }

    internal OutboxMessage(string type, string content)
    {
        Type = type;
        Content = content;
        OccurredOnUtc = DateTimeOffset.UtcNow;
    }

    public string Type { get; private set; } = string.Empty;
    public string Content { get; private set; } = string.Empty;
    public DateTimeOffset OccurredOnUtc { get; private set; }
    public DateTimeOffset? ProcessedOnUtc { get; private set; }
    public int Attempts { get; private set; }
    public string? Error { get; private set; }

    public static OutboxMessage Create(IDomainEvent domainEvent, string content) =>
        new(domainEvent.GetType().AssemblyQualifiedName ?? domainEvent.GetType().FullName ?? domainEvent.GetType().Name, content);

    public void MarkProcessed()
    {
        ProcessedOnUtc = DateTimeOffset.UtcNow;
        Error = null;
    }

    public void MarkFailed(string error)
    {
        Attempts++;
        Error = error.Length > 2000 ? error[..2000] : error;
    }
}
