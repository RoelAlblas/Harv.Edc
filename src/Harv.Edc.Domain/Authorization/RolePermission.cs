using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class RolePermission : Entity
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }

    private RolePermission() { }

    public RolePermission(Guid roleId, Guid permissionId)
    {
        Update(roleId, permissionId);
        GrantedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Update(Guid roleId, Guid permissionId)
    {
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");
        if (permissionId == Guid.Empty)
            throw new DomainException("Permission is required.");

        RoleId = roleId;
        PermissionId = permissionId;
    }
}
