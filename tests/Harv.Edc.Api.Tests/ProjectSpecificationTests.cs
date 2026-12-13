using Harv.Edc.Domain.Projects;
using Harv.Edc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Api.Tests;

public sealed class ProjectSpecificationTests
{
    [Fact]
    public async Task Repository_FiltersProjectsByExactNumber()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new EdcDbContext(options);
        db.Projects.AddRange(new Project("P-1", "One", "First"), new Project("P-2", "Two", "Second"));
        await db.SaveChangesAsync();

        var results = await new GenericRepository<Project>(db).FindAsync(new ProjectNumberSpecification("P-2"));

        Assert.Equal("P-2", Assert.Single(results).ProjectNumber);
    }

    [Fact]
    public void Specification_CanBeTranslatedBySqlServer()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseSqlServer("Server=localhost;Database=placeholder;Integrated Security=true;TrustServerCertificate=true").Options;
        using var db = new EdcDbContext(options);

        var sql = db.Projects.Where(new ProjectNumberSpecification("P-2").ToExpression()).ToQueryString();

        Assert.Contains("WHERE", sql);
        Assert.Contains("ProjectNumber", sql);
        Assert.Contains("P-2", sql);
    }
}
