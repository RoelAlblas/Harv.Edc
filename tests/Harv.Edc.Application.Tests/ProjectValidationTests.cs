using FluentValidation;
using FluentValidation.Results;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Projects;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Contracts;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Employees;
using Microsoft.Extensions.DependencyInjection;

namespace Harv.Edc.Application.Tests;

public sealed class ProjectValidationTests
{
    [Fact]
    public void AddApplication_RegistersProjectValidators()
    {
        var services = new ServiceCollection().AddApplication();

        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<CreateProjectInput>) &&
            descriptor.ImplementationType == typeof(CreateProjectInputValidator));
        Assert.Contains(services, descriptor => descriptor.ServiceType == typeof(IValidator<PatchProjectInput>) &&
            descriptor.ImplementationType == typeof(PatchProjectInputValidator));
    }

    [Fact]
    public async Task Create_ReportsAllFieldErrorsWithExistingMessages()
    {
        var validation = await new CreateProjectInputValidator().ValidateAsync(new CreateProjectInput(null!, " ", "\t", null, Guid.NewGuid()));
        var errors = validation.ToDictionary();

        Assert.Equal(3, errors.Count);
        Assert.Equal(new[] { ProjectInputErrors.ProjectNumberRequired }, errors[nameof(CreateProjectInput.ProjectNumber)]);
        Assert.Equal(new[] { ProjectInputErrors.NameRequired }, errors[nameof(CreateProjectInput.Name)]);
        Assert.Equal(new[] { ProjectInputErrors.DescriptionRequired }, errors[nameof(CreateProjectInput.Description)]);
    }

    [Fact]
    public async Task Patch_RejectsEmptyAndBlankValuesButAcceptsOmittedFields()
    {
        var validator = new PatchProjectInputValidator();
        var id = Guid.NewGuid();
        var empty = (await validator.ValidateAsync(new PatchProjectInput(id, null, null, null))).ToDictionary();
        var blank = (await validator.ValidateAsync(new PatchProjectInput(id, " ", "\t", ""))).ToDictionary();
        var valid = await validator.ValidateAsync(new PatchProjectInput(id, null, "Updated", null));

        Assert.Single(empty);
        Assert.Equal(new[] { "Provide at least one field to update." }, empty["input"]);
        Assert.Equal(3, blank.Count);
        Assert.Equal(new[] { ProjectInputErrors.ProjectNumberRequired }, blank[nameof(PatchProjectInput.ProjectNumber)]);
        Assert.Equal(new[] { ProjectInputErrors.NameRequired }, blank[nameof(PatchProjectInput.Name)]);
        Assert.Equal(new[] { ProjectInputErrors.DescriptionRequired }, blank[nameof(PatchProjectInput.Description)]);
        Assert.True(valid.IsValid);
    }

    [Fact]
    public async Task Handler_PassesCancellationAndGroupsFailuresBeforePersistence()
    {
        using var source = new CancellationTokenSource();
        var validator = new CapturingValidator();
        var repository = new UnusedRepository();
        var handler = new CreateProjectHandler(repository, new UnusedEmployees(), new UnusedUnitOfWork(), validator);

        var result = await handler.HandleAsync(new CreateProjectInput("number", "name", "description", null, Guid.NewGuid()), source.Token);

        Assert.Equal(source.Token, validator.Token);
        var errors = Assert.IsType<Error.Validation>(Assert.IsType<Result<CreateProjectResult>.Failure>(result).Error).Errors;
        Assert.Single(errors);
        Assert.Equal(new[] { "first", "second" }, errors[nameof(CreateProjectInput.Name)]);
    }

    private sealed class CapturingValidator : AbstractValidator<CreateProjectInput>
    {
        public CancellationToken Token { get; private set; }

        public override Task<ValidationResult> ValidateAsync(ValidationContext<CreateProjectInput> context, CancellationToken cancellation = default)
        {
            Token = cancellation;
            return Task.FromResult(new ValidationResult([
                new ValidationFailure(nameof(CreateProjectInput.Name), "first"),
                new ValidationFailure(nameof(CreateProjectInput.Name), "second")
            ]));
        }
    }

    private sealed class UnusedUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Invalid input must not be saved.");
    }

    private sealed class UnusedEmployees : IRepository<Employee>
    {
        public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Employee>> FindAsync(ISpecification<Employee> specification, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task AddAsync(Employee entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task UpdateAsync(Employee entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }

    private sealed class UnusedRepository : IRepository<Project>
    {
        public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<IReadOnlyList<Project>> FindAsync(ISpecification<Project> specification, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task AddAsync(Project entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException("Invalid input must not be persisted.");
        public Task UpdateAsync(Project entity, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => throw new InvalidOperationException();
    }
}
