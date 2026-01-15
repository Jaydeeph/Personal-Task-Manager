using System.Windows;

namespace PersonalTaskManager.UI;

public partial class SaveProfileDialog : Window
{
    public string ProfileName { get; private set; } = string.Empty;

    public SaveProfileDialog()
    {
        InitializeComponent();
        ProfileNameTextBox.Focus();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        ProfileName = ProfileNameTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(ProfileName))
        {
            MessageBox.Show("Please enter a profile name.", "Invalid Name", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
