namespace Harv.Edc.Domain.Common;

public abstract class Entity
{
    public Guid Id { get; protected set; }

    private protected Entity(Guid? id = null) => Id = id ?? Guid.NewGuid();

    public override bool Equals(object? obj) =>
        obj is Entity other && other.GetType() == GetType() && other.Id == Id;

    public override int GetHashCode() => Id.GetHashCode();
}
