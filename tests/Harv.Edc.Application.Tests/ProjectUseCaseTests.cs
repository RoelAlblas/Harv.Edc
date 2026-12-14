using Harv.Edc.Application.Abstractions;
using Harv.Edc.Application.Exceptions;
using Harv.Edc.Application.Projects;
using Harv.Edc.Contracts;
using Harv.Edc.BuildingBlocks.Results;
using Harv.Edc.Domain.Common;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Domain.Specifications;
using Harv.Edc.Domain.Employees;

namespace Harv.Edc.Application.Tests;

public sealed class ProjectUseCaseTests
{
    [Fact]
    public async Task CreateProject_PersistsProjectAndSavesChanges()
    {
        var repository = new FakeProjectRepository();
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new CreateProjectHandler(repository, new FakeEmployeeRepository(), unitOfWork, new CreateProjectInputValidator());

        var result = await useCase.HandleAsync(new CreateProjectInput(" P-100 ", " Project ", " Description ", null, Guid.NewGuid()));
        var project = Assert.IsType<Result<CreateProjectResult>.Success>(result).Value;

        Assert.Equal("P-100", project.ProjectNumber);
        Assert.Equal("Project", project.Name);
        Assert.Equal("Description", project.Description);
        var saved = Assert.IsType<Project>(await repository.GetByIdAsync(project.Id));
        Assert.Equal(project.ProjectNumber, saved.ProjectNumber);
        Assert.Equal(project.Name, saved.Name);
        Assert.Equal(project.Description, saved.Description);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task PatchProject_ChangesOnlyProvidedFields()
    {
        var project = new Project("P-100", "Project", "Description");
        var repository = new FakeProjectRepository(project);
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new PatchProjectHandler(repository, new FakeEmployeeRepository(), unitOfWork, new PatchProjectInputValidator());

        var result = await useCase.HandleAsync(new PatchProjectInput(project.Id, null, "Updated", null));

        Assert.Equal(project.Id, Assert.IsType<Result<PatchProjectResult>.Success>(result).Value.Id);
        Assert.Equal("P-100", project.ProjectNumber);
        Assert.Equal("Updated", project.Name);
        Assert.Equal("Description", project.Description);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task PatchProject_RejectsEmptyInputWithoutSaving()
    {
        var project = new Project("P-100", "Project", "Description");
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new PatchProjectHandler(
            new FakeProjectRepository(project), new FakeEmployeeRepository(), unitOfWork, new PatchProjectInputValidator());

        var result = await useCase.HandleAsync(new PatchProjectInput(project.Id, null, null, null));

        var failure = Assert.IsType<Result<PatchProjectResult>.Failure>(result);
        Assert.NotEmpty(Assert.IsType<Error.Validation>(failure.Error).Errors);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateProject_UpdatesAggregateAndSavesChanges()
    {
        var project = new Project("P-100", "Project", "Description");
        var repository = new FakeProjectRepository(project);
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new PatchProjectHandler(repository, new FakeEmployeeRepository(), unitOfWork, new PatchProjectInputValidator());

        var result = await useCase.HandleAsync(
            new PatchProjectInput(project.Id, "P-200", "Updated", "New description"));
        var updated = Assert.IsType<Result<PatchProjectResult>.Success>(result).Value;

        Assert.Equal(project.Id, updated.Id);
        Assert.Equal("P-200", project.ProjectNumber);
        Assert.Equal("Updated", project.Name);
        Assert.Equal("New description", project.Description);
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task UpdateProject_ReturnsNotFoundAndDoesNotSaveWhenProjectDoesNotExist()
    {
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new PatchProjectHandler(new FakeProjectRepository(), new FakeEmployeeRepository(), unitOfWork, new PatchProjectInputValidator());

        var result = await useCase.HandleAsync(
            new PatchProjectInput(Guid.NewGuid(), "P-100", "Project", "Description"));
        Assert.IsType<Error.NotFound>(Assert.IsType<Result<PatchProjectResult>.Failure>(result).Error);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateProject_ReturnsValidationErrorsAndDoesNotSaveInvalidInput()
    {
        var repository = new FakeProjectRepository();
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new CreateProjectHandler(repository, new FakeEmployeeRepository(), unitOfWork, new CreateProjectInputValidator());

        var result = await useCase.HandleAsync(new CreateProjectInput(" ", " ", " ", null, Guid.NewGuid()));
        var failure = Assert.IsType<Result<CreateProjectResult>.Failure>(result);
        var errors = Assert.IsType<Error.Validation>(failure.Error).Errors;
        Assert.Equal(3, errors.Count);
        Assert.Equal(new[] { ProjectInputErrors.ProjectNumberRequired }, errors[nameof(CreateProjectInput.ProjectNumber)]);
        Assert.Equal(new[] { ProjectInputErrors.NameRequired }, errors[nameof(CreateProjectInput.Name)]);
        Assert.Equal(new[] { ProjectInputErrors.DescriptionRequired }, errors[nameof(CreateProjectInput.Description)]);
        Assert.Empty(await repository.GetAllAsync());
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task CreateProject_ConvertsExpectedPersistenceConflict()
    {
        var handler = new CreateProjectHandler(new FakeProjectRepository(), new FakeEmployeeRepository(),
            new ThrowingUnitOfWork(new ResourceConflictException("Duplicate project.")), new CreateProjectInputValidator());

        var result = await handler.HandleAsync(new CreateProjectInput("P-100", "Project", "Description", null, Guid.NewGuid()));

        var error = Assert.IsType<Error.Conflict>(Assert.IsType<Result<CreateProjectResult>.Failure>(result).Error);
        Assert.Equal("Duplicate project.", error.Message);
    }

    [Fact]
    public async Task CreateProject_ConvertsDomainFailures()
    {
        var handler = new CreateProjectHandler(new FakeProjectRepository(), new FakeEmployeeRepository(),
            new ThrowingUnitOfWork(new DomainException("Domain rule failed.")), new CreateProjectInputValidator());

        var result = await handler.HandleAsync(new CreateProjectInput("P-100", "Project", "Description", null, Guid.NewGuid()));

        var error = Assert.IsType<Error.DomainRuleViolation>(Assert.IsType<Result<CreateProjectResult>.Failure>(result).Error);
        Assert.Equal("Domain rule failed.", error.Message);
    }

    [Fact]
    public async Task CreateProject_PropagatesUnexpectedFailureAndCancellation()
    {
        var exception = new InvalidOperationException("Unexpected failure.");
        var handler = new CreateProjectHandler(new FakeProjectRepository(), new FakeEmployeeRepository(), new ThrowingUnitOfWork(exception), new CreateProjectInputValidator());
        var input = new CreateProjectInput("P-100", "Project", "Description", null, Guid.NewGuid());
        Assert.Same(exception, await Assert.ThrowsAsync<InvalidOperationException>(() => handler.HandleAsync(input)));

        using var source = new CancellationTokenSource();
        source.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => handler.HandleAsync(input, source.Token));

        var cancellation = new OperationCanceledException("Save canceled.");
        var canceledHandler = new CreateProjectHandler(new FakeProjectRepository(), new FakeEmployeeRepository(), new ThrowingUnitOfWork(cancellation), new CreateProjectInputValidator());
        Assert.Same(cancellation, await Assert.ThrowsAsync<OperationCanceledException>(() => canceledHandler.HandleAsync(input)));
    }

    [Fact]
    public async Task DeleteProject_DeletesAndSavesExistingProject()
    {
        var project = new Project("P-100", "Project", "Description");
        var repository = new FakeProjectRepository(project);
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new DeleteProjectHandler(repository, unitOfWork);

        var result = await useCase.HandleAsync(new DeleteProjectInput(project.Id));

        Assert.Equal(project.Id, Assert.IsType<Result<DeleteProjectResult>.Success>(result).Value.Id);
        Assert.Null(await repository.GetByIdAsync(project.Id));
        Assert.Equal(1, unitOfWork.SaveChangesCount);
    }

    [Fact]
    public async Task DeleteProject_ReturnsNotFoundWithoutSavingWhenProjectDoesNotExist()
    {
        var unitOfWork = new FakeUnitOfWork();
        var useCase = new DeleteProjectHandler(new FakeProjectRepository(), unitOfWork);

        var result = await useCase.HandleAsync(new DeleteProjectInput(Guid.NewGuid()));
        Assert.IsType<Error.NotFound>(Assert.IsType<Result<DeleteProjectResult>.Failure>(result).Error);
        Assert.Equal(0, unitOfWork.SaveChangesCount);
    }

    private sealed class FakeProjectRepository(params Project[] initialProjects) : IRepository<Project>
    {
        private readonly List<Project> _projects = [.. initialProjects];

        public Task<Project?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_projects.SingleOrDefault(project => project.Id == id));

        public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Project>>(_projects.ToArray());

        public Task<IReadOnlyList<Project>> FindAsync(
            ISpecification<Project> specification, CancellationToken cancellationToken = default)
        {
            var predicate = specification.ToExpression().Compile();
            return Task.FromResult<IReadOnlyList<Project>>(_projects.Where(predicate).ToArray());
        }

        public Task AddAsync(Project entity, CancellationToken cancellationToken = default)
        {
            _projects.Add(entity);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Project entity, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_projects.RemoveAll(project => project.Id == id) > 0);
    }

    private sealed class FakeEmployeeRepository(params Employee[] initialEmployees) : IRepository<Employee>
    {
        private readonly List<Employee> _employees = [.. initialEmployees];

        public Task<Employee?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
            Task.FromResult(_employees.SingleOrDefault(employee => employee.Id == id));

        public Task<IReadOnlyList<Employee>> GetAllAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Employee>>(_employees.ToArray());

        public Task<IReadOnlyList<Employee>> FindAsync(ISpecification<Employee> specification, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<Employee>>(_employees.Where(specification.IsSatisfiedBy).ToArray());

        public Task AddAsync(Employee entity, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task UpdateAsync(Employee entity, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult(false);
    }

    private sealed class ThrowingUnitOfWork(Exception exception) : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => throw exception;
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCount { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            SaveChangesCount++;
            return Task.FromResult(1);
        }
    }
}
