using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214134724_AddDocumentOwner : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "OwnerId",
            table: "ControlledDocuments",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ControlledDocuments_OwnerId",
            table: "ControlledDocuments",
            column: "OwnerId");

        migrationBuilder.AddForeignKey(
            name: "FK_ControlledDocuments_Employees_OwnerId",
            table: "ControlledDocuments",
            column: "OwnerId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ControlledDocuments_Employees_OwnerId",
            table: "ControlledDocuments");

        migrationBuilder.DropIndex(
            name: "IX_ControlledDocuments_OwnerId",
            table: "ControlledDocuments");

        migrationBuilder.DropColumn(
            name: "OwnerId",
            table: "ControlledDocuments");
    }
}
