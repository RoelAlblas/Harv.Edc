using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class EdcDbContextFactory : IDesignTimeDbContextFactory<EdcDbContext>
{
    public EdcDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Edc")
            ?? throw new InvalidOperationException(
                "Set the ConnectionStrings__Edc environment variable to run design-time EF commands.");
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new EdcDbContext(options);
    }
}
