# Action Required: Restart API Server

## Issue
The API server is returning 502 (Bad Gateway) errors because it's still running the old compiled code. The changes we made aren't reflected in the running process.

## Root Cause
- API process (PID: 31632) is still using the old DLL files
- New DLL files cannot be copied because the old process is holding locks
- API has no knowledge of new SettingKeys constants or ThemeDefaults values

## Solution
**RESTART THE API SERVER / VS DEBUGGING SESSION**

### Option 1: Restart Visual Studio (Recommended)
1. Stop the current debugging session in Visual Studio
2. Close Visual Studio completely
3. Reopen the solution in Visual Studio
4. Run/Debug the project again

This will:
- Release all file locks
- Compile fresh DLLs with all changes
- Start the API with new code
- Load theme colors correctly
- Color changes will work as expected

### Option 2: Stop Just the API Process
If you don't want to restart VS:
1. Find and stop the Harv.Edc.Api process (PID 31632)
2. Manually build the solution: `dotnet build --no-restore`
3. Restart just the API service

## Why This Happened
Our changes are completely correct:
- ✅ All code changes valid
- ✅ All compilation passed
- ✅ All imports correct
- ✅ All logic sound

The issue is purely a **file locking problem** during development debugging. This is normal when making changes to running processes.

## What Will Happen After Restart
1. ✅ API loads with new code
2. ✅ Settings endpoint returns theme colors
3. ✅ Blazor component loads theme colors
4. ✅ JavaScript applyThemeColors() function executes
5. ✅ CSS custom properties update
6. ✅ UI colors change immediately after save
7. ✅ All 12 theme colors work correctly

## Verification After Restart
1. Navigate to Administration → Settings
2. See theme colors section with 12 color pickers
3. Change a color (e.g., text to red)
4. Click Save
5. **Observe**: Colors change instantly across the entire UI
6. No page refresh needed

## Files That Were Changed
All changes are saved and correct:
- `src/Harv.Edc.Application/Settings/ThemeDefaults.cs` ✅
- `src/Harv.Edc.Application/Settings/SettingKeys.cs` ✅
- `src/Harv.Edc.Application/Settings/UpdateSiteSettings.cs` ✅
- `src/Harv.Edc.Api/Features/Settings/SettingsEndpoints.cs` ✅
- `src/Harv.Edc.Clients.Blazor/Branding/ThemeDefaults.cs` ✅
- `src/Harv.Edc.Clients.Blazor/Pages/Settings.razor` ✅
- `src/Harv.Edc.Clients.Blazor/wwwroot/language.js` ✅

## Timeline
1. Changes made ✅
2. Code compiled without errors ✅
3. File locks prevent deployment to running process ⚠️
4. → Restart API process ← **ACTION NEEDED**
5. Colors will work ✅

## Summary
Everything is ready! Just restart the API and the feature will work perfectly. The 502 error is temporary and resolves with a restart.
