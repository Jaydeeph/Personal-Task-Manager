namespace PersonalTaskManager.Core.Models;

public class Profile
{
    public string Name { get; set; } = string.Empty;
    public DateTime CreatedDate { get; set; }
    public DateTime LastModified { get; set; }
    public List<ProfileProcess> Processes { get; set; } = new();
    public List<ProfileService> Services { get; set; } = new();
}

public class ProfileProcess
{
    public string Name { get; set; } = string.Empty;
    public string? Path { get; set; }
}

public class ProfileService
{
    public string ServiceName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public ServiceStartMode OriginalStartupType { get; set; }
    public bool WasRunning { get; set; }
}
