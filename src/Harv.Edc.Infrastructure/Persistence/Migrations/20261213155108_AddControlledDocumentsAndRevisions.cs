using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213155108_AddControlledDocumentsAndRevisions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ControlledDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DocumentNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_CS_AS"),
                Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Classification = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ControlledDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ControlledDocuments_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Revisions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ControlledDocumentId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RevisionNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_CS_AS"),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                FileReference = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ReleasedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ArchivedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Metadata = table.Column<string>(type: "nvarchar(max)", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Revisions", x => x.Id);
                table.ForeignKey(
                    name: "FK_Revisions_ControlledDocuments_ControlledDocumentId",
                    column: x => x.ControlledDocumentId,
                    principalTable: "ControlledDocuments",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ControlledDocuments_ProjectId",
            table: "ControlledDocuments",
            column: "ProjectId");

        migrationBuilder.CreateIndex(
            name: "UX_ControlledDocuments_DocumentNumber",
            table: "ControlledDocuments",
            column: "DocumentNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_Revisions_DocumentId_RevisionNumber",
            table: "Revisions",
            columns: new[] { "ControlledDocumentId", "RevisionNumber" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Revisions");

        migrationBuilder.DropTable(
            name: "ControlledDocuments");
    }
}
