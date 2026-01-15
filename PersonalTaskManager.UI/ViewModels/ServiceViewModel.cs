using CommunityToolkit.Mvvm.ComponentModel;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.UI.ViewModels;

public partial class ServiceViewModel : ObservableObject
{
    private readonly ServiceInfo _serviceInfo;

    [ObservableProperty]
    private bool _isSelected;

    public ServiceViewModel(ServiceInfo serviceInfo)
    {
        _serviceInfo = serviceInfo;
    }

    public string ServiceName => _serviceInfo.ServiceName;
    public string DisplayName => _serviceInfo.DisplayName;
    public string? Description => _serviceInfo.Description;
    public int ProcessId => _serviceInfo.ProcessId;
    public string StatusText => _serviceInfo.StatusText;
    public string StartTypeText => _serviceInfo.StartTypeText;
    public bool IsCritical => _serviceInfo.IsCritical;
    public bool IsRunning => _serviceInfo.IsRunning;
    public ServiceInfo ServiceInfo => _serviceInfo;
}
