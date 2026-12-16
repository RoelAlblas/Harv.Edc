using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Domain.Employees;

public sealed class Employee : AggregateRoot
{
    public string EmployeeNumber { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public User? User { get; private set; }
    public Guid? UserId { get; private set; }

    private Employee() { }

    public Employee(string employeeNumber, string name, User? user = null, Guid? actorEmployeeId = null)
    {
        EmployeeNumber = Required(employeeNumber, "Employee number");
        Name = Required(name, "Name");
        User = user;
        UserId = user?.Id;
        RaiseDomainEvent(new EmployeeCreated(Id, actorEmployeeId));
    }

    public void Update(string employeeNumber, string name, User? user, Guid? actorEmployeeId = null)
    {
        var previous = (EmployeeNumber, Name, UserId);
        EmployeeNumber = Required(employeeNumber, "Employee number");
        Name = Required(name, "Name");
        User = user;
        UserId = user?.Id;
        if (previous != (EmployeeNumber, Name, UserId))
            RaiseDomainEvent(new EmployeeUpdated(Id, actorEmployeeId,
                EmployeeNumber, Name, UserId,
                previous.EmployeeNumber, previous.Name, previous.UserId));
    }

    public void MarkDeleted(Guid? actorEmployeeId = null) =>
        RaiseDomainEvent(new EmployeeDeleted(Id, actorEmployeeId, EmployeeNumber));

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
