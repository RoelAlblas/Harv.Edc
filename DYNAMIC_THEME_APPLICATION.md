# Dynamic Theme Color Application - Implementation Summary

## Problem
When users changed theme colors in the Settings panel and clicked Save, the colors were persisted to the database but were not immediately visible in the UI. The page would need to be refreshed to see the new colors.

## Solution
Implemented dynamic theme color application via JavaScript that updates CSS custom properties immediately after save and on page load.

## Implementation Details

### 1. JavaScript Function (language.js)
Added `applyThemeColors()` function to the `harvBranding` namespace:

```javascript
const applyThemeColors = (colors) => {
	const root = document.documentElement;
	if (colors.text) root.style.setProperty('--theme-text', colors.text);
	if (colors.panel) root.style.setProperty('--theme-panel', colors.panel);
	if (colors.companyName) root.style.setProperty('--theme-company-name', colors.companyName);
	if (colors.inputBorder) root.style.setProperty('--theme-input-border', colors.inputBorder);
	if (colors.inputBackground) root.style.setProperty('--theme-input-background', colors.inputBackground);
	if (colors.inputText) root.style.setProperty('--theme-input-text', colors.inputText);
	if (colors.accent) root.style.setProperty('--theme-accent', colors.accent);
	if (colors.buttonBackground) root.style.setProperty('--theme-button-background', colors.buttonBackground);
	if (colors.buttonText) root.style.setProperty('--theme-button-text', colors.buttonText);
	if (colors.focus) root.style.setProperty('--theme-focus', colors.focus);
	if (colors.loadingTrack) root.style.setProperty('--theme-loading-track', colors.loadingTrack);
	if (colors.selectionBackground) root.style.setProperty('--theme-selection-background', colors.selectionBackground);
};
```

This function dynamically sets all 12 theme CSS custom properties on the document root element.

### 2. Blazor Component Changes (Settings.razor)

#### On Load (LoadAsync)
After fetching settings from the API, the component now immediately applies the theme colors:

```csharp
await JS.InvokeVoidAsync("harvBranding.applyThemeColors", new
{
	text = settings.ThemeText,
	panel = settings.ThemePanel,
	companyName = settings.ThemeCompanyName,
	inputBorder = settings.ThemeInputBorder,
	inputBackground = settings.ThemeInputBackground,
	inputText = settings.ThemeInputText,
	accent = settings.ThemeAccent,
	buttonBackground = settings.ThemeButtonBackground,
	buttonText = settings.ThemeButtonText,
	focus = settings.ThemeFocus,
	loadingTrack = settings.ThemeLoadingTrack,
	selectionBackground = settings.ThemeSelectionBackground
});
```

#### On Save (SaveAsync)
After successfully updating settings via API, the component applies the new theme colors:

```csharp
await JS.InvokeVoidAsync("harvBranding.applyThemeColors", new
{
	text = settings.ThemeText,
	panel = settings.ThemePanel,
	companyName = settings.ThemeCompanyName,
	// ... all 12 colors
});
```

### 3. How It Works

The flow is now:

1. **User navigates to Settings**
   - `LoadAsync()` fetches settings from API
   - `applyThemeColors()` JS function is called with all theme colors
   - CSS custom properties are updated immediately
   - Settings form displays with current colors in pickers

2. **User modifies a color**
   - User clicks color picker
   - Selects new color
   - Color value updates in the form field

3. **User clicks Save**
   - Form is validated
   - Settings sent to API
   - API persists to database
   - Response includes saved settings
   - `applyThemeColors()` JS function is called with new colors
   - CSS custom properties are updated immediately
   - All elements using those properties instantly update
   - "Saved" message displays

### 4. CSS Integration

The existing CSS was already set up to use CSS custom properties:

```css
body {
	color: var(--theme-text, #fff);
	background: var(--theme-panel, rgba(0, 20, 45, 0.82));
}

input, textarea {
	border: 1px solid var(--theme-input-border, #9db8d3);
	background: var(--theme-input-background, #fff);
	color: var(--theme-input-text, #102a43);
}

.app-button-login {
	background: var(--theme-button-background, #075c92);
	color: var(--theme-button-text, #fff);
}
```

By updating the CSS custom properties, all elements automatically reflect the changes.

### 5. Fallback Behavior

- If the JavaScript function doesn't run, the browser defaults to the CSS fallback values from theme.css
- If a color property is null/empty, the JavaScript only sets properties that have values
- The API always provides defaults, so no color should be empty

## Files Modified

1. **src/Harv.Edc.Clients.Blazor/wwwroot/language.js**
   - Added `applyThemeColors()` function to `harvBranding` namespace

2. **src/Harv.Edc.Clients.Blazor/Pages/Settings.razor**
   - Modified `LoadAsync()` to call `applyThemeColors()` after loading
   - Modified `SaveAsync()` to call `applyThemeColors()` after saving

## Testing the Feature

1. Navigate to Administration > Settings
2. Scroll to "Theme Settings" section
3. Click on a color picker (e.g., "Text color")
4. Select a new color (e.g., red)
5. Click "Save" / "Opslaan"
6. Observe: Theme colors change immediately across the entire page
7. No page refresh needed
8. Colors persist on page reload (from database)

## Performance Considerations

- The JavaScript function is very lightweight (12 property assignments)
- CSS custom properties are natively supported and efficiently updated
- No repaints or reflows are caused by updating custom properties
- DOM updates are minimal - only CSS properties are changed

## Browser Compatibility

- CSS custom properties supported in all modern browsers
- JavaScript uses standard DOM APIs (supported everywhere)
- Fallback values in CSS ensure graceful degradation

## Future Enhancements

Potential improvements:
1. Add CSS transitions to fade colors when changed
2. Add color preview before saving
3. Add "Reset to defaults" button
4. Add theme preset options
5. Store theme in localStorage for instant application on next visit
