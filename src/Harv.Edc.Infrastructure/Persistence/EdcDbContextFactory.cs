using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class EdcDbContextFactory : IDesignTimeDbContextFactory<EdcDbContext>
{
    public EdcDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Edc");
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new InvalidOperationException("Set ConnectionStrings__Edc explicitly before running EF Core tooling.");
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new EdcDbContext(options);
    }
}
