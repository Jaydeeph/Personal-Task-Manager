using System.Diagnostics;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Core.Services;

public class ProcessManager
{
    public List<ProcessInfo> GetAllProcesses()
    {
        var processes = new List<ProcessInfo>();

        try
        {
            foreach (var process in Process.GetProcesses())
            {
                try
                {
                    var processInfo = new ProcessInfo
                    {
                        Id = process.Id,
                        Name = process.ProcessName,
                        ProcessName = process.ProcessName,
                        MemoryUsage = process.WorkingSet64,
                        CpuUsage = 0,
                        StartTime = process.StartTime,
                        IsSystemProcess = IsSystemProcess(process)
                    };

                    try
                    {
                        processInfo.Path = process.MainModule?.FileName;

                        if (!string.IsNullOrEmpty(processInfo.Path))
                        {
                            var versionInfo = System.Diagnostics.FileVersionInfo.GetVersionInfo(processInfo.Path);
                            processInfo.Description = versionInfo.FileDescription;
                        }
                    }
                    catch
                    {
                        processInfo.Path = null;
                        processInfo.Description = null;
                    }

                    try
                    {
                        processInfo.WindowTitle = process.MainWindowTitle;
                    }
                    catch
                    {
                        processInfo.WindowTitle = null;
                    }

                    processes.Add(processInfo);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error accessing process {process.ProcessName}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error enumerating processes: {ex.Message}");
        }

        return processes.OrderBy(p => p.Name).ToList();
    }

    public bool KillProcess(int processId, bool killTree = true)
    {
        try
        {
            var process = Process.GetProcessById(processId);
            process.Kill(killTree);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error killing process {processId}: {ex.Message}");
            return false;
        }
    }

    public bool KillProcesses(List<int> processIds, bool killTree = true)
    {
        bool allSuccess = true;
        foreach (var processId in processIds)
        {
            if (!KillProcess(processId, killTree))
            {
                allSuccess = false;
            }
        }
        return allSuccess;
    }

    public bool RestartProcess(string? executablePath)
    {
        if (string.IsNullOrEmpty(executablePath) || !File.Exists(executablePath))
        {
            return false;
        }

        try
        {
            Process.Start(executablePath);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error restarting process {executablePath}: {ex.Message}");
            return false;
        }
    }

    private bool IsSystemProcess(Process process)
    {
        try
        {
            var path = process.MainModule?.FileName;
            if (path != null)
            {
                var systemPaths = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.Windows),
                    Environment.GetFolderPath(Environment.SpecialFolder.System)
                };

                return systemPaths.Any(sysPath =>
                    path.StartsWith(sysPath, StringComparison.OrdinalIgnoreCase));
            }
        }
        catch
        {
        }

        return false;
    }
}
