using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261215113542_AddDocumentLifecycleAndOutbox : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "ObsoletedDate",
            table: "Revisions",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ReplacesRevisionId",
            table: "Revisions",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DueDate",
            table: "Reviews",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Anchor",
            table: "ReviewComments",
            type: "nvarchar(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ParentCommentId",
            table: "ReviewComments",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.AlterColumn<string>(
            name: "Classification",
            table: "ControlledDocuments",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "NextReviewDate",
            table: "ControlledDocuments",
            type: "datetimeoffset",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "RetentionDays",
            table: "ControlledDocuments",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            table: "ControlledDocuments",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "Active");

        migrationBuilder.CreateTable(
            name: "OutboxMessages",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Type = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ProcessedOnUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Attempts = table.Column<int>(type: "int", nullable: false),
                Error = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_OutboxMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Revisions_ReplacesRevisionId",
            table: "Revisions",
            column: "ReplacesRevisionId");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_ParentCommentId",
            table: "ReviewComments",
            column: "ParentCommentId");

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_Unprocessed",
            table: "OutboxMessages",
            columns: new[] { "ProcessedOnUtc", "OccurredOnUtc" });

        migrationBuilder.AddForeignKey(
            name: "FK_ReviewComments_ReviewComments_ParentCommentId",
            table: "ReviewComments",
            column: "ParentCommentId",
            principalTable: "ReviewComments",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Revisions_Revisions_ReplacesRevisionId",
            table: "Revisions",
            column: "ReplacesRevisionId",
            principalTable: "Revisions",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ReviewComments_ReviewComments_ParentCommentId",
            table: "ReviewComments");

        migrationBuilder.DropForeignKey(
            name: "FK_Revisions_Revisions_ReplacesRevisionId",
            table: "Revisions");

        migrationBuilder.DropTable(
            name: "OutboxMessages");

        migrationBuilder.DropIndex(
            name: "IX_Revisions_ReplacesRevisionId",
            table: "Revisions");

        migrationBuilder.DropIndex(
            name: "IX_ReviewComments_ParentCommentId",
            table: "ReviewComments");

        migrationBuilder.DropColumn(
            name: "ObsoletedDate",
            table: "Revisions");

        migrationBuilder.DropColumn(
            name: "ReplacesRevisionId",
            table: "Revisions");

        migrationBuilder.DropColumn(
            name: "DueDate",
            table: "Reviews");

        migrationBuilder.DropColumn(
            name: "Anchor",
            table: "ReviewComments");

        migrationBuilder.DropColumn(
            name: "ParentCommentId",
            table: "ReviewComments");

        migrationBuilder.DropColumn(
            name: "NextReviewDate",
            table: "ControlledDocuments");

        migrationBuilder.DropColumn(
            name: "RetentionDays",
            table: "ControlledDocuments");

        migrationBuilder.DropColumn(
            name: "Status",
            table: "ControlledDocuments");

        migrationBuilder.AlterColumn<string>(
            name: "Classification",
            table: "ControlledDocuments",
            type: "nvarchar(max)",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(100)",
            oldMaxLength: 100);
    }
}
