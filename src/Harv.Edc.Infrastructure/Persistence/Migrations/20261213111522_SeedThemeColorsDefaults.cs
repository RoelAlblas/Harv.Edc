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
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeCompanyName')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeCompanyName', '#70dcff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputBorder')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputBorder', '#9db8d3');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputBackground')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputBackground', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputText', '#102a43');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeAccent')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeAccent', '#5cccf2');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeButtonBackground')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeButtonBackground', '#075c92');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeButtonText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeButtonText', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeFocus')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeFocus', '#7ce8ff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeLoadingTrack')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeLoadingTrack', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeSelectionBackground')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeSelectionBackground', '#5ccff2');
        ");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Delete seeded defaults
        migrationBuilder.Sql(@"
            DELETE FROM Settings WHERE [Key] IN (
                'ThemeText', 'ThemePanel', 'ThemeCompanyName', 'ThemeInputBorder',
                'ThemeInputBackground', 'ThemeInputText', 'ThemeAccent', 'ThemeButtonBackground',
                'ThemeButtonText', 'ThemeFocus', 'ThemeLoadingTrack', 'ThemeSelectionBackground'
            );
        ");
    }
}
