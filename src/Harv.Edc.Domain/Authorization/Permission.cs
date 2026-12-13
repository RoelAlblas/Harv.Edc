using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class Permission : Entity
{
    public string Key { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; private set; }

    private Permission() { }

    public Permission(string key, string description)
    {
        Key = Required(key, "Permission key");
        Description = Required(description, "Permission description");
        CreatedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Update(string key, string description)
    {
        Key = Required(key, "Permission key");
        Description = Required(description, "Permission description");
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
