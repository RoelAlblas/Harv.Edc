using FluentValidation;
using Harv.Edc.Application;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Auth;
using Harv.Edc.Application.Authorization;
using Harv.Edc.Application.Users;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;
using Harv.Edc.Domain.Authorization;
using Harv.Edc.Domain.Specifications;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Application.Tests;

public sealed class MutationValidationTests
{
    [Fact]
    public void AddApplication_RegistersMutationValidators()
    {
        var services = new ServiceCollection().AddApplication();
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CreatePermissionInput>) && descriptor.ImplementationType == typeof(CreatePermissionInputValidator));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<UpdateRoleInput>) && descriptor.ImplementationType == typeof(UpdateRoleInputValidator));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CreateUserRoleInput>) && descriptor.ImplementationType == typeof(CreateUserRoleInputValidator));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<UpdateUserInput>) && descriptor.ImplementationType == typeof(UpdateUserInputValidator));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<RequestLoginLinkInput>) && descriptor.ImplementationType == typeof(RequestLoginLinkInputValidator));
    }

    [Fact]
    public async Task CreatePermission_RejectsInvalidInputBeforePersistence()
    {
        var repository = new UnusedRepository();
        var unit = new UnusedUnitOfWork();
        var handler = new CreatePermissionHandler(repository, unit, new CreatePermissionInputValidator());

        var result = await handler.HandleAsync(new CreatePermissionInput(" ", ""));

        var errors = Assert.IsType<Error.Validation>(Assert.IsType<Result<CreatePermissionResult>.Failure>(result).Error).Errors;
        Assert.Equal(new[] { "Permission key is required." }, errors[nameof(CreatePermissionInput.Key)]);
        Assert.Equal(new[] { "Permission description is required." }, errors[nameof(CreatePermissionInput.Description)]);
    }

    [Fact]
    public async Task AssignmentValidators_RejectEmptyIdsAndAcceptValues()
    {
        var validator = new CreateUserRoleInputValidator();
        var invalid = await validator.ValidateAsync(new CreateUserRoleInput(Guid.Empty, Guid.Empty));
        var valid = await validator.ValidateAsync(new CreateUserRoleInput(Guid.NewGuid(), Guid.NewGuid()));

        Assert.Equal(2, invalid.Errors.Count);
        Assert.True(valid.IsValid);
    }

    [Fact]
    public async Task MutationValidators_RejectInvalidFieldsAndAcceptValidInputs()
    {
        var id = Guid.NewGuid();
        await Check(new CreatePermissionInputValidator(), new CreatePermissionInput("", ""), new CreatePermissionInput("key", "description"), 2);
        await Check(new UpdatePermissionInputValidator(), new UpdatePermissionInput(id, "", ""), new UpdatePermissionInput(id, "key", "description"), 2);
        await Check(new CreateRoleInputValidator(), new CreateRoleInput("", "", false), new CreateRoleInput("name", "description", false), 2);
        await Check(new UpdateRoleInputValidator(), new UpdateRoleInput(id, "", "", false), new UpdateRoleInput(id, "name", "description", false), 2);
        await Check(new CreateRolePermissionInputValidator(), new CreateRolePermissionInput(Guid.Empty, Guid.Empty), new CreateRolePermissionInput(id, id), 2);
        await Check(new UpdateRolePermissionInputValidator(), new UpdateRolePermissionInput(id, Guid.Empty, Guid.Empty), new UpdateRolePermissionInput(id, id, id), 2);
        await Check(new CreateUserRoleInputValidator(), new CreateUserRoleInput(Guid.Empty, Guid.Empty), new CreateUserRoleInput(id, id), 2);
        await Check(new UpdateUserRoleInputValidator(), new UpdateUserRoleInput(id, Guid.Empty, Guid.Empty), new UpdateUserRoleInput(id, id, id), 2);
        await Check(new CreateUserInputValidator(), new CreateUserInput("", "", ""), new CreateUserInput("name", "user@example.test", "display"), 3);
        await Check(new UpdateUserInputValidator(), new UpdateUserInput(id, "", "", "", true), new UpdateUserInput(id, "name", "user@example.test", "display", true), 3);
    }

    private static async Task Check<T>(IValidator<T> validator, T invalid, T valid, int expectedErrors)
    {
        Assert.Equal(expectedErrors, (await validator.ValidateAsync(invalid)).Errors.Count);
        Assert.True((await validator.ValidateAsync(valid)).IsValid);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("not-an-email")]
    public async Task LoginRequestValidator_RejectsInvalidEmail(string email)
    {
        var result = await new RequestLoginLinkInputValidator().ValidateAsync(new RequestLoginLinkInput(email));
        Assert.False(result.IsValid);
        Assert.Equal(nameof(RequestLoginLinkInput.Email), Assert.Single(result.Errors).PropertyName);
    }

    private sealed class UnusedUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException("Invalid input must not be saved.");
    }

    private sealed class UnusedRepository : IRepository<Permission>
    {
        public Task<Permission?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Permission>> GetAllAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Permission>> FindAsync(ISpecification<Permission> specification, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task AddAsync(Permission entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Invalid input must not be persisted.");
        public Task UpdateAsync(Permission entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
}
