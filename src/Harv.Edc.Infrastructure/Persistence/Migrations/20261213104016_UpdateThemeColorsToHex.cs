using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Harv.Edc.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261213104016_UpdateThemeColorsToHex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Convert rgba theme colors to hex format for compatibility with HTML color input
        migrationBuilder.Sql("UPDATE Settings SET Value = '#001429' WHERE [Key] = 'ThemePanel' AND Value = 'rgba(0, 20, 45, 0.82)'");
        migrationBuilder.Sql("UPDATE Settings SET Value = '#ffffff' WHERE [Key] = 'ThemeLoadingTrack' AND Value = 'rgba(255, 255, 255, 0.3)'");
        migrationBuilder.Sql("UPDATE Settings SET Value = '#5ccff2' WHERE [Key] = 'ThemeSelectionBackground' AND Value = 'rgba(92, 204, 242, 0.15)'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Revert to rgba format
        migrationBuilder.Sql("UPDATE Settings SET Value = 'rgba(0, 20, 45, 0.82)' WHERE [Key] = 'ThemePanel' AND Value = '#001429'");
        migrationBuilder.Sql("UPDATE Settings SET Value = 'rgba(255, 255, 255, 0.3)' WHERE [Key] = 'ThemeLoadingTrack' AND Value = '#ffffff'");
        migrationBuilder.Sql("UPDATE Settings SET Value = 'rgba(92, 204, 242, 0.15)' WHERE [Key] = 'ThemeSelectionBackground' AND Value = '#5ccff2'");
    }
}
