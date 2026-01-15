using System.Windows;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.UI;

public partial class SettingsWindow : Window
{
    public AppSettings Settings { get; private set; }

    public SettingsWindow(AppSettings currentSettings)
    {
        InitializeComponent();

        Settings = currentSettings;
        LoadSettings();
    }

    private void LoadSettings()
    {
        // Refresh Settings
        AutoRefreshCheckBox.IsChecked = Settings.AutoRefreshEnabled;
        RefreshIntervalTextBox.Text = Settings.AutoRefreshIntervalSeconds.ToString();

        // Safety Settings
        ShowCriticalWarningsCheckBox.IsChecked = Settings.ShowCriticalWarnings;
        ConfirmBeforeStoppingCheckBox.IsChecked = Settings.ConfirmBeforeStopping;

        // Search Settings
        SearchEngineComboBox.SelectedIndex = (int)Settings.DefaultSearchEngine;

        // Display Settings
        ShowSystemProcessesCheckBox.IsChecked = Settings.ShowSystemProcesses;
        RememberWindowPositionCheckBox.IsChecked = Settings.RememberWindowPosition;
    }

    private void AutoRefreshCheckBox_CheckedChanged(object sender, RoutedEventArgs e)
    {
        // This is handled by binding in XAML
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        // Validate refresh interval
        if (!int.TryParse(RefreshIntervalTextBox.Text, out int refreshInterval) || refreshInterval < 1)
        {
            MessageBox.Show(
                "Refresh interval must be a positive number (minimum 1 second).",
                "Invalid Input",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        if (refreshInterval < 3)
        {
            var result = MessageBox.Show(
                "A refresh interval less than 3 seconds may impact performance.\n\nContinue anyway?",
                "Performance Warning",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result != MessageBoxResult.Yes)
            {
                return;
            }
        }

        // Save settings
        Settings.AutoRefreshEnabled = AutoRefreshCheckBox.IsChecked == true;
        Settings.AutoRefreshIntervalSeconds = refreshInterval;
        Settings.ShowCriticalWarnings = ShowCriticalWarningsCheckBox.IsChecked == true;
        Settings.ConfirmBeforeStopping = ConfirmBeforeStoppingCheckBox.IsChecked == true;
        Settings.DefaultSearchEngine = (SearchEngine)SearchEngineComboBox.SelectedIndex;
        Settings.ShowSystemProcesses = ShowSystemProcessesCheckBox.IsChecked == true;
        Settings.RememberWindowPosition = RememberWindowPositionCheckBox.IsChecked == true;

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
