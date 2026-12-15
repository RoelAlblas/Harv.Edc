using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215101716_AddDistributions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Distributions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DistributedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DistributedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Note = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Distributions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Distributions_Employees_DistributedById",
                    column: x => x.DistributedById,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Distributions_Revisions_RevisionId",
                    column: x => x.RevisionId,
                    principalTable: "Revisions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "DistributionReceipts",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DistributionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ConfirmedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_DistributionReceipts", x => x.Id);
                table.ForeignKey(
                    name: "FK_DistributionReceipts_Distributions_DistributionId",
                    column: x => x.DistributionId,
                    principalTable: "Distributions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_DistributionReceipts_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_DistributionReceipts_EmployeeId",
            table: "DistributionReceipts",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "UX_DistributionReceipts_DistributionId_EmployeeId",
            table: "DistributionReceipts",
            columns: new[] { "DistributionId", "EmployeeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Distributions_DistributedById",
            table: "Distributions",
            column: "DistributedById");

        migrationBuilder.CreateIndex(
            name: "IX_Distributions_RevisionId",
            table: "Distributions",
            column: "RevisionId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "DistributionReceipts");

        migrationBuilder.DropTable(
            name: "Distributions");
    }
}
