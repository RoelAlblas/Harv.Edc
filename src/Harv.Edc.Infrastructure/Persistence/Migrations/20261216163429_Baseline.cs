using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216163429_Baseline : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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

        migrationBuilder.CreateTable(
            name: "Permissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Key = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Permissions", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "RevokedTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Jti = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RevokedTokens", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Roles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                IsSystemRole = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Roles", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Settings",
            columns: table => new
            {
                Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Value = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Settings", x => x.Key);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Username = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                DisplayName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                PasswordChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                TwoFactorSecret = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                FailedAccessCount = table.Column<int>(type: "int", nullable: false),
                LockoutEndUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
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
            name: "RolePermissions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                PermissionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                GrantedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RolePermissions", x => x.Id);
                table.ForeignKey(
                    name: "FK_RolePermissions_Permissions_PermissionId",
                    column: x => x.PermissionId,
                    principalTable: "Permissions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RolePermissions_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Employees",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EmployeeNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_CS_AS"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Employees", x => x.Id);
                table.ForeignKey(
                    name: "FK_Employees_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "LoginLinkTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_LoginLinkTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_LoginLinkTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "PasswordResetTokens",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PasswordResetTokens", x => x.Id);
                table.ForeignKey(
                    name: "FK_PasswordResetTokens_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "TwoFactorChallenges",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TwoFactorChallenges", x => x.Id);
                table.ForeignKey(
                    name: "FK_TwoFactorChallenges_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserRecoveryCodes",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CodeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ConsumedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRecoveryCodes", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRecoveryCodes_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "UserRoles",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserRoles", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserRoles_Roles_RoleId",
                    column: x => x.RoleId,
                    principalTable: "Roles",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_UserRoles_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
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
            name: "AuditRecords",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                EventType = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ActorEmployeeId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                Payload = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditRecords", x => x.Id);
                table.ForeignKey(
                    name: "FK_AuditRecords_Employees_ActorEmployeeId",
                    column: x => x.ActorEmployeeId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Projects",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ProjectNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_CS_AS"),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projects", x => x.Id);
                table.ForeignKey(
                    name: "FK_Projects_Employees_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Reviews",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SubjectType = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                SubjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                StartedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StartedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CompletedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                DueDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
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
            });

        migrationBuilder.CreateTable(
            name: "ControlledDocuments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DocumentNumber = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false, collation: "Latin1_General_100_CS_AS"),
                Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Classification = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Origin = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Status = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                NextReviewDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                RetentionDays = table.Column<int>(type: "int", nullable: true),
                ApprovalRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ProjectId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ControlledDocuments", x => x.Id);
                table.ForeignKey(
                    name: "FK_ControlledDocuments_ApprovalRoutes_ApprovalRouteId",
                    column: x => x.ApprovalRouteId,
                    principalTable: "ApprovalRoutes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ControlledDocuments_Employees_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ControlledDocuments_Projects_ProjectId",
                    column: x => x.ProjectId,
                    principalTable: "Projects",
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
            name: "ReviewComments",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ReviewId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AuthorId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Text = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Anchor = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                ParentCommentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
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
                    name: "FK_ReviewComments_ReviewComments_ParentCommentId",
                    column: x => x.ParentCommentId,
                    principalTable: "ReviewComments",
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
                EffectiveDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ObsoletedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ArchivedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                ReplacesRevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ChangeReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CancelledReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Metadata = table.Column<string>(type: "nvarchar(max)", nullable: true),
                OwnerId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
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
                table.ForeignKey(
                    name: "FK_Revisions_Employees_OwnerId",
                    column: x => x.OwnerId,
                    principalTable: "Employees",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Revisions_Revisions_ReplacesRevisionId",
                    column: x => x.ReplacesRevisionId,
                    principalTable: "Revisions",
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

        migrationBuilder.CreateTable(
            name: "Distributions",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                RevisionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DistributedById = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                DistributedDate = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                Note = table.Column<string>(type: "nvarchar(max)", nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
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

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_ActorEmployeeId",
            table: "AuditRecords",
            column: "ActorEmployeeId");

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_OccurredAt",
            table: "AuditRecords",
            column: "OccurredAt");

        migrationBuilder.CreateIndex(
            name: "IX_AuditRecords_SubjectId",
            table: "AuditRecords",
            column: "SubjectId");

        migrationBuilder.CreateIndex(
            name: "IX_ControlledDocuments_ApprovalRouteId",
            table: "ControlledDocuments",
            column: "ApprovalRouteId");

        migrationBuilder.CreateIndex(
            name: "IX_ControlledDocuments_OwnerId",
            table: "ControlledDocuments",
            column: "OwnerId");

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

        migrationBuilder.CreateIndex(
            name: "IX_Employees_UserId",
            table: "Employees",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_Employees_EmployeeNumber",
            table: "Employees",
            column: "EmployeeNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_LoginLinkTokens_UserId",
            table: "LoginLinkTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_LoginLinkTokens_TokenHash",
            table: "LoginLinkTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_OutboxMessages_Unprocessed",
            table: "OutboxMessages",
            columns: new[] { "ProcessedOnUtc", "OccurredOnUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_PasswordResetTokens_UserId",
            table: "PasswordResetTokens",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "UX_PasswordResetTokens_TokenHash",
            table: "PasswordResetTokens",
            column: "TokenHash",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_Permissions_Key",
            table: "Permissions",
            column: "Key",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Projects_OwnerId",
            table: "Projects",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "UX_Projects_ProjectNumber",
            table: "Projects",
            column: "ProjectNumber",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_AuthorId",
            table: "ReviewComments",
            column: "AuthorId");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_ClosedById",
            table: "ReviewComments",
            column: "ClosedById");

        migrationBuilder.CreateIndex(
            name: "IX_ReviewComments_ParentCommentId",
            table: "ReviewComments",
            column: "ParentCommentId");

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
            name: "IX_Reviews_Subject",
            table: "Reviews",
            columns: new[] { "SubjectId", "SubjectType" });

        migrationBuilder.CreateIndex(
            name: "UX_Reviews_ActiveSubject",
            table: "Reviews",
            columns: new[] { "SubjectType", "SubjectId" },
            unique: true,
            filter: "[Status] = 'InProgress'");

        migrationBuilder.CreateIndex(
            name: "IX_Revisions_OwnerId",
            table: "Revisions",
            column: "OwnerId");

        migrationBuilder.CreateIndex(
            name: "IX_Revisions_ReplacesRevisionId",
            table: "Revisions",
            column: "ReplacesRevisionId");

        migrationBuilder.CreateIndex(
            name: "UX_Revisions_DocumentId_RevisionNumber",
            table: "Revisions",
            columns: new[] { "ControlledDocumentId", "RevisionNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RevokedTokens_ExpiresAtUtc",
            table: "RevokedTokens",
            column: "ExpiresAtUtc");

        migrationBuilder.CreateIndex(
            name: "UX_RevokedTokens_Jti",
            table: "RevokedTokens",
            column: "Jti",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RolePermissions_PermissionId",
            table: "RolePermissions",
            column: "PermissionId");

        migrationBuilder.CreateIndex(
            name: "UX_RolePermissions_RoleId_PermissionId",
            table: "RolePermissions",
            columns: new[] { "RoleId", "PermissionId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_Roles_Name",
            table: "Roles",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_TwoFactorChallenges_UserId",
            table: "TwoFactorChallenges",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRecoveryCodes_UserId",
            table: "UserRecoveryCodes",
            column: "UserId");

        migrationBuilder.CreateIndex(
            name: "IX_UserRoles_RoleId",
            table: "UserRoles",
            column: "RoleId");

        migrationBuilder.CreateIndex(
            name: "UX_UserRoles_UserId_RoleId",
            table: "UserRoles",
            columns: new[] { "UserId", "RoleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_Users_Email",
            table: "Users",
            column: "Email",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_Users_Username",
            table: "Users",
            column: "Username",
            unique: true);

        migrationBuilder.Sql("""
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeText', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemePanel')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemePanel', '#001429');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeAccent')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeAccent', '#5cccf2');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeSurface')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeSurface', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeSurfaceText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeSurfaceText', '#172b45');
            """);

        migrationBuilder.Sql(
            "UPDATE ApprovalRouteAssignees SET Kind = 'SubjectOwner' WHERE Kind = 'RevisionOwner'");

        migrationBuilder.Sql("""
            IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name = 'admin')
                INSERT INTO Roles (Id, Name, Description, IsSystemRole, CreatedAtUtc)
                VALUES (NEWID(), 'admin', 'System administrator', 1, SYSUTCDATETIME());

            IF NOT EXISTS (SELECT 1 FROM Roles WHERE Name = 'projectmanager')
                INSERT INTO Roles (Id, Name, Description, IsSystemRole, CreatedAtUtc)
                VALUES (NEWID(), 'projectmanager', 'Project manager', 0, SYSUTCDATETIME());

            DECLARE @keys TABLE ([Key] nvarchar(200) NOT NULL, [Description] nvarchar(500) NOT NULL);
            INSERT INTO @keys ([Key], [Description]) VALUES
                ('projects.view', 'View projects'),
                ('projects.create', 'Create projects'),
                ('projects.update', 'Update projects'),
                ('projects.delete', 'Delete projects'),
                ('documents.view', 'View documents'),
                ('documents.create', 'Create documents'),
                ('documents.update', 'Update documents'),
                ('documents.delete', 'Delete documents'),
                ('reviews.view', 'View reviews'),
                ('reviews.manage', 'Manage reviews'),
                ('distributions.view', 'View distributions'),
                ('distributions.create', 'Create distributions');

            INSERT INTO Permissions (Id, [Key], [Description], CreatedAtUtc)
            SELECT NEWID(), k.[Key], k.[Description], SYSUTCDATETIME()
            FROM @keys k
            WHERE NOT EXISTS (SELECT 1 FROM Permissions p WHERE p.[Key] = k.[Key]);

            INSERT INTO RolePermissions (Id, RoleId, PermissionId, GrantedAtUtc)
            SELECT NEWID(), r.Id, p.Id, SYSUTCDATETIME()
            FROM Roles r
            CROSS JOIN Permissions p
            WHERE r.Name IN ('admin', 'projectmanager')
              AND NOT EXISTS (SELECT 1 FROM RolePermissions rp WHERE rp.RoleId = r.Id AND rp.PermissionId = p.Id);

            INSERT INTO UserRoles (Id, UserId, RoleId, AssignedAtUtc)
            SELECT NEWID(), u.Id, r.Id, SYSUTCDATETIME()
            FROM Users u
            JOIN Roles r ON r.Name = 'projectmanager'
            WHERE u.Email = 'roelalblas@gmail.com'
              AND NOT EXISTS (SELECT 1 FROM UserRoles ur WHERE ur.UserId = u.Id AND ur.RoleId = r.Id);
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ApprovalRouteAssignees");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflowAssignees");

        migrationBuilder.DropTable(
            name: "AuditRecords");

        migrationBuilder.DropTable(
            name: "DistributionReceipts");

        migrationBuilder.DropTable(
            name: "LoginLinkTokens");

        migrationBuilder.DropTable(
            name: "OutboxMessages");

        migrationBuilder.DropTable(
            name: "PasswordResetTokens");

        migrationBuilder.DropTable(
            name: "ReviewComments");

        migrationBuilder.DropTable(
            name: "Reviewers");

        migrationBuilder.DropTable(
            name: "RevokedTokens");

        migrationBuilder.DropTable(
            name: "RolePermissions");

        migrationBuilder.DropTable(
            name: "Settings");

        migrationBuilder.DropTable(
            name: "TwoFactorChallenges");

        migrationBuilder.DropTable(
            name: "UserRecoveryCodes");

        migrationBuilder.DropTable(
            name: "UserRoles");

        migrationBuilder.DropTable(
            name: "ApprovalRouteSteps");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflowSteps");

        migrationBuilder.DropTable(
            name: "Distributions");

        migrationBuilder.DropTable(
            name: "Permissions");

        migrationBuilder.DropTable(
            name: "Roles");

        migrationBuilder.DropTable(
            name: "ApprovalWorkflows");

        migrationBuilder.DropTable(
            name: "Reviews");

        migrationBuilder.DropTable(
            name: "Revisions");

        migrationBuilder.DropTable(
            name: "ControlledDocuments");

        migrationBuilder.DropTable(
            name: "ApprovalRoutes");

        migrationBuilder.DropTable(
            name: "Projects");

        migrationBuilder.DropTable(
            name: "Employees");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
