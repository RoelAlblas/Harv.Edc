using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214154119_AddAuditRecordActor : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ActorEmployeeId",
            table: "AuditRecords",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_ActorEmployeeId",
            table: "AuditRecords",
            column: "ActorEmployeeId");

        migrationBuilder.AddForeignKey(
            name: "FK_AuditRecords_Employees_ActorEmployeeId",
            table: "AuditRecords",
            column: "ActorEmployeeId",
            principalTable: "Employees",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_AuditRecords_Employees_ActorEmployeeId",
            table: "AuditRecords");

        migrationBuilder.DropIndex(
            name: "IX_AuditRecords_ActorEmployeeId",
            table: "AuditRecords");

        migrationBuilder.DropColumn(
            name: "ActorEmployeeId",
            table: "AuditRecords");
    }
}
