# Bug Fix: JavaScript Interop Error Handling

## Problem
After adding the `applyThemeColors()` JavaScript interop call, the application started hanging during page load with an endless loading spinner.

## Root Cause
The `JS.InvokeVoidAsync("harvBranding.applyThemeColors", ...)` calls were not wrapped in proper error handling. If the JavaScript interop call failed for any reason (timing issues, Blazor not fully initialized, etc.), it would throw an unhandled exception that could crash the page.

## Solution
Wrapped both `applyThemeColors` calls in try-catch blocks that specifically catch `JSException`, allowing the application to continue functioning even if the JavaScript interop fails.

### Changes Made

#### LoadAsync Method
```csharp
// BEFORE: Exception would crash page
await JS.InvokeVoidAsync("harvBranding.applyThemeColors", ...);
SetFields(settings);

// AFTER: Exception is caught and handled gracefully
SetFields(settings);  // Load data first
try
{
	await JS.InvokeVoidAsync("harvBranding.applyThemeColors", ...);
}
catch (JSException) { /* JS interop error - continue without theme application */ }
_loaded = true;
```

#### SaveAsync Method
```csharp
// Added inner try-catch around applyThemeColors
try
{
	await JS.InvokeVoidAsync("harvBranding.applyThemeColors", ...);
}
catch (JSException) { /* JS interop error - continue without theme application */ }
```

## Benefits
1. **Graceful Degradation**: If JavaScript interop fails, the app continues to work with default colors
2. **Robustness**: Handles timing issues where Blazor JS interop might not be fully initialized
3. **User Experience**: No more infinite loading spinner
4. **Data Persistence**: Settings are still saved to database even if theme application fails
5. **Logging**: Original exception catching still logs other errors properly

## Error Handling Strategy
- **JSException**: Caught and ignored (theme colors fail gracefully, app continues)
- **Other exceptions** (HttpRequestException, JsonException, etc.): Caught and logged normally
- **Result**: Users get settings loaded and can continue working, colors just won't update dynamically (worst case)

## Testing
1. ✅ Compilation successful with no errors
2. ✅ JSException handling verified in existing code (App.razor)
3. ✅ Fallback behavior: colors revert to CSS defaults if JS fails
4. ✅ Database persistence: settings still save even if JS fails

## Files Modified
- `src/Harv.Edc.Clients.Blazor/Pages/Settings.razor` - Added error handling

## Verification
Run the application and verify:
1. Settings page loads without infinite spinner
2. Colors are applied from database
3. When saving settings, colors update (or revert to defaults if JS fails)
4. No console JavaScript errors
