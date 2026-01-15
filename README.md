# Personal Task Manager - Windows Resource Manager

A powerful desktop application for Windows 11 that enables fine-grained control over system resources by managing processes and services. Create profiles to quickly optimize your system for different use cases like gaming, work, or performance testing.

## Features

### Core Functionality
- **Process Management**: View all running processes with detailed information (PID, memory usage, description, file path)
- **Service Management**: View and control all Windows services with status and startup type information
- **Process Tree Termination**: Kill processes along with all child processes
- **Service Control**: Stop, start, and modify service startup types (Automatic/Manual/Disabled)
- **Bidirectional Linking**: Automatically select related processes when selecting services, and vice versa

### Profile System
- **Save Profiles**: Create named profiles for different scenarios (Gaming, Work, Performance, etc.)
- **Quick Apply**: Instantly select all processes/services from a saved profile
- **Smart Restoration**: Restore stopped services to their original state with preserved startup types
- **Temporary Profiles**: Automatically tracks what was stopped for easy restoration without saving a profile

### Safety Features
- **Critical Component Detection**: Warns when attempting to stop critical system processes or services
- **Confirmation Dialogs**: Optional confirmation before stopping processes/services
- **Undo Functionality**: Rollback the last stop action to restore processes and services
- **Admin Privilege Checking**: Validates administrator rights before allowing dangerous operations

### Search & Filter
- **Real-time Search**: Filter processes and services by name, description, PID, or path
- **Dynamic Counts**: Shows total and filtered counts for easy tracking
- **Context Menu**: Right-click processes to open file location or search online for information

### Customization
- **Settings Window**: Comprehensive configuration for all application behavior
- **Auto-Refresh**: Optional automatic refresh of process/service lists at configurable intervals
- **Search Engine Selection**: Choose between Google, Bing, or DuckDuckGo for online searches
- **Window Position Memory**: Automatically saves and restores window size/position
- **System Process Toggle**: Show or hide system processes for cleaner views

## Tech Stack

- **.NET 8**: Modern, high-performance framework
- **WPF (Windows Presentation Foundation)**: Rich desktop UI with XAML
- **MVVM Pattern**: Clean separation using CommunityToolkit.Mvvm
- **System.Diagnostics**: Process enumeration and termination
- **System.ServiceProcess**: Service control and management
- **System.Management (WMI)**: Advanced service configuration and process information
- **JSON Serialization**: Profile and settings persistence

## Requirements

- **Operating System**: Windows 11 (or Windows 10 with compatible APIs)
- **Administrator Privileges**: Required for process/service management
- **.NET 8 Runtime**: Included in self-contained builds

## Installation

### From Source
1. Clone the repository
2. Open `PersonalTaskManager.sln` in Visual Studio 2022 or later
3. Build the solution (Ctrl+Shift+B)
4. Run `PersonalTaskManager.UI` project

### Building Executable
```bash
dotnet publish PersonalTaskManager.UI -c Release -r win-x64 --self-contained
```

The executable will be in `PersonalTaskManager.UI\bin\Release\net8.0-windows\win-x64\publish\`

## Usage

### First Launch
1. **Run as Administrator**: Right-click the executable and select "Run as administrator"
2. The application will display a warning if not running with admin privileges
3. The main window shows processes on the left and services on the right

### Creating a Profile
1. Select processes and services you want to include by checking their checkboxes
2. Click **Save Profile** and enter a descriptive name (e.g., "Gaming Mode")
3. The profile is saved and available in the dropdown

### Applying a Profile
1. Select a profile from the dropdown
2. Click **Apply Profile** to automatically select all items from that profile
3. Click **Stop Selected** to terminate the selected processes and stop services

### Restoring Services
1. Click **Restore Services** to restart all services from the selected profile
2. If no profile is selected, it will restore the last stopped items
3. Services are restored with their original startup types and running states

### Using Undo
1. After stopping processes/services, click **Undo Last Action**
2. Services will be restarted, and the application will attempt to restart processes
3. Note: Process restart may fail if the process requires specific arguments or context

### Searching
1. Use the search boxes above process/service lists
2. Search filters by name, description, PID (processes), or path (processes)
3. The count shows "X total (Y shown)" to indicate active filtering

### Context Menu Actions (Processes)
- **Open File Location**: Opens Windows Explorer and selects the process executable
- **Search Online**: Opens your default browser with a search for the process name

### Configuring Settings
1. Click the **⚙️ Settings** button in the toolbar
2. Configure refresh behavior, safety warnings, search engine, and display options
3. Click **Save** to apply changes immediately

## Project Structure

```
PersonalTaskManager/
├── PersonalTaskManager.Core/          # Business logic and domain models
│   ├── Models/                        # Data models (ProcessInfo, ServiceInfo, Profile, AppSettings)
│   ├── Services/                      # Core services (ProcessManager, ServiceManager, etc.)
│   └── Utilities/                     # Helper utilities (AdminHelper)
├── PersonalTaskManager.UI/            # WPF user interface
│   ├── Views/                         # XAML windows (MainWindow, SettingsWindow, etc.)
│   ├── ViewModels/                    # MVVM view models
│   └── Converters/                    # Value converters for data binding
└── PersonalTaskManager.Data/          # Data persistence layer
    └── Repositories/                  # JSON-based storage (ProfileRepository, SettingsRepository)
```

## Data Storage

All data is stored in the Windows user's AppData folder:
- **Profiles**: `%APPDATA%\PersonalTaskManager\Profiles\` (one JSON file per profile)
- **Settings**: `%APPDATA%\PersonalTaskManager\settings.json`

## Important Notes

### Administrator Privileges
This application **MUST** run as administrator to:
- Terminate certain processes (especially system processes)
- Stop and start Windows services
- Modify service startup types

### Critical System Components
The application maintains blacklists of critical processes and services:
- **Protected Processes**: explorer.exe, winlogon.exe, csrss.exe, services.exe, svchost.exe, etc.
- **Protected Services**: EventLog, RpcSs, DHCP, Dnscache, etc.

Attempting to stop these will trigger warnings (if enabled in settings).

### Process Restoration Limitations
- Services can be reliably restored with original startup types and running states
- Process restoration is best-effort and may fail if:
  - The process requires specific command-line arguments
  - The process needs elevated privileges
  - The process depends on specific runtime context

### Service Dependencies
When stopping services, Windows will automatically warn about dependent services. The application relays these warnings to the user.

## Safety Recommendations

1. **Always test profiles before relying on them**: Verify that your system remains stable after applying a profile
2. **Keep critical warnings enabled**: Don't disable safety warnings unless you're confident in your selections
3. **Use profiles for repeatability**: Save profiles instead of manually selecting each time
4. **Test restoration**: After creating a profile, test the restore functionality to ensure services come back correctly

## Known Limitations

- Process name ambiguity: Multiple instances of the same process (e.g., chrome.exe) are matched by path when applying profiles
- Some protected services cannot be stopped even with admin privileges (Windows enforces this)
- Process restart relies on saved executable paths and may not restore the exact state
- System processes may not have accessible file paths due to security restrictions

## Future Enhancement Ideas

- Import/export profiles to share with other users
- Schedule profile application at specific times
- CPU usage monitoring and display
- Process priority adjustment
- Service dependency visualization
- Dark mode theme
- Multi-language support

## License

This project is licensed under the MIT License - see the [LICENSE](LICENSE) file for details.

## Support

For issues or questions, please refer to the CLAUDE.md file for technical implementation details.

---

**Warning**: This application can stop critical system processes and services. Always ensure you understand what you're stopping, and keep system restore points available as a safety net.
