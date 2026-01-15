using System.Diagnostics;
using System.Text.Json;
using PersonalTaskManager.Core.Models;

namespace PersonalTaskManager.Data.Repositories;

public class ProfileRepository
{
    private readonly string _profilesDirectory;
    private readonly JsonSerializerOptions _jsonOptions;

    public ProfileRepository()
    {
        var appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _profilesDirectory = Path.Combine(appDataPath, "PersonalTaskManager", "Profiles");

        if (!Directory.Exists(_profilesDirectory))
        {
            Directory.CreateDirectory(_profilesDirectory);
        }

        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true
        };
    }

    public bool SaveProfile(Profile profile)
    {
        try
        {
            profile.LastModified = DateTime.Now;
            var fileName = GetSafeFileName(profile.Name);
            var filePath = Path.Combine(_profilesDirectory, $"{fileName}.json");

            var json = JsonSerializer.Serialize(profile, _jsonOptions);
            File.WriteAllText(filePath, json);

            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error saving profile {profile.Name}: {ex.Message}");
            return false;
        }
    }

    public Profile? LoadProfile(string profileName)
    {
        try
        {
            var fileName = GetSafeFileName(profileName);
            var filePath = Path.Combine(_profilesDirectory, $"{fileName}.json");

            if (!File.Exists(filePath))
            {
                return null;
            }

            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<Profile>(json, _jsonOptions);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error loading profile {profileName}: {ex.Message}");
            return null;
        }
    }

    public List<Profile> GetAllProfiles()
    {
        var profiles = new List<Profile>();

        try
        {
            var files = Directory.GetFiles(_profilesDirectory, "*.json");

            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file);
                    var profile = JsonSerializer.Deserialize<Profile>(json, _jsonOptions);

                    if (profile != null)
                    {
                        profiles.Add(profile);
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Error loading profile from {file}: {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error getting all profiles: {ex.Message}");
        }

        return profiles.OrderBy(p => p.Name).ToList();
    }

    public bool DeleteProfile(string profileName)
    {
        try
        {
            var fileName = GetSafeFileName(profileName);
            var filePath = Path.Combine(_profilesDirectory, $"{fileName}.json");

            if (File.Exists(filePath))
            {
                File.Delete(filePath);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error deleting profile {profileName}: {ex.Message}");
            return false;
        }
    }

    public bool ProfileExists(string profileName)
    {
        var fileName = GetSafeFileName(profileName);
        var filePath = Path.Combine(_profilesDirectory, $"{fileName}.json");
        return File.Exists(filePath);
    }

    public string GetProfilesDirectory()
    {
        return _profilesDirectory;
    }

    private string GetSafeFileName(string fileName)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        var safeName = string.Join("_", fileName.Split(invalidChars, StringSplitOptions.RemoveEmptyEntries));
        return safeName;
    }
}
