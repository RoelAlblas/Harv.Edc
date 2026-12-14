using System.Linq.Expressions;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Administration;

internal static class AdministrationChecks
{
    public static async Task UserIsUniqueAsync(IRepository<User> users, string username, string email, Guid? excludeId, CancellationToken cancellationToken)
    {
        var usernames = await users.FindAsync(new Match<User>(user => user.Id != excludeId && user.Username == username), cancellationToken);
        if (usernames.Count > 0)
            throw new ResourceConflictException("Username is already in use.");
        var emails = await users.FindAsync(new Match<User>(user => user.Id != excludeId && user.Email == email), cancellationToken);
        if (emails.Count > 0)
            throw new ResourceConflictException("Email is already in use.");
    }

    public static async Task EmployeeIsUniqueAsync(IRepository<Employee> employees, string employeeNumber, Guid? excludeId, CancellationToken cancellationToken)
    {
        var numbers = await employees.FindAsync(new Match<Employee>(employee => employee.Id != excludeId && employee.EmployeeNumber == employeeNumber), cancellationToken);
        if (numbers.Count > 0)
            throw new ResourceConflictException("Employee number is already in use.");
    }

    public static async Task PermissionIsUniqueAsync(IRepository<Permission> permissions, string key, Guid? excludeId, CancellationToken cancellationToken)
    {
        var matches = await permissions.FindAsync(new Match<Permission>(permission => permission.Id != excludeId && permission.Key == key), cancellationToken);
        if (matches.Count > 0)
            throw new ResourceConflictException("Permission key is already in use.");
    }

    public static async Task UserRoleIsValidAsync(IRepository<UserRole> assignments, IRepository<User> users, IRepository<Role> roles, Guid userId, Guid roleId, Guid? excludeId, CancellationToken cancellationToken)
    {
        if (await users.GetByIdAsync(userId, cancellationToken) is null || await roles.GetByIdAsync(roleId, cancellationToken) is null)
            throw new ResourceNotFoundException();
        var matches = await assignments.FindAsync(new Match<UserRole>(assignment => assignment.Id != excludeId && assignment.UserId == userId && assignment.RoleId == roleId), cancellationToken);
        if (matches.Count > 0)
            throw new ResourceConflictException("User already has this role.");
    }

    public static async Task PermissionIsUnassignedAsync(IRepository<RolePermission> assignments, Guid permissionId, CancellationToken cancellationToken)
    {
        var matches = await assignments.FindAsync(new Match<RolePermission>(assignment => assignment.PermissionId == permissionId), cancellationToken);
        if (matches.Count > 0)
            throw new ResourceConflictException("Permission is assigned to a role.");
    }

    private sealed class Match<T>(Expression<Func<T, bool>> predicate) : Specification<T>
    {
        public override Expression<Func<T, bool>> ToExpression() => predicate;
    }
}
