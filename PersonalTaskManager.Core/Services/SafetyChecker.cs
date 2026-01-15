using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Core.Services;

public class SafetyChecker
{
    private static readonly HashSet<string> CriticalProcessNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "System",
        "Registry",
        "smss",
        "csrss",
        "wininit",
        "services",
        "lsass",
        "svchost",
        "winlogon",
        "explorer",
        "dwm",
        "RuntimeBroker",
        "dllhost",
        "taskhostw",
        "sihost",
        "fontdrvhost",
        "conhost",
        "audiodg",
        "spoolsv",
        "SearchIndexer",
        "MsMpEng",
        "NisSrv",
        "SecurityHealthService",
        "SgrmBroker",
        "System Idle Process",
        "Idle"
    };

    private static readonly HashSet<string> CriticalServiceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "EventLog",
        "RpcSs",
        "DcomLaunch",
        "PlugPlay",
        "Power",
        "ProfSvc",
        "BFE",
        "BITS",
        "CryptSvc",
        "Dhcp",
        "Dnscache",
        "EventSystem",
        "gpsvc",
        "LanmanServer",
        "LanmanWorkstation",
        "MMCSS",
        "NlaSvc",
        "nsi",
        "Schedule",
        "SENS",
        "ShellHWDetection",
        "SystemEventsBroker",
        "Themes",
        "UserManager",
        "W32Time",
        "Wcmsvc",
        "WinDefend",
        "WinHttpAutoProxySvc",
        "Winmgmt",
        "WpnService",
        "wscsvc",
        "WSearch",
        "wuauserv",
        "AudioSrv",
        "AudioEndpointBuilder",
        "Appinfo",
        "mpssvc",
        "SamSs",
        "VaultSvc",
        "WinRM",
        "TrustedInstaller"
    };

    public bool IsProcessCritical(ProcessInfo process)
    {
        return CriticalProcessNames.Contains(process.ProcessName) || process.IsSystemProcess;
    }

    public bool IsServiceCritical(ServiceInfo service)
    {
        return CriticalServiceNames.Contains(service.ServiceName);
    }

    public void MarkCriticalProcesses(List<ProcessInfo> processes)
    {
        foreach (var process in processes)
        {
            process.IsCritical = IsProcessCritical(process);
        }
    }

    public void MarkCriticalServices(List<ServiceInfo> services)
    {
        foreach (var service in services)
        {
            service.IsCritical = IsServiceCritical(service);
        }
    }

    public List<string> GetCriticalWarnings(List<ProcessInfo> selectedProcesses, List<ServiceInfo> selectedServices)
    {
        var warnings = new List<string>();

        var criticalProcesses = selectedProcesses.Where(IsProcessCritical).ToList();
        var criticalServices = selectedServices.Where(IsServiceCritical).ToList();

        if (criticalProcesses.Any())
        {
            warnings.Add($"You have selected {criticalProcesses.Count} critical process(es): {string.Join(", ", criticalProcesses.Select(p => p.ProcessName))}");
            warnings.Add("Stopping these processes may cause system instability or crashes.");
        }

        if (criticalServices.Any())
        {
            warnings.Add($"You have selected {criticalServices.Count} critical service(s): {string.Join(", ", criticalServices.Select(s => s.DisplayName))}");
            warnings.Add("Stopping these services may cause system instability or loss of functionality.");
        }

        return warnings;
    }

    public bool ShouldWarnUser(List<ProcessInfo> selectedProcesses, List<ServiceInfo> selectedServices)
    {
        return selectedProcesses.Any(IsProcessCritical) || selectedServices.Any(IsServiceCritical);
    }
}
