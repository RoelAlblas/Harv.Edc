# Debug Steps - Theme Colors Not Fully Applying

## What was fixed:
1. ✅ Converted all 12 theme colors from rgba to hex format
2. ✅ Updated defaults in ThemeDefaults.cs (Application and Blazor)
3. ✅ Updated theme.css to use hex colors
4. ✅ Created and applied database migration to convert rgba→hex

## Why it might still not be working:

### 1. API Process Still Running Old Code
The API (.NET process) needs to be fully restarted to load new code.

**Action**: 
- Stop the Visual Studio debugging session (Shift+F5)
- Clear browser cache (Ctrl+Shift+Delete) or hard refresh (Ctrl+Shift+R)
- Restart Visual Studio and debugging
- Reload the Settings page in browser

### 2. Browser CSS Caching
Old CSS with rgba values might be cached.

**Action**:
- Press Ctrl+Shift+R (hard refresh) in browser
- Or clear browser cache entirely

### 3. Database Migration Didn't Apply
The migration converted rgba values, but need to verify it ran.

**Action**:
- In Visual Studio, open Package Manager Console
- Run: `Update-Database` 
- Or from cmd: `dotnet ef database update -p src/Harv.Edc.Infrastructure -c EdcDbContext`

### 4. Check Browser Console for Errors
Open DevTools (F12) and check Console tab for:
- JavaScript errors in applyThemeColors()
- Failed API calls

**Action**:
- Press F12 in browser
- Go to Console tab
- Look for red error messages
- Check Network tab to see what /api/settings returns

### 5. Verify Database Values Changed
Check if the database update actually changed the stored values.

**Action**:
- SQL Server Object Explorer in VS
- Right-click HarvEdc database → New Query
- Run: `SELECT * FROM Settings WHERE [Key] LIKE 'Theme%'`
- Verify values are hex (e.g., #001429) not rgba

## Expected Result:
When Settings page loads:
- All 12 color pickers should show color swatches (not empty)
- When you change a color and click "Save/Opslaan", the page colors should change immediately
- All 12 CSS custom properties should be updated: --theme-text, --theme-panel, etc.

## If still broken after trying above:
Please share:
1. Browser DevTools Network tab screenshot (what /api/settings returns)
2. Browser DevTools Console screenshot (any errors)
3. SQL query results showing current theme color values in database
4. Which specific colors ARE working vs NOT working
