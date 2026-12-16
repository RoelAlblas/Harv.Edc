using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216145530_MakeReviewSubjectPolymorphic : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Reviews_Revisions_RevisionId",
            table: "Reviews");

        migrationBuilder.DropIndex(
            name: "UX_Reviews_ActiveRevision",
            table: "Reviews");

        migrationBuilder.RenameColumn(
            name: "RevisionId",
            table: "Reviews",
            newName: "SubjectId");

        migrationBuilder.AddColumn<string>(
            name: "SubjectType",
            table: "Reviews",
            type: "nvarchar(50)",
            maxLength: 50,
            nullable: false,
            defaultValue: "Revision");

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_Subject",
            table: "Reviews",
            columns: new[] { "SubjectId", "SubjectType" });

        migrationBuilder.CreateIndex(
            name: "UX_Reviews_ActiveSubject",
            table: "Reviews",
            columns: new[] { "SubjectType", "SubjectId" },
            unique: true,
            filter: "[Status] = 'InProgress'");

        migrationBuilder.Sql(
            "UPDATE ApprovalRouteAssignees SET Kind = 'SubjectOwner' WHERE Kind = 'RevisionOwner'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            "UPDATE ApprovalRouteAssignees SET Kind = 'RevisionOwner' WHERE Kind = 'SubjectOwner'");

        migrationBuilder.DropIndex(
            name: "UX_Reviews_ActiveSubject",
            table: "Reviews");

        migrationBuilder.DropIndex(
            name: "IX_Reviews_Subject",
            table: "Reviews");

        migrationBuilder.DropColumn(
            name: "SubjectType",
            table: "Reviews");

        migrationBuilder.RenameColumn(
            name: "SubjectId",
            table: "Reviews",
            newName: "RevisionId");

        migrationBuilder.CreateIndex(
            name: "UX_Reviews_ActiveRevision",
            table: "Reviews",
            column: "RevisionId",
            unique: true,
            filter: "[Status] = 'InProgress'");

        migrationBuilder.AddForeignKey(
            name: "FK_Reviews_Revisions_RevisionId",
            table: "Reviews",
            column: "RevisionId",
            principalTable: "Revisions",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }
}
