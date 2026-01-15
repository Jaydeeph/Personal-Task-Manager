using CommunityToolkit.Mvvm.ComponentModel;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.UI.ViewModels;

public partial class ProcessViewModel : ObservableObject
{
    private readonly ProcessInfo _processInfo;

    [ObservableProperty]
    private bool _isSelected;

    public ProcessViewModel(ProcessInfo processInfo)
    {
        _processInfo = processInfo;
    }

    public int Id => _processInfo.Id;
    public string Name => _processInfo.Name;
    public string ProcessName => _processInfo.ProcessName;
    public string? Path => _processInfo.Path;
    public string? Description => _processInfo.Description;
    public long MemoryUsage => _processInfo.MemoryUsage;
    public string MemoryUsageFormatted => _processInfo.MemoryUsageFormatted;
    public double CpuUsage => _processInfo.CpuUsage;
    public bool IsCritical => _processInfo.IsCritical;
    public bool IsSystemProcess => _processInfo.IsSystemProcess;
    public ProcessInfo ProcessInfo => _processInfo;
}
