using Harv.Edc.Domain.Common;

namespace Harv.Edc.Domain.Authorization;

public sealed class UserRole : Entity
{
    public Guid UserId { get; private set; }
    public Guid RoleId { get; private set; }
    public DateTimeOffset AssignedAtUtc { get; private set; }

    private UserRole() { }

    public UserRole(Guid userId, Guid roleId)
    {
        Update(userId, roleId);
        AssignedAtUtc = DateTimeOffset.UtcNow;
    }

    public void Update(Guid userId, Guid roleId)
    {
        if (userId == Guid.Empty)
            throw new DomainException("User is required.");
        if (roleId == Guid.Empty)
            throw new DomainException("Role is required.");

        UserId = userId;
        RoleId = roleId;
    }
}
