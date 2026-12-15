using Harv.Edc.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Harv.Edc.Api.Tests.SqlServer;

/// <summary>
/// Creates a throwaway SQL Server database with all migrations applied and
/// drops it on dispose. Requires the EDC_TEST_SQLSERVER environment variable.
/// </summary>
public sealed class SqlServerTestDatabase : IAsyncDisposable
{
    private readonly string _serverConnectionString;

    public string DatabaseName { get; }
    public string ConnectionString { get; }

    private SqlServerTestDatabase(string serverConnectionString)
    {
        DatabaseName = $"HarvEdcTest_{Guid.NewGuid():N}";
        _serverConnectionString = serverConnectionString;
        ConnectionString = new SqlConnectionStringBuilder(serverConnectionString) { InitialCatalog = DatabaseName }.ConnectionString;
    }

    public static async Task<SqlServerTestDatabase> CreateAsync()
    {
        var serverConnectionString = new SqlConnectionStringBuilder(
            Environment.GetEnvironmentVariable(SqlServerFactAttribute.ConnectionStringVariable)!)
        {
            InitialCatalog = "master"
        }.ConnectionString;
        var database = new SqlServerTestDatabase(serverConnectionString);
        await using var context = database.CreateContext();
        await context.Database.MigrateAsync();
        return database;
    }

    public EdcDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<EdcDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new EdcDbContext(options);
    }

    public async ValueTask DisposeAsync()
    {
        await using var connection = new SqlConnection(_serverConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(
            $"ALTER DATABASE [{DatabaseName}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{DatabaseName}];",
            connection);
        await command.ExecuteNonQueryAsync();
    }
}
