using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213111522_SeedThemeColorsDefaults : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Seed default theme colors if they don't exist
        migrationBuilder.Sql(@"
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeText', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemePanel')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemePanel', '#001429');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeAccent')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeAccent', '#5cccf2');
        ");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Delete seeded defaults
        migrationBuilder.Sql(@"
            DELETE FROM Settings WHERE [Key] IN (
                'ThemeText', 'ThemePanel', 'ThemeAccent'
            );
        ");
    }
}
