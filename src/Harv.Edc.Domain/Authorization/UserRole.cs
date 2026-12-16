using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class UserRole : AggregateRoot
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId, Guid? actorEmployeeId = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");

        UserId = userId;
        RoleId = roleId;
        AssignedAtUtc = DateTimeOffset.UtcNow;
        RaiseDomainEvent(new UserRoleAssigned(userId, roleId, actorEmployeeId));
    }

    public void Update(Guid userId, Guid roleId, Guid? actorEmployeeId = null)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");

        var changed = UserId != userId || RoleId != roleId;
        UserId = userId;
        RoleId = roleId;
        if (changed)
            RaiseDomainEvent(new UserRoleAssigned(userId, roleId, actorEmployeeId));
    }

    public void Unassign(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new UserRoleRevoked(UserId, RoleId, actorEmployeeId));
}
