using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class Role : Entity
{
    public const string AdministratorName = "admin";

    public string Name { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public bool IsSystemRole { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Role() { }

    public Role(string name, string description, bool isSystemRole = false)
    {
        Name = Required(name, "Role name");
        Description = Required(description, "Role description");
        IsSystemRole = isSystemRole;
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public bool IsAdministrator() =>
        string.Equals(Name, AdministratorName, StringComparison.OrdinalIgnoreCase);

    public void Update(string name, string description, bool isSystemRole)
    {
        Name = Required(name, "Role name");
        Description = Required(description, "Role description");
        IsSystemRole = isSystemRole;
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
