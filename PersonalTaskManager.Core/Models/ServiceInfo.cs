using System.ServiceProcess;

namespace PersonalTaskManager.Core.Models;

public class ServiceInfo
{
    public string ServiceName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public ServiceControllerStatus Status { get; set; }
    public ServiceStartMode StartType { get; set; }
    public string? Description { get; set; }
    public int ProcessId { get; set; }
    public bool IsCritical { get; set; }

    public string StatusText => Status.ToString();
    public string StartTypeText => StartType.ToString();

    public bool IsRunning => Status == ServiceControllerStatus.Running;
    public bool IsStopped => Status == ServiceControllerStatus.Stopped;
}

public enum ServiceStartMode
{
    Automatic,
    Manual,
    Disabled,
    AutomaticDelayedStart,
    Unknown
}
