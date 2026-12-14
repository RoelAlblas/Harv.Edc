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

    public Employee(string employeeNumber, string name, User? user = null)
    {
        EmployeeNumber = Required(employeeNumber, "Employee number");
        Name = Required(name, "Name");
        User = user;
        UserId = user?.Id;
    }

    public void Update(string employeeNumber, string name, User? user)
    {
        EmployeeNumber = Required(employeeNumber, "Employee number");
        Name = Required(name, "Name");
        User = user;
        UserId = user?.Id;
    }

    private static string Required(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{fieldName} is required.");

        return value.Trim();
    }
}
