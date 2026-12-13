# Theme Colors Settings Implementation

## Overview
Moved theme color definitions from a static theme folder to the Settings panel, allowing administrators to customize colors through color picker inputs in the administration interface. When no custom value is selected, the system uses default values from the theme.css file.

## Default Values
The system includes built-in default theme colors extracted from `theme.css`:

| Setting | Default Value | Purpose |
|---------|---------------|---------|
| ThemeText | #ffffff | Text color |
| ThemePanel | rgba(0, 20, 45, 0.82) | Panel/background color |
| ThemeCompanyName | #70dcff | Company name color |
| ThemeInputBorder | #9db8d3 | Input border color |
| ThemeInputBackground | #ffffff | Input field background |
| ThemeInputText | #102a43 | Input text color |
| ThemeAccent | #5cccf2 | Accent color |
| ThemeButtonBackground | #075c92 | Button background |
| ThemeButtonText | #ffffff | Button text color |
| ThemeFocus | #7ce8ff | Focus state color |
| ThemeLoadingTrack | rgba(255, 255, 255, 0.3) | Loading animation track |
| ThemeSelectionBackground | rgba(92, 204, 242, 0.15) | Selection highlight color |

## Changes Made

### 1. Backend Configuration (Application Layer)

#### `src/Harv.Edc.Application/Settings/SettingKeys.cs`
- Added 12 new setting keys for theme colors

#### `src/Harv.Edc.Application/Settings/ThemeDefaults.cs` (NEW)
- Created constants class containing default values for all 12 theme colors
- Extracted directly from theme.css for consistency

#### `src/Harv.Edc.Application/Settings/UpdateSiteSettings.cs`
- Updated `UpdateSiteSettingsInput` and `UpdateSiteSettingsResult` records with 12 new theme color parameters
- Enhanced `UpdateSiteSettingsValidator` to validate color format
- Modified `UpdateSiteSettingsHandler` to use `ThemeDefaults` when no value is provided

### 2. API Layer

#### `src/Harv.Edc.Api/Features/Settings/SettingsEndpoints.cs`
- Updated `ReadAsync` method to fetch theme colors from settings and use `ThemeDefaults` as fallback
- Updated `SettingsResponse` record to include theme color fields

### 3. Blazor Client

#### `src/Harv.Edc.Clients.Blazor/Branding/ThemeDefaults.cs` (NEW)
- Created constants class with default values matching the backend
- Ensures client-side consistency with server-side defaults

#### `src/Harv.Edc.Clients.Blazor/Branding/SettingsClient.cs`
- Updated `SiteSettings` record with 12 theme color fields
- Enhanced `Validate` method to validate color format using regex

#### `src/Harv.Edc.Clients.Blazor/Pages/Settings.razor`
- Added new "Theme Settings" section to the settings form
- Added 12 color picker inputs initialized with `ThemeDefaults`
- Color pickers automatically display default values when form loads
- Updated code-behind to initialize and manage theme colors with defaults

#### `src/Harv.Edc.Clients.Blazor/wwwroot/css/app.css`
- Added `.theme-colors-grid` - responsive grid layout for color pickers
- Added `.color-input-group` - styling for color input groups

### 4. Localization

#### `src/Harv.Edc.Clients.Blazor/Localization/SiteLanguage.cs`
- Added "ThemeSettings" localization key
- Added 12 localization entries for each theme color (English and Dutch)

## Default Value Flow

### On Settings Load
```
API ReadAsync
  ↓
Check database for color value
  ↓
If empty → Use ThemeDefaults.Color
  ↓
Return SettingsResponse with defaults
  ↓
Blazor client displays defaults in color pickers
```

### On Settings Save
```
Admin adjusts colors in color pickers
  ↓
Sends SiteSettings with new colors to API
  ↓
UpdateSiteSettingsHandler receives input
  ↓
If input.Color is null/empty → Use ThemeDefaults.Color
  ↓
Persist to database
```

## Color Format
- **Input Format**: HTML hex colors (#RRGGBB) from color picker
- **Storage Format**: Hex string (#RRGGBB) or rgba() format
- **Validation**: Regex pattern matching for hex format with alpha support

## Usage in Themes

Theme colors are applied via CSS custom properties:

```css
:root {
	--theme-text: var(--stored-theme-text, #ffffff);
	--theme-panel: var(--stored-theme-panel, rgba(0, 20, 45, 0.82));
	/* ... etc ... */
}
```

Administrators can now customize these colors through the Settings UI without modifying CSS files. When no custom value is set, the system automatically uses the defaults from theme.css.

## Flow

1. Admin navigates to Settings (/admin/settings)
2. Settings page loads and fetches current theme colors from API
3. API returns colors from database or defaults if empty
4. Color picker inputs display current color values (or defaults)
5. Admin adjusts colors as needed
6. Admin clicks "Save"
7. Settings are validated and persisted to database
8. Changes take effect immediately in the UI

## Validation

- All color inputs are validated for hex color format or rgba format
- Empty strings are allowed and trigger use of defaults
- Backend validates all colors before persisting
- Frontend provides real-time color feedback via HTML color picker

