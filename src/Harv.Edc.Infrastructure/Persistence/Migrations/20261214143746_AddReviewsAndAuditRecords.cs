using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214143746_AddReviewsAndAuditRecords : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "AuditRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditRecords", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                StartedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StartedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CompletedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviews", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reviews_Employees_StartedById",
                    column: x => x.StartedById,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviews_Revisions_RevisionId",
                    column: x => x.RevisionId,
                    principalTable: "Revisions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ReviewComments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CreatedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ClosedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ClosedById = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReviewComments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReviewComments_Employees_AuthorId",
                    column: x => x.AuthorId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ReviewComments_Employees_ClosedById",
                    column: x => x.ClosedById,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ReviewComments_Reviews_ReviewId",
                    column: x => x.ReviewId,
                    principalTable: "Reviews",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Reviewers",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Decision = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                DecidedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Reviewers", x => x.Id);
                table.ForeignKey(
                    name: "FK_Reviewers_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Reviewers_Reviews_ReviewId",
                    column: x => x.ReviewId,
                    principalTable: "Reviews",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_OccurredAt",
            table: "AuditRecords",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_SubjectId",
            table: "AuditRecords",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_AuthorId",
            table: "ReviewComments",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_ClosedById",
            table: "ReviewComments",
            column: "ClosedById");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_ReviewId",
            table: "ReviewComments",
            column: "ReviewId");

        migrationBuilder.CreateIndex(
            name: "IX_Reviewers_EmployeeId",
            table: "Reviewers",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "UX_Reviewers_ReviewId_EmployeeId",
            table: "Reviewers",
            columns: new[] { "ReviewId", "EmployeeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Reviews_StartedById",
            table: "Reviews",
            column: "StartedById");

        migrationBuilder.CreateIndex(
            name: "UX_Reviews_ActiveRevision",
            table: "Reviews",
            column: "RevisionId",
            unique: true,
            filter: "[Status] = 'InProgress'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditRecords");

        migrationBuilder.DropTable(
            name: "ReviewComments");

        migrationBuilder.DropTable(
            name: "Reviewers");

        migrationBuilder.DropTable(
            name: "Reviews");
    }
}
