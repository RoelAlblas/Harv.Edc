using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class Permission : AggregateRoot
{
    public string Key { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Permission() { }

    public Permission(string key, string description, Guid? actorEmployeeId = null)
    {
        Key = Required(key, "Permission key");
        Description = Required(description, "Permission description");
        CreatedAtUtc = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new PermissionCreated(Id, actorEmployeeId));
    }

    public void Update(string key, string description, Guid? actorEmployeeId = null)
    {
        var previous = (Key, Description);
        Key = Required(key, "Permission key");
        Description = Required(description, "Permission description");
        if (previous != (Key, Description))
            RaiseDomainEvent(new PermissionUpdated(Id, actorEmployeeId,
                Key, Description,
                previous.Key, previous.Description));
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new PermissionDeleted(Id, actorEmployeeId, Key));

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
