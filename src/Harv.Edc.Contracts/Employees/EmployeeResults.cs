namespace Harv.Edc.Contracts;

public sealed record CreateEmployeeResult(Guid Id, string EmployeeNumber, string Name, Guid? UserId);
public sealed record DeleteEmployeeResult(Guid Id);
public sealed record GetEmployeeResult(Guid Id, string EmployeeNumber, string Name, Guid? UserId, string? UserDisplayName);
public sealed record ListEmployeesResult(IReadOnlyList<ListEmployeesResult.Item> Employees)
{
    public sealed record Item(Guid Id, string EmployeeNumber, string Name, Guid? UserId, string? UserDisplayName);
}
public sealed record UpdateEmployeeResult(Guid Id, string EmployeeNumber, string Name, Guid? UserId);
public sealed record EmployeeLookupResult(IReadOnlyList<EmployeeLookupResult.Item> Employees)
{
    public sealed record Item(Guid Id, string EmployeeNumber, string Name);
}
