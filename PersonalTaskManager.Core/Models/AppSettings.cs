namespace PersonalTaskManager.Core.Models;

public class AppSettings
{
    // Refresh Settings
    public bool AutoRefreshEnabled { get; set; } = false;
    public int AutoRefreshIntervalSeconds { get; set; } = 5;

    // Safety Settings
    public bool ShowCriticalWarnings { get; set; } = true;
    public bool ConfirmBeforeStopping { get; set; } = true;

    // UI Settings
    public bool RememberWindowPosition { get; set; } = true;
    public double WindowWidth { get; set; } = 1200;
    public double WindowHeight { get; set; } = 700;
    public double WindowLeft { get; set; } = 100;
    public double WindowTop { get; set; } = 100;

    // Search Settings
    public SearchEngine DefaultSearchEngine { get; set; } = SearchEngine.Google;

    // Display Settings
    public bool ShowSystemProcesses { get; set; } = true;
}

public enum SearchEngine
{
    Google,
    Bing,
    DuckDuckGo
}
