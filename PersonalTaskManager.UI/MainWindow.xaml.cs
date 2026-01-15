using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using PersonalTaskManager.Core.Models;
using PersonalTaskManager.Core.Services;
using PersonalTaskManager.Core.Utilities;
using PersonalTaskManager.Data.Repositories;
using PersonalTaskManager.UI.ViewModels;

namespace PersonalTaskManager.UI;

public partial class MainWindow : Window
{
    private readonly ProcessManager _processManager;
    private readonly ServiceManager _serviceManager;
    private readonly SafetyChecker _safetyChecker;
    private readonly UndoManager _undoManager;
    private readonly ProfileManager _profileManager;
    private readonly ProfileRepository _profileRepository;
    private readonly SettingsRepository _settingsRepository;

    private ObservableCollection<ProcessViewModel> _processes = new();
    private ObservableCollection<ServiceViewModel> _services = new();
    private ObservableCollection<Profile> _profiles = new();
    private bool _isUpdatingLinkedSelections = false;
    private Profile? _lastStoppedProfile = null;

    private List<ProcessViewModel> _allProcesses = new();
    private List<ServiceViewModel> _allServices = new();

    private AppSettings _settings;
    private System.Windows.Threading.DispatcherTimer? _autoRefreshTimer;

    public MainWindow()
    {
        InitializeComponent();

        _processManager = new ProcessManager();
        _serviceManager = new ServiceManager();
        _safetyChecker = new SafetyChecker();
        _undoManager = new UndoManager(_serviceManager, _processManager);
        _profileManager = new ProfileManager(_serviceManager);
        _profileRepository = new ProfileRepository();
        _settingsRepository = new SettingsRepository();

        _settings = _settingsRepository.LoadSettings();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        ApplySettings();
        CheckAdminPrivileges();
        LoadProfiles();
        LoadProcessesAndServices();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_settings.RememberWindowPosition && WindowState == WindowState.Normal)
        {
            _settings.WindowWidth = Width;
            _settings.WindowHeight = Height;
            _settings.WindowLeft = Left;
            _settings.WindowTop = Top;
        }

        _settingsRepository.SaveSettings(_settings);

        _autoRefreshTimer?.Stop();
    }

    private void CheckAdminPrivileges()
    {
        bool isAdmin = AdminHelper.IsRunningAsAdministrator();
        AdminStatusTextBlock.Text = isAdmin ? "Admin: Yes" : "Admin: No";

        if (!isAdmin)
        {
            MessageBox.Show(
                "This application requires administrator privileges to manage processes and services.\n\n" +
                "Please run the application as administrator.",
                "Administrator Privileges Required",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void LoadProfiles()
    {
        _profiles.Clear();
        var profiles = _profileRepository.GetAllProfiles();

        foreach (var profile in profiles)
        {
            _profiles.Add(profile);
        }

        ProfileComboBox.ItemsSource = _profiles;
    }

    private void LoadProcessesAndServices()
    {
        SetStatus("Loading processes and services...");

        var processes = _processManager.GetAllProcesses();
        _safetyChecker.MarkCriticalProcesses(processes);

        var services = _serviceManager.GetAllServices();
        _safetyChecker.MarkCriticalServices(services);

        _processes.Clear();
        _allProcesses.Clear();
        foreach (var process in processes)
        {
            var processVm = new ProcessViewModel(process);
            processVm.PropertyChanged += ProcessViewModel_PropertyChanged;
            _processes.Add(processVm);
            _allProcesses.Add(processVm);
        }

        _services.Clear();
        _allServices.Clear();
        foreach (var service in services)
        {
            var serviceVm = new ServiceViewModel(service);
            serviceVm.PropertyChanged += ServiceViewModel_PropertyChanged;
            _services.Add(serviceVm);
            _allServices.Add(serviceVm);
        }

        ProcessesDataGrid.ItemsSource = _processes;
        ServicesDataGrid.ItemsSource = _services;

        ProcessCountTextBlock.Text = $"{_allProcesses.Count} processes ({_processes.Count} shown)";
        ServiceCountTextBlock.Text = $"{_allServices.Count} services ({_services.Count} shown)";

        UpdateSelectedCount();
        SetStatus("Ready");

        _undoManager.ClearUndoHistory();
        UpdateUndoButton();
    }

    private void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        LoadProcessesAndServices();
    }

    private void SelectAllProcessesCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        foreach (var process in _processes)
        {
            process.IsSelected = true;
        }
        UpdateSelectedCount();
    }

    private void SelectAllProcessesCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        foreach (var process in _processes)
        {
            process.IsSelected = false;
        }
        UpdateSelectedCount();
    }

    private void SelectAllServicesCheckBox_Checked(object sender, RoutedEventArgs e)
    {
        foreach (var service in _services)
        {
            service.IsSelected = true;
        }
        UpdateSelectedCount();
    }

    private void SelectAllServicesCheckBox_Unchecked(object sender, RoutedEventArgs e)
    {
        foreach (var service in _services)
        {
            service.IsSelected = false;
        }
        UpdateSelectedCount();
    }

    private void ProcessesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSelectedCount();
    }

    private void ServicesDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateSelectedCount();
    }

    private void UpdateSelectedCount()
    {
        int selectedProcesses = _processes.Count(p => p.IsSelected);
        int selectedServices = _services.Count(s => s.IsSelected);

        SelectedCountTextBlock.Text = $"Selected: {selectedProcesses} processes, {selectedServices} services";
    }

    private void StopSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        var selectedProcesses = _processes.Where(p => p.IsSelected).Select(p => p.ProcessInfo).ToList();
        var selectedServices = _services.Where(s => s.IsSelected).Select(s => s.ServiceInfo).ToList();

        if (!selectedProcesses.Any() && !selectedServices.Any())
        {
            MessageBox.Show("Please select at least one process or service to stop.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        // Confirmation dialog (if enabled in settings)
        if (_settings.ConfirmBeforeStopping)
        {
            var result = MessageBox.Show(
                $"Are you sure you want to stop {selectedProcesses.Count} process(es) and {selectedServices.Count} service(s)?",
                "Confirm Action",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }
        }

        // Critical warnings (if enabled in settings)
        if (_settings.ShowCriticalWarnings && _safetyChecker.ShouldWarnUser(selectedProcesses, selectedServices))
        {
            var warnings = _safetyChecker.GetCriticalWarnings(selectedProcesses, selectedServices);
            var warningMessage = string.Join("\n\n", warnings) + "\n\nDo you want to continue?";

            var result = MessageBox.Show(warningMessage, "Critical Components Warning", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result != MessageBoxResult.Yes)
            {
                return;
            }
        }

        SetStatus("Stopping selected processes and services...");

        var killedProcesses = new List<ProcessInfo>();
        var stoppedServices = new List<ServiceInfo>();

        foreach (var process in selectedProcesses)
        {
            if (_processManager.KillProcess(process.Id, killTree: true))
            {
                killedProcesses.Add(process);
            }
        }

        foreach (var service in selectedServices)
        {
            if (_serviceManager.StopService(service.ServiceName))
            {
                stoppedServices.Add(service);
            }
        }

        _undoManager.RecordAction(killedProcesses, stoppedServices);
        UpdateUndoButton();

        // Save what was stopped as a temporary profile for restoration
        _lastStoppedProfile = _profileManager.CreateProfile(
            $"Last Stopped ({DateTime.Now:yyyy-MM-dd HH:mm:ss})",
            killedProcesses,
            stoppedServices);

        MessageBox.Show(
            $"Stopped {killedProcesses.Count} process(es) and {stoppedServices.Count} service(s).",
            "Operation Complete",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        LoadProcessesAndServices();
    }

    private void RestoreServicesButton_Click(object sender, RoutedEventArgs e)
    {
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
                MessageBox.Show(
                    "No profile selected and no previous stop action found.\n\n" +
                    "Either select a profile from the dropdown or stop some processes/services first.",
                    "No Profile Available",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }
        }

        SetStatus("Restoring services from profile...");

        var result = _profileManager.RestoreProfile(profileToRestore);

        if (result.Success)
        {
            MessageBox.Show(result.Message, "Restore Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show($"Restore completed with errors:\n\n{result.Message}", "Restore Errors", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        LoadProcessesAndServices();
    }

    private void UndoButton_Click(object sender, RoutedEventArgs e)
    {
        SetStatus("Undoing last action...");

        var result = _undoManager.PerformUndo();

        if (result.Success)
        {
            MessageBox.Show(result.Message, "Undo Complete", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        else
        {
            MessageBox.Show($"Undo completed with errors:\n\n{result.Message}", "Undo Errors", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        UpdateUndoButton();
        LoadProcessesAndServices();
    }

    private void SaveProfileButton_Click(object sender, RoutedEventArgs e)
    {
        var selectedProcesses = _processes.Where(p => p.IsSelected).Select(p => p.ProcessInfo).ToList();
        var selectedServices = _services.Where(s => s.IsSelected).Select(s => s.ServiceInfo).ToList();

        if (!selectedProcesses.Any() && !selectedServices.Any())
        {
            MessageBox.Show("Please select at least one process or service to save in the profile.", "No Selection", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveProfileDialog();
        if (dialog.ShowDialog() == true)
        {
            var profileName = dialog.ProfileName;

            if (_profileRepository.ProfileExists(profileName))
            {
                var result = MessageBox.Show(
                    $"A profile named '{profileName}' already exists. Do you want to overwrite it?",
                    "Profile Exists",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                {
                    return;
                }
            }

            var profile = _profileManager.CreateProfile(profileName, selectedProcesses, selectedServices);

            if (_profileRepository.SaveProfile(profile))
            {
                MessageBox.Show($"Profile '{profileName}' saved successfully.", "Profile Saved", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadProfiles();
            }
            else
            {
                MessageBox.Show($"Failed to save profile '{profileName}'.", "Save Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void ApplyProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileComboBox.SelectedItem is not Profile selectedProfile)
        {
            MessageBox.Show("Please select a profile to apply.", "No Profile Selected", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = _profileManager.ApplyProfile(selectedProfile,
            _processes.Select(p => p.ProcessInfo).ToList(),
            _services.Select(s => s.ServiceInfo).ToList());

        foreach (var process in _processes)
        {
            process.IsSelected = result.ProcessesToStop.Any(p => p.Id == process.Id);
        }

        foreach (var service in _services)
        {
            service.IsSelected = result.ServicesToStop.Any(s => s.ServiceName == service.ServiceName);
        }

        UpdateSelectedCount();
        SetStatus($"Applied profile: {selectedProfile.Name}");
    }

    private void DeleteProfileButton_Click(object sender, RoutedEventArgs e)
    {
        if (ProfileComboBox.SelectedItem is not Profile selectedProfile)
        {
            MessageBox.Show("Please select a profile to delete.", "No Profile Selected", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var result = MessageBox.Show(
            $"Are you sure you want to delete the profile '{selectedProfile.Name}'?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result == MessageBoxResult.Yes)
        {
            if (_profileRepository.DeleteProfile(selectedProfile.Name))
            {
                MessageBox.Show($"Profile '{selectedProfile.Name}' deleted successfully.", "Profile Deleted", MessageBoxButton.OK, MessageBoxImage.Information);
                LoadProfiles();
            }
            else
            {
                MessageBox.Show($"Failed to delete profile '{selectedProfile.Name}'.", "Delete Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    private void UpdateUndoButton()
    {
        UndoButton.IsEnabled = _undoManager.CanUndo;
        if (_undoManager.CanUndo)
        {
            UndoButton.Content = _undoManager.GetUndoDescription();
        }
        else
        {
            UndoButton.Content = "Undo Last Action";
        }
    }

    private void SetStatus(string message)
    {
        StatusTextBlock.Text = message;
    }

    private void ProcessViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ProcessViewModel.IsSelected) && !_isUpdatingLinkedSelections)
        {
            if (sender is ProcessViewModel processVm)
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

                UpdateSelectedCount();
            }
        }
    }

    private void ServiceViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ServiceViewModel.IsSelected) && !_isUpdatingLinkedSelections)
        {
            if (sender is ServiceViewModel serviceVm && serviceVm.ProcessId != 0)
            {
                _isUpdatingLinkedSelections = true;
                try
                {
                    // Find the process hosting this service
                    var hostProcess = _processes.FirstOrDefault(p => p.Id == serviceVm.ProcessId);

                    if (hostProcess != null)
                    {
                        // If service is being selected, select the host process
                        // If service is being deselected, only deselect the process if no other services in that process are selected
                        if (serviceVm.IsSelected)
                        {
                            hostProcess.IsSelected = true;
                        }
                        else
                        {
                            // Check if any other services in the same process are still selected
                            var otherSelectedServices = _services
                                .Where(s => s.ProcessId == serviceVm.ProcessId && s.IsSelected && s != serviceVm)
                                .Any();

                            if (!otherSelectedServices)
                            {
                                hostProcess.IsSelected = false;
                            }
                        }
                    }
                }
                finally
                {
                    _isUpdatingLinkedSelections = false;
                }

                UpdateSelectedCount();
            }
        }
    }

    private void OpenFileLocation_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessesDataGrid.SelectedItem is ProcessViewModel selectedProcess)
        {
            var filePath = selectedProcess.Path;

            if (string.IsNullOrEmpty(filePath))
            {
                MessageBox.Show(
                    $"Cannot determine file location for process '{selectedProcess.Name}'.\n\nThis may be a system process with restricted access.",
                    "File Location Not Available",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            if (!File.Exists(filePath))
            {
                MessageBox.Show(
                    $"The file path does not exist:\n{filePath}",
                    "File Not Found",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            try
            {
                // Open Windows Explorer and select the file
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{filePath}\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to open file location:\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        else
        {
            MessageBox.Show(
                "Please select a process first.",
                "No Process Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void SearchOnline_Click(object sender, RoutedEventArgs e)
    {
        if (ProcessesDataGrid.SelectedItem is ProcessViewModel selectedProcess)
        {
            var processName = selectedProcess.Name;
            var searchQuery = Uri.EscapeDataString($"{processName} process what is it");

            // Build search URL based on selected search engine
            var searchUrl = _settings.DefaultSearchEngine switch
            {
                SearchEngine.Google => $"https://www.google.com/search?q={searchQuery}",
                SearchEngine.Bing => $"https://www.bing.com/search?q={searchQuery}",
                SearchEngine.DuckDuckGo => $"https://duckduckgo.com/?q={searchQuery}",
                _ => $"https://www.google.com/search?q={searchQuery}"
            };

            try
            {
                // Open default browser with search query
                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = searchUrl,
                    UseShellExecute = true
                };
                System.Diagnostics.Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Failed to open browser:\n{ex.Message}",
                    "Error",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
        else
        {
            MessageBox.Show(
                "Please select a process first.",
                "No Process Selected",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
    }

    private void ProcessSearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        FilterProcesses();
    }

    private void ServiceSearchBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        FilterServices();
    }

    private void FilterProcesses()
    {
        var searchText = ProcessSearchBox?.Text?.ToLower() ?? string.Empty;

        _processes.Clear();

        var filteredProcesses = string.IsNullOrWhiteSpace(searchText)
            ? _allProcesses
            : _allProcesses.Where(p =>
                p.Name.ToLower().Contains(searchText) ||
                (p.Description?.ToLower().Contains(searchText) ?? false) ||
                p.Id.ToString().Contains(searchText) ||
                (p.Path?.ToLower().Contains(searchText) ?? false)
            ).ToList();

        foreach (var process in filteredProcesses)
        {
            _processes.Add(process);
        }

        ProcessCountTextBlock.Text = $"{_allProcesses.Count} processes ({_processes.Count} shown)";
    }

    private void FilterServices()
    {
        var searchText = ServiceSearchBox?.Text?.ToLower() ?? string.Empty;

        _services.Clear();

        var filteredServices = string.IsNullOrWhiteSpace(searchText)
            ? _allServices
            : _allServices.Where(s =>
                s.ServiceName.ToLower().Contains(searchText) ||
                s.DisplayName.ToLower().Contains(searchText) ||
                (s.Description?.ToLower().Contains(searchText) ?? false)
            ).ToList();

        foreach (var service in filteredServices)
        {
            _services.Add(service);
        }

        ServiceCountTextBlock.Text = $"{_allServices.Count} services ({_services.Count} shown)";
    }

    private void ApplySettings()
    {
        // Apply window position and size if enabled
        if (_settings.RememberWindowPosition)
        {
            Width = _settings.WindowWidth;
            Height = _settings.WindowHeight;

            // Only restore position if it's within screen bounds
            if (_settings.WindowLeft >= 0 && _settings.WindowTop >= 0)
            {
                Left = _settings.WindowLeft;
                Top = _settings.WindowTop;
            }
        }

        // Setup auto-refresh timer
        SetupAutoRefresh();
    }

    private void SetupAutoRefresh()
    {
        // Stop existing timer if any
        _autoRefreshTimer?.Stop();
        _autoRefreshTimer = null;

        // Create new timer if auto-refresh is enabled
        if (_settings.AutoRefreshEnabled)
        {
            _autoRefreshTimer = new System.Windows.Threading.DispatcherTimer();
            _autoRefreshTimer.Interval = TimeSpan.FromSeconds(_settings.AutoRefreshIntervalSeconds);
            _autoRefreshTimer.Tick += (s, e) => LoadProcessesAndServices();
            _autoRefreshTimer.Start();
        }
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settingsWindow = new SettingsWindow(_settings);
        if (settingsWindow.ShowDialog() == true)
        {
            _settings = settingsWindow.Settings;
            _settingsRepository.SaveSettings(_settings);
            ApplySettings();
        }
    }
}
