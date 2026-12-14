using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Harv.Edc.Infrastructure.Persistence;

public sealed class EdcDbContextFactory : IDesignTimeDbContextFactory<EdcDbContext>
{
    public EdcDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Edc")
            ?? "Server=13.140.157.65;Database=Harv.Edc;User Id=sa;Password=yVyKCTL*awWUmG6H#s4n;TrustServerCertificate=True;";
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseSqlServer(connectionString)
            .Options;
        return new EdcDbContext(options);
    }
}
