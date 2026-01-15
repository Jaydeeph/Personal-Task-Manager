using System.Diagnostics;
using System.Management;
using System.ServiceProcess;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Core.Services;

public class ServiceManager
{
    private const int ServiceTimeoutMilliseconds = 30000;

    public List<ServiceInfo> GetAllServices()
    {
        var services = new List<ServiceInfo>();

        try
        {
            foreach (var service in ServiceController.GetServices())
            {
                try
                {
                    var serviceInfo = new ServiceInfo
                    {
                        ServiceName = service.ServiceName,
                        DisplayName = service.DisplayName,
                        Status = service.Status,
                        StartType = GetServiceStartMode(service.ServiceName)
                    };

                    // Get additional info from WMI
                    var wmiInfo = GetServiceWmiInfo(service.ServiceName);
                    if (wmiInfo != null)
                    {
                        serviceInfo.Description = wmiInfo.Description;
                        serviceInfo.ProcessId = wmiInfo.ProcessId;
                    }

                    services.Add(serviceInfo);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error accessing service {service.ServiceName}: {ex.Message}");
                }
                finally
                {
                    service.Dispose();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error enumerating services: {ex.Message}");
        }

        return services.OrderBy(s => s.DisplayName).ToList();
    }

    public bool StopService(string serviceName)
    {
        try
        {
            using var service = new ServiceController(serviceName);
            if (service.Status == ServiceControllerStatus.Running)
            {
                service.Stop();
                service.WaitForStatus(ServiceControllerStatus.Stopped,
                    TimeSpan.FromMilliseconds(ServiceTimeoutMilliseconds));
                return true;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error stopping service {serviceName}: {ex.Message}");
            return false;
        }
    }

    public bool StartService(string serviceName)
    {
        try
        {
            using var service = new ServiceController(serviceName);
            if (service.Status == ServiceControllerStatus.Stopped)
            {
                service.Start();
                service.WaitForStatus(ServiceControllerStatus.Running,
                    TimeSpan.FromMilliseconds(ServiceTimeoutMilliseconds));
                return true;
            }
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error starting service {serviceName}: {ex.Message}");
            return false;
        }
    }

    public bool ChangeServiceStartMode(string serviceName, Models.ServiceStartMode startMode)
    {
        try
        {
            var wmiStartMode = ConvertToWmiStartMode(startMode);
            using var managementObject = new ManagementObject($"Win32_Service.Name='{serviceName}'");
            var parameters = new object[] { wmiStartMode };
            managementObject.InvokeMethod("ChangeStartMode", parameters);
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error changing service {serviceName} start mode: {ex.Message}");
            return false;
        }
    }

    public Models.ServiceStartMode GetServiceStartMode(string serviceName)
    {
        try
        {
            using var managementObject = new ManagementObject($"Win32_Service.Name='{serviceName}'");
            managementObject.Get();
            var startMode = managementObject["StartMode"]?.ToString();

            return startMode switch
            {
                "Auto" => Models.ServiceStartMode.Automatic,
                "Manual" => Models.ServiceStartMode.Manual,
                "Disabled" => Models.ServiceStartMode.Disabled,
                "Delayed Auto Start" => Models.ServiceStartMode.AutomaticDelayedStart,
                _ => Models.ServiceStartMode.Unknown
            };
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error getting service {serviceName} start mode: {ex.Message}");
            return Models.ServiceStartMode.Unknown;
        }
    }

    public ServiceInfo? GetServiceInfo(string serviceName)
    {
        try
        {
            using var service = new ServiceController(serviceName);
            return new ServiceInfo
            {
                ServiceName = service.ServiceName,
                DisplayName = service.DisplayName,
                Status = service.Status,
                StartType = GetServiceStartMode(service.ServiceName)
            };
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error getting service info for {serviceName}: {ex.Message}");
            return null;
        }
    }

    private ServiceWmiInfo? GetServiceWmiInfo(string serviceName)
    {
        try
        {
            using var managementObject = new ManagementObject($"Win32_Service.Name='{serviceName}'");
            managementObject.Get();

            var description = managementObject["Description"]?.ToString();
            var processIdObj = managementObject["ProcessId"];
            var processId = processIdObj != null ? Convert.ToInt32(processIdObj) : 0;

            return new ServiceWmiInfo
            {
                Description = description,
                ProcessId = processId
            };
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error getting WMI info for service {serviceName}: {ex.Message}");
            return null;
        }
    }

    private string ConvertToWmiStartMode(Models.ServiceStartMode startMode)
    {
        return startMode switch
        {
            Models.ServiceStartMode.Automatic => "Automatic",
            Models.ServiceStartMode.Manual => "Manual",
            Models.ServiceStartMode.Disabled => "Disabled",
            Models.ServiceStartMode.AutomaticDelayedStart => "Automatic",
            _ => "Manual"
        };
    }
}

internal class ServiceWmiInfo
{
    public string? Description { get; set; }
    public int ProcessId { get; set; }
}
