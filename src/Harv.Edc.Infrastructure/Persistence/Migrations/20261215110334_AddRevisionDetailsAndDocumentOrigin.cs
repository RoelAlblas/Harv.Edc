using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215110334_AddRevisionDetailsAndDocumentOrigin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "CancelledReason",
            table: "Revisions",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "ChangeReason",
            table: "Revisions",
            type: "nvarchar(500)",
            maxLength: 500,
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "EffectiveDate",
            table: "Revisions",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Origin",
            table: "ControlledDocuments",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            defaultValue: "Internal");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "CancelledReason",
            table: "Revisions");

        migrationBuilder.DropColumn(
            name: "ChangeReason",
            table: "Revisions");

        migrationBuilder.DropColumn(
            name: "EffectiveDate",
            table: "Revisions");

        migrationBuilder.DropColumn(
            name: "Origin",
            table: "ControlledDocuments");
    }
}
