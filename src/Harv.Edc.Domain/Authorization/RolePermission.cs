using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class RolePermission : AggregateRoot
{
    public Guid RoleId { get; private set; }
    public Guid PermissionId { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }

    private RolePermission() { }

    public RolePermission(Guid roleId, Guid permissionId, Guid? actorEmployeeId = null)
    {
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");
        if (permissionId == Guid.Empty)
            throw new DomainException("Permission is required.");

        RoleId = roleId;
        PermissionId = permissionId;
        GrantedAtUtc = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new RolePermissionGranted(roleId, permissionId, actorEmployeeId));
    }

    public void Update(Guid roleId, Guid permissionId, Guid? actorEmployeeId = null)
    {
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");
        if (permissionId == Guid.Empty)
            throw new DomainException("Permission is required.");

        var changed = RoleId != roleId || PermissionId != permissionId;
        RoleId = roleId;
        PermissionId = permissionId;
        if (changed)
            RaiseDomainEvent(new RolePermissionGranted(roleId, permissionId, actorEmployeeId));
    }

    public void Revoke(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new RolePermissionRevoked(RoleId, PermissionId, actorEmployeeId));
}
