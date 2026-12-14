using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214141748_RemoveEmployeeEmail : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "UX_Employees_Email",
            table: "Employees");

        migrationBuilder.DropColumn(
            name: "Email",
            table: "Employees");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "Email",
            table: "Employees",
            type: "nvarchar(320)",
            maxLength: 320,
            nullable: false,
            defaultValue: "");

        migrationBuilder.CreateIndex(
            name: "UX_Employees_Email",
            table: "Employees",
            column: "Email",
            unique: true);
    }
}
