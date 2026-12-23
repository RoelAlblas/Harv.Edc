using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261217145551_RenameRejectionActionReturnForRevision : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE ApprovalRouteSteps SET OnRejection = 'ReturnForRevision' WHERE OnRejection = 'ReturnToDraft';
            UPDATE ApprovalWorkflowSteps SET OnRejection = 'ReturnForRevision' WHERE OnRejection = 'ReturnToDraft';
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE ApprovalRouteSteps SET OnRejection = 'ReturnToDraft' WHERE OnRejection = 'ReturnForRevision';
            UPDATE ApprovalWorkflowSteps SET OnRejection = 'ReturnToDraft' WHERE OnRejection = 'ReturnForRevision';
            """);
    }
}
