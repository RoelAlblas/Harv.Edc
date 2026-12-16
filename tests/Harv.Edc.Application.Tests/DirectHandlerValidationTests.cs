using FluentValidation;
using FluentValidation.Results;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Authorization;
using Harv.Edc.Application.Projects;
using Harv.Edc.Application.Users;
using Harv.Edc.BuildingBlocks.Requests;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Employees;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Users;

namespace Harv.Edc.Application.Tests;

public sealed class DirectHandlerValidationTests
{
    [Fact]
    public async Task Mutations_ReturnGroupedValidationErrorsBeforeAccessingPersistence()
    {
        var permissions = new UnusedRepository<Permission>();
        var roles = new UnusedRepository<Role>();
        var rolePermissions = new UnusedRepository<RolePermission>();
        var userRoles = new UnusedRepository<UserRole>();
        var users = new UnusedRepository<User>();
        var employees = new UnusedRepository<Employee>();
        var projects = new UnusedRepository<Project>();
        var unit = new UnusedUnitOfWork();
        var id = Guid.NewGuid();

        await Check<CreatePermissionInput, CreatePermissionResult>(v => new CreatePermissionHandler(permissions, unit, v), new("key", "description"));
        await Check<UpdatePermissionInput, UpdatePermissionResult>(v => new UpdatePermissionHandler(permissions, unit, v), new(id, "key", "description"));
        await Check<CreateRoleInput, CreateRoleResult>(v => new CreateRoleHandler(roles, unit, v), new("name", "description", false));
        await Check<UpdateRoleInput, UpdateRoleResult>(v => new UpdateRoleHandler(roles, unit, v), new(id, "name", "description", false));
        await Check<CreateRolePermissionInput, CreateRolePermissionResult>(v => new CreateRolePermissionHandler(rolePermissions, unit, v), new(id, id));
        await Check<UpdateRolePermissionInput, UpdateRolePermissionResult>(v => new UpdateRolePermissionHandler(rolePermissions, unit, v), new(id, id, id));
        await Check<CreateUserRoleInput, CreateUserRoleResult>(v => new CreateUserRoleHandler(userRoles, users, roles, unit, v), new(id, id));
        await Check<UpdateUserRoleInput, UpdateUserRoleResult>(v => new UpdateUserRoleHandler(userRoles, users, roles, unit, v), new(id, id, id));
        await Check<CreateUserInput, CreateUserResult>(v => new CreateUserHandler(users, unit, new UnusedPasswordAuthService(), v), new("user", "user@example.test", "User"));
        await Check<UpdateUserInput, UpdateUserResult>(v => new UpdateUserHandler(users, userRoles, roles, unit, v), new(id, "user", "user@example.test", "User", true));
        await Check<PatchProjectInput, PatchProjectResult>(v => new PatchProjectHandler(projects, employees, unit, v), new(id, null, "Updated", null));
    }

    [Fact]
    public async Task Lists_ReturnGroupedValidationErrorsBeforeReadingPages()
    {
        await Check<ListUsersInput, ListUsersResult>(v => new ListUsersHandler(new UnusedPagedReader<User>(), v), new());
        await Check<ListRolesInput, ListRolesResult>(v => new ListRolesHandler(new UnusedPagedReader<Role>(), v), new());
        await Check<ListPermissionsInput, ListPermissionsResult>(v => new ListPermissionsHandler(new UnusedPagedReader<Permission>(), v), new());
        await Check<ListUserRolesInput, ListUserRolesResult>(v => new ListUserRolesHandler(new UnusedPagedReader<UserRole>(), v), new());
        await Check<ListRolePermissionsInput, ListRolePermissionsResult>(v => new ListRolePermissionsHandler(new UnusedPagedReader<RolePermission>(), v), new());
    }

    [Fact]
    public async Task ReadsUpdatesAndDeletes_ReturnNotFoundWithoutSaving()
    {
        var permissions = new MissingRepository<Permission>();
        var roles = new MissingRepository<Role>();
        var rolePermissions = new MissingRepository<RolePermission>();
        var userRoles = new MissingRepository<UserRole>();
        var users = new MissingRepository<User>();
        var employees = new MissingRepository<Employee>();
        var projects = new MissingRepository<Project>();
        var unit = new UnusedUnitOfWork();
        var id = Guid.NewGuid();

        await CheckMissing(new GetProjectHandler(projects, employees), new GetProjectInput(id));
        await CheckMissing(new GetUserHandler(users, employees), new GetUserInput(id));
        await CheckMissing(new GetRoleHandler(roles), new GetRoleInput(id));
        await CheckMissing(new GetPermissionHandler(permissions), new GetPermissionInput(id));
        await CheckMissing(new GetUserRoleHandler(userRoles), new GetUserRoleInput(id));
        await CheckMissing(new GetRolePermissionHandler(rolePermissions), new GetRolePermissionInput(id));
        await CheckMissing(new DeleteProjectHandler(projects, unit), new DeleteProjectInput(id));
        await CheckMissing(new DeleteUserHandler(users, userRoles, roles, employees,
            new MissingRepository<PasswordResetToken>(), new MissingRepository<LoginLinkToken>(),
            new MissingRepository<TwoFactorChallenge>(), new MissingRepository<UserRecoveryCode>(), unit), new DeleteUserInput(id));
        await CheckMissing(new DeleteRoleHandler(roles, unit), new DeleteRoleInput(id));
        await CheckMissing(new DeletePermissionHandler(permissions, rolePermissions, unit), new DeletePermissionInput(id));
        await CheckMissing(new DeleteUserRoleHandler(userRoles, roles, unit), new DeleteUserRoleInput(id));
        await CheckMissing(new DeleteRolePermissionHandler(rolePermissions, unit), new DeleteRolePermissionInput(id));
        await CheckMissing(new UpdateUserHandler(users, userRoles, roles, unit, new UpdateUserInputValidator()), new UpdateUserInput(id, "user", "user@example.test", "User", true));
        await CheckMissing(new UpdateRoleHandler(roles, unit, new UpdateRoleInputValidator()), new UpdateRoleInput(id, "role", "description", false));
        await CheckMissing(new UpdatePermissionHandler(permissions, unit, new UpdatePermissionInputValidator()), new UpdatePermissionInput(id, "key", "description"));
        await CheckMissing(new UpdateUserRoleHandler(userRoles, users, roles, unit, new UpdateUserRoleInputValidator()), new UpdateUserRoleInput(id, id, id));
        await CheckMissing(new UpdateRolePermissionHandler(rolePermissions, unit, new UpdateRolePermissionInputValidator()), new UpdateRolePermissionInput(id, id, id));
        await CheckMissing(new PatchProjectHandler(projects, employees, unit, new PatchProjectInputValidator()), new PatchProjectInput(id, null, "Updated", null));
    }

    private static async Task CheckMissing<TInput, TResult>(IRequestHandler<TInput, Result<TResult>> handler, TInput input)
        where TInput : IRequest<Result<TResult>>
    {
        var result = await handler.HandleAsync(input);
        Assert.IsType<Error.NotFound>(Assert.IsType<Result<TResult>.Failure>(result).Error);
    }

    private static async Task Check<TInput, TResult>(
        Func<IValidator<TInput>, IRequestHandler<TInput, Result<TResult>>> createHandler, TInput input)
        where TInput : IRequest<Result<TResult>>
    {
        using var source = new CancellationTokenSource();
        var validator = new CapturingValidator<TInput>();
        var result = await createHandler(validator).HandleAsync(input, source.Token);

        Assert.Equal(source.Token, validator.Token);
        var errors = Assert.IsType<Error.Validation>(Assert.IsType<Result<TResult>.Failure>(result).Error).Errors;
        Assert.Single(errors);
        Assert.Equal(new[] { "first", "second" }, errors["field"]);
    }

    private sealed class CapturingValidator<TInput> : AbstractValidator<TInput>
    {
        public CancellationToken Token { get; private set; }

        public override Task<ValidationResult> ValidateAsync(ValidationContext<TInput> context, CancellationToken cancellation = default)
        {
            Token = cancellation;
            return Task.FromResult(new ValidationResult([
                new ValidationFailure("field", "first"),
                new ValidationFailure("field", "second")
            ]));
        }
    }

    private sealed class UnusedUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Validation must run before saving.");
    }

    private sealed class UnusedPagedReader<T> : IPagedReader<T> where T : Entity
    {
        public Task<PagedItems<T>> ReadPageAsync(ISpecification<T>? filter, Func<IQueryable<T>, IOrderedQueryable<T>> order,
            int page, int pageSize, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Validation must run before reading.");
    }

    private sealed class MissingRepository<T> : IRepository<T> where T : Entity
    {
        public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<T?>(null);
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<T>> FindAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task AddAsync(T entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task UpdateAsync(T entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    private sealed class UnusedPasswordAuthService : IPasswordAuthService
    {
        public Task<PasswordSignInOutcome> SignInAsync(string usernameOrEmail, string password, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<AuthToken?> CompleteTwoFactorAsync(Guid challengeId, string code, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task RequestPasswordResetAsync(string email, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<AccountActivationStatus> SendAccountActivationAsync(Guid userId, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<PasswordResetOutcome?> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> ChangePasswordAsync(Guid userId, string? currentPassword, string newPassword, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<TwoFactorSetupOutcome?> BeginTwoFactorSetupAsync(Guid userId, string password, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<TwoFactorConfirmOutcome?> ConfirmTwoFactorSetupAsync(Guid userId, string code, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> DisableTwoFactorAsync(Guid userId, string code, string password, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    private sealed class UnusedRepository<T> : IRepository<T> where T : Entity
    {
        public Task<T?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<T>> FindAsync(ISpecification<T> specification, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task AddAsync(T entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task UpdateAsync(T entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
}
