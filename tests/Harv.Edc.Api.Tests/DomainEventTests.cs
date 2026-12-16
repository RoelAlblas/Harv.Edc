using Harv.Edc.Application;
using Harv.Edc.Application.Abstractions;
using Harv.Edc.Domain.Projects;
using Harv.Edc.Infrastructure.Persistence;
using Harv.Edc.Infrastructure.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Api.Tests;

public sealed class DomainEventTests
{
    [Fact]
    public async Task UnitOfWork_DispatchesProjectCreatedAfterSaveOnce()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new EdcDbContext(options);
        var handler = new CaptureHandler(options);
        var unit = new UnitOfWork(db, new DomainEventDispatcher([handler]), new OutboxSerializer());
        var project = new Project("P-1", "Name", "Description");
        db.Projects.Add(project);

        await unit.SaveChangesAsync();
        await unit.SaveChangesAsync();

        Assert.Equal(project.Id, Assert.Single(handler.ProjectIds));
        Assert.Empty(project.DomainEvents);
    }

    [Fact]
    public async Task UnitOfWork_RecordsHandlerFailureOnOutboxMessage()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new EdcDbContext(options);
        var unit = new UnitOfWork(db, new DomainEventDispatcher([new FailingHandler()]), new OutboxSerializer());
        var project = new Project("P-2", "Name", "Description");
        db.Projects.Add(project);

        // The write is already committed when dispatch runs, so a handler
        // failure must not surface as a request failure — the outbox retries it.
        await unit.SaveChangesAsync();

        Assert.NotNull(await db.Projects.FindAsync(project.Id));
        Assert.Empty(project.DomainEvents);
        var message = Assert.Single(db.OutboxMessages);
        Assert.Null(message.ProcessedOnUtc);
        Assert.Equal(1, message.Attempts);
        Assert.Equal("Handler failed.", message.Error);
    }

    [Fact]
    public async Task UnitOfWork_DoesNotDispatchWhenSaveIsCancelled()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new EdcDbContext(options);
        var handler = new CaptureHandler(options);
        var unit = new UnitOfWork(db, new DomainEventDispatcher([handler]), new OutboxSerializer());
        var project = new Project("P-3", "Name", "Description");
        db.Projects.Add(project);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => unit.SaveChangesAsync(cancellation.Token));

        Assert.Empty(handler.ProjectIds);
        Assert.IsType<ProjectCreated>(Assert.Single(project.DomainEvents));
    }

    private sealed class CaptureHandler(DbContextOptions<EdcDbContext> options) : DomainEventHandler<ProjectCreated>
    {
        public List<Guid> ProjectIds { get; } = [];

        protected override async Task HandleAsync(ProjectCreated domainEvent, CancellationToken cancellationToken)
        {
            await using var verification = new EdcDbContext(options);
            Assert.NotNull(await verification.Projects.FindAsync([domainEvent.ProjectId], cancellationToken));
            ProjectIds.Add(domainEvent.ProjectId);
        }
    }

    private sealed class FailingHandler : DomainEventHandler<ProjectCreated>
    {
        protected override Task HandleAsync(ProjectCreated domainEvent, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Handler failed.");
    }
}
