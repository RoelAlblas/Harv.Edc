using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261216152330_SeedRolesAndPermissions : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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
        migrationBuilder.Sql("""
            DECLARE @keys TABLE ([Key] nvarchar(200) NOT NULL);
            INSERT INTO @keys ([Key]) VALUES
                ('projects.view'), ('projects.create'), ('projects.update'), ('projects.delete'),
                ('documents.view'), ('documents.create'), ('documents.update'), ('documents.delete'),
                ('reviews.view'), ('reviews.manage'),
                ('distributions.view'), ('distributions.create');

            DELETE ur
            FROM UserRoles ur
            JOIN Roles r ON ur.RoleId = r.Id AND r.Name = 'projectmanager'
            JOIN Users u ON ur.UserId = u.Id AND u.Email = 'roelalblas@gmail.com';

            DELETE rp
            FROM RolePermissions rp
            JOIN Roles r ON rp.RoleId = r.Id AND r.Name IN ('admin', 'projectmanager')
            JOIN Permissions p ON rp.PermissionId = p.Id
            JOIN @keys k ON p.[Key] = k.[Key];

            DELETE p
            FROM Permissions p
            JOIN @keys k ON p.[Key] = k.[Key]
            WHERE NOT EXISTS (SELECT 1 FROM RolePermissions rp WHERE rp.PermissionId = p.Id);
            """);
    }
}
