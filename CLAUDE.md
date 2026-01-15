# CLAUDE.md - Technical Implementation Guide

This document provides comprehensive technical details for Claude AI to understand and continue development on the Personal Task Manager application.

## Project Overview

**Type**: Desktop Windows Application
**Framework**: .NET 8 with WPF
**Architecture**: MVVM Pattern with layered architecture
**Purpose**: System resource management through selective process/service termination with profile-based restoration

## Solution Structure

The solution consists of three projects:

### 1. PersonalTaskManager.Core
**Location**: `PersonalTaskManager.Core/`
**Type**: Class Library (.NET 8)
**Purpose**: Business logic, domain models, and core services

**Key Files**:
- `Models/ProcessInfo.cs` - Process data model with Id, Name, Path, Description, MemoryUsage, IsCritical
- `Models/ServiceInfo.cs` - Service data model with ServiceName, DisplayName, Status, StartType, Description, ProcessId
- `Models/Profile.cs` - Profile with ProfileProcess and ProfileService collections for save/restore
- `Models/AppSettings.cs` - Application settings with SearchEngine enum
- `Services/ProcessManager.cs` - Process enumeration and termination using System.Diagnostics.Process
- `Services/ServiceManager.cs` - Service control using ServiceController and WMI
- `Services/SafetyChecker.cs` - Critical component detection with hardcoded blacklists
- `Services/UndoManager.cs` - Last action tracking and rollback functionality
- `Services/ProfileManager.cs` - Profile application logic and matching algorithms
- `Utilities/AdminHelper.cs` - UAC/administrator privilege detection

### 2. PersonalTaskManager.Data
**Location**: `PersonalTaskManager.Data/`
**Type**: Class Library (.NET 8)
**Purpose**: Data persistence and storage

**Key Files**:
- `Repositories/ProfileRepository.cs` - JSON-based profile storage in %APPDATA%/PersonalTaskManager/Profiles/
- `Repositories/SettingsRepository.cs` - JSON-based settings storage in %APPDATA%/PersonalTaskManager/settings.json

### 3. PersonalTaskManager.UI
**Location**: `PersonalTaskManager.UI/`
**Type**: WPF Application (.NET 8 Windows)
**Purpose**: User interface layer

**Key Files**:
- `MainWindow.xaml` - Main application window with split-panel layout
- `MainWindow.xaml.cs` - Main window code-behind (671 lines)
- `SettingsWindow.xaml` - Settings dialog with grouped configuration options
- `SettingsWindow.xaml.cs` - Settings window code-behind with validation
- `SaveProfileDialog.xaml` - Simple dialog for profile name input
- `ViewModels/ProcessViewModel.cs` - ObservableObject wrapper for ProcessInfo with IsSelected property
- `ViewModels/ServiceViewModel.cs` - ObservableObject wrapper for ServiceInfo with IsSelected property
- `Converters/BoolToColorConverter.cs` - Converts boolean to color for critical indicator
- `app.manifest` - Contains UAC requireAdministrator elevation

## Key Technical Implementations

### 1. Process Management (ProcessManager.cs)

**GetAllProcesses() Implementation**:
- Uses `Process.GetProcesses()` to enumerate all processes
- Enriches with `FileVersionInfo.GetVersionInfo()` for descriptions
- Handles AccessDenied exceptions for protected processes
- Returns `List<ProcessInfo>` with all available information

**KillProcess() Implementation**:
```csharp
Process.GetProcessById(processId)?.Kill(entireProcessTree: true)
```
- Uses .NET 5+ feature to kill entire process tree
- Prevents orphaned child processes

**RestartProcess() Implementation**:
- Uses saved process path from ProcessInfo
- Attempts `Process.Start(path)` for simple restart
- Limited by lack of command-line arguments and context

### 2. Service Management (ServiceManager.cs)

**GetAllServices() Implementation**:
- Uses `ServiceController.GetServices()` to enumerate
- Calls `GetServiceWmiInfo()` to enrich with WMI data
- Retrieves Description and ProcessId via WMI queries

**WMI Integration**:
```csharp
ManagementObjectSearcher searcher = new ManagementObjectSearcher(
    $"SELECT Description, ProcessId FROM Win32_Service WHERE Name = '{serviceName}'");
```
- Query: `SELECT Description, ProcessId FROM Win32_Service WHERE Name = '{serviceName}'`
- Provides additional metadata not available through ServiceController

**ChangeServiceStartMode() Implementation**:
```csharp
ManagementObject service = new ManagementObject($"Win32_Service.Name='{serviceName}'");
service.InvokeMethod("ChangeStartMode", new object[] { startMode });
```
- Uses WMI `ChangeStartMode` method
- Accepts: "Automatic", "Manual", "Disabled"
- Requires admin privileges

**Important Note**: There's a type ambiguity with ServiceStartMode:
- `System.ServiceProcess.ServiceStartMode` (enum from ServiceController)
- `PersonalTaskManager.Core.Models.ServiceStartMode` (our enum)
- Always use `Models.ServiceStartMode` explicitly in ServiceManager.cs

### 3. Bidirectional Process-Service Linking (MainWindow.xaml.cs)

**Challenge**: Prevent infinite loops when selecting linked items

**Solution**: `_isUpdatingLinkedSelections` flag

**ProcessViewModel_PropertyChanged** (lines 459-484):
```csharp
if (e.PropertyName == nameof(ProcessViewModel.IsSelected) && !_isUpdatingLinkedSelections)
{
    _isUpdatingLinkedSelections = true;
    try
    {
        // Find all services running in this process
        var relatedServices = _services.Where(s => s.ProcessId == processVm.Id && s.ProcessId != 0).ToList();
        foreach (var service in relatedServices)
        {
            service.IsSelected = processVm.IsSelected;
        }
    }
    finally
    {
        _isUpdatingLinkedSelections = false;
    }
}
```

**ServiceViewModel_PropertyChanged** (lines 486-528):
- When service selected: Select host process
- When service deselected: Only deselect process if no other services in that process are selected
- This prevents premature process deselection

### 4. Search/Filter Implementation (MainWindow.xaml.cs)

**Pattern**: Maintain two collections
- `_allProcesses` / `_allServices` - Complete dataset loaded once
- `_processes` / `_services` - Observable collections bound to DataGrid

**FilterProcesses()** (lines 627-648):
```csharp
var filteredProcesses = string.IsNullOrWhiteSpace(searchText)
    ? _allProcesses
    : _allProcesses.Where(p =>
        p.Name.ToLower().Contains(searchText) ||
        (p.Description?.ToLower().Contains(searchText) ?? false) ||
        p.Id.ToString().Contains(searchText) ||
        (p.Path?.ToLower().Contains(searchText) ?? false)
    ).ToList();

_processes.Clear();
foreach (var process in filteredProcesses)
{
    _processes.Add(process);
}
```

**Performance**: No re-querying, just in-memory LINQ filtering

### 5. Profile System (ProfileManager.cs)

**CreateProfile()**:
- Takes current selections and creates Profile object
- Stores original service StartType and Status for restoration
- Stores process path for restart attempts

**ApplyProfile()**:
- Matches profile items to current processes/services
- Process matching: Checks both Name and Path (handles multiple chrome.exe instances)
- Service matching: Uses ServiceName (unique identifier)
- Returns lists of matched items for selection

**RestoreProfile()**:
- Restarts services using `ServiceManager.StartService()`
- Restores original startup type using `ServiceManager.ChangeServiceStartMode()`
- Attempts to restart processes (best-effort, may fail)
- Returns result with success count and error messages

### 6. Undo System (UndoManager.cs)

**RecordAction()**:
- Stores last killed processes and stopped services
- Saves full state for restoration

**PerformUndo()**:
- Restarts services with original states
- Attempts to restart processes from saved paths
- Clears undo history after execution

**ClearUndoHistory()**:
- Called on manual refresh to prevent stale undo data

### 7. Smart Restoration Logic (MainWindow.xaml.cs)

**RestoreServicesButton_Click()** (lines 285-322):
```csharp
Profile? profileToRestore = ProfileComboBox.SelectedItem as Profile;

// If no profile selected from combo box, try to use last stopped profile
if (profileToRestore == null)
{
    if (_lastStoppedProfile != null)
    {
        profileToRestore = _lastStoppedProfile;
    }
    else
    {
        // Show error message
        return;
    }
}
```

**_lastStoppedProfile** (line 27):
- Automatically created in `StopSelectedButton_Click()` (line 271-274)
- Enables restoration without explicit profile save
- Named: "Last Stopped (yyyy-MM-dd HH:mm:ss)"

### 8. Settings System

**AppSettings.cs** - All settings with defaults:
```csharp
public bool AutoRefreshEnabled { get; set; } = false;
public int AutoRefreshIntervalSeconds { get; set; } = 5;
public bool ShowCriticalWarnings { get; set; } = true;
public bool ConfirmBeforeStopping { get; set; } = true;
public bool RememberWindowPosition { get; set; } = true;
public double WindowWidth { get; set; } = 1200;
public double WindowHeight { get; set; } = 700;
public double WindowLeft { get; set; } = 100;
public double WindowTop { get; set; } = 100;
public SearchEngine DefaultSearchEngine { get; set; } = SearchEngine.Google;
public bool ShowSystemProcesses { get; set; } = true;
```

**ApplySettings()** (MainWindow.xaml.cs lines 672-690):
- Restores window position/size if RememberWindowPosition is true
- Calls `SetupAutoRefresh()` to configure timer

**SetupAutoRefresh()** (lines 692-706):
- Stops existing timer if any
- Creates new `DispatcherTimer` if auto-refresh enabled
- Timer calls `LoadProcessesAndServices()` at configured interval

**SettingsButton_Click()** (lines 708-717):
- Opens SettingsWindow as modal dialog
- Saves settings on OK
- Calls `ApplySettings()` to apply changes immediately

**SearchOnline_Click()** (lines 580-623):
- Uses switch expression to select search URL based on `_settings.DefaultSearchEngine`
- Supports Google, Bing, DuckDuckGo

**StopSelectedButton_Click()** (lines 207-283):
- Checks `_settings.ConfirmBeforeStopping` before showing confirmation dialog
- Checks `_settings.ShowCriticalWarnings` before showing critical warnings

**MainWindow_Closing()** (lines 61-74):
- Saves window dimensions if `RememberWindowPosition` is true
- Stops auto-refresh timer

### 9. Safety System (SafetyChecker.cs)

**Critical Process Blacklist**:
```csharp
"explorer", "winlogon", "csrss", "smss", "services", "lsass", "wininit",
"dwm", "svchost", "conhost", "system", "registry", "systemsettings"
```

**Critical Service Blacklist**:
```csharp
"EventLog", "RpcSs", "DHCP", "Dnscache", "EventSystem", "PlugPlay",
"Power", "ProfSvc", "Schedule", "SENS", "ShellHWDetection", "Themes",
"UserManager", "Winmgmt", "WSearch", "wuauserv", "BFE", "MpsSvc"
```

**MarkCriticalProcesses/Services()**:
- Sets `IsCritical = true` on matching items

**ShouldWarnUser()**:
- Returns true if any selected item is critical

**GetCriticalWarnings()**:
- Generates formatted warning messages for display

## Important Patterns and Conventions

### 1. MVVM Pattern
- ViewModels inherit from `ObservableObject` (CommunityToolkit.Mvvm)
- Use `[ObservableProperty]` attribute for automatic INotifyPropertyChanged
- ViewModels wrap domain models (ProcessInfo, ServiceInfo)
- Code-behind handles UI logic, not business logic

### 2. Error Handling
- Try-catch blocks in all service operations
- User-friendly MessageBox for errors
- Graceful degradation (e.g., process description may be null)

### 3. Threading
- WPF runs on UI thread
- `DispatcherTimer` for auto-refresh (UI-thread safe)
- No background threads needed (operations are fast enough)

### 4. Data Binding
- ObservableCollection for dynamic UI updates
- `UpdateSourceTrigger=PropertyChanged` for checkboxes
- IsReadOnly on individual columns, not entire DataGrid

### 5. File I/O
- JSON serialization with `System.Text.Json`
- `WriteIndented = true` for human-readable files
- Error handling with Debug.WriteLine for diagnostics

## Build Warnings (Expected and Safe)

The solution produces CA1416 warnings:
```
warning CA1416: This call site is reachable on all platforms. 'WindowsIdentity.GetCurrent()' is only supported on: 'windows'.
```

**Why**: Code uses Windows-only APIs (Process, ServiceController, WMI, WindowsIdentity)
**Safe to Ignore**: Application targets Windows only (net8.0-windows in .csproj)
**Resolution**: Not needed, warnings are informational only

## Data Flow Examples

### Stopping Processes/Services Flow:
1. User checks checkboxes in UI
2. `ProcessViewModel.IsSelected` / `ServiceViewModel.IsSelected` updated
3. PropertyChanged events trigger bidirectional linking logic
4. User clicks "Stop Selected"
5. `StopSelectedButton_Click()` retrieves selected items
6. Shows confirmation dialog (if enabled)
7. Shows critical warnings (if enabled and critical items selected)
8. Calls `ProcessManager.KillProcess()` for each process
9. Calls `ServiceManager.StopService()` for each service
10. Records action in `UndoManager`
11. Creates `_lastStoppedProfile` for restoration
12. Calls `LoadProcessesAndServices()` to refresh UI

### Profile Save Flow:
1. User selects items and clicks "Save Profile"
2. `SaveProfileButton_Click()` opens `SaveProfileDialog`
3. User enters profile name
4. `ProfileManager.CreateProfile()` creates Profile object
5. `ProfileRepository.SaveProfile()` serializes to JSON
6. JSON written to `%APPDATA%\PersonalTaskManager\Profiles\{name}.json`
7. `LoadProfiles()` refreshes dropdown

### Profile Apply Flow:
1. User selects profile from dropdown
2. Clicks "Apply Profile"
3. `ApplyProfileButton_Click()` calls `ProfileManager.ApplyProfile()`
4. ProfileManager matches profile items to current processes/services
5. Sets `IsSelected = true` on matched ViewModels
6. UI updates via data binding
7. User can click "Stop Selected" to execute

## Key File Locations

**Code Files**:
- Main window: `PersonalTaskManager.UI\MainWindow.xaml.cs` (671 lines)
- Process manager: `PersonalTaskManager.Core\Services\ProcessManager.cs` (114 lines)
- Service manager: `PersonalTaskManager.Core\Services\ServiceManager.cs` (188 lines)
- Settings repository: `PersonalTaskManager.Data\Repositories\SettingsRepository.cs` (64 lines)

**XAML Files**:
- Main UI: `PersonalTaskManager.UI\MainWindow.xaml` (282 lines)
- Settings UI: `PersonalTaskManager.UI\SettingsWindow.xaml` (114 lines)

**Data Storage**:
- Profiles: `%APPDATA%\PersonalTaskManager\Profiles\*.json`
- Settings: `%APPDATA%\PersonalTaskManager\settings.json`

## Extension Points

### Adding New Settings:
1. Add property to `AppSettings.cs`
2. Add UI control in `SettingsWindow.xaml`
3. Add binding in `SettingsWindow.xaml.cs` `LoadSettings()`
4. Add save logic in `SettingsWindow.xaml.cs` `SaveButton_Click()`
5. Apply setting in `MainWindow.xaml.cs` `ApplySettings()` or relevant method

### Adding New Columns to DataGrid:
1. Add property to `ProcessInfo.cs` or `ServiceInfo.cs`
2. Expose property in ViewModel
3. Add `DataGridTextColumn` or `DataGridTemplateColumn` in XAML
4. Set `IsReadOnly="True"` if not editable

### Adding Context Menu Items:
1. Add `MenuItem` to `DataGrid.ContextMenu` in XAML
2. Add `Click` event handler in MainWindow.xaml.cs
3. Get selected item using `ProcessesDataGrid.SelectedItem`

### Adding New Profile Features:
1. Add data to `ProfileProcess` or `ProfileService` classes
2. Update `ProfileManager.CreateProfile()` to capture new data
3. Update `ProfileManager.ApplyProfile()` to use new data
4. Update `ProfileManager.RestoreProfile()` if restoration logic needed

## Known Issues and Limitations

1. **Process Name Ambiguity**: Multiple instances of same process (e.g., chrome.exe) - Resolved by matching both Name and Path in ApplyProfile()

2. **Process Restart Limitations**: Processes may not restart correctly due to:
   - Missing command-line arguments
   - Required elevated privileges
   - Runtime context dependencies
   - Solution: Best-effort restart, services are reliable

3. **Service Dependencies**: Windows handles this automatically with warnings

4. **Protected Resources**: Some system processes/services cannot be accessed even with admin privileges

5. **WMI Performance**: WMI queries can be slow for large service lists - Cached during single `GetAllServices()` call

6. **Search Performance**: Real-time filtering works well up to ~1000 items

## Development Guidelines

### When Adding Features:
1. Update `AppSettings.cs` if configuration needed
2. Update `SettingsWindow.xaml` if user control needed
3. Apply settings in `ApplySettings()` method
4. Update XAML for UI changes
5. Follow MVVM pattern - no business logic in code-behind
6. Handle exceptions gracefully with user feedback
7. Test with administrator privileges

### When Fixing Bugs:
1. Check admin privilege requirements
2. Verify WMI query syntax if service-related
3. Check `_isUpdatingLinkedSelections` flag if selection issues
4. Review PropertyChanged event handlers for infinite loops
5. Test profile save/load/restore cycle

### Code Style:
- Use explicit types, not `var` (when type isn't obvious)
- Descriptive variable names (selectedProcesses, not sp)
- Comments for complex logic only
- MessageBox for user feedback
- Debug.WriteLine for diagnostics

## Testing Checklist

When making changes, test:
1. ✓ Process selection and deselection
2. ✓ Service selection and deselection
3. ✓ Bidirectional linking (process ↔ services)
4. ✓ Search/filter functionality
5. ✓ Profile save/load/delete
6. ✓ Stop selected (processes + services)
7. ✓ Restore services (with and without profile)
8. ✓ Undo functionality
9. ✓ Settings save/load
10. ✓ Auto-refresh timer
11. ✓ Window position memory
12. ✓ Search engine selection
13. ✓ Context menu (open location, search online)
14. ✓ Critical warnings
15. ✓ Confirmation dialogs

## Dependencies

**NuGet Packages**:
- CommunityToolkit.Mvvm (8.2.2) - MVVM helpers
- System.Management (8.0.0) - WMI access

**Framework Dependencies**:
- System.Diagnostics - Process management
- System.ServiceProcess - Service control
- System.Text.Json - JSON serialization
- System.Security.Principal - Admin checking
- System.Windows.Threading - DispatcherTimer

## Build and Run

```bash
# Restore dependencies
dotnet restore PersonalTaskManager.sln

# Build solution
dotnet build PersonalTaskManager.sln

# Run (must be as administrator)
dotnet run --project PersonalTaskManager.UI
```

**Important**: Must run as administrator for full functionality.

## Future Development Considerations

### High Priority:
- Implement `ShowSystemProcesses` filtering (setting exists but not applied)
- Add process priority adjustment
- Add CPU usage monitoring
- Export/import profiles

### Medium Priority:
- Dark mode theme
- Process dependency visualization
- Scheduled profile application
- Multi-select operations (bulk actions)

### Low Priority:
- Multi-language support
- Custom critical process lists
- Performance metrics logging
- Integration with Windows Task Scheduler

## Contact and Collaboration

This codebase is fully documented. Future Claude sessions should:
1. Read this CLAUDE.md file first
2. Review README.md for user-facing features
3. Examine MainWindow.xaml.cs for UI logic (most complex file)
4. Check specific manager classes for domain logic
5. Test changes with administrator privileges

## Version History

**v1.0** (2026-01-08):
- Initial release
- Core process/service management
- Profile system
- Bidirectional linking
- Search/filter
- Settings window
- Undo functionality
- Context menu
- Safety checks

---

**Last Updated**: 2026-01-08
**Claude Session**: Initial development completed
**Status**: Feature-complete, production-ready
