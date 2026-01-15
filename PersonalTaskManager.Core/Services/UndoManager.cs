using System.Diagnostics;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Core.Services;

public class UndoManager
{
    private UndoAction? _lastAction;
    private readonly ServiceManager _serviceManager;
    private readonly ProcessManager _processManager;

    public bool CanUndo => _lastAction != null;

    public UndoManager(ServiceManager serviceManager, ProcessManager processManager)
    {
        _serviceManager = serviceManager;
        _processManager = processManager;
    }

    public void RecordAction(List<ProcessInfo> killedProcesses, List<ServiceInfo> stoppedServices)
    {
        _lastAction = new UndoAction
        {
            Timestamp = DateTime.Now,
            KilledProcesses = killedProcesses.Select(p => new UndoProcessInfo
            {
                Name = p.ProcessName,
                Path = p.Path
            }).ToList(),
            StoppedServices = stoppedServices.Select(s => new UndoServiceInfo
            {
                ServiceName = s.ServiceName,
                DisplayName = s.DisplayName,
                OriginalStartMode = s.StartType,
                WasRunning = s.IsRunning
            }).ToList()
        };
    }

    public UndoResult PerformUndo()
    {
        if (_lastAction == null)
        {
            return new UndoResult { Success = false, Message = "No action to undo" };
        }

        var result = new UndoResult { Success = true };
        var errors = new List<string>();

        foreach (var service in _lastAction.StoppedServices)
        {
            try
            {
                if (service.WasRunning)
                {
                    var started = _serviceManager.StartService(service.ServiceName);
                    if (!started)
                    {
                        errors.Add($"Failed to start service: {service.DisplayName}");
                    }
                }

                if (service.OriginalStartMode != ServiceStartMode.Unknown)
                {
                    _serviceManager.ChangeServiceStartMode(service.ServiceName, service.OriginalStartMode);
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Error restoring service {service.DisplayName}: {ex.Message}");
                Debug.WriteLine($"Error in undo for service {service.ServiceName}: {ex.Message}");
            }
        }

        foreach (var process in _lastAction.KilledProcesses)
        {
            try
            {
                if (!string.IsNullOrEmpty(process.Path))
                {
                    var restarted = _processManager.RestartProcess(process.Path);
                    if (!restarted)
                    {
                        errors.Add($"Failed to restart process: {process.Name} (path may be invalid or require additional arguments)");
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Error restarting process {process.Name}: {ex.Message}");
                Debug.WriteLine($"Error in undo for process {process.Name}: {ex.Message}");
            }
        }

        if (errors.Any())
        {
            result.Success = false;
            result.Message = string.Join(Environment.NewLine, errors);
        }
        else
        {
            result.Message = "Successfully undone last action";
        }

        ClearUndoHistory();

        return result;
    }

    public void ClearUndoHistory()
    {
        _lastAction = null;
    }

    public string GetUndoDescription()
    {
        if (_lastAction == null)
        {
            return "No action to undo";
        }

        var parts = new List<string>();

        if (_lastAction.KilledProcesses.Any())
        {
            parts.Add($"{_lastAction.KilledProcesses.Count} process(es)");
        }

        if (_lastAction.StoppedServices.Any())
        {
            parts.Add($"{_lastAction.StoppedServices.Count} service(s)");
        }

        return $"Undo: Restore {string.Join(" and ", parts)}";
    }
}

public class UndoAction
{
    public DateTime Timestamp { get; set; }
    public List<UndoProcessInfo> KilledProcesses { get; set; } = new();
    public List<UndoServiceInfo> StoppedServices { get; set; } = new();
}

public class UndoProcessInfo
{
    public string Name { get; set; } = string.Empty;
    public string? Path { get; set; }
}

public class UndoServiceInfo
{
    public string ServiceName { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public ServiceStartMode OriginalStartMode { get; set; }
    public bool WasRunning { get; set; }
}

public class UndoResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
