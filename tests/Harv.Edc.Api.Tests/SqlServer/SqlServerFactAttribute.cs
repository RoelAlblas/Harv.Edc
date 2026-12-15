namespace Harv.Edc.Api.Tests.SqlServer;

/// <summary>
/// Marks a test that requires a real SQL Server. The test is skipped unless the
/// EDC_TEST_SQLSERVER environment variable contains a connection string for a
/// server on which the test may create and drop databases, e.g.
/// "Server=(localdb)\MSSQLLocalDB;Integrated Security=true".
/// </summary>
public sealed class SqlServerFactAttribute : FactAttribute
{
    public const string ConnectionStringVariable = "EDC_TEST_SQLSERVER";

    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(ConnectionStringVariable)))
            Skip = $"Set {ConnectionStringVariable} to a SQL Server connection string to run integration tests.";
    }
}
