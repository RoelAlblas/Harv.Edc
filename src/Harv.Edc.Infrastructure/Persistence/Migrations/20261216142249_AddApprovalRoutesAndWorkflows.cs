using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216142249_AddApprovalRoutesAndWorkflows : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "ApprovalRouteId",
            table: "ControlledDocuments",
            type: "uniqueidentifier",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "ApprovalRoutes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ScopeType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ScopeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalRoutes", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ApprovalRouteSteps",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Order = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Kind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CompletionRule = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                OnRejection = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ReturnToStepOrder = table.Column<int>(type: "int", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalRouteSteps", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApprovalRouteSteps_ApprovalRoutes_RouteId",
                    column: x => x.RouteId,
                    principalTable: "ApprovalRoutes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "ApprovalWorkflows",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SubjectType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                StartedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StartedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CompletedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalWorkflows", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflows_ApprovalRoutes_RouteId",
                    column: x => x.RouteId,
                    principalTable: "ApprovalRoutes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflows_Employees_StartedById",
                    column: x => x.StartedById,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ApprovalRouteAssignees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Kind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalRouteAssignees", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApprovalRouteAssignees_ApprovalRouteSteps_StepId",
                    column: x => x.StepId,
                    principalTable: "ApprovalRouteSteps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ApprovalRouteAssignees_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ApprovalWorkflowSteps",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                WorkflowId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Order = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Kind = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                CompletionRule = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                OnRejection = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ReturnToStepOrder = table.Column<int>(type: "int", nullable: true),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalWorkflowSteps", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflowSteps_ApprovalWorkflows_WorkflowId",
                    column: x => x.WorkflowId,
                    principalTable: "ApprovalWorkflows",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflowSteps_Reviews_ReviewId",
                    column: x => x.ReviewId,
                    principalTable: "Reviews",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "ApprovalWorkflowAssignees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StepId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ApprovalWorkflowAssignees", x => x.Id);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflowAssignees_ApprovalWorkflowSteps_StepId",
                    column: x => x.StepId,
                    principalTable: "ApprovalWorkflowSteps",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_ApprovalWorkflowAssignees_Employees_EmployeeId",
                    column: x => x.EmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ControlledDocuments_ApprovalRouteId",
            table: "ControlledDocuments",
            column: "ApprovalRouteId");

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalRouteAssignees_EmployeeId",
            table: "ApprovalRouteAssignees",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalRouteAssignees_StepId",
            table: "ApprovalRouteAssignees",
            column: "StepId");

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalRoutes_Scope",
            table: "ApprovalRoutes",
            columns: new[] { "ScopeType", "ScopeId" });

        migrationBuilder.CreateIndex(
            name: "UX_ApprovalRouteSteps_RouteId_Order",
            table: "ApprovalRouteSteps",
            columns: new[] { "RouteId", "Order" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalWorkflowAssignees_EmployeeId",
            table: "ApprovalWorkflowAssignees",
            column: "EmployeeId");

        migrationBuilder.CreateIndex(
            name: "UX_ApprovalWorkflowAssignees_StepId_EmployeeId",
            table: "ApprovalWorkflowAssignees",
            columns: new[] { "StepId", "EmployeeId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalWorkflows_RouteId",
            table: "ApprovalWorkflows",
            column: "RouteId");

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalWorkflows_StartedById",
            table: "ApprovalWorkflows",
            column: "StartedById");

        migrationBuilder.CreateIndex(
            name: "UX_ApprovalWorkflows_ActiveSubject",
            table: "ApprovalWorkflows",
            columns: new[] { "SubjectType", "SubjectId" },
            unique: true,
            filter: "[Status] = 'InProgress'");

        migrationBuilder.CreateIndex(
            name: "IX_ApprovalWorkflowSteps_ReviewId",
            table: "ApprovalWorkflowSteps",
            column: "ReviewId");

        migrationBuilder.CreateIndex(
            name: "UX_ApprovalWorkflowSteps_WorkflowId_Order",
            table: "ApprovalWorkflowSteps",
            columns: new[] { "WorkflowId", "Order" },
            unique: true);

        migrationBuilder.AddForeignKey(
            name: "FK_ControlledDocuments_ApprovalRoutes_ApprovalRouteId",
            table: "ControlledDocuments",
            column: "ApprovalRouteId",
            principalTable: "ApprovalRoutes",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_ControlledDocuments_ApprovalRoutes_ApprovalRouteId",
            table: "ControlledDocuments");

        migrationBuilder.DropTable(
            name: "ApprovalRouteAssignees");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflowAssignees");

        migrationBuilder.DropTable(
            name: "ApprovalRouteSteps");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflowSteps");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflows");

        migrationBuilder.DropTable(
            name: "ApprovalRoutes");

        migrationBuilder.DropIndex(
            name: "IX_ControlledDocuments_ApprovalRouteId",
            table: "ControlledDocuments");

        migrationBuilder.DropColumn(
            name: "ApprovalRouteId",
            table: "ControlledDocuments");
    }
}
