using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261214121500_CleanupUnusedThemeColors : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Remove unused theme color settings that are no longer part of the simplified color scheme
        migrationBuilder.Sql(@"
            DELETE FROM Settings WHERE [Key] IN (
                'ThemeCompanyName', 'ThemeInputBorder', 'ThemeInputBackground', 'ThemeInputText',
                'ThemeButtonBackground', 'ThemeButtonText', 'ThemeFocus', 'ThemeLoadingTrack',
                'ThemeSelectionBackground', 'ThemeEmailBackground',
                'ThemeRelationsSidebarBg', 'ThemeRelationsIconBg', 'ThemeRelationsIconText',
                'ThemeRelationsIconBorder', 'ThemeRelationsIconHoverBg', 'ThemeRelationsIconHoverText',
                'ThemeRelationsIconActiveBg', 'ThemeRelationsIconActiveText', 'ThemeRelationsBadgeBg',
                'ThemeRelationsBadgeText', 'ThemeRelationsGridBg', 'ThemeRelationsHeaderText',
                'ThemeRelationsTableHeaderBg', 'ThemeRelationsTableHeaderText', 'ThemeRelationsTableText',
                'ThemeRelationsTableBorder'
            );

            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeSurface')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeSurface', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeSurfaceText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeSurfaceText', '#172b45');
        ");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Restore removed settings with their previous default values
        migrationBuilder.Sql(@"
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeCompanyName')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeCompanyName', '#70dcff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputBorder')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputBorder', '#9db8d3');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputBackground')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputBackground', '#ffffff');
            IF NOT EXISTS (SELECT 1 FROM Settings WHERE [Key] = 'ThemeInputText')
                INSERT INTO Settings ([Key], Value) VALUES ('ThemeInputText', '#102a43');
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
}
