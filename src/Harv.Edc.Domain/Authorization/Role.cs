using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class Role : AggregateRoot
{
    public const string AdministratorName = "admin";

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystemRole { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Role() { }

    public Role(string name, string description, bool isSystemRole = false, Guid? actorEmployeeId = null)
    {
        Name = Required(name, "Role name");
        Description = Required(description, "Role description");
        IsSystemRole = isSystemRole;
        CreatedAtUtc = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new RoleCreated(Id, actorEmployeeId));
    }

    public bool IsAdministrator() =>
        string.Equals(Name, AdministratorName, StringComparison.OrdinalIgnoreCase);

    public void Update(string name, string description, bool isSystemRole, Guid? actorEmployeeId = null)
    {
        var previous = (Name, Description, IsSystemRole);
        Name = Required(name, "Role name");
        Description = Required(description, "Role description");
        IsSystemRole = isSystemRole;
        if (previous != (Name, Description, IsSystemRole))
            RaiseDomainEvent(new RoleUpdated(Id, actorEmployeeId,
                Name, Description, IsSystemRole,
                previous.Name, previous.Description, previous.IsSystemRole));
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new RoleDeleted(Id, actorEmployeeId, Name));

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
