using System.Diagnostics;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Core.Services;

public class ProfileManager
{
    private readonly ServiceManager _serviceManager;

    public ProfileManager(ServiceManager serviceManager)
    {
        _serviceManager = serviceManager;
    }

    public Profile CreateProfile(string name, List<ProcessInfo> selectedProcesses, List<ServiceInfo> selectedServices)
    {
        return new Profile
        {
            Name = name,
            CreatedDate = DateTime.Now,
            LastModified = DateTime.Now,
            Processes = selectedProcesses.Select(p => new ProfileProcess
            {
                Name = p.ProcessName,
                Path = p.Path
            }).ToList(),
            Services = selectedServices.Select(s => new ProfileService
            {
                ServiceName = s.ServiceName,
                DisplayName = s.DisplayName,
                OriginalStartupType = s.StartType,
                WasRunning = s.IsRunning
            }).ToList()
        };
    }

    public ApplyProfileResult ApplyProfile(Profile profile, List<ProcessInfo> allProcesses, List<ServiceInfo> allServices)
    {
        var result = new ApplyProfileResult();

        foreach (var profileProcess in profile.Processes)
        {
            var matchingProcess = allProcesses.FirstOrDefault(p =>
                p.ProcessName.Equals(profileProcess.Name, StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrEmpty(profileProcess.Path) || p.Path?.Equals(profileProcess.Path, StringComparison.OrdinalIgnoreCase) == true));

            if (matchingProcess != null)
            {
                result.ProcessesToStop.Add(matchingProcess);
            }
        }

        foreach (var profileService in profile.Services)
        {
            var matchingService = allServices.FirstOrDefault(s =>
                s.ServiceName.Equals(profileService.ServiceName, StringComparison.OrdinalIgnoreCase));

            if (matchingService != null)
            {
                result.ServicesToStop.Add(matchingService);
            }
        }

        return result;
    }

    public RestoreProfileResult RestoreProfile(Profile profile)
    {
        var result = new RestoreProfileResult { Success = true };
        var errors = new List<string>();

        foreach (var service in profile.Services)
        {
            try
            {
                _serviceManager.ChangeServiceStartMode(service.ServiceName, service.OriginalStartupType);

                if (service.WasRunning)
                {
                    var started = _serviceManager.StartService(service.ServiceName);
                    if (!started)
                    {
                        errors.Add($"Failed to start service: {service.DisplayName}");
                    }
                }
            }
            catch (Exception ex)
            {
                errors.Add($"Error restoring service {service.DisplayName}: {ex.Message}");
                Debug.WriteLine($"Error restoring service {service.ServiceName}: {ex.Message}");
            }
        }

        if (errors.Any())
        {
            result.Success = false;
            result.Message = string.Join(Environment.NewLine, errors);
        }
        else
        {
            result.Message = $"Successfully restored {profile.Services.Count} service(s)";
        }

        return result;
    }
}

public class ApplyProfileResult
{
    public List<ProcessInfo> ProcessesToStop { get; set; } = new();
    public List<ServiceInfo> ServicesToStop { get; set; } = new();
}

public class RestoreProfileResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
}
