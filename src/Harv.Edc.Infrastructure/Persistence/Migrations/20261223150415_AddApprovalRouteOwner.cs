using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261223150415_AddApprovalRouteOwner : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "OwnerId",
            table: "ApprovalRoutes",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalRoutes_OwnerId",
            table: "ApprovalRoutes",
            column: "OwnerId");

        migrationBuilder.AddForeignKey(
            name: "FK_ApprovalRoutes_Employees_OwnerId",
            table: "ApprovalRoutes",
            column: "OwnerId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ApprovalRoutes_Employees_OwnerId",
            table: "ApprovalRoutes");

        migrationBuilder.DropIndex(
            name: "IX_ApprovalRoutes_OwnerId",
            table: "ApprovalRoutes");

        migrationBuilder.DropColumn(
            name: "OwnerId",
            table: "ApprovalRoutes");
    }
}
